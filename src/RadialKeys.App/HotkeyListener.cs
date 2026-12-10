using System.Windows.Input;
using System.Windows.Interop;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

internal static class HotkeyIds
{
    public const int Toggle = 1;
    public const int Escape = 2;
}

internal sealed class HotkeyListener : IDisposable
{
    private static readonly IntPtr MessageOnlyParent = new(-3);
    private readonly HwndSource source;
    private readonly HashSet<int> registered = [];

    public HotkeyListener()
    {
        source = new HwndSource(new HwndSourceParameters("RadialKeys.Hotkey") { ParentWindow = MessageOnlyParent, WindowStyle = 0 });
        source.AddHook(WndProc);
    }

    public event Action<int>? Pressed;

    public bool Register(int id, HotkeySpec spec) =>
        TryVirtualKey(spec.Key, out var vk) && Register(id, (uint)spec.Modifiers, vk);

    public bool Register(int id, uint modifiers, uint vk)
    {
        Unregister(id);
        if (!RegisterHotKey(source.Handle, id, modifiers | MOD_NOREPEAT, vk))
            return false;

        registered.Add(id);
        return true;
    }

    public void Unregister(int id)
    {
        if (registered.Remove(id))
            UnregisterHotKey(source.Handle, id);
    }

    public void Dispose()
    {
        foreach (var id in registered.ToArray())
            Unregister(id);
        source.RemoveHook(WndProc);
        source.Dispose();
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
        // Only a hotkey message carries an id; the wParam of any other one may not even fit in an int.
        if (msg != WM_HOTKEY)
            return IntPtr.Zero;

        var id = wParam.ToInt32();
        if (registered.Contains(id))
        {
            handled = true;
            Pressed?.Invoke(id);
        }

        return IntPtr.Zero;
    }
}
