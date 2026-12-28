using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BrimDeck.Core;

internal static class CcSwitchTests
{
    private static readonly CcSwitchReference Windows = new("windows", "windows-id", "codex", "a");
    private static readonly CcSwitchReference Wsl = new("wsl", "wsl-id", "codex", "a");
    private sealed class Bridge : ICcSwitchBridge
    {
        internal CcSwitchCatalog Catalog = new([
            new("windows", "windows-id", "codex", true, "b", "r1", [new("a", "原名", false, "station"), new("b", "备用", false, "station")]),
            new("wsl", "wsl-id", "codex", true, "b", "r-wsl", [new("a", "WSL 名称", false, "station")])
        ], []);
        internal int Switches, Acks, Queries;
        internal string? Failure;
        internal string? SwitchFailure;
        internal string? QuotaFailure;
        internal TaskCompletionSource<CcSwitchQuota>? DeferredQuota;
        internal readonly List<CcSwitchReference> Uses = [];
        public Task<CcSwitchCatalog> CatalogAsync(CancellationToken ct = default) => Failure is { } error ? Task.FromException<CcSwitchCatalog>(new CcSwitchBridgeException(error)) : Task.FromResult(Catalog);
        public Task<bool> AcknowledgeImportAsync(string id, CancellationToken ct = default) { Acks++; Catalog = Catalog with { Imports = Catalog.Imports.Where(row => row.Id != id).ToList() }; return Task.FromResult(true); }
        public Task<CcSwitchQuota> QuotaAsync(CcSwitchReference reference, CancellationToken ct = default)
        {
            Queries++;
            if (DeferredQuota is not null) return DeferredQuota.Task;
            if (QuotaFailure is { } error) return Task.FromException<CcSwitchQuota>(new CcSwitchBridgeException(error));
            return Task.FromResult(new CcSwitchQuota(reference, false, default, JsonSerializer.SerializeToElement(new { available = true, data = new[] { new { remaining = 12, unit = "USD" } } }),
                JsonSerializer.SerializeToElement(new { items = new[] { new { days = 1, actualCost = (decimal?)null, totalTokens = 20, requests = 2 } } })));
        }
        public Task<CcSwitchUseResult> UseAsync(CcSwitchReference reference, string revision, CancellationToken ct = default)
        {
            Switches++; Uses.Add(reference);
            if (SwitchFailure is { } error) throw new CcSwitchBridgeException(error);
            if (Catalog.Target(reference)?.Revision != revision) throw new CcSwitchBridgeException("revision_conflict");
            Catalog = Catalog with { Targets = Catalog.Targets.Select(target => target.Environment == reference.Environment ? target with { CurrentProviderId = reference.ProviderId, Revision = "r2" } : target).ToList() };
            return Task.FromResult(new CcSwitchUseResult([], Catalog));
        }
    }
    internal static async Task Run(string root, Action<string, bool> check)
    {
        foreach(var (number,text) in new (decimal,string)[]{(0,"0"),(999,"999"),(1000,"1K"),(5919151,"5.92M"),(189441618,"189.44M"),(1234567890,"1.23B"),(999999,"1M"),(-1500,"-1.5K")})
            check("cc-switch compact token count "+number,CcSwitchPresentation.CompactCount(number)==text);
        string folder = Path.Combine(root, "cc-switch");
        var store = new CcSwitchDisplays(folder);
        var fake = new Bridge(); var session = new CcSwitchSession(fake, store);
        await session.RefreshAsync();
        check("cc-switch starts empty and catalog never auto imports", store.State.Displays.Count == 0 && fake.Switches == 0 && fake.Queries == 0);
        session.Import(Windows, "站点"); session.Import(Windows, "另一组"); session.Import(Wsl, "站点");
        check("cc-switch import is idempotent and separates environments", store.State.Displays.Count == 2 && store.State.Groups.Count == 2 && fake.Switches == 0);
        await session.RefreshAsync();
        check("cc-switch quota reference is exact and absent amount stays null", session.Reading(Windows)?.Quota.Reference == Windows && CcSwitchPresentation.Period(session.Reading(Windows), 1)?.ActualCost is null);
        check("cc-switch uses original provider name", CcSwitchPresentation.Columns(session)[0].Entry.Name == "Codex · 原名");
        int queries = fake.Queries; await session.RefreshAsync();
        check("cc-switch metadata polling reuses quota within a minute", queries == fake.Queries);
        fake.Catalog = fake.Catalog with { Targets = fake.Catalog.Targets.Select(target => target.Environment == "windows" ? target with { Revision = "renamed", Providers = [new("a", "新名称", false, "station"), new("b", "备用", false, "station")] } : target).ToList() };
        await session.RefreshAsync();
        check("cc-switch rename follows source without duplicating identity", CcSwitchPresentation.Columns(session)[0].Entry.Name == "Codex · 新名称" && store.State.Displays.Count == 2);
        session.SelectEnvironment("wsl"); await session.RefreshAsync();
        check("cc-switch environment view never switches", fake.Switches == 0 && CcSwitchPresentation.Columns(session).Single().Entry.Name == "Codex · WSL 名称");
        var wslDisplay = store.State.Displays.Single(row => row.Reference == Wsl);
        await session.UseAsync(wslDisplay.Id);
        check("cc-switch use writes only selected WSL reference", fake.Switches == 1 && fake.Uses.Single() == Wsl && session.Catalog!.Target(Windows)!.CurrentProviderId == "b");
        fake.SwitchFailure = "result_unknown"; await session.UseAsync(wslDisplay.Id);
        check("cc-switch lost use response is not retried or treated as success", fake.Switches == 2 && session.Error == "result_unknown");
        session.SelectEnvironment("windows"); await session.UseAsync(wslDisplay.Id);
        check("cc-switch stale UI cannot use hidden environment", fake.Switches == 2 && session.Error == "revision_conflict");
        fake.Failure = "bridge_offline"; await session.RefreshAsync();
        check("cc-switch offline keeps explicitly stale reference-scoped quota", !session.Online && session.Reading(Windows) is { Stale: true } && session.Reading(Wsl) is { Stale: true });
        var winDisplay = store.State.Displays.Single(row => row.Reference == Windows);
        int providerCount = fake.Catalog.Target(Windows)!.Providers.Count;
        session.Remove(winDisplay.Id);
        check("cc-switch removing display never removes upstream provider", fake.Catalog.Target(Windows)!.Providers.Count == providerCount && store.State.Groups.Count == 1);
        check("cc-switch restart preserves chosen environment and bindings", new CcSwitchDisplays(folder).State.Displays.Single().Reference == Wsl && new CcSwitchDisplays(folder).State.Environment == "windows");
        fake.Failure = null;
        fake.Catalog = fake.Catalog with { Imports = [new(Guid.NewGuid().ToString(), Windows)] };
        await session.RefreshAsync(); await session.RefreshAsync();
        check("cc-switch explicit outbox import saves before idempotent ack", store.State.Displays.Count == 2 && fake.Acks == 1);
        fake.Catalog = fake.Catalog with { Targets = fake.Catalog.Targets.Select(target => target.Environment == "windows" ? target with { Providers = [] } : target).ToList() };
        await session.RefreshAsync();
        check("cc-switch deleted provider clears previous quota", session.Reading(Windows) is null && session.ReadingError(Windows) == "provider_missing");

        string corrupt = Path.Combine(root, "cc-corrupt"); Directory.CreateDirectory(corrupt);
        foreach (string json in new[] { "{\"version\":1,\"environment\":\"windows\",\"displays\":null,\"groups\":[]}", "{}", "null" })
        {
            var path = Path.Combine(corrupt, "cc-switch-displays.json"); File.WriteAllText(path, json);
            bool refused = false; try { _ = new CcSwitchDisplays(corrupt); } catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException) { refused = true; }
            check("cc-switch corrupt display store refuses without replacement " + json.Length, refused && File.ReadAllText(path) == json);
        }
        var official = new CcSwitchQuota(Windows, true, JsonSerializer.SerializeToElement(new { planName = "Pro", tiers = new[] {
            new { name = "five_hour", utilization = 23, resetsAt = "2026-12-28T01:00:00Z" }, new { name = "seven_day", utilization = 44, resetsAt = "2027-01-01T00:00:00Z" } } }), default, default);
        var snapshot = CcSwitchPresentation.Snapshot(ProviderId.Codex, new(official, "r", DateTimeOffset.Now));
        check("cc-switch official preserves native periods reset and plan", snapshot.Plan == "Pro" && snapshot.Metrics.Count == 2 && snapshot.Metrics[0].Window == 300 && snapshot.Metrics[1].Window == 10080 && snapshot.Metrics.All(row => row.ResetAt is not null));
        await PipeRoundTrip(root, check);
        await LocalHistory(root, check);
        var limitedBridge = new Bridge { QuotaFailure = "unauthorized" };
        var limited = new CcSwitchSession(limitedBridge, new CcSwitchDisplays(Path.Combine(root, "cc-switch-rate-limit")));
        await limited.RefreshAsync(); limited.Import(Windows, "站点");
        await limited.RefreshAsync(); await limited.RefreshAsync();
        check("cc-switch failed quota is throttled during frequent metadata polls", limitedBridge.Queries == 1 && limited.Reading(Windows) is null && limited.ReadingError(Windows) == "unauthorized");
        await limited.RefreshAsync(forceQuota: true);
        check("cc-switch explicit refresh can retry a throttled quota without switching", limitedBridge.Queries == 2 && limitedBridge.Switches == 0);
        var slowBridge = new Bridge();
        var responsive = new CcSwitchSession(slowBridge, new CcSwitchDisplays(Path.Combine(root, "cc-switch-responsive")));
        await responsive.RefreshAsync(); responsive.Import(Windows, "站点");
        slowBridge.DeferredQuota = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = responsive.RefreshAsync();
        var visible = responsive.Displays.State.Displays.Single();
        await responsive.UseAsync(visible.Id).WaitAsync(TimeSpan.FromSeconds(2));
        check("cc-switch use does not wait for a slow quota HTTP read", slowBridge.Switches == 1 && !pending.IsCompleted && responsive.Catalog!.Target(Windows)!.CurrentProviderId == "a");
        slowBridge.DeferredQuota.SetResult(new(Windows, false, default, JsonSerializer.SerializeToElement(new { available = true, data = new[] { new { remaining = 999 } } }), default));
        await pending;
        check("cc-switch discards an old quota round after use updates the target generation", responsive.Reading(Windows) is null && responsive.Catalog!.Target(Windows)!.CurrentProviderId == "a");
    }

    private static async Task LocalHistory(string root, Action<string, bool> check)
    {
        var local = new CcSwitchLocalUsage();
        foreach (var (environment, index) in new[] { ("windows", 1), ("wsl", 2) })
        foreach (var tool in new[] { "claude", "codex" })
        {
            string folder = Path.Combine(root, "official-" + environment + "-" + tool);
            string logs = Path.Combine(folder, tool == "claude" ? "projects" : "sessions"); Directory.CreateDirectory(logs);
            var now = DateTimeOffset.Now.AddMinutes(-1);
            object row = tool == "claude" ? new { timestamp = now, type = "assistant", message = new { id = "synthetic-" + environment, model = "claude-sonnet-4-5", usage = new { input_tokens = 10 * index, output_tokens = 20 } } }
                : new { timestamp = now, type = "event_msg", payload = new { type = "token_count", info = new { total_token_usage = new { total_tokens = 10 * index + 20 }, last_token_usage = new { input_tokens = 10 * index, output_tokens = 20 } } } };
            File.WriteAllText(Path.Combine(logs, "synthetic.jsonl"), JsonSerializer.Serialize(row) + "\n");
            var reference = new CcSwitchReference(environment, environment + "-id", tool, "official");
            var target = new CcSwitchTarget(environment, reference.EnvironmentId, tool, true, "official", "r", [new("official", "Official", true, null)], folder);
            var reading = await local.ReadAsync(reference, target);
            check($"cc-switch official {environment}/{tool} reuses original reader with isolated token history", reading.UsageAvailable && reading.Entries.Sum(entry => entry.Total) == 10 * index + 20 && reading.Scope.Contains("不区分 Key"));
            var rejected = await local.ReadAsync(reference with { EnvironmentId = "different-target" }, target);
            check($"cc-switch official {environment}/{tool} never falls back from mismatched environment history", !rejected.UsageAvailable && rejected.Entries.Count == 0);
        }
    }

    private static async Task PipeRoundTrip(string root, Action<string, bool> check)
    {
        string path = Path.Combine(root, "discovery.json"), name = "cc-switch-brimdeck-" + Guid.NewGuid().ToString("N");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new { version = 1, pipeName = name }));
        using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var round = Task.Run(async () =>
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await server.WaitForConnectionAsync(timeout.Token);
            using var reader = new StreamReader(server, Encoding.UTF8, leaveOpen: true);
            using var request = JsonDocument.Parse((await reader.ReadLineAsync(timeout.Token))!);
            using var writer = new StreamWriter(server, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { version = 1, requestId = request.RootElement.GetProperty("requestId").GetString(), ok = true, data = new { targets = Array.Empty<object>(), imports = Array.Empty<object>() } }));
        });
        var result = await new CcSwitchBridge(path).CatalogAsync(); await round;
        check("cc-switch C# transport uses local versioned pipe with matching request ID", result.Targets.Count == 0 && result.Imports.Count == 0);
        await File.WriteAllTextAsync(path, "{\"version\":1,\"pipeName\":\"remote\\\\pipe\"}");
        bool rejected = false; try { await new CcSwitchBridge(path).CatalogAsync(); } catch (CcSwitchBridgeException) { rejected = true; }
        check("cc-switch rejects nonlocal discovery endpoint", rejected);
    }
}
