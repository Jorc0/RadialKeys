using System.Runtime.InteropServices;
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
    public RadialWindow(RadialView view)
    {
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

        var x = Math.Clamp(cx - (width / 2), work.Left, Math.Max(work.Left, work.Right - width));
        var y = Math.Clamp(cy - (int)(height * RadialView.RingCenterRatio), work.Top, Math.Max(work.Top, work.Bottom - height));
        SetWindowPos(Handle, HWND_TOPMOST, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }
}
