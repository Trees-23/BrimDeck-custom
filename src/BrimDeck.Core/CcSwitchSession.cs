namespace BrimDeck.Core;

public sealed record CcSwitchReading(CcSwitchQuota Quota, string Revision, DateTimeOffset Time, bool Stale = false);

// Only display references are persisted. Credentials stay inside CC Switch.
public sealed class CcSwitchSession(ICcSwitchBridge bridge, CcSwitchDisplays displays)
{
    private readonly SemaphoreSlim _round = new(1, 1);
    private readonly Dictionary<CcSwitchReference, CcSwitchReading> _readings = [];
    private readonly Dictionary<CcSwitchReference, string> _errors = [];
    private readonly Dictionary<CcSwitchReference, ProviderSnapshot> _histories = [];
    private readonly Dictionary<CcSwitchReference, (string Revision, DateTimeOffset Time)> _attempts = [];
    private readonly CcSwitchLocalUsage _local = new();
    private long _generation;
    private int _using;
    public CcSwitchDisplays Displays { get; } = displays;
    public CcSwitchCatalog? Catalog { get; private set; }
    public bool Online { get; private set; }
    public bool Busy { get; private set; }
    public string? Error { get; private set; }
    public event Action? Changed;
    public CcSwitchReading? Reading(CcSwitchReference reference) => _readings.GetValueOrDefault(reference);
    public string? ReadingError(CcSwitchReference reference) => _errors.GetValueOrDefault(reference);
    public ProviderSnapshot? History(CcSwitchReference reference) => _histories.GetValueOrDefault(reference);

