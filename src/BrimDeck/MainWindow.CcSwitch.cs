using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using BrimDeck.Core;

namespace BrimDeck;

public partial class MainWindow
{
    private string? _ccSwitchUiError;
    private bool _ccSwitchMenuOpen;
    private void TrackCcSwitchMenu(ContextMenu menu)
    {
        menu.Opened += (_, _) => _ccSwitchMenuOpen = true;
        menu.Closed += (_, _) => { _ccSwitchMenuOpen = false; CcSwitchChanged(); };
    }
    private IReadOnlyList<AppEntry> QuotaApps => _app.CcSwitch is { } bridge ? CcSwitchPresentation.Columns(bridge).Select(row => row.Entry).ToList() : Settings.EnabledApps;
    private ProviderSnapshot QuotaSnapshot(AppEntry entry) => _app.CcSwitch is { } bridge
        ? CcSwitchPresentation.Columns(bridge).FirstOrDefault(row => row.Entry.InstanceId == entry.InstanceId)?.Quota ?? new(entry.QuotaSource)
        : DashboardUsage.Quota(entry, Snapshots);

    internal void CcSwitchChanged()
    {
        _usageBuilt = null; _usageDirty = true;
        if (!_ccSwitchMenuOpen) { RenderUsage(); RenderCompact(); }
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
        var session = _app.CcSwitch!;
        var menu = new ContextMenu { Style = (Style)FindResource("ShelfMenu"), PlacementTarget = button, Placement = PlacementMode.Bottom };
        TrackCcSwitchMenu(menu);
        var groupName = new TextBox { MinWidth = 180, MaxLength = 160, ToolTip = "分组名称，留空按站点分组" };
        AutomationProperties.SetName(groupName, "分组名称（可选）");
        menu.Items.Add(new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = groupName, StaysOpenOnClick = true });
        menu.Items.Add(new Separator());
        if (!session.Online) menu.Items.Add(new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = "请打开 CC Switch", IsEnabled = false });
        else foreach (var target in session.Catalog!.Targets.Where(target => target.Available && target.Environment == session.Displays.State.Environment))
        {
            var tool = new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = target.Tool == "claude" ? "Claude" : "Codex" };
            foreach (var provider in target.Providers)
            {
                var reference = new CcSwitchReference(target.Environment, target.EnvironmentId!, target.Tool, provider.Id);
                var item = new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = provider.Name, IsCheckable = true, IsChecked = session.Displays.State.Displays.Any(row => row.Reference == reference) };
                item.IsEnabled = !item.IsChecked; item.InputGestureText = item.IsChecked ? "✓" : "";
                item.Click += (_, _) => CcSwitchEdit(() => { session.Import(reference, string.IsNullOrWhiteSpace(groupName.Text) ? provider.Station ?? provider.Name : groupName.Text); _ = session.RefreshAsync(ct: _app.Lifetime.Token); });
                tool.Items.Add(item);
            }
            menu.Items.Add(tool);
        }
        button.ContextMenu = menu; menu.IsOpen = true;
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
        Button? keys = null;
        keys = ModelAction(group.Name + " ▾", "选择 " + group.Name + " 的 Key", () =>
        {
            var menu = new ContextMenu { Style = (Style)FindResource("ShelfMenu"), PlacementTarget = keys, Placement = PlacementMode.Bottom };
            TrackCcSwitchMenu(menu);
            foreach (var member in session.Displays.State.Displays.Where(row => row.GroupId == group.Id))
            {
                string name = session.Catalog?.Provider(member.Reference)?.Name ?? "配置不可用";
                var item = new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = (member.Reference.Tool == "claude" ? "Claude · " : "Codex · ") + name, IsCheckable = true, IsChecked = member.Id == displayId };
                item.Click += (_, _) => CcSwitchEdit(() => { session.Select(member.Id); _ = session.RefreshAsync(ct: _app.Lifetime.Token); }); menu.Items.Add(item);
            }
            menu.Items.Add(new Separator());
            var remove = new MenuItem { Style = (Style)FindResource("ShelfMenuItem"), Header = "移除此显示" };
            remove.Click += (_, _) => CcSwitchEdit(() => session.Remove(displayId)); menu.Items.Add(remove);
            keys!.ContextMenu = menu; menu.IsOpen = true;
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
            string tokens = period?.TotalTokens is { } total ? total.ToString("#,0") : "—";
            string requests = period?.Requests is { } count ? count.ToString("#,0") : "—";
            var row = UI.Text($"{(days == 1 ? "今日" : days + "日")}   {money}   {tokens} Token   {requests} 次", font, Look.Secondary);
            row.ToolTip = "Asia/Shanghai · 含今天的自然日\n实际费用 · Token · 请求数\n同一 Key 跨环境共用站点统计";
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
