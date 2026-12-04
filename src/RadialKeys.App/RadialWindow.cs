using System.Runtime.InteropServices;
using RadialKeys.Core;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

/// <summary>
/// Click-through, never-activated topmost window: the game keeps keyboard focus while the ring is shown.
/// </summary>
internal sealed class RadialWindow : Window
{
    private readonly RingGeometry geometry;

    public RadialWindow(RadialView view, RingGeometry geometry)
    {
        this.geometry = geometry;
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

    public void ShowAt(POINT point, bool centerOfMonitor)
    {
        if (!IsVisible)
            Show();
        Place(point, centerOfMonitor);

        // WPF resizes the window after a DPI change between monitors; place it again once that settles.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Place(point, centerOfMonitor));
    }

    private void Place(POINT point, bool centerOfMonitor)
    {
        var info = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST), ref info);
        var work = info.Work;

        GetWindowRect(Handle, out var rect);
        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var cx = centerOfMonitor ? (work.Left + work.Right) / 2 : point.X;
        var cy = centerOfMonitor ? (work.Top + work.Bottom) / 2 : point.Y;

        // The transparent margin may hang off the screen; only the visible panel has to stay on it.
        var margin = (int)(width * RingGeometry.Margin / geometry.Width);
        var x = Math.Clamp(cx - (int)(width * geometry.Center.X / geometry.Width), work.Left - margin, Math.Max(work.Left - margin, work.Right - width + margin));
        var y = Math.Clamp(cy - (int)(height * geometry.Center.Y / geometry.Height), work.Top - margin, Math.Max(work.Top - margin, work.Bottom - height + margin));
        SetWindowPos(Handle, HWND_TOPMOST, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }
}