    public async Task RefreshAsync(bool forceQuota = false, CancellationToken ct = default)
    {
        if (!await _round.WaitAsync(0, ct)) return;
        long generation = Volatile.Read(ref _generation);
        try
        {
            var catalog = await bridge.CatalogAsync(ct);
            if (generation != Volatile.Read(ref _generation)) return;
            Validate(catalog);
            Catalog = catalog; Online = true; Error = null;
            foreach (var intent in catalog.Imports)
            {
                var provider = catalog.Provider(intent.Reference);
                if (provider is null) continue;
                // The CC Switch menu click is explicit import authorization.
                Displays.Import(intent.Reference, provider.Station ?? provider.Name);
                await bridge.AcknowledgeImportAsync(intent.Id, ct);
            }
            var bound = Displays.State.Displays.Select(row => row.Reference).ToHashSet();
            foreach (var reference in _readings.Keys.Where(key => !bound.Contains(key)).ToList()) _readings.Remove(reference);
            foreach (var reference in _histories.Keys.Where(key => !bound.Contains(key)).ToList()) _histories.Remove(reference);
            foreach (var reference in _attempts.Keys.Where(key => !bound.Contains(key)).ToList()) _attempts.Remove(reference);
            var selected = Displays.State.Groups.Where(group => group.Environment == Displays.State.Environment)
                .Select(group => Displays.State.Displays.Single(row => row.Id == group.SelectedDisplay)).ToList();
            foreach (var reference in bound)
            {
                if (catalog.Provider(reference) is null || _readings.TryGetValue(reference, out var old) && old.Revision != catalog.Target(reference)?.Revision)
                { _readings.Remove(reference); _histories.Remove(reference); }
            }
            // Metadata/current-state polling is frequent; HTTP quotas at most once a minute.
            foreach (var display in selected)
            {
                var reference = display.Reference;
                var target = catalog.Target(reference);
                if (target?.Revision is not { } revision || catalog.Provider(reference) is null) { _errors[reference] = "provider_missing"; continue; }
                if (!forceQuota && _attempts.TryGetValue(reference, out var attempt) && attempt.Revision == revision && DateTimeOffset.Now - attempt.Time < TimeSpan.FromMinutes(1)) continue;
                if (!forceQuota && _readings.TryGetValue(reference, out var kept) && !kept.Stale && DateTimeOffset.Now - kept.Time < TimeSpan.FromMinutes(1)) continue;
                _attempts[reference] = (revision, DateTimeOffset.Now);
                try
                {
                    var quota = await bridge.QuotaAsync(reference, ct);
                    if (generation != Volatile.Read(ref _generation)) return;
                    if (quota.Reference != reference) throw new CcSwitchBridgeException("response_invalid");
                    _readings[reference] = new(quota, revision, DateTimeOffset.Now);
                    _errors.Remove(reference);
                }
                catch (CcSwitchBridgeException ex)
                {
                    if (generation != Volatile.Read(ref _generation)) return;
                    _errors[reference] = ex.Code;
                    if (_readings.TryGetValue(reference, out var previous)) _readings[reference] = previous with { Stale = true };
                }
                // Local CLI history remains available even if official HTTP quota fails.
                if (catalog.Provider(reference)?.Official == true)
                {
                    try
                    {
                        var history = await _local.ReadAsync(reference, target, ct);
                        if (generation != Volatile.Read(ref _generation)) return;
                        _histories[reference] = history;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _histories.Remove(reference); }
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) when (ex is CcSwitchBridgeException or IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            if (generation != Volatile.Read(ref _generation)) return;
            Online = false; Error = ex is CcSwitchBridgeException bridgeError ? bridgeError.Code : "display_store_unavailable";
            foreach (var reference in _readings.Keys.ToList()) _readings[reference] = _readings[reference] with { Stale = true };
        }
        finally { _round.Release(); Changed?.Invoke(); }
    }

    private static void Validate(CcSwitchCatalog value)
    {
        if (value.Targets is null || value.Imports is null || value.Targets.Count > 4 || value.Imports.Count > 256 ||
            value.Targets.Any(target => target is null || target.Environment is not ("windows" or "wsl") || target.Tool is not ("claude" or "codex") ||
                target.Providers is null || target.Providers.Count > 4096 || target.Available && (string.IsNullOrWhiteSpace(target.EnvironmentId) || string.IsNullOrWhiteSpace(target.Revision)) ||
                target.Providers.Any(row => row is null || string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Name))) ||
            value.Targets.Select(target => (target.Environment, target.Tool)).Distinct().Count() != value.Targets.Count ||
            value.Imports.Any(row => row is null || row.Reference is null || !Guid.TryParse(row.Id, out _))) throw new CcSwitchBridgeException("response_invalid");
    }

    public void SelectEnvironment(string environment) { Displays.SelectEnvironment(environment); Error = null; Changed?.Invoke(); }
    public void Select(Guid display) { Displays.Select(display); Changed?.Invoke(); }
    public void Import(CcSwitchReference reference, string group)
    {
        if (!Online || Catalog?.Provider(reference) is null) throw new CcSwitchBridgeException("provider_missing");
        Displays.Import(reference, group); Changed?.Invoke();
    }
    public void Remove(Guid display) { Displays.Remove(display); Changed?.Invoke(); }
    public async Task UseAsync(Guid displayId, CancellationToken ct = default)
    {
        if (Interlocked.CompareExchange(ref _using, 1, 0) != 0) return;
        Interlocked.Increment(ref _generation);
        Busy = true; Error = null; Changed?.Invoke();
        try
        {
            var reference = Displays.State.Displays.FirstOrDefault(row => row.Id == displayId)?.Reference ?? throw new CcSwitchBridgeException("provider_missing");
            if (reference.Environment != Displays.State.Environment) throw new CcSwitchBridgeException("revision_conflict");
            var target = Catalog?.Target(reference);
            if (!Online || target?.Revision is not { } revision || Catalog?.Provider(reference) is null) throw new CcSwitchBridgeException("bridge_offline");
            var result = await bridge.UseAsync(reference, revision, ct);
            try { Validate(result.Catalog); }
            catch (CcSwitchBridgeException) { throw new CcSwitchBridgeException("result_unknown"); }
            Catalog = result.Catalog;
            Error = result.Warnings.Contains("environment_restart_required") ? "environment_restart_required" : null;
        }
        catch (CcSwitchBridgeException ex) { Error = ex.Code; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        finally { Interlocked.Increment(ref _generation); Busy = false; Interlocked.Exchange(ref _using, 0); Changed?.Invoke(); }
    }
}
