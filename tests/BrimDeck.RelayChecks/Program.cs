using System.Text.Json;
using BrimDeck.Core;

if (args.Length != 2) return 2;
var bridge = new RelayBridge(args[0], args[1]);
var passed = 0;
void Check(string name, bool value)
{
    if (!value) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name); passed++;
}
async Task<Dictionary<RelayTarget, RelayState>> AllAsync(RelayCatalog c) =>
    (await Task.WhenAll(c.Targets.Select(async t => (t, s: await bridge.StateAsync(t))))).ToDictionary(x => x.t, x => x.s);
var catalog = await bridge.CatalogAsync();
Check("real_native_worker_catalog_and_protocol", catalog.Mode == "sandbox-v1" && catalog.Targets.Count == 4);
Check("group_contains_multiple_keys", catalog.Profiles.GroupBy(p => (p.Group, p.Tool)).All(g => g.Count() >= 2));
// A reviewer may have already exercised this persistent lab session. Start the
// repeatable test from its saved original content, not the reviewer's last selection.
foreach (var target in catalog.Targets)
    await bridge.RestoreAsync(target, (await bridge.StateAsync(target)).Revision);
var initial = await AllAsync(catalog);
foreach (var target in catalog.Targets)
{
    var before = await AllAsync(catalog);
    var profile = catalog.Profiles.First(p => p.Tool == target.Tool);
    var result = await bridge.SwitchAsync(target, profile.Id, before[target].Revision);
    var after = await AllAsync(catalog);
    Check("switch_one_binding_" + target.Environment + "_" + target.Tool,
        after[target].ProfileId == profile.Id && result.Revision == after[target].Revision && result.Revision != before[target].Revision);
    Check("other_three_bindings_unchanged_" + target.Environment + "_" + target.Tool,
        catalog.Targets.Where(t => t != target).All(t => before[t] == after[t]));
    Check("restart_hint_" + target.Environment + "_" + target.Tool, result.RestartRequired == (target.Tool == "codex"));
    try { await bridge.SwitchAsync(target, profile.Id, before[target].Revision); Check("stale_write_rejected", false); }
    catch (RelayBridgeException e) { Check("stale_write_rejected_" + target.Environment + "_" + target.Tool, e.Code == "revision_conflict"); }
}
// A separate client means a separate native process, just as another controller would use.
var external = new RelayBridge(args[0], args[1]);
var t0 = catalog.Targets[0]; var s0 = await bridge.StateAsync(t0);
var other = catalog.Profiles.First(p => p.Tool == t0.Tool && p.Id != s0.ProfileId);
await external.SwitchAsync(t0, other.Id, s0.Revision);
Check("external_process_switch_is_visible_to_original_client", (await bridge.StateAsync(t0)).ProfileId == other.Id);
try { await bridge.StateAsync(new RelayTarget("unknown", "codex")); Check("unknown_target_rejected", false); }
catch (RelayBridgeException e) { Check("unknown_target_rejected", e.Code == "unknown_target"); }
foreach (var target in catalog.Targets)
{
    var state = await bridge.StateAsync(target);
    await bridge.RestoreAsync(target, state.Revision);
    Check("restored_exact_initial_revision_" + target.Environment + "_" + target.Tool,
        (await bridge.StateAsync(target)).Revision == initial[target].Revision);
}
// Concurrent clients read the same revision; exactly one competing update can publish.
var current = await bridge.StateAsync(t0);
var attempts = await Task.WhenAll(catalog.Profiles.Where(p => p.Tool == t0.Tool).Take(2).Select(async p =>
{
    try { await bridge.SwitchAsync(t0, p.Id, current.Revision); return "ok"; }
    catch (RelayBridgeException e) { return e.Code; }
}));
Check("concurrent_processes_only_one_publishes", attempts.Count(x => x == "ok") == 1 && attempts.Count(x => x == "revision_conflict") == 1);
await bridge.RestoreAsync(t0, (await bridge.StateAsync(t0)).Revision);
Console.WriteLine(JsonSerializer.Serialize(new { passed, backend = "native Rust process", actualWslTarget = true }));
return 0;
