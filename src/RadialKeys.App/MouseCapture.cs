using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

internal enum MouseAction
{
    Left,
    Right,
    Middle,
    Back,
    Forward,
    WheelUp,
    WheelDown,
    TiltLeft,
    TiltRight,
}

/// <summary>
/// While active, a low-level hook swallows all mouse input so the window underneath (usually a game)
/// sees nothing, and reports relative motion and presses instead. Releases are swallowed only when the
/// matching press was: buttons held before opening are released normally and never get stuck.
/// </summary>
internal sealed class MouseCapture : IDisposable
{
    private readonly LowLevelProc proc;
    private readonly Dispatcher dispatcher;
    private readonly HashSet<int> swallowed = [];
    private IntPtr hook;
    private bool active;
    private int wheel;
    private int tilt;

    public MouseCapture(Dispatcher dispatcher)
    {
        this.dispatcher = dispatcher;
        proc = Callback;
    }

    public event Action<int, int>? Moved;

    public event Action<MouseAction>? Acted;

    public event Action<MouseAction>? Released;

    public void Start()
    {
        wheel = 0;
        tilt = 0;

        // Windows silently drops a hook that answered too slowly, so a handle kept from last time may be dead.
        if (hook != IntPtr.Zero)
            UnhookWindowsHookEx(hook);

        hook = SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(null), 0);
        if (hook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        active = true;
    }

    public void Stop()
    {
        active = false;
        if (swallowed.Count == 0)
            Unhook();
    }

    public void Dispose()
    {
        active = false;
        swallowed.Clear();
        Unhook();
    }

    private void Unhook()
    {
        if (hook == IntPtr.Zero || active)
            return;

        UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
    }

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0)
            return CallNextHookEx(hook, code, wParam, lParam);

        var message = (int)wParam;
        var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

        if (ReleasedButton(message, data.MouseData) is { } released)
        {
            if (!swallowed.Remove(released))
                return CallNextHookEx(hook, code, wParam, lParam);
            if (active && ButtonAction(released) is { } button)
                dispatcher.BeginInvoke(() => Released?.Invoke(button));
            if (!active && swallowed.Count == 0)
                dispatcher.BeginInvoke(Unhook);
            return 1;
        }

        if (!active)
        {
            // A new press of a button whose release is still awaited means that release was lost (lock screen,
            // UAC prompt); swallowing this one's instead would leave the button stuck down in the app underneath.
            if (PressedButton(message, data.MouseData) is { } pressed && swallowed.Remove(pressed) && swallowed.Count == 0)
                dispatcher.BeginInvoke(Unhook);
            return CallNextHookEx(hook, code, wParam, lParam);
        }

        switch (message)
        {
            case WM_MOUSEMOVE:
                // Measured against the live cursor, not a stored anchor: games may recenter it on their own.
                GetCursorPos(out var cursor);
                var dx = data.Pt.X - cursor.X;
                var dy = data.Pt.Y - cursor.Y;
                if (dx != 0 || dy != 0)
                    Moved?.Invoke(dx, dy);
                break;
            case WM_MOUSEWHEEL:
                Accumulate(ref wheel, (short)HighWord(data.MouseData), MouseAction.WheelUp, MouseAction.WheelDown);
                break;
            case WM_MOUSEHWHEEL:
                Accumulate(ref tilt, (short)HighWord(data.MouseData), MouseAction.TiltRight, MouseAction.TiltLeft);
                break;
            default:
                if (PressedButton(message, data.MouseData) is { } id && ButtonAction(id) is { } action)
                {
                    swallowed.Add(id);
                    Post(action);
                }

                break;
        }

        return 1;
    }

    private void Accumulate(ref int total, int delta, MouseAction positive, MouseAction negative)
    {
        total += delta;
        for (; total >= WHEEL_DELTA; total -= WHEEL_DELTA)
            Post(positive);
        for (; total <= -WHEEL_DELTA; total += WHEEL_DELTA)
            Post(negative);
    }

    private void Post(MouseAction action) => dispatcher.BeginInvoke(() => Acted?.Invoke(action));

    private static int? PressedButton(int message, uint mouseData) => message switch
    {
        WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN => message,
        WM_XBUTTONDOWN => XButtonId(HighWord(mouseData)),
        _ => null,
    };

    private static int? ReleasedButton(int message, uint mouseData) => message switch
    {
        WM_LBUTTONUP => WM_LBUTTONDOWN,
        WM_RBUTTONUP => WM_RBUTTONDOWN,
        WM_MBUTTONUP => WM_MBUTTONDOWN,
        WM_XBUTTONUP => XButtonId(HighWord(mouseData)),
        _ => null,
    };

    private static MouseAction? ButtonAction(int id) => id switch
    {
        WM_LBUTTONDOWN => MouseAction.Left,
        WM_RBUTTONDOWN => MouseAction.Right,
        WM_MBUTTONDOWN => MouseAction.Middle,
        _ when id == XButtonId(1) => MouseAction.Back,
        _ when id == XButtonId(2) => MouseAction.Forward,
        _ => null,
    };

    private static int XButtonId(int button) => (WM_XBUTTONDOWN << 4) | button;

    private static int HighWord(uint value) => (int)(value >> 16) & 0xFFFF;
}
