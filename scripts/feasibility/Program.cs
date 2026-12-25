using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Reflection;
using System.Text.Json;
using BrimDeck.Core;

// Isolated feasibility probe: never writes application settings or switches a real provider.
if (args is ["pipe-client", var pipeName])
{
    using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
    await pipe.ConnectAsync(5000);
    using var reader = new StreamReader(pipe, leaveOpen: true);
    using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
    await writer.WriteLineAsync("{\"version\":1,\"requestId\":\"probe-1\",\"environment\":\"wsl:Ubuntu:kdm\",\"tool\":\"codex\",\"operation\":\"get-state\"}");
    using var reply = JsonDocument.Parse((await reader.ReadLineAsync())!);
    return reply.RootElement.GetProperty("requestId").GetString() == "probe-1" ? 0 : 1;
}

var checks = new List<object>();
void Check(string name, bool passed) => checks.Add(new { name, passed });
const string adapter = """
async function fetchUsage(ctx) {
  const res = await ctx.http.get(ctx.site + "/v1/usage", {
    headers: {Authorization: "Bearer " + ctx.secrets.key}
  });
  if (res.status !== 200) throw new Error("HTTP " + res.status);
  let data;
  try { data = res.json(); } catch { throw new Error("Response is not JSON"); }
  if (data.isValid === false || data.is_active === false) throw new Error("Inactive key");
  const remaining = data.remaining ?? data.balance ?? data.quota?.remaining;
  if (typeof remaining !== "number" || !Number.isFinite(remaining)) throw new Error("Missing numeric balance");
  return {scope: "unknown", metrics: [{id: "remaining", kind: "balance", label: "剩余额度",
    amount: remaining, currency: data.unit ?? data.quota?.unit ?? "USD"}]};
}
""";
var entry = new AppEntry { QuotaSource = ProviderId.Custom, Site = "https://fixture.invalid", Script = adapter, SecretRevision = Guid.NewGuid() };
var secrets = new FixtureSecrets(); secrets.Write(entry.InstanceId, "fixture-only-key");
using var handler = new FixtureHandler();
using var http = new HttpClient(handler);
using var providers = new ConfiguredProviders(secrets, http);

handler.Body = "{\"remaining\":12.5,\"unit\":\"USD\"}";
var first = (await providers.TestAsync(entry)).Snapshot;
Check("real_brimdeck_script_host_parses_balance", first.LiveQuota && first.Metrics.Single().Amount == 12.5m);
handler.Body = "{\"balance\":0,\"unit\":\"USD\"}";
var zero = (await providers.TestAsync(entry)).Snapshot;
Check("zero_is_valid_balance", zero.LiveQuota && zero.Metrics.Single().Amount == 0);
handler.Status = HttpStatusCode.Unauthorized;
var denied = (await providers.TestAsync(entry)).Snapshot;
Check("401_is_failure_and_cached_value_is_stale", !denied.LiveQuota && denied.IsStale
    && denied.Metrics.Single().Amount == 0
    && denied.StatusLabel == Loc.T("密钥无效", "Invalid key"));
handler.Status = HttpStatusCode.OK; handler.Body = "<html>not an API</html>";
var html = (await providers.TestAsync(entry)).Snapshot;
Check("html_is_not_a_balance", !html.LiveQuota && html.Status.Contains("not JSON"));
handler.Body = "{\"unit\":\"USD\"}";
Check("missing_balance_is_not_zero", !(await providers.TestAsync(entry)).Snapshot.LiveQuota);
handler.Body = "{\"remaining\":1,\"isValid\":false}";
Check("inactive_key_is_not_valid_balance", !(await providers.TestAsync(entry)).Snapshot.LiveQuota);

var other = entry.Copy(); other.InstanceId = Guid.NewGuid(); other.SecretRevision = Guid.NewGuid();
secrets.Write(other.InstanceId, "fixture-only-key-b");
handler.Body = "{\"remaining\":7}"; handler.Calls = 0;
var separate = await providers.RefreshAsync([entry, other], default);
Check("different_keys_have_independent_requests_and_snapshots", separate.Count == 2 && handler.Calls == 2);
var shared = entry.Copy(); shared.InstanceId = Guid.NewGuid(); secrets.Write(shared.InstanceId, "fixture-only-key");
handler.Calls = 0;
var deduplicated = await providers.RefreshAsync([entry, shared], default);
Check("same_key_reused_in_two_environments_queries_once", deduplicated.Count == 1 && handler.Calls == 1);
Check("official_sources_remain_available", ProviderCatalog.Sources.Contains(ProviderId.Claude) && ProviderCatalog.Sources.Contains(ProviderId.Codex));

// Optional live body is supplied in memory by the Python read-only collector, never stored here.
var input = await Console.In.ReadToEndAsync();
if (!string.IsNullOrWhiteSpace(input))
{
    using var live = JsonDocument.Parse(input);
    foreach (var sample in live.RootElement.EnumerateArray())
    {
        var liveEntry = entry.Copy(); liveEntry.InstanceId = Guid.NewGuid(); liveEntry.SecretRevision = Guid.NewGuid();
        secrets.Write(liveEntry.InstanceId, "fixture-live-response");
        handler.Status = (HttpStatusCode)sample.GetProperty("status").GetInt32();
        handler.Body = sample.GetProperty("body").GetString()!;
        var snapshot = (await providers.TestAsync(liveEntry)).Snapshot;
        var expected = sample.GetProperty("expected");
        Check("live_response_" + sample.GetProperty("app").GetString(),
            expected.ValueKind == JsonValueKind.Number
                ? snapshot.LiveQuota && snapshot.Metrics.Single().Amount == expected.GetDecimal()
                : !snapshot.LiveQuota);
    }
}

// Actual cross-process Windows named pipe; fixture response, not a CC Switch implementation.
var name = "BrimDeck.Feasibility." + Guid.NewGuid().ToString("N");
using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
start.ArgumentList.Add("pipe-client"); start.ArgumentList.Add(name);
using var child = Process.Start(start)!;
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await server.WaitForConnectionAsync(deadline.Token);
using var incoming = new StreamReader(server, leaveOpen: true);
using var outgoing = new StreamWriter(server, leaveOpen: true) { AutoFlush = true };
using var request = JsonDocument.Parse((await incoming.ReadLineAsync(deadline.Token))!);
var target = request.RootElement.GetProperty("environment").GetString();
await outgoing.WriteLineAsync("{\"version\":1,\"requestId\":\"probe-1\",\"providerId\":\"fixture-only\"}");
await child.WaitForExitAsync(deadline.Token);
Check("cross_process_current_user_pipe_with_environment_and_request_id", child.ExitCode == 0 && target == "wsl:Ubuntu:kdm");

Console.WriteLine(JsonSerializer.Serialize(new { checks, scope = "Real BrimDeck Core + fixture transport; no CC Switch runtime bridge or production switch" }));
return checks.All(x => (bool)x.GetType().GetProperty("passed")!.GetValue(x)!) ? 0 : 1;

sealed class FixtureSecrets : IProviderSecrets
{
    readonly Dictionary<Guid, string> values = [];
    public string Read(Guid id) => values.GetValueOrDefault(id, "");
    public void Write(Guid id, string value) => values[id] = value;
    public void Delete(Guid id) => values.Remove(id);
}
sealed class FixtureHandler : HttpMessageHandler
{
    public string Body = "{}";
    public HttpStatusCode Status = HttpStatusCode.OK;
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref Calls);
        return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
    }
}
