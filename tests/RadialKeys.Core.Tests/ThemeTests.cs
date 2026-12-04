using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class ThemeTests
{
    private static ThemeCatalog Catalog(params string[] extra) =>
        new(new FileCatalog([.. extra, AppPaths.Themes(AppContext.BaseDirectory)]));

    [Theory]
    [InlineData("default")]
    [InlineData("futuristic")]
    [InlineData("flat-light")]
    [InlineData("flat-dark")]
    [InlineData("high-contrast")]
    public void Bundled_themes_load(string id)
    {
        var theme = Catalog().Resolve(id);
        Assert.Equal(id, theme.Id);
    }

    [Fact]
    public void Default_file_matches_the_built_in_defaults()
    {
        var file = Catalog().Resolve("default");
        Assert.Equal(new Theme().AllColors(), file.AllColors());
    }

    [Fact]
    public void Partial_theme_keeps_defaults()
    {
        var theme = ThemeParser.Parse("""{ "id": "x", "colors": { "accent": "#FF0000" } }""");
        Assert.Equal("#FF0000", theme.Colors.Accent);
        Assert.Equal(new ThemeColors().Petal, theme.Colors.Petal);
        Assert.True(Theme.TryParseColor(theme.Colors.Accent, out var argb));
        Assert.Equal(0xFFFF0000u, argb);
    }

    [Theory]
    [InlineData("""{ "id": "x", "colors": { "accent": "red" } }""")]
    [InlineData("""{ "id": "x", "glow": { "color": "#12" } }""")]
    [InlineData("""{ "id": "x", "fontSize": 0 }""")]
    [InlineData("""{ "id": "", "name": "x" }""")]
    [InlineData("""{ "id": "x", "shape": "hexagons" }""")]
    public void Invalid_themes_are_rejected(string json) => Assert.Throws<ThemeException>(() => ThemeParser.Parse(json));

    [Fact]
    public void Broken_or_missing_theme_falls_back_to_default()
    {
        var directory = Directory.CreateTempSubdirectory("radialkeys-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "broken.json"), """{ "id": "broken", "colors": { "disc": "nope" } }""");
            string? failed = null;
            Assert.Equal("default", Catalog(directory).Resolve("broken", (id, _) => failed = id).Id);
            Assert.Equal("broken", failed);
            Assert.Equal("default", Catalog(directory).Resolve("missing").Id);
            Assert.DoesNotContain(Catalog(directory).List(), t => t.Id == "broken");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
