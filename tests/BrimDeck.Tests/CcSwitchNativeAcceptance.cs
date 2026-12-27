using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BrimDeck.Core;

internal static class CcSwitchNativeAcceptance
{
    internal static async Task Run(string root, string evidence)
    {
        root = Path.GetFullPath(root);
        if (!Path.GetFileName(root).StartsWith("native-acceptance-", StringComparison.Ordinal) ||
            File.ReadAllText(Path.Combine(root, ".acceptance-owned")) != "cc-switch-native-acceptance-v1") throw new InvalidOperationException("isolated fixture required");
        string discovery = Path.Combine(root, ".cc-switch", "brimdeck-bridge.json");
        string profilePath = Path.Combine(root, "app", "relay-profile.json");
        if (File.Exists(profilePath))
        {
            using var profile = JsonDocument.Parse(File.ReadAllText(profilePath));
            string directory = Path.GetFullPath(profile.RootElement.GetProperty("dataDirectory").GetString()!);
            if (!directory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || File.ReadAllText(Path.Combine(directory, ".relay-data-owned")) != "relay-data-v1:cc-switch")
                throw new InvalidOperationException("Native profile must use fixture-owned custom data");
            discovery = Path.Combine(directory, "brimdeck-bridge.json");
        }
        var bridge = new CcSwitchBridge(discovery);
        var checks = new List<string>();
        void Check(string label, bool ok) { if (!ok) throw new InvalidOperationException("FAIL: " + label); checks.Add(label); Console.WriteLine("PASS: " + label); }
        var catalog = await bridge.CatalogAsync();
        Check("Rust pipe accepts C# local client and all four scoped targets", catalog.Targets.Count == 4 && catalog.Targets.All(target => target.Available && target.Providers.Count == 2));
        Check("only synthetic provider fixture is present", catalog.Targets.All(target => target.Providers.All(provider => (provider.Id is "relay-a" or "relay-b") && provider.Name.StartsWith("XinDu", StringComparison.Ordinal))));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "native-acceptance.json")));
        string wslRoot = manifest.RootElement.GetProperty("wslRoot").GetString()!;
        Check("native history directories are bound to the four isolated environment targets", catalog.Targets.All(target =>
            target.UsageDirectory == Path.Combine(target.Environment == "windows" ? root : wslRoot, target.Tool == "claude" ? ".claude" : ".codex")));
        string encoded = JsonSerializer.Serialize(catalog);
        Check("catalog exports no synthetic credentials or provider settings", !encoded.Contains("synthetic-") && !encoded.Contains("settingsConfig") && !encoded.Contains("OPENAI_API_KEY") && !encoded.Contains("AUTH_TOKEN"));
        var before = catalog.Targets.ToDictionary(target => (target.Environment, target.Tool), target => target.CurrentProviderId);
        foreach (var target in catalog.Targets)
        {
            var reference = new CcSwitchReference(target.Environment, target.EnvironmentId!, target.Tool, "relay-b");
            var latest = await bridge.CatalogAsync();
            var result = await bridge.UseAsync(reference, latest.Target(reference)!.Revision!);
            Check($"{target.Environment}/{target.Tool} use publishes matching pointer", result.Catalog.Target(reference)!.CurrentProviderId == "relay-b");
            Check($"{target.Environment}/{target.Tool} use leaves other three pointers unchanged", result.Catalog.Targets.Where(row => (row.Environment, row.Tool) != (target.Environment, target.Tool)).All(row => row.CurrentProviderId == before[(row.Environment, row.Tool)]));
            before[(target.Environment, target.Tool)] = "relay-b";
            bool refused = false;
            try { await bridge.UseAsync(reference, "stale-revision"); } catch (CcSwitchBridgeException ex) { refused = ex.Code == "revision_conflict"; }
            Check($"{target.Environment}/{target.Tool} stale revision refuses", refused);
            var quota = await bridge.QuotaAsync(reference);
            Check($"{target.Environment}/{target.Tool} unavailable quota stays unavailable with exact reference", quota.Reference == reference && quota.Balance.Get("available").ValueKind == JsonValueKind.False && quota.Periods.Get("error").Text() == "unsupported");
        }
        var first = (await bridge.CatalogAsync()).Targets[0];
        var firstRef = new CcSwitchReference(first.Environment, first.EnvironmentId!, first.Tool, "relay-a");
        string id = Guid.NewGuid().ToString();
        string request = JsonSerializer.Serialize(new { version = 1, requestId = id, operation = "switch", reference = firstRef, expectedRevision = first.Revision }, CcSwitchBridge.Json);
        string replay1 = await Raw(discovery, request), replay2 = await Raw(discovery, request);
        Check("same mutation request ID replays identical result without reexecuting stale revision", replay1 == replay2 && JsonDocument.Parse(replay1).RootElement.GetProperty("ok").GetBoolean());
        var conflict = JsonDocument.Parse(await Raw(discovery, request.Replace("relay-a", "relay-b")));
        Check("same request ID with different payload refuses", conflict.RootElement.GetProperty("error").GetProperty("code").GetString() == "request_id_conflict");
        var unknown = JsonDocument.Parse(await Raw(discovery, "{\"version\":1,\"requestId\":\"" + Guid.NewGuid() + "\",\"operation\":\"catalog\",\"key\":\"synthetic\"}"));
        Check("unknown protocol fields refuse", !unknown.RootElement.GetProperty("ok").GetBoolean());
        string sessionFolder = Path.Combine(root, "brimdeck-core-" + Guid.NewGuid().ToString("N")); var store = new CcSwitchDisplays(sessionFolder); var session = new CcSwitchSession(bridge, store);
        await session.RefreshAsync();
        Check("native catalog alone never populates display list", store.State.Displays.Count == 0);
        session.Import(firstRef, "验收站点");
        await session.RefreshAsync();
        Check("native imported provider name comes directly from CC Switch", CcSwitchPresentation.Columns(session).Single().Entry.Name.EndsWith("XinDu · A", StringComparison.Ordinal));
        var secondRef = firstRef with { ProviderId = "relay-b" }; session.Import(secondRef, "验收站点");
        Check("native multiple keys stay in one explicitly imported group", store.State.Groups.Count == 1 && store.State.Displays.Count == 2);
        var selected = store.State.Displays.Single(row => row.Reference == secondRef); session.Select(selected.Id);
        Check("native selecting displayed Key leaves actual current pointer unchanged", (await bridge.CatalogAsync()).Target(firstRef)!.CurrentProviderId == "relay-a");
        await session.UseAsync(selected.Id);
        Check("native session uses selected key and refreshes catalog", session.Catalog!.Target(firstRef)!.CurrentProviderId == "relay-b");
        session.Remove(selected.Id);
        Check("native remove retains CC Switch provider", (await bridge.CatalogAsync()).Provider(secondRef) is not null);
        Check("native display bindings survive restart", new CcSwitchDisplays(sessionFolder).State.Displays.Single().Reference == firstRef);
        await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { stage = 7, nativePipe = true, syntheticOnly = true, checks, count = checks.Count }, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static async Task<string> Raw(string discovery, string request)
    {
        using var value = JsonDocument.Parse(await File.ReadAllTextAsync(discovery));
        using var pipe = new NamedPipeClientStream(".", value.RootElement.GetProperty("pipeName").GetString()!, PipeDirection.InOut, PipeOptions.Asynchronous);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)); await pipe.ConnectAsync(3000, timeout.Token);
        await pipe.WriteAsync(Encoding.UTF8.GetBytes(request + "\n"), timeout.Token); await pipe.FlushAsync(timeout.Token);
        using var reader = new StreamReader(pipe); return (await reader.ReadLineAsync(timeout.Token))!;
    }
}
