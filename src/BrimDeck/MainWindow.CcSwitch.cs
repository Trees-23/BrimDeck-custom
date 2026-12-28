using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using BrimDeck.Core;

namespace BrimDeck;

public partial class MainWindow
{
    private string? _ccSwitchUiError;
    private string? _ccSwitchPanel;
    private Guid _ccSwitchPanelGroup;
    private Guid _ccSwitchRemoveDisplay;
    private bool _ccSwitchPanelRendered;
    private void CloseCcSwitchPanel(bool render = true)
    {
        if (_ccSwitchPanel is null) return;
        _ccSwitchPanel = null; _ccSwitchPanelRendered = false; _usageBuilt = null; _usageDirty = true;
        if (render) RenderUsage();
    }
    private IReadOnlyList<AppEntry> QuotaApps => _app.CcSwitch is { } bridge ? CcSwitchPresentation.Columns(bridge).Select(row => row.Entry).ToList() : Settings.EnabledApps;
    private ProviderSnapshot QuotaSnapshot(AppEntry entry) => _app.CcSwitch is { } bridge
        ? CcSwitchPresentation.Columns(bridge).FirstOrDefault(row => row.Entry.InstanceId == entry.InstanceId)?.Quota ?? new(entry.QuotaSource)
        : DashboardUsage.Quota(entry, Snapshots);

