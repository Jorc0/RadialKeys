using System.Globalization;
using System.Text.Json;

namespace RadialKeys.Core;

public static class CultureFallback
{
    public const string Default = "en";

    /// <summary>
    /// "auto" follows <paramref name="ui"/>; then the neutral language ("es-ES" → "es"), then English.
    /// </summary>
    public static IReadOnlyList<string> Candidates(string? requested, CultureInfo ui)
    {
        var name = string.IsNullOrWhiteSpace(requested) || requested.Equals("auto", StringComparison.OrdinalIgnoreCase)
            ? ui.Name
            : requested.Trim();

        var result = new List<string>();
        void Add(string candidate)
        {
            if (candidate.Length > 0 && !result.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                result.Add(candidate);
        }

        Add(name);
        var dash = name.IndexOf('-');
        if (dash > 0)
            Add(name[..dash]);
        Add(Default);
        return result;
    }
}

/// <summary>
/// Looks up files by id across directories ordered from highest to lowest priority,
/// so users can override or add layouts and translations without rebuilding.
/// </summary>
public sealed class FileCatalog(IReadOnlyList<string> directories, string extension = ".json")
{
    public IReadOnlyList<string> Directories { get; } = directories;

    public string? Find(string id)
    {
        foreach (var directory in Directories)
        {
            var path = Path.Combine(directory, id + extension);
            if (File.Exists(path))
                return path;
        }

        return null;
    }

    public IReadOnlyList<string> Ids() => Directories
        .Where(Directory.Exists)
        .SelectMany(d => Directory.EnumerateFiles(d, "*" + extension))
        .Select(Path.GetFileNameWithoutExtension)
        .OfType<string>()
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

public sealed class LayoutCatalog(FileCatalog files)
{
    public IReadOnlyList<(string Id, string Name)> List() => files.Ids()
        .Select(id => (id, LayoutParser.ReadName(File.ReadAllText(files.Find(id)!))))
        .Where(entry => entry.Item2 is not null)
        .Select(entry => (entry.id, entry.Item2!))
        .ToArray();

    public Layout Load(string id)
    {
        var path = files.Find(id) ?? throw new LayoutException($"Layout \"{id}\" not found.");
        return LayoutParser.Parse(File.ReadAllText(path));
    }

    public Layout Resolve(string? requested, CultureInfo ui, Action<string, Exception>? onError = null)
    {
        foreach (var candidate in CultureFallback.Candidates(requested, ui))
        {
            if (files.Find(candidate) is null)
                continue;

            try
            {
                return Load(candidate);
            }
            catch (LayoutException ex)
            {
                onError?.Invoke(candidate, ex);
            }
        }

        throw new LayoutException("No usable layout found.");
    }
}

public sealed class Localizer
{
    private readonly Dictionary<string, string> strings;

    private Localizer(Dictionary<string, string> strings, string language)
    {
        this.strings = strings;
        Language = language;
    }

    public string Language { get; }

    public string this[string key] => Get(key, key);

    public string Get(string key, string fallback) => strings.TryGetValue(key, out var value) ? value : fallback;

    public string Format(string key, params object?[] args) => string.Format(CultureInfo.CurrentCulture, this[key], args);

    /// <summary>
    /// Merges every matching file, from English up to the most specific culture, so missing keys fall back gracefully.
    /// </summary>
    public static Localizer Load(FileCatalog files, string? requested, CultureInfo ui)
    {
        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
        var candidates = CultureFallback.Candidates(requested, ui);
        var language = CultureFallback.Default;

        foreach (var candidate in candidates.Reverse())
        {
            foreach (var directory in files.Directories.Reverse())
            {
                var path = Path.Combine(directory, candidate + ".json");
                if (!File.Exists(path))
                    continue;

                Dictionary<string, string>? table;
                try
                {
                    table = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                }
                catch (JsonException)
                {
                    continue;
                }

                if (table is null)
                    continue;

                foreach (var (key, value) in table)
                    strings[key] = value;
                language = candidate;
            }
        }

        return new Localizer(strings, language);
    }
}
