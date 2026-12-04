using System.Runtime.InteropServices;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

/// <summary>
/// Types into the foreground window. In <see cref="InputMode.Auto"/> each character that exists on the
/// active keyboard layout (alone or with Shift) is sent as a scan code, which games reading raw or
/// DirectInput keyboards understand; everything else (accents, emoji, AltGr symbols, dead keys,
/// letters while Caps Lock is on) falls back to Unicode packets.
/// </summary>
internal sealed class KeySender
{
    private const ushort ShiftScan = 0x2A;
    private static readonly int InputSize = Marshal.SizeOf<INPUT>();

    public InputMode Mode { get; set; }

    public void SendText(string text)
    {
        var inputs = new List<INPUT>(text.Length * 4);
        var layout = ForegroundLayout();
        var capsLock = (GetKeyState(VK_CAPITAL) & 1) != 0;
        Span<char> units = stackalloc char[2];

        foreach (var rune in text.EnumerateRunes())
        {
            if (Mode == InputMode.Auto && rune.IsBmp && TryAddLayoutKey(inputs, (char)rune.Value, layout, capsLock))
                continue;

            var count = rune.EncodeToUtf16(units);
            for (var i = 0; i < count; i++)
            {
                inputs.Add(Keyboard(units[i], KEYEVENTF_UNICODE));
                inputs.Add(Keyboard(units[i], KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
            }
        }

        Send(inputs);
    }

    public void SendKey(NamedKey key)
    {
        var vk = VirtualKey(key);
        var inputs = new List<INPUT>(2);
        if (TryScan(vk, ForegroundLayout(), out var scan, out var extended))
        {
            AddStroke(inputs, scan, extended);
        }
        else
        {
            inputs.Add(new INPUT { Type = INPUT_KEYBOARD, Data = { Keyboard = new KEYBDINPUT { Vk = vk } } });
            inputs.Add(new INPUT { Type = INPUT_KEYBOARD, Data = { Keyboard = new KEYBDINPUT { Vk = vk, Flags = KEYEVENTF_KEYUP } } });
        }

        Send(inputs);
    }

    private static bool TryAddLayoutKey(List<INPUT> inputs, char ch, IntPtr layout, bool capsLock)
    {
        if (capsLock && char.IsLetter(ch))
            return false;

        var result = VkKeyScanEx(ch, layout);
        if (result == -1)
            return false;

        var vk = (ushort)(result & 0xFF);
        var shiftState = (result >> 8) & 0xFF;
        if ((shiftState & ~1) != 0)
            return false;
        if ((MapVirtualKeyEx(vk, MAPVK_VK_TO_CHAR, layout) & 0x80000000) != 0)
            return false;
        if (!TryScan(vk, layout, out var scan, out var extended))
            return false;

        var shift = (shiftState & 1) != 0;
        if (shift)
            inputs.Add(Scan(ShiftScan, 0));
        AddStroke(inputs, scan, extended);
        if (shift)
            inputs.Add(Scan(ShiftScan, KEYEVENTF_KEYUP));
        return true;
    }

    private static bool TryScan(ushort vk, IntPtr layout, out ushort scan, out bool extended)
    {
        var code = MapVirtualKeyEx(vk, MAPVK_VK_TO_VSC_EX, layout);
        scan = (ushort)(code & 0xFF);
        extended = (code & 0xFF00) is 0xE000 or 0xE100;
        return scan != 0;
    }

    private static void AddStroke(List<INPUT> inputs, ushort scan, bool extended)
    {
        var flags = extended ? KEYEVENTF_EXTENDEDKEY : 0;
        inputs.Add(Scan(scan, flags));
        inputs.Add(Scan(scan, flags | KEYEVENTF_KEYUP));
    }

    private static INPUT Scan(ushort scan, uint flags) => Keyboard(scan, flags | KEYEVENTF_SCANCODE);

    private static INPUT Keyboard(ushort scan, uint flags) =>
        new() { Type = INPUT_KEYBOARD, Data = { Keyboard = new KEYBDINPUT { Scan = scan, Flags = flags } } };

    private static void Send(List<INPUT> inputs)
    {
        if (inputs.Count == 0)
            return;

        var array = inputs.ToArray();
        var sent = SendInput((uint)array.Length, array, InputSize);
        if (sent != array.Length)
            FileLog.Error($"SendInput delivered {sent}/{array.Length} events (error {Marshal.GetLastWin32Error()}); the target may run elevated.");
    }

    private static IntPtr ForegroundLayout() => GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero));

    private static ushort VirtualKey(NamedKey key) => key switch
    {
        NamedKey.Enter => 0x0D,
        NamedKey.Backspace => 0x08,
        NamedKey.Tab => 0x09,
        NamedKey.Escape => 0x1B,
        NamedKey.Space => 0x20,
        NamedKey.Left => 0x25,
        NamedKey.Up => 0x26,
        NamedKey.Right => 0x27,
        NamedKey.Down => 0x28,
        NamedKey.Home => 0x24,
        NamedKey.End => 0x23,
        NamedKey.Delete => 0x2E,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };
}
