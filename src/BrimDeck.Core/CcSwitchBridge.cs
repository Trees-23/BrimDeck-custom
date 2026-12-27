using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace BrimDeck.Core;

public sealed record CcSwitchReference(string Environment, string EnvironmentId, string Tool, string ProviderId);
public sealed record CcSwitchProvider(string Id, string Name, bool Official, string? Station);
public sealed record CcSwitchTarget(string Environment, string? EnvironmentId, string Tool, bool Available,
    string? CurrentProviderId, string? Revision, List<CcSwitchProvider> Providers, string? UsageDirectory = null);
public sealed record CcSwitchImport(string Id, CcSwitchReference Reference);
public sealed record CcSwitchCatalog(List<CcSwitchTarget> Targets, List<CcSwitchImport> Imports)
{
    public CcSwitchTarget? Target(CcSwitchReference reference) => Targets.FirstOrDefault(target => target.Available &&
        target.Environment == reference.Environment && target.EnvironmentId == reference.EnvironmentId && target.Tool == reference.Tool);
    public CcSwitchProvider? Provider(CcSwitchReference reference) => Target(reference)?.Providers.FirstOrDefault(row => row.Id == reference.ProviderId);
}
public sealed record CcSwitchUseResult(List<string> Warnings, CcSwitchCatalog Catalog);
public sealed record CcSwitchQuota(CcSwitchReference Reference, bool Official, JsonElement Subscription, JsonElement Balance, JsonElement Periods);
public sealed class CcSwitchBridgeException(string code) : Exception(code) { public string Code { get; } = code; }

public interface ICcSwitchBridge
{
    Task<CcSwitchCatalog> CatalogAsync(CancellationToken ct = default);
    Task<CcSwitchQuota> QuotaAsync(CcSwitchReference reference, CancellationToken ct = default);
    Task<CcSwitchUseResult> UseAsync(CcSwitchReference reference, string revision, CancellationToken ct = default);
    Task<bool> AcknowledgeImportAsync(string id, CancellationToken ct = default);
}
public sealed class CcSwitchBridge(string discoveryPath) : ICcSwitchBridge
{
    internal static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    public Task<CcSwitchCatalog> CatalogAsync(CancellationToken ct = default) => SendAsync<CcSwitchCatalog>("catalog", null, null, null, ct);
    public Task<CcSwitchQuota> QuotaAsync(CcSwitchReference reference, CancellationToken ct = default) => SendAsync<CcSwitchQuota>("quota", reference, null, null, ct);
    public Task<CcSwitchUseResult> UseAsync(CcSwitchReference reference, string revision, CancellationToken ct = default)
        => SendAsync<CcSwitchUseResult>("switch", reference, revision, null, ct);
    public Task<bool> AcknowledgeImportAsync(string id, CancellationToken ct = default) => SendAsync<bool>("ackImport", null, null, id, ct);

    private async Task<T> SendAsync<T>(string operation, CcSwitchReference? reference, string? revision, string? intentId, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        bool sent = false;
        try
        {
            if (!Path.IsPathFullyQualified(discoveryPath)) throw new CcSwitchBridgeException("discovery_invalid");
            var info = new FileInfo(discoveryPath);
            if (!info.Exists || info.Length > 16_384) throw new CcSwitchBridgeException("bridge_offline");
            using var discovery = JsonDocument.Parse(await File.ReadAllTextAsync(discoveryPath, deadline.Token));
            string name = discovery.RootElement.GetProperty("pipeName").GetString() ?? "";
            if (discovery.RootElement.GetProperty("version").GetInt32() != 1 || !name.StartsWith("cc-switch-brimdeck-", StringComparison.Ordinal)
                || name.Length > 128 || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')) throw new CcSwitchBridgeException("protocol_mismatch");
            using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(3_000, deadline.Token);
            string id = Guid.NewGuid().ToString("N");
            byte[] request = JsonSerializer.SerializeToUtf8Bytes(new { version = 1, requestId = id, operation, reference, expectedRevision = revision, intentId }, Json);
            if (request.Length > 65_535) throw new CcSwitchBridgeException("request_too_large");
            // From the first byte onwards, a lost response cannot prove non-use.
            sent = true;
            await pipe.WriteAsync(request, deadline.Token);
            await pipe.WriteAsync(new byte[] { (byte)'\n' }, deadline.Token);
            await pipe.FlushAsync(deadline.Token);
            sent = true;
            using var reader = new StreamReader(pipe, new UTF8Encoding(false, true), false, 4096, leaveOpen: true);
            var line = new StringBuilder();
            var buffer = new char[4096];
            bool ended = false;
            while (!ended)
            {
                int count = await reader.ReadAsync(buffer, deadline.Token);
                if (count == 0) throw new IOException("incomplete response");
                int newline = Array.IndexOf(buffer, '\n', 0, count);
                int used = newline < 0 ? count : newline;
                if (line.Length + used > 4_000_000) throw new CcSwitchBridgeException("response_too_large");
                line.Append(buffer, 0, used); ended = newline >= 0;
            }
            using var response = JsonDocument.Parse(line.ToString());
            var root = response.RootElement;
            if (root.GetProperty("version").GetInt32() != 1 || root.GetProperty("requestId").GetString() != id) throw new CcSwitchBridgeException("protocol_mismatch");
            if (!root.GetProperty("ok").GetBoolean()) throw new CcSwitchBridgeException(root.GetProperty("error").GetProperty("code").GetString() ?? "operation_failed");
            return root.GetProperty("data").Deserialize<T>(Json) ?? throw new CcSwitchBridgeException("response_invalid");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new CcSwitchBridgeException(sent && operation == "switch" ? "result_unknown" : "bridge_timeout"); }
        catch (OperationCanceledException) when (sent && operation == "switch") { throw new CcSwitchBridgeException("result_unknown"); }
        catch (TimeoutException) { throw new CcSwitchBridgeException("bridge_offline"); }
        catch (IOException) { throw new CcSwitchBridgeException(sent && operation == "switch" ? "result_unknown" : "bridge_offline"); }
        catch (UnauthorizedAccessException) { throw new CcSwitchBridgeException("bridge_denied"); }
        catch (CcSwitchBridgeException ex) when (sent && operation == "switch" && ex.Code is "response_invalid" or "response_too_large" or "protocol_mismatch") { throw new CcSwitchBridgeException("result_unknown"); }
        catch (JsonException) { throw new CcSwitchBridgeException(sent && operation == "switch" ? "result_unknown" : "response_invalid"); }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException) { throw new CcSwitchBridgeException(sent && operation == "switch" ? "result_unknown" : "response_invalid"); }
    }
}
