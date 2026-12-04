using System.Windows.Input;
using System.Windows.Interop;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

internal sealed class HotkeyListener : IDisposable
{
    private const int Id = 0x524B;
    private static readonly IntPtr MessageOnlyParent = new(-3);
    private readonly HwndSource source;
    private bool registered;

    public HotkeyListener()
    {
        source = new HwndSource(new HwndSourceParameters("RadialKeys.Hotkey") { ParentWindow = MessageOnlyParent, WindowStyle = 0 });
        source.AddHook(WndProc);
    }

    public event Action? Pressed;

    public bool Register(HotkeySpec spec)
    {
        Unregister();
        if (!TryVirtualKey(spec.Key, out var vk))
            return false;

        registered = RegisterHotKey(source.Handle, Id, (uint)spec.Modifiers | MOD_NOREPEAT, vk);
        return registered;
    }

    public void Dispose()
    {
        Unregister();
        source.RemoveHook(WndProc);
        source.Dispose();
    }

    private void Unregister()
    {
        if (registered)
            UnregisterHotKey(source.Handle, Id);
        registered = false;
    }

    private static bool TryVirtualKey(string name, out uint vk)
    {
        vk = 0;
        if (name.All(char.IsAsciiDigit) && name.Length > 1)
            return false;

        var keyName = name.Length == 1 && char.IsAsciiDigit(name[0]) ? "D" + name : name;
        if (!Enum.TryParse<Key>(keyName, ignoreCase: true, out var key) || key == Key.None)
            return false;

        vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        return vk != 0;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == Id)
        {
            handled = true;
            Pressed?.Invoke();
        }

        return IntPtr.Zero;
    }
}
