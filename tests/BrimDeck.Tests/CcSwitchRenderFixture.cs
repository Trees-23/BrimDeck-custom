using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BrimDeck.Core;

// Controlled protocol data for checking the original island's official periods
// and relay date rows. This is not evidence of a real official HTTP query.
internal static class CcSwitchRenderFixture
{
    internal static async Task Run(string root)
    {
        if (!Path.IsPathFullyQualified(root) || !Path.GetFileName(root).StartsWith("native-acceptance-render-", StringComparison.Ordinal) ||
            File.ReadAllText(Path.Combine(root, ".acceptance-owned")) != "cc-switch-native-acceptance-v1") throw new InvalidOperationException("marked render fixture root required");
        string home = Path.Combine(root, "synthetic-claude"), projects = Path.Combine(home, "projects"); Directory.CreateDirectory(projects);
        var now = DateTimeOffset.Now;
        var empty = JsonSerializer.SerializeToElement<object?>(null);
        File.WriteAllLines(Path.Combine(projects, "fixture.jsonl"), new[] { now.AddMinutes(-1), now.AddDays(-3) }.Select((time, index) => JsonSerializer.Serialize(new {
            timestamp = time, type = "assistant", message = new { id = "fixture-" + index, model = "claude-sonnet-4-5", usage = new { input_tokens = 2300 * (index + 1), output_tokens = 680 * (index + 1) } }
        })));
        var official = new CcSwitchReference("windows", "render-windows", "claude", "official");
        var relay = new CcSwitchReference("windows", "render-windows", "codex", "relay");
        var imports = new List<CcSwitchImport> { new(Guid.NewGuid().ToString(), official), new(Guid.NewGuid().ToString(), relay) };
        CcSwitchCatalog Catalog() => new([
            new("windows", "render-windows", "claude", true, "official", "fixture-1", [new("official", "主订阅", true, null)], home),
            new("windows", "render-windows", "codex", true, "relay", "fixture-2", [new("relay", "XinDu-主用", false, "xindu.xyz")])
        ], imports.ToList());
        string name = "cc-switch-brimdeck-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Path.Combine(root, ".cc-switch"));
        File.WriteAllText(Path.Combine(root, ".cc-switch", "brimdeck-bridge.json"), JsonSerializer.Serialize(new { version = 1, pipeName = name, processId = Environment.ProcessId }));
        Console.WriteLine("Controlled render fixture ready (no credentials, no external HTTP)");
        while (true)
        {
            using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await pipe.WaitForConnectionAsync();
            using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
            string? line = await reader.ReadLineAsync(); if (line is null) continue;
            using var request = JsonDocument.Parse(line); var value = request.RootElement;
            object? data = null;
            switch (value.GetProperty("operation").GetString())
            {
                case "catalog": data = Catalog(); break;
                case "ackImport": imports.RemoveAll(item => item.Id == value.GetProperty("intentId").GetString()); data = true; break;
                case "quota":
                    var reference = value.GetProperty("reference").Deserialize<CcSwitchReference>(CcSwitchBridge.Json)!;
                    data = reference == official
                        ? new CcSwitchQuota(reference, true, JsonSerializer.SerializeToElement(new { planName = "Pro", tiers = new[] {
                            new { name = "five_hour", utilization = 23, resetsAt = now.AddHours(2).ToString("o") },
                            new { name = "seven_day", utilization = 41, resetsAt = now.AddDays(4).ToString("o") } } }), empty, empty)
                        : new CcSwitchQuota(reference, false, empty, JsonSerializer.SerializeToElement(new { available = true, data = new[] { new { remaining = 42.36, unit = "USD" } } }),
                            JsonSerializer.SerializeToElement(new { available = true, currency = "USD", timezone = "Asia/Shanghai", items = new[] {
                                new { days = 1, actualCost = 0.42, totalTokens = 21300, requests = 18 },
                                new { days = 7, actualCost = 3.27, totalTokens = 189000, requests = 146 },
                                new { days = 30, actualCost = 12.61, totalTokens = 780000, requests = 604 } } }));
                    break;
            }
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { version = 1, requestId = value.GetProperty("requestId").GetString(), ok = data is not null, data }, CcSwitchBridge.Json));
        }
    }
}