    internal void CcSwitchChanged()
    {
        _usageBuilt = null; _usageDirty = true;
        if (_ccSwitchPanel is null) { RenderUsage(); RenderCompact(); }
    }
    private void CcSwitchEdit(Action edit)
    {
        try { _ccSwitchUiError = null; edit(); }
        catch (Exception ex) when (ex is System.IO.IOException or System.IO.InvalidDataException or UnauthorizedAccessException or CcSwitchBridgeException or InvalidOperationException)
        { _ccSwitchUiError = "显示配置未保存，请重试"; RenderUsage(); }
    }
    private FrameworkElement CcSwitchHeader()
    {
        var session = _app.CcSwitch!;
        var row = new DockPanel { Height = 32, Margin = new Thickness(6, 0, 6, 4) };
        var environment = Segmented([
            new("Windows", "Windows", session.Displays.State.Environment == "windows", () => Select("windows")),
            new("WSL", "WSL", session.Displays.State.Environment == "wsl", () => Select("wsl"))
        ], 11, 22, 10, glide: "cc-switch-environment");
        void Select(string value) => CcSwitchEdit(() => { session.SelectEnvironment(value); _ = session.RefreshAsync(ct: _app.Lifetime.Token); });
        environment.HorizontalAlignment = HorizontalAlignment.Left;
        DockPanel.SetDock(environment, System.Windows.Controls.Dock.Left); row.Children.Add(environment);
        Button? import = null;
        import = ModelAction("＋", "从 CC Switch 导入", () => OpenCcSwitchImport(import!));
        import.HorizontalAlignment = HorizontalAlignment.Right; DockPanel.SetDock(import, System.Windows.Controls.Dock.Right); row.Children.Add(import);
        string? error = _ccSwitchUiError ?? (session.Error is { } code ? CcSwitchPresentation.Message(code) : null);
        var status = UI.Centered(error is null && session.Online ? "" : "!", 12, Look.Secondary);
        status.ToolTip = error; AutomationProperties.SetName(status, error ?? "已连接 CC Switch");
        status.HorizontalAlignment = HorizontalAlignment.Right; row.Children.Add(status);
        return row;
    }
    private void RenderCcSwitchEmpty()
    {
        _usageForm = "cc-switch-empty";
        var content = new DockPanel(); var header = CcSwitchHeader(); DockPanel.SetDock(header, System.Windows.Controls.Dock.Top); content.Children.Add(header);
        var message = UI.Centered("从 CC Switch 导入", 13, Look.Secondary);
        message.HorizontalAlignment = HorizontalAlignment.Center; message.VerticalAlignment = VerticalAlignment.Center;
        content.Children.Add(message); UsageContent.Children.Add(content);
    }
    private void OpenCcSwitchImport(Button button)
    {
        _ccSwitchPanel = "import"; _ccSwitchPanelRendered = false; RenderUsage();
    }
    private void RenderCcSwitchPanel()
    {
        var session = _app.CcSwitch!;
        _usageForm = "cc-switch-panel";
        UsageContent.Margin = new Thickness(12, 0, 12, 12);
        var panel = new DockPanel { ClipToBounds = true };
        var title = new DockPanel { Height = 32, Margin = new Thickness(0, 0, 0, 6) };
        var close = ModelAction("×", "关闭供应商面板", () => CloseCcSwitchPanel());
        DockPanel.SetDock(close, System.Windows.Controls.Dock.Right); title.Children.Add(close);
        title.Children.Add(UI.Centered(_ccSwitchPanel switch { "import" => "从 CC Switch 导入", "remove" => "移除显示？", _ => "选择 Key" }, 13, Look.Primary));
        DockPanel.SetDock(title, System.Windows.Controls.Dock.Top); panel.Children.Add(title);
        var rows = new StackPanel();
        void Add(string label, string name, Action action, bool enabled = true)
        {
            var button = ModelAction(label, name, action, height: 28, toolTip: true);
            button.HorizontalContentAlignment = HorizontalAlignment.Left; button.IsEnabled = enabled;
            button.Margin = new Thickness(0, 1, 0, 1); rows.Children.Add(button);
        }
        if (_ccSwitchPanel == "import")
        {
            var groupName = new TextBox { MaxLength = 160, Height = 28, Padding = new Thickness(7, 3, 7, 3),
                Background = UI.Brush(Look.FillSelected), Foreground = UI.Brush(Look.Primary), BorderBrush = UI.Brush(Look.Hairline),
                ToolTip = "分组名称，留空按站点分组", Margin = new Thickness(0, 0, 0, 6) };
            AutomationProperties.SetName(groupName, "分组名称（可选）");
            DockPanel.SetDock(groupName, System.Windows.Controls.Dock.Top); panel.Children.Add(groupName);
            if (!session.Online) rows.Children.Add(UI.Text("请打开 CC Switch", 12, Look.Secondary));
            else foreach (var target in session.Catalog!.Targets.Where(target => target.Available && target.Environment == session.Displays.State.Environment))
            {
                rows.Children.Add(UI.Text(target.Tool == "claude" ? "Claude" : "Codex", 11, Look.Secondary));
                foreach (var provider in target.Providers)
                {
                    var reference = new CcSwitchReference(target.Environment, target.EnvironmentId!, target.Tool, provider.Id);
                    bool imported = session.Displays.State.Displays.Any(row => row.Reference == reference);
                    Add((imported ? "✓  " : "") + provider.Name, "导入 " + target.Tool + " · " + provider.Name, () => CcSwitchEdit(() =>
                    {
                        string name = string.IsNullOrWhiteSpace(groupName.Text) ? provider.Station ?? provider.Name : groupName.Text;
                        CloseCcSwitchPanel(false); session.Import(reference, name); _ = session.RefreshAsync(ct: _app.Lifetime.Token);
                    }), !imported);
                }
            }
        }
        else if (_ccSwitchPanel == "remove")
        {
            var display = session.Displays.State.Displays.FirstOrDefault(row => row.Id == _ccSwitchRemoveDisplay);
            if (display is null) { rows.Children.Add(UI.Text("此显示已移除", 12, Look.Secondary)); }
            else
            {
                string name = session.Catalog?.Provider(display.Reference)?.Name ?? "此配置";
                var nameLine = UI.Text(name, 13, Look.Primary); nameLine.TextWrapping = TextWrapping.Wrap; rows.Children.Add(nameLine);
                var description = UI.Text("仅从灵动岛移除，不删除 CC Switch 配置，也不切换 Key。", 12, Look.Secondary);
                description.TextWrapping = TextWrapping.Wrap; description.Margin = new Thickness(0, 8, 0, 12); rows.Children.Add(description);
                Add("取消", "取消移除显示", () => CloseCcSwitchPanel());
                Add("确认移除", "确认移除显示", () => CcSwitchEdit(() =>
                {
                    if (session.Busy || display.Reference.Environment != session.Displays.State.Environment)
                        throw new InvalidOperationException("环境已变化，请重新选择显示");
                    CloseCcSwitchPanel(false); session.Remove(display.Id);
                }), !session.Busy);
            }
        }
        else
        {
            var group = session.Displays.State.Groups.FirstOrDefault(row => row.Id == _ccSwitchPanelGroup);
            if (group is not null)
            {
                foreach (var member in session.Displays.State.Displays.Where(row => row.GroupId == group.Id))
                {
                    string name = session.Catalog?.Provider(member.Reference)?.Name ?? "配置不可用";
                    string label = (member.Reference.Tool == "claude" ? "Claude · " : "Codex · ") + name;
                    Add((group.SelectedDisplay == member.Id ? "✓  " : "") + label, "显示 " + label, () => CcSwitchEdit(() =>
                    {
                        CloseCcSwitchPanel(false); session.Select(member.Id); _ = session.RefreshAsync(ct: _app.Lifetime.Token);
                    }));
                }
            }
        }
        panel.Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        UsageContent.Children.Add(panel); _ccSwitchPanelRendered = true;
    }
    private FrameworkElement CcSwitchColumnControls(Guid displayId, FrameworkElement column)
    {
        var session = _app.CcSwitch!;
        var display = session.Displays.State.Displays.Single(row => row.Id == displayId);
        var group = session.Displays.State.Groups.Single(row => row.Id == display.GroupId);
        var content = new DockPanel();
        var actions = new DockPanel { Height = 28, Margin = new Thickness(6, 0, 6, 2) };
        bool active = session.Online && session.Catalog?.Target(display.Reference)?.CurrentProviderId == display.Reference.ProviderId;
        var use = ModelAction(active ? "使用中" : "使用", "使用 " + (session.Catalog?.Provider(display.Reference)?.Name ?? "配置"), async () => await session.UseAsync(displayId, _app.Lifetime.Token));
        use.IsEnabled = !active && !session.Busy && session.Online && session.Catalog?.Provider(display.Reference) is not null;
        DockPanel.SetDock(use, System.Windows.Controls.Dock.Right); actions.Children.Add(use);
        var remove = ModelAction("移除", "移除当前显示", () =>
        {
            _ccSwitchRemoveDisplay = displayId; _ccSwitchPanel = "remove"; _ccSwitchPanelRendered = false; RenderUsage();
        });
        remove.IsEnabled = !session.Busy;
        DockPanel.SetDock(remove, System.Windows.Controls.Dock.Right); actions.Children.Add(remove);
        Button? keys = null;
        keys = ModelAction(group.Name + " ▾", "选择 " + group.Name + " 的 Key", () =>
        {
            _ccSwitchPanel = "keys"; _ccSwitchPanelGroup = group.Id; _ccSwitchPanelRendered = false; RenderUsage();
        });
        keys.HorizontalAlignment = HorizontalAlignment.Left; actions.Children.Add(keys);
        DockPanel.SetDock(actions, System.Windows.Controls.Dock.Top); content.Children.Add(actions); content.Children.Add(column);
        return content;
    }
    private FrameworkElement CcSwitchTotals(Guid displayId, CcSwitchSession session, double font)
    {
        var reference = session.Displays.State.Displays.Single(row => row.Id == displayId).Reference;
        var reading = session.Reading(reference);
        var footer = new StackPanel { Margin = new Thickness(0, 7, 0, 0) };
        footer.Children.Add(new Border { Height = 1, Background = UI.Brush(Look.Hairline), Margin = new Thickness(0, 0, 0, 5) });
        if (reading?.Quota.Official == true)
        {
            // Official data retains its native quota periods above; never invent token history.
            footer.ToolTip = "官方周期按账户接口显示";
            return footer;
        }
        foreach (int days in new[] { 1, 7, 30 })
        {
            var period = CcSwitchPresentation.Period(reading, days);
            string money = period?.ActualCost is { } cost ? UsageMetric.Money(cost, reading!.Quota.Periods.Get("currency").Text()) : "—";
            string tokens = period?.TotalTokens is { } total ? CcSwitchPresentation.CompactCount(total) : "—";
            string requests = period?.Requests is { } count ? CcSwitchPresentation.CompactCount(count) : "—";
            var row = UI.Text($"{(days == 1 ? "今日" : days + "日")}   {money}   {tokens} Token   {requests} 次", font, Look.Secondary);
            row.ToolTip = $"Asia/Shanghai · 含今天的自然日\n实际费用 · Token · 请求数\nToken：{period?.TotalTokens?.ToString("#,0") ?? "—"} · 请求：{period?.Requests?.ToString("#,0") ?? "—"}\n同一 Key 跨环境共用站点统计";
            footer.Children.Add(row);
        }
        if (reading is null || reading.Stale) footer.Opacity = UsageLastSeen.Dimmed;
        var periods = reading?.Quota.Periods ?? default;
        string? error = periods.Get("error").Text();
        if (!string.IsNullOrEmpty(error)) footer.ToolTip = CcSwitchPresentation.Message(error);
        return footer;
    }
    private static bool CcSwitchOfficial(Guid displayId, CcSwitchSession session)
    {
        var reference = session.Displays.State.Displays.Single(row => row.Id == displayId).Reference;
        return session.Catalog?.Provider(reference)?.Official == true;
    }
}
