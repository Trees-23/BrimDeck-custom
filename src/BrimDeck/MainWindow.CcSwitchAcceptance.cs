using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BrimDeck.Core;

namespace BrimDeck;

public partial class MainWindow
{
    internal void OpenCcSwitchAcceptance()
    {
        if (!RelayPreview.Isolated) return;
        _expandPinned = true;
        SetExpanded(true, instant: true);
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, CaptureCcSwitchAcceptance);
    }
    internal void CaptureCcSwitchAcceptance()
    {
        if (!RelayPreview.Isolated || !IsLoaded || _app.CcSwitch is not { } session) return;
        try
        {
            double width = Math.Max(1, Island.ActualWidth), height = Math.Max(1, Island.ActualHeight);
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
            var visual = new DrawingVisual();
            using (var drawing = visual.RenderOpen()) drawing.DrawRectangle(new VisualBrush(Island) { Stretch = Stretch.Fill }, null, new Rect(0, 0, width, height));
            bitmap.Render(visual); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(Path.Combine(DataHome.Root, "native-island.png"))) encoder.Save(stream);
            var buttons = new List<object>();
            void Visit(DependencyObject node)
            {
                if (node is Button button && button.IsVisible)
                {
                    var point = button.PointToScreen(new Point());
                    buttons.Add(new { name = AutomationProperties.GetName(button), enabled = button.IsEnabled, x = point.X, y = point.Y, width = button.ActualWidth, height = button.ActualHeight });
                }
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Visit(VisualTreeHelper.GetChild(node, i));
            }
            Visit(this);
            var islandStart = Island.PointToScreen(new Point());
            var islandEnd = Island.PointToScreen(new Point(Island.ActualWidth, Island.ActualHeight));
            File.WriteAllText(Path.Combine(DataHome.Root, "native-view.json"), JsonSerializer.Serialize(new {
                online = session.Online, environment = session.Displays.State.Environment, error = session.Error, panel = _ccSwitchPanel, expanded = _expanded,
                island = new { left = islandStart.X, top = islandStart.Y, right = islandEnd.X, bottom = islandEnd.Y },
                displays = session.Displays.State.Displays.Count, groups = session.Displays.State.Groups.Count,
                columns = CcSwitchPresentation.Columns(session).Select(row => row.Entry.Name), buttons
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (IOException) { }
    }
}
