using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BrimDeck.Core;

namespace BrimDeck;

/// <summary>Explicit opt-in sandbox UI. Does not initialize App, hooks, updates, or production settings.</summary>
internal sealed class RelayLabWindow : Window
{
    private readonly RelayBridge _bridge;
    private readonly ComboBox _target = new() { DisplayMemberPath = "Label", MinWidth = 240 };
    private readonly ComboBox _profile = new() { DisplayMemberPath = "Label", MinWidth = 360 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _states = new() { LineHeight = 30, FontFamily = new FontFamily("Microsoft YaHei UI") };
    private readonly StackPanel _groups = new();
    private readonly StackPanel _actions = new() { Orientation = Orientation.Horizontal };
    private readonly CancellationTokenSource _closed = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly Dictionary<RelayTarget, RelayState> _latest = [];
    private RelayCatalog? _catalog;
    private bool _busy;
    internal RelayLabWindow(string manifest, string worker)
    {
        _bridge = new RelayBridge(worker, manifest);
        Title = "BrimDeck · Windows / WSL 环境管理验收版";
        Width = 850; Height = 720; MinWidth = 700; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(20, 24, 32));
        Foreground = Brushes.WhiteSmoke; FontFamily = new FontFamily("Microsoft YaHei UI"); FontSize = 14;
        var body = new StackPanel { Margin = new Thickness(28) };
        Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new TextBlock { Text = "Windows / WSL 独立切换", FontSize = 25, FontWeight = FontWeights.SemiBold });
        body.Children.Add(new TextBlock { Text = "隔离验收版：合成 Key 与模拟余额，只读写实验目录，不改日常配置。", Foreground = Brushes.LightSkyBlue, Margin = new Thickness(0, 8, 0, 22), TextWrapping = TextWrapping.Wrap });
        AddLabel(body, "1  选择环境和工具"); body.Children.Add(_target);
        AddLabel(body, "2  选择中转站组 / Key / 模型"); body.Children.Add(_profile);
        _actions.Margin = new Thickness(0, 16, 0, 14); body.Children.Add(_actions);
        Button("应用到选定目标", () => ChangeAsync("switch"));
        Button("模拟外部切换", () => ChangeAsync("external"));
        Button("还原该目标", () => ChangeAsync("restore"));
        body.Children.Add(_status);
        AddLabel(body, "四个独立目标的当前状态"); body.Children.Add(_states);
        AddLabel(body, "组内 Key 与模拟额度"); body.Children.Add(_groups);
        body.Children.Add(new TextBlock { Text = "“模拟外部切换”会启动另一个原生工作进程修改同一实验目标，界面每 2 秒读取状态。\n这验证了外部进程与界面的同步机制，尚未接入 CC Switch 原版界面。\nCodex 的“需重启”仅为提示，本验收版不会启动或重启任何客户端。", Foreground = Brushes.Gray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 20, 0, 0), FontSize = 12 });
        _target.SelectionChanged += (_, _) => SelectProfiles();
        _timer.Tick += async (_, _) =>
        {
            if (!_target.IsDropDownOpen && !_profile.IsDropDownOpen) await GuardAsync(RefreshAsync, interactive: false);
        };
        Loaded += async (_, _) => await GuardAsync(async () =>
        {
            _catalog = await _bridge.CatalogAsync(_closed.Token);
            if (_catalog.Mode != "sandbox-v1") throw new RelayBridgeException("sandbox_required");
            _target.ItemsSource = _catalog.Targets; _target.SelectedIndex = 0;
            await RefreshAsync(); RenderGroups(); _timer.Start();
            _status.Text = "已连接隔离工作进程。选择一个 Key 后应用，观察其他目标保持不变。";
        });
        Closed += (_, _) => { _timer.Stop(); _closed.Cancel(); };
    }
    private static void AddLabel(Panel body, string text) => body.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 18, 0, 10) });
    private void Button(string label, Func<Task> action)
    {
        var button = new Button { Content = label, Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 0, 10, 0) };
        button.Click += async (_, _) => await GuardAsync(action); _actions.Children.Add(button);
    }
    private void SelectProfiles()
    {
        if (_catalog is null || _target.SelectedItem is not RelayTarget t) return;
        _profile.ItemsSource = _catalog.Profiles.Where(p => p.Tool == t.Tool).ToList(); _profile.SelectedIndex = 0;
    }
    private async Task RefreshAsync()
    {
        if (_catalog is null) return;
        var states = await Task.WhenAll(_catalog.Targets.Select(async t => (Target: t, State: await _bridge.StateAsync(t, _closed.Token))));
        foreach (var (target, state) in states) _latest[target] = state;
        _states.Text = string.Join("\n", _catalog.Targets.Select(t =>
        {
            var s = _latest[t]; var p = _catalog.Profiles.FirstOrDefault(p => p.Id == s.ProfileId);
            return $"{t.Label}    →    {(s.ExternalChange ? "配置由外部修改" : p is null ? "初始配置 / 已还原" : p.Name + " · " + p.Model)}";
        }));
    }
    private async Task ChangeAsync(string operation)
    {
        if (_target.SelectedItem is not RelayTarget t || _profile.SelectedItem is not RelayProfile p || _catalog is null) return;
        // Use the displayed revision: a competing writer produces a visible conflict instead of being overwritten.
        var state = _latest.GetValueOrDefault(t) ?? await _bridge.StateAsync(t, _closed.Token);
        if (operation == "restore") await _bridge.RestoreAsync(t, state.Revision, _closed.Token);
        else
        {
            if (operation == "external") p = _catalog.Profiles.First(x => x.Tool == t.Tool && x.Id != state.ProfileId);
            await _bridge.SwitchAsync(t, p.Id, state.Revision, _closed.Token);
        }
        if (operation != "external") await RefreshAsync();
        _status.Foreground = Brushes.LightGreen;
        _status.Text = operation == "external" ? "外部工作进程已完成切换，等待下一次状态同步。"
            : $"{t.Label}：{(operation == "restore" ? "已还原实验初始配置" : "已切换到 " + p.Name)}。" + (t.Tool == "codex" ? "实际 Codex 使用新配置通常需要重启。" : "");
    }
    private void RenderGroups()
    {
        _groups.Children.Clear();
        if (_catalog is null) return;
        foreach (var group in _catalog.Profiles.GroupBy(p => p.Group))
        {
            _groups.Children.Add(new TextBlock { Text = group.Key, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 4) });
            foreach (var p in group) _groups.Children.Add(new TextBlock { Text = $"  {p.Name}  ·  {p.Tool}  ·  {p.Model}  ·  模拟余额 {(p.Id.EndsWith("a") ? "$12.50" : "$7.00")}", Foreground = Brushes.Silver, Margin = new Thickness(0, 3, 0, 3) });
        }
    }
    private async Task GuardAsync(Func<Task> action, bool interactive = true)
    {
        if (_busy || _closed.IsCancellationRequested) return;
        _busy = true;
        try
        {
            if (interactive) { _actions.IsEnabled = false; _target.IsEnabled = false; _profile.IsEnabled = false; }
            await action();
        }
        catch (OperationCanceledException) when (_closed.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _status.Foreground = Brushes.Salmon;
            _status.Text = ex is RelayBridgeException e ? e.Code switch {
                "revision_conflict" => "配置已被其他操作修改，请等待刷新后重试。",
                "root_unavailable" => "实验目录暂不可访问，请检查 WSL 是否可用。",
                "invalid_config" => "目标配置无法解析，本次未覆盖该文件。",
                _ => "操作失败：" + e.Code
            } : "无法连接工作进程，请查看验收说明中的构建与目录要求。";
        }
        finally
        {
            _busy = false;
            if (interactive) { _actions.IsEnabled = true; _target.IsEnabled = true; _profile.IsEnabled = true; }
        }
    }
}
