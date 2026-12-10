using System.Globalization;
using System.Text.Json;

namespace RadialKeys.Core;

public sealed record LayoutPage(string Id, IReadOnlyList<IReadOnlyList<KeyToken>> Petals)
{
    public KeyToken this[int petal, Slot slot] => Petals[petal][(int)slot];
}

public sealed record Layout(string Id, string Name, IReadOnlyList<LayoutPage> Pages);

public sealed class LayoutException(string message, Exception? inner = null) : Exception(message, inner);

public static class LayoutParser
{
    public const int PetalCount = 8;
    public const int SlotCount = 4;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static Layout Parse(string json)
    {
        LayoutDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<LayoutDto>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new LayoutException($"Invalid JSON: {ex.Message}", ex);
        }

        if (dto is null || string.IsNullOrWhiteSpace(dto.Id))
            throw new LayoutException("Missing \"id\".");
        if (dto.Pages is not { Count: > 0 })
            throw new LayoutException("A layout needs at least one page.");

        var culture = CultureFor(dto.Id);
        var pages = new List<LayoutPage>();
        foreach (var page in dto.Pages)
        {
            if (page is null || string.IsNullOrWhiteSpace(page.Id))
                throw new LayoutException("Every page needs an \"id\".");
            var id = page.Id;
            if (pages.Any(p => p.Id == id))
                throw new LayoutException($"Duplicated page \"{id}\".");

            pages.Add(page.From is null
                ? new LayoutPage(id, ParsePetals(page))
                : Derive(id, page, pages, dto.Pages, culture));
        }

        return new Layout(dto.Id, string.IsNullOrWhiteSpace(dto.Name) ? dto.Id : dto.Name, pages);
    }

    public static string? ReadName(string json)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<LayoutDto>(json, Options);
            return string.IsNullOrWhiteSpace(dto?.Name) ? dto?.Id : dto.Name;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlyList<IReadOnlyList<KeyToken>> ParsePetals(PageDto page)
    {
        if (page.Petals is not { Count: PetalCount })
            throw new LayoutException($"Page \"{page.Id}\" must have exactly {PetalCount} petals.");

        return page.Petals.Select((petal, index) =>
        {
            if (petal is null || petal.Count > SlotCount)
                throw new LayoutException($"Petal {index + 1} of page \"{page.Id}\" must have at most {SlotCount} entries.");

            try
            {
                return (IReadOnlyList<KeyToken>)Enumerable.Range(0, SlotCount)
                    .Select(slot => KeyToken.Parse(slot < petal.Count ? petal[slot] : null))
                    .ToArray();
            }
            catch (FormatException ex)
            {
                throw new LayoutException($"Page \"{page.Id}\", petal {index + 1}: {ex.Message}", ex);
            }
        }).ToArray();
    }

    private static LayoutPage Derive(string id, PageDto page, List<LayoutPage> built, List<PageDto> declared, CultureInfo culture)
    {
        var source = built.FirstOrDefault(p => p.Id == page.From);
        if (source is null || declared.First(p => p.Id == page.From).From is not null)
            throw new LayoutException($"Page \"{id}\" derives from \"{page.From}\", which must be an earlier page with its own petals.");

        Func<KeyToken, KeyToken> transform = page.Transform?.ToLowerInvariant() switch
        {
            "upper" => t => t.ToUpper(culture),
            "lower" => t => t.ToLower(culture),
            _ => throw new LayoutException($"Page \"{id}\" needs \"transform\": \"upper\" or \"lower\"."),
        };

        return new LayoutPage(id, source.Petals.Select(p => (IReadOnlyList<KeyToken>)p.Select(transform).ToArray()).ToArray());
    }

    private static CultureInfo CultureFor(string id)
    {
        try
        {
            return CultureInfo.GetCultureInfo(id);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private sealed record LayoutDto(string? Id, string? Name, List<PageDto>? Pages);

    private sealed record PageDto(string? Id, string? From, string? Transform, List<List<string>?>? Petals);
}
