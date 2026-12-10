using System.Globalization;

namespace RadialKeys.Core;

public enum NamedKey
{
    Enter,
    Backspace,
    Tab,
    Escape,
    Space,
    Left,
    Right,
    Up,
    Down,
    Home,
    End,
    Delete,
}

public enum Slot
{
    Left = 0,
    Right = 1,
    Up = 2,
    Down = 3,
}

public readonly record struct KeyToken
{
    private KeyToken(string? text, NamedKey? key)
    {
        Text = text;
        Key = key;
    }

    public string? Text { get; }

    public NamedKey? Key { get; }

    public bool IsEmpty => Text is null && Key is null;

    public static KeyToken Empty => default;

    public static KeyToken FromText(string text) => new(text, null);

    public static KeyToken FromKey(NamedKey key) => new(null, key);

    /// <summary>
    /// Parses a layout slot: "" is empty, "{Name}" is a <see cref="NamedKey"/>, anything else is literal text.
    /// </summary>
    public static KeyToken Parse(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return Empty;

        if (raw.Length > 2 && raw[0] == '{' && raw[^1] == '}' && raw[1..^1].All(char.IsAsciiLetter))
        {
            return Enum.TryParse<NamedKey>(raw[1..^1], ignoreCase: true, out var key)
                ? FromKey(key)
                : throw new FormatException($"Unknown key \"{raw}\".");
        }

        if (raw.Any(char.IsControl))
            throw new FormatException("Control characters are not allowed; use a named key such as {Enter} or {Tab}.");

        return FromText(raw);
    }

    public string Label => Key switch
    {
        null => Text ?? string.Empty,
        NamedKey.Enter => "⏎",
        NamedKey.Backspace => "⌫",
        NamedKey.Tab => "⇥",
        NamedKey.Escape => "Esc",
        NamedKey.Space => "␣",
        NamedKey.Left => "←",
        NamedKey.Right => "→",
        NamedKey.Up => "↑",
        NamedKey.Down => "↓",
        NamedKey.Home => "⇱",
        NamedKey.End => "⇲",
        NamedKey.Delete => "⌦",
        _ => Key.Value.ToString(),
    };

    public KeyToken ToUpper(CultureInfo culture) => Text is null ? this : FromText(Text.ToUpper(culture));

    public KeyToken ToLower(CultureInfo culture) => Text is null ? this : FromText(Text.ToLower(culture));
}
