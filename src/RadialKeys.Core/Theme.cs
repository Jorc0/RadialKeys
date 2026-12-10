using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RadialKeys.Core;

public enum ThemeShape
{
    Petals,
    Segments,
}

/// <summary>
/// Visual theme loaded from JSON. Every property has a default (the "default" theme), so a theme file
/// only needs the values it changes. Colors are "#RRGGBB" or "#AARRGGBB".
/// </summary>
public sealed class Theme
{
    public const string DefaultId = "default";

    public string Id { get; set; } = DefaultId;

    public string Name { get; set; } = "Default";

    public ThemeShape Shape { get; set; } = ThemeShape.Segments;

    public string FontFamily { get; set; } = "Segoe UI";

    public string FontWeight { get; set; } = "SemiBold";

    public double FontSize { get; set; } = 20;

    public double HoverFontSize { get; set; } = 28;

    public double BorderWidth { get; set; } = 1;

    public double HoverBorderWidth { get; set; } = 3;

    public double CornerRadius { get; set; } = 14;

    public double PointerRadius { get; set; } = 9;

    public ThemeColors Colors { get; set; } = new();

    public ThemeGlow? Glow { get; set; }

    public IEnumerable<(string Name, string Value)> AllColors()
    {
        var colors = new List<(string, string)>();
        foreach (var property in typeof(ThemeColors).GetProperties())
            colors.Add(($"colors.{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}", (string)property.GetValue(Colors)!));
        if (Glow is not null)
            colors.Add(("glow.color", Glow.Color));
        return colors;
    }

    /// <summary>Parses "#RRGGBB" or "#AARRGGBB" into 0xAARRGGBB.</summary>
    public static bool TryParseColor(string? text, out uint argb)
    {
        argb = 0;
        if (text is not { Length: 7 or 9 } || text[0] != '#'
            || !uint.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            return false;

        argb = text.Length == 7 ? 0xFF000000 | value : value;
        return true;
    }
}

public sealed class ThemeColors
{
    public string Backdrop { get; set; } = "#00000000";

    public string Panel { get; set; } = "#F0161B22";

    public string PanelBorder { get; set; } = "#40FFFFFF";

    public string Text { get; set; } = "#FFFFFFFF";

    public string Muted { get; set; } = "#B0C9D1D9";

    public string Disc { get; set; } = "#F0161B22";

    public string DiscBorder { get; set; } = "#40FFFFFF";

    public string Petal { get; set; } = "#FF232A35";

    public string PetalBorder { get; set; } = "#30FFFFFF";

    public string PetalHover { get; set; } = "#FF2B3D57";

    public string Key { get; set; } = "#FFE6EDF3";

    public string KeyHover { get; set; } = "#FF0D1117";

    public string KeyHoverBackground { get; set; } = "#FF58A6FF";

    public string Hub { get; set; } = "#FF1C2330";

    public string HubText { get; set; } = "#FFFFFFFF";

    public string Accent { get; set; } = "#FF58A6FF";

    public string Button { get; set; } = "#FF232A35";

    public string ButtonHover { get; set; } = "#FF2B3D57";

    public string ButtonText { get; set; } = "#FFE6EDF3";

    public string Close { get; set; } = "#FFFF8182";

    public string Pointer { get; set; } = "#FFFFFFFF";

    public string PointerBorder { get; set; } = "#FF0D1117";
}

public sealed class ThemeGlow
{
    public string Color { get; set; } = "#FF58A6FF";

    public double Radius { get; set; } = 12;
}

public sealed class ThemeException(string message, Exception? inner = null) : Exception(message, inner);

public static class ThemeParser
{
    private const double MaxFontSize = 200;
    private const double MaxLength = 100;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static Theme Parse(string json)
    {
        Theme? theme;
        try
        {
            theme = JsonSerializer.Deserialize<Theme>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new ThemeException($"Invalid JSON: {ex.Message}", ex);
        }

        if (theme is null || string.IsNullOrWhiteSpace(theme.Id))
            throw new ThemeException("Missing \"id\".");
        if (theme.Colors is null)
            throw new ThemeException("\"colors\" must be an object.");
        if (string.IsNullOrWhiteSpace(theme.Name))
            theme.Name = theme.Id;

        // WPF would read "location#family" as a font file to fetch, also from a network share.
        if (string.IsNullOrWhiteSpace(theme.FontFamily) || theme.FontFamily.AsSpan().IndexOfAny("#\\/:") >= 0)
            throw new ThemeException("\"fontFamily\" must name installed fonts, separated by commas.");
        if (string.IsNullOrWhiteSpace(theme.FontWeight))
            throw new ThemeException("Missing \"fontWeight\".");

        foreach (var (name, value) in theme.AllColors())
        {
            if (!Theme.TryParseColor(value, out _))
                throw new ThemeException($"\"{name}\" is not a color (\"#RRGGBB\" or \"#AARRGGBB\"): \"{value}\".");
        }

        Check("fontSize", theme.FontSize, 1, MaxFontSize);
        Check("hoverFontSize", theme.HoverFontSize, 1, MaxFontSize);
        Check("pointerRadius", theme.PointerRadius, 1, MaxLength);
        Check("borderWidth", theme.BorderWidth, 0, MaxLength);
        Check("hoverBorderWidth", theme.HoverBorderWidth, 0, MaxLength);
        Check("cornerRadius", theme.CornerRadius, 0, MaxLength);
        if (theme.Glow is not null)
            Check("glow.radius", theme.Glow.Radius, 0, MaxLength);

        return theme;
    }

    private static void Check(string name, double value, double min, double max)
    {
        if (!(value >= min && value <= max))
            throw new ThemeException($"\"{name}\" must be between {min} and {max}.");
    }
}

/// <summary>
/// A theme is known by its file name, whatever "id" its JSON carries: that is what the settings and the menu refer to.
/// </summary>
public sealed class ThemeCatalog(FileCatalog files)
{
    public IReadOnlyList<(string Id, string Name)> List() => files.Ids()
        .Select(id => (id, Theme: files.FindAll(id).Select(path => TryLoad(id, path, null)).FirstOrDefault(theme => theme is not null)))
        .Where(entry => entry.Theme is not null)
        .Select(entry => (entry.id, entry.Theme!.Name))
        .ToArray();

    /// <summary>Falls back to the "default" file and finally to the built-in defaults, so the keyboard always opens.</summary>
    public Theme Resolve(string? requested, Action<string, Exception>? onError = null)
    {
        foreach (var id in new[] { requested, Theme.DefaultId }.OfType<string>().Distinct())
        {
            var paths = files.FindAll(id).ToArray();
            if (paths.Length == 0 && id != Theme.DefaultId)
                onError?.Invoke(id, new ThemeException("File not found."));

            foreach (var path in paths)
            {
                if (TryLoad(id, path, onError) is { } theme)
                    return theme;
            }
        }

        return new Theme();
    }

    private static Theme? TryLoad(string id, string path, Action<string, Exception>? onError)
    {
        try
        {
            var theme = ThemeParser.Parse(File.ReadAllText(path));
            theme.Id = id;
            return theme;
        }
        catch (Exception ex) when (ex is ThemeException or IOException or UnauthorizedAccessException)
        {
            onError?.Invoke(id, ex);
            return null;
        }
    }
}
