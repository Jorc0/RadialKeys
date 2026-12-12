using System.Text.Json;
using System.Text.Json.Serialization;

namespace RadialKeys.Core;

public enum Anchor
{
    Cursor,
    Center,
}

public enum InputMode
{
    Auto,
    Unicode,
}

/// <summary>
/// Pointer: aim at a key and click. Stick: the mouse works like an analog stick that picks a group of
/// four by direction, and the button pressed picks the key, so nothing has to be aimed at.
/// </summary>
public enum ControlMode
{
    Pointer,
    Stick,
}

public sealed class AppSettings
{
    public string Language { get; set; } = "auto";

    public string Layout { get; set; } = "auto";

    public string Hotkey { get; set; } = "Ctrl+Alt+Shift+K";

    public Anchor Anchor { get; set; } = Anchor.Cursor;

    public InputMode InputMode { get; set; } = InputMode.Auto;

    public string Theme { get; set; } = "default";

    public ControlMode Control { get; set; } = ControlMode.Pointer;

    public double PointerSpeed { get; set; } = 1.0;

    public double Travel { get; set; } = 140;

    public double Deadzone { get; set; } = 0.35;

    public bool CloseAfterEnter { get; set; } = true;

    public double Scale { get; set; } = 1.0;

    public ButtonSettings Buttons { get; set; } = new();

    public AppSettings Normalize()
    {
        PointerSpeed = Math.Clamp(PointerSpeed, 0.2, 5);
        Travel = Math.Clamp(Travel, 30, 1000);
        Deadzone = Math.Clamp(Deadzone, 0.05, 0.9);
        Scale = Math.Clamp(Scale, 0.5, 3);
        Buttons ??= new ButtonSettings();
        return this;
    }
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            var defaults = new AppSettings();
            Save(path, defaults);
            return defaults;
        }

        return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? new AppSettings()).Normalize();
    }

    /// <summary>Written to a sibling file and swapped in, so a crash mid-write cannot leave half a file.</summary>
    public static void Save(string path, AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
        File.Move(temporary, path, overwrite: true);
    }
}

public static class AppPaths
{
    public const string HomeVariable = "RADIALKEYS_HOME";

    /// <summary>
    /// The user-level variable is read straight from the registry on Windows, so a value set after the
    /// launching process (e.g. Logi Plugin Service) started still applies.
    /// </summary>
    public static string ResolveHome()
    {
        var home = Environment.GetEnvironmentVariable(HomeVariable);
        if (string.IsNullOrWhiteSpace(home) && OperatingSystem.IsWindows())
            home = Environment.GetEnvironmentVariable(HomeVariable, EnvironmentVariableTarget.User);

        return string.IsNullOrWhiteSpace(home)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadialKeys")
            : home;
    }

    public static string Settings(string home) => Path.Combine(home, "settings.json");

    public static string Log(string home) => Path.Combine(home, "logs", "radialkeys.log");

    public static string Layouts(string root) => Path.Combine(root, "layouts");

    public static string Locales(string root) => Path.Combine(root, "locales");

    public static string Themes(string root) => Path.Combine(root, "themes");
}

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

public readonly record struct HotkeySpec(HotkeyModifiers Modifiers, string Key)
{
    public static bool TryParse(string? text, out HotkeySpec spec)
    {
        spec = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return false;

        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var modifier = ParseModifier(part);
            if (modifier == HotkeyModifiers.None)
                return false;
            modifiers |= modifier;
        }

        if (ParseModifier(parts[^1]) != HotkeyModifiers.None)
            return false;

        spec = new HotkeySpec(modifiers, parts[^1]);
        return true;
    }

    public override string ToString()
    {
        var names = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
            names.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
            names.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
            names.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win))
            names.Add("Win");
        names.Add(Key.Length == 1 ? Key.ToUpperInvariant() : Key);
        return string.Join('+', names);
    }

    private static HotkeyModifiers ParseModifier(string part) => part.ToLowerInvariant() switch
    {
        "ctrl" or "control" => HotkeyModifiers.Control,
        "alt" => HotkeyModifiers.Alt,
        "shift" => HotkeyModifiers.Shift,
        "win" or "windows" => HotkeyModifiers.Win,
        _ => HotkeyModifiers.None,
    };
}
