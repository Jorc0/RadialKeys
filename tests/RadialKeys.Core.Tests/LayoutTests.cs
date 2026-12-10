using System.Globalization;
using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class LayoutTests
{
    private static readonly string Assets = AppContext.BaseDirectory;

    private static LayoutCatalog Catalog() => new(new FileCatalog([AppPaths.Layouts(Assets)]));

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Bundled_layouts_are_valid(string id)
    {
        var layout = Catalog().Load(id);
        Assert.All(layout.Pages, page => Assert.Equal(LayoutParser.PetalCount, page.Petals.Count));
        Assert.All(layout.Pages.SelectMany(p => p.Petals), petal => Assert.Equal(LayoutParser.SlotCount, petal.Count));
    }

    [Fact]
    public void Upper_page_is_derived_with_the_layout_culture()
    {
        var layout = Catalog().Load("es");
        var upper = layout.Pages.Single(p => p.Id == "upper");
        Assert.Equal("Ñ", upper[3, Slot.Up].Text);
        Assert.Equal("A", upper[0, Slot.Left].Text);
        Assert.Equal("?", upper[7, Slot.Up].Text);
    }

    [Fact]
    public void Named_keys_and_padding_are_parsed()
    {
        var layout = LayoutParser.Parse("""
            { "id": "t", "pages": [ { "id": "p", "petals": [ ["{Enter}"], [], [], [], [], [], [], ["a", "b"] ] } ] }
            """);
        var page = layout.Pages[0];
        Assert.Equal(NamedKey.Enter, page[0, Slot.Left].Key);
        Assert.True(page[0, Slot.Right].IsEmpty);
        Assert.Equal("b", page[7, Slot.Right].Text);
        Assert.Equal("t", layout.Name);
    }

    [Theory]
    [InlineData("""{ "id": "t", "pages": [ { "id": "p", "petals": [ [] ] } ] }""")]
    [InlineData("""{ "id": "t", "pages": [ { "id": "p", "petals": [ ["{Nope}"], [], [], [], [], [], [], [] ] } ] }""")]
    [InlineData("""{ "id": "t", "pages": [ { "id": "p", "petals": [ ["a","b","c","d","e"], [], [], [], [], [], [], [] ] } ] }""")]
    [InlineData("""{ "id": "t", "pages": [ { "id": "u", "from": "p", "transform": "upper" } ] }""")]
    [InlineData("""{ "id": "t", "pages": [] }""")]
    [InlineData("""{ "id": "t", "pages": [ null ] }""")]
    [InlineData("""{ "id": "t", "pages": [ { "id": "p", "petals": [ ["\u0007"], [], [], [], [], [], [], [] ] } ] }""")]
    [InlineData("""not json""")]
    public void Invalid_layouts_are_rejected(string json) => Assert.Throws<LayoutException>(() => LayoutParser.Parse(json));

    [Fact]
    public void Literal_braces_stay_text()
    {
        Assert.Equal("{", KeyToken.Parse("{").Text);
        Assert.Equal("{1}", KeyToken.Parse("{1}").Text);
    }

    [Fact]
    public void Resolve_falls_back_from_region_to_language_to_english()
    {
        var catalog = Catalog();
        Assert.Equal("es", catalog.Resolve("auto", CultureInfo.GetCultureInfo("es-MX")).Id);
        Assert.Equal("en", catalog.Resolve("auto", CultureInfo.GetCultureInfo("fi-FI")).Id);
        Assert.Equal("en", catalog.Resolve("en", CultureInfo.GetCultureInfo("es-ES")).Id);
    }

    [Fact]
    public void Broken_user_copy_of_a_bundled_layout_falls_back_to_the_bundled_one()
    {
        var directory = Directory.CreateTempSubdirectory("radialkeys-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "es.json"), "{ broken");
            var catalog = new LayoutCatalog(new FileCatalog([directory, AppPaths.Layouts(Assets)]));
            string? failed = null;
            Assert.Equal("es", catalog.Resolve("es", CultureInfo.InvariantCulture, (id, _) => failed = id).Id);
            Assert.Equal("es", failed);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void An_id_cannot_reach_outside_the_catalog_folders()
    {
        var root = Directory.CreateTempSubdirectory("radialkeys-").FullName;
        try
        {
            var inside = Directory.CreateDirectory(Path.Combine(root, "layouts")).FullName;
            File.Copy(Path.Combine(AppPaths.Layouts(Assets), "en.json"), Path.Combine(root, "secret.json"));
            var files = new FileCatalog([inside]);
            Assert.Null(files.Find("..\\secret"));
            Assert.Null(files.Find("../secret"));
            Assert.Null(files.Find(Path.Combine(root, "secret")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
