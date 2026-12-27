namespace BrimDeck.Core;

// Reuse the original incremental log reader, pointed only at the selected
// environment's tool directory. Never consult the host's default tool folders.
public sealed class CcSwitchLocalUsage
{
    private readonly Dictionary<(string Environment, string Tool, string Directory), LogReader> _readers = [];
    public Task<ProviderSnapshot> ReadAsync(CcSwitchReference reference, CcSwitchTarget target, CancellationToken ct = default)
    {
        var id = reference.Tool == "claude" ? ProviderId.Claude : ProviderId.Codex;
        if (target.EnvironmentId != reference.EnvironmentId || target.Environment != reference.Environment || target.Tool != reference.Tool ||
            target.UsageDirectory is not { } folder || !Path.IsPathFullyQualified(folder)) return Task.FromResult(new ProviderSnapshot(id));
        var key = (reference.EnvironmentId, reference.Tool, folder);
        if (!_readers.TryGetValue(key, out var reader)) _readers[key] = reader = new LogReader();
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var snapshot = reader.Read(id, folder, DateTimeOffset.Now);
            snapshot.Scope = "所选环境本地 CLI 记录，不区分 Key 或账户";
            snapshot.UsageNote = "本地 Token 与估算费用，不是站点账单";
            return snapshot;
        }, ct);
    }
}
