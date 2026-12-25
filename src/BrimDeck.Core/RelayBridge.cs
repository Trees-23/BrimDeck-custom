using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace BrimDeck.Core;

/// <summary>Versioned private-stdio client for the isolated CC Switch environment worker.</summary>
public sealed class RelayBridge(string executable, string manifest)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    public Task<RelayCatalog> CatalogAsync(CancellationToken ct = default) => SendAsync<RelayCatalog>("catalog", null, null, null, ct);
    public Task<RelayState> StateAsync(RelayTarget target, CancellationToken ct = default) => SendAsync<RelayState>("state", target, null, null, ct);
    public Task<RelayState> SwitchAsync(RelayTarget target, string profile, string revision, CancellationToken ct = default)
        => SendAsync<RelayState>("switch", target, profile, revision, ct);
    public Task<RelayState> RestoreAsync(RelayTarget target, string revision, CancellationToken ct = default)
        => SendAsync<RelayState>("restore", target, null, revision, ct);

    private async Task<T> SendAsync<T>(string operation, RelayTarget? target, string? profileId, string? revision, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(manifest)) throw new RelayBridgeException("invalid_path");
        var requestId = Guid.NewGuid().ToString("N");
        var request = JsonSerializer.Serialize(new { version = 1, requestId, operation,
            environment = target?.Environment, tool = target?.Tool, profileId, expectedRevision = revision }, Json);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8 };
        start.ArgumentList.Add("--manifest"); start.ArgumentList.Add(manifest);
        using var child = new Process { StartInfo = start };
        try
        {
            if (!child.Start()) throw new RelayBridgeException("worker_unavailable");
            // Errors from the native worker are fixed codes. Drain stderr without retaining it.
            var drain = DrainAsync(child.StandardError, deadline.Token);
            await child.StandardInput.WriteLineAsync(request.AsMemory(), deadline.Token);
            child.StandardInput.Close();
            var response = await ReadBoundedLineAsync(child.StandardOutput, deadline.Token);
            await child.WaitForExitAsync(deadline.Token);
            await drain;
            if (child.ExitCode != 0 || response is null) throw new RelayBridgeException("worker_failed");
            using var doc = JsonDocument.Parse(response);
            var root = doc.RootElement;
            if (root.GetProperty("version").GetInt32() != 1 || root.GetProperty("requestId").GetString() != requestId)
                throw new RelayBridgeException("protocol_mismatch");
            if (!root.GetProperty("ok").GetBoolean()) throw new RelayBridgeException(root.GetProperty("error").GetString() ?? "worker_error");
            return root.GetProperty("data").Deserialize<T>(Json) ?? throw new RelayBridgeException("invalid_response");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new RelayBridgeException("worker_timeout"); }
        catch (System.ComponentModel.Win32Exception) { throw new RelayBridgeException("worker_unavailable"); }
        finally
        {
            try { if (child.Id > 0 && !child.HasExited) child.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }
    private static async Task DrainAsync(StreamReader reader, CancellationToken ct)
    {
        var buffer = new char[1024];
        while (await reader.ReadAsync(buffer, ct) > 0) { }
    }
    private static async Task<string?> ReadBoundedLineAsync(StreamReader reader, CancellationToken ct)
    {
        var text = new StringBuilder(); var buffer = new char[1];
        while (await reader.ReadAsync(buffer, ct) > 0)
        {
            if (buffer[0] == '\n') return text.ToString().TrimEnd('\r');
            if (text.Length >= 1_000_000) throw new RelayBridgeException("response_too_large");
            text.Append(buffer[0]);
        }
        return text.Length > 0 ? text.ToString() : null;
    }
}

public sealed class RelayBridgeException(string code) : Exception(code) { public string Code { get; } = code; }
public sealed record RelayTarget(string Environment, string Tool)
{
    public string Label => $"{(Environment == "windows" ? "Windows" : Environment.Replace("wsl:", "WSL · "))} / {(Tool == "codex" ? "Codex" : "Claude Code")}";
}
public sealed record RelayProfile(string Id, string Group, string Name, string Tool, string Model)
{
    public string Label => $"{Group} / {Name} · {Model}";
}
public sealed record RelayCatalog(string Mode, List<RelayTarget> Targets, List<RelayProfile> Profiles);
public sealed record RelayState(string Environment, string Tool, string Revision, string? ProfileId, bool ExternalChange, bool RestartRequired);
