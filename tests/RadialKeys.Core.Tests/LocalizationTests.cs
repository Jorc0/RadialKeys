using System.Globalization;
using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public sealed class LocalizationTests : IDisposable
{
    private readonly string overrides = Directory.CreateTempSubdirectory("radialkeys-").FullName;

    private FileCatalog Locales() => new([overrides, AppPaths.Locales(AppContext.BaseDirectory)]);

    [Fact]
    public void Every_locale_has_exactly_the_english_keys()
    {
        var directory = AppPaths.Locales(AppContext.BaseDirectory);
        var english = Read(Path.Combine(directory, "en.json"));
        foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
        {
            Assert.Empty(english.Keys.Except(Read(file).Keys));
            Assert.Empty(Read(file).Keys.Except(english.Keys));
        }
    }

    [Fact]
    public void Every_bundled_page_and_theme_has_a_translated_name()
    {
        var english = Read(Path.Combine(AppPaths.Locales(AppContext.BaseDirectory), "en.json"));
        var layouts = new LayoutCatalog(new FileCatalog([AppPaths.Layouts(AppContext.BaseDirectory)]));
        var themes = new ThemeCatalog(new FileCatalog([AppPaths.Themes(AppContext.BaseDirectory)]));

        foreach (var page in layouts.List().SelectMany(l => layouts.Load(l.Id).Pages))
            Assert.Contains($"page.{page.Id}", english.Keys);
        foreach (var theme in themes.List())
            Assert.Contains($"theme.{theme.Id}", english.Keys);
    }

    [Fact]
    public void Region_falls_back_to_language()
    {
        var localizer = Localizer.Load(Locales(), "auto", CultureInfo.GetCultureInfo("es-AR"));
        Assert.Equal("Salir", localizer["tray.exit"]);
        Assert.Equal("es", localizer.Language);
    }

    [Fact]
    public void User_files_override_single_keys_and_missing_keys_fall_back()
    {
        File.WriteAllText(Path.Combine(overrides, "es.json"), """{ "tray.exit": "Cerrar" }""");
        File.WriteAllText(Path.Combine(overrides, "fr.json"), """{ "tray.exit": "Quitter" }""");

        Assert.Equal("Cerrar", Localizer.Load(Locales(), "es", CultureInfo.InvariantCulture)["tray.exit"]);
        var french = Localizer.Load(Locales(), "fr-FR", CultureInfo.InvariantCulture);
        Assert.Equal("Quitter", french["tray.exit"]);
        Assert.Equal("Open settings folder", french["tray.settings"]);
        Assert.Equal("missing.key", french["missing.key"]);
    }

    [Fact]
    public void Broken_user_file_is_ignored()
    {
        File.WriteAllText(Path.Combine(overrides, "es.json"), "{ broken");
        Assert.Equal("Salir", Localizer.Load(Locales(), "es", CultureInfo.InvariantCulture)["tray.exit"]);
    }

    [Theory]
    [InlineData("Ctrl+Alt+Shift+K", HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, "K")]
    [InlineData("win + f13", HotkeyModifiers.Win, "f13")]
    [InlineData("F24", HotkeyModifiers.None, "F24")]
    public void Hotkeys_parse(string text, HotkeyModifiers modifiers, string key)
    {
        Assert.True(HotkeySpec.TryParse(text, out var spec));
        Assert.Equal(modifiers, spec.Modifiers);
        Assert.Equal(key, spec.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Hyper+K")]
    public void Bad_hotkeys_are_rejected(string text) => Assert.False(HotkeySpec.TryParse(text, out _));

    public void Dispose() => Directory.Delete(overrides, recursive: true);

    private static Dictionary<string, string> Read(string path) =>
        System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))!;
}
