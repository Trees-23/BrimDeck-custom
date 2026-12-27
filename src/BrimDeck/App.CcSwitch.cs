using System.Windows.Threading;
using BrimDeck.Core;

namespace BrimDeck;

public partial class App
{
    internal CcSwitchSession? CcSwitch { get; private set; }
    private DispatcherTimer? _ccSwitchPoll;
    private void InitializeCcSwitch(string folder)
    {
        if (!RelayPreview.Enabled) return;
        // A damaged display file is not replaced with an empty one.
        try { CcSwitch = new(new CcSwitchBridge(RelayPreview.DiscoveryPath), new CcSwitchDisplays(folder)); }
        catch (Exception ex) when (ex is System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show("BrimDeck 显示配置无法读取，请检查 cc-switch-displays.json。", "BrimDeck");
            throw;
        }
        CcSwitch.Changed += () =>
        {
            if (Exiting || Deck is null) return;
            foreach (var deck in Decks) deck.CcSwitchChanged();
            if (RelayPreview.Isolated) Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => Deck.CaptureCcSwitchAcceptance());
        };
    }
    private void StartCcSwitch()
    {
        if (CcSwitch is null) return;
        _ccSwitchPoll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _ccSwitchPoll.Tick += async (_, _) => { if (!Exiting) await CcSwitch.RefreshAsync(ct: Lifetime.Token); };
        _ccSwitchPoll.Start();
        _ = CcSwitch.RefreshAsync(ct: Lifetime.Token);
        if (RelayPreview.Isolated)
        {
            if (Deck.IsLoaded) Deck.OpenCcSwitchAcceptance();
            else Deck.Loaded += (_, _) => Deck.OpenCcSwitchAcceptance();
        }
        Exit += (_, _) => _ccSwitchPoll.Stop();
    }
}
