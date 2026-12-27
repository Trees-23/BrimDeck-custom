using System.Text.Json;

namespace BrimDeck.Core;

public sealed record CcSwitchDisplay(Guid Id, CcSwitchReference Reference, Guid GroupId);
public sealed record CcSwitchGroup(Guid Id, string Environment, string Name, Guid SelectedDisplay);
public sealed record CcSwitchDisplayState(int Version, string Environment, List<CcSwitchDisplay> Displays, List<CcSwitchGroup> Groups);

public sealed class CcSwitchDisplays
{
    private readonly string _path;
    private readonly object _gate = new();
    public CcSwitchDisplayState State { get; private set; }
    public CcSwitchDisplays(string folder)
    {
        _path = Path.Combine(folder, "cc-switch-displays.json");
        State = Read();
    }
    private CcSwitchDisplayState Read()
    {
        string text;
        try
        {
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > 1_000_000) throw new InvalidDataException("显示配置过大");
            using var reader = new StreamReader(stream); text = reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return new(1, "windows", [], []); }
        var state = JsonSerializer.Deserialize<CcSwitchDisplayState>(text, CcSwitchBridge.Json) ?? throw new InvalidDataException("显示配置无效");
        Validate(state);
        return state;
    }
    private static void Validate(CcSwitchDisplayState state)
    {
        if (state.Version != 1 || !EnvironmentValid(state.Environment) || state.Displays is null || state.Groups is null || state.Displays.Count > 1024 || state.Groups.Count > 256 ||
            state.Displays.Any(row => row is null || row.Id == Guid.Empty || row.Reference is null) || state.Groups.Any(row => row is null || row.Id == Guid.Empty) ||
            state.Displays.Select(row => row.Id).Distinct().Count() != state.Displays.Count || state.Groups.Select(row => row.Id).Distinct().Count() != state.Groups.Count ||
            state.Displays.Select(row => row.Reference).Distinct().Count() != state.Displays.Count ||
            state.Displays.Any(row => !ReferenceValid(row.Reference) || !state.Groups.Any(group => group.Id == row.GroupId && group.Environment == row.Reference.Environment)) ||
            state.Groups.Any(group => !EnvironmentValid(group.Environment) || string.IsNullOrWhiteSpace(group.Name) || group.Name.Length > 160 ||
                !state.Displays.Any(row => row.GroupId == group.Id && row.Id == group.SelectedDisplay))) throw new InvalidDataException("显示配置无效");
    }
    private static bool EnvironmentValid(string environment) => environment is "windows" or "wsl";
    private static bool ReferenceValid(CcSwitchReference value) => EnvironmentValid(value.Environment) && value.Tool is "claude" or "codex" &&
        !string.IsNullOrWhiteSpace(value.EnvironmentId) && !string.IsNullOrWhiteSpace(value.ProviderId);
    private void Change(Func<CcSwitchDisplayState, CcSwitchDisplayState> edit)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using var exclusive = new FileStream(_path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var next = edit(Read());
            Validate(next);
            string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonSerializer.Serialize(next, CcSwitchBridge.Json));
                File.Move(temporary, _path, overwrite: true);
                State = next;
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
    public void SelectEnvironment(string environment)
    {
        if (!EnvironmentValid(environment)) throw new ArgumentException("environment");
        Change(state => state with { Environment = environment });
    }
    public void Import(CcSwitchReference reference, string groupName)
    {
        groupName = groupName.Trim();
        if (!ReferenceValid(reference) || groupName.Length is 0 or > 160) throw new ArgumentException("显示引用或分组无效");
        Change(state =>
        {
            if (state.Displays.Any(row => row.Reference == reference)) return state;
            if (state.Displays.Count >= 1024) throw new InvalidOperationException("显示项过多");
            var groups = state.Groups.ToList();
            var group = groups.FirstOrDefault(row => row.Environment == reference.Environment && row.Name == groupName);
            var display = new CcSwitchDisplay(Guid.NewGuid(), reference, group?.Id ?? Guid.NewGuid());
            if (group is null) groups.Add(new(display.GroupId, reference.Environment, groupName, display.Id));
            return state with { Displays = [.. state.Displays, display], Groups = groups };
        });
    }
    public void Select(Guid displayId) => Change(state =>
    {
        var display = state.Displays.Single(row => row.Id == displayId);
        return state with { Groups = state.Groups.Select(group => group.Id == display.GroupId ? group with { SelectedDisplay = displayId } : group).ToList() };
    });
    public void Remove(Guid displayId) => Change(state =>
    {
        var displays = state.Displays.Where(row => row.Id != displayId).ToList();
        var groups = state.Groups.Where(group => displays.Any(row => row.GroupId == group.Id)).Select(group =>
            displays.Any(row => row.GroupId == group.Id && row.Id == group.SelectedDisplay) ? group : group with { SelectedDisplay = displays.First(row => row.GroupId == group.Id).Id }).ToList();
        return state with { Displays = displays, Groups = groups };
    });
}
