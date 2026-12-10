using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

/// <summary>
/// Click-through, never-activated topmost window: the game keeps keyboard focus while the ring is shown.
/// </summary>
internal sealed class RadialWindow : Window
{
    private readonly RingGeometry geometry;
    private readonly RadialView view;

    public RadialWindow(RadialView view, RingGeometry geometry)
    {
        this.geometry = geometry;
        this.view = view;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Focusable = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        Left = -32000;
        Top = -32000;
        Content = view;
        SourceInitialized += (_, _) =>
        {
            var style = GetWindowLongPtr(Handle, GWL_EXSTYLE).ToInt64();
            SetWindowLongPtr(Handle, GWL_EXSTYLE, new IntPtr(style | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST));
        };
    }

    private IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

    public void ShowAt(POINT point, bool centerOfMonitor, double requestedScale)
    {
        var monitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(monitor, ref info);
        var dpi = GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out var dpiX, out _) == 0 ? dpiX / 96.0 : 1.0;
        var work = new PixelRect(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
        var placement = Placement.Compute(geometry, work, dpi, requestedScale, point.X, point.Y, centerOfMonitor);
        FileLog.Info($"Open at {point.X},{point.Y}: monitor work {work.Left},{work.Top} {work.Width}x{work.Height} at {dpi:P0}, window {placement.X},{placement.Y} {placement.Width}x{placement.Height}, scale {placement.Scale:0.##}");

        if (view.Scale != placement.Scale)
        {
            view.Scale = placement.Scale;
            view.InvalidateMeasure();
        }

        if (!IsVisible)
            Show();
        Move(placement);

        // Moving to a monitor with another DPI makes WPF resize the window and may shift it; settle it once that is
        // done, unless the keyboard was closed in the meantime.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (IsVisible)
                Move(placement);
        });
    }

    private void Move(WindowPlacement placement) =>
        SetWindowPos(Handle, HWND_TOPMOST, placement.X, placement.Y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
}
