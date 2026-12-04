using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RadialKeys.Core;

namespace RadialKeys.App;

/// <summary>
/// <c>RadialKeys.exe --preview &lt;theme id or .json path&gt; [output.png] [language] [pointer|stick]</c> renders
/// the keyboard with a selected key and some typed text, so theme authors can check their work without opening it.
/// </summary>
internal static class ThemePreview
{
    public static int Render(string themeArgument, string? output, string? language, ControlMode control)
    {
        var home = AppPaths.ResolveHome();
        var root = AppContext.BaseDirectory;
        var ui = CultureInfo.CurrentUICulture;
        var theme = File.Exists(themeArgument)
            ? ThemeParser.Parse(File.ReadAllText(themeArgument))
            : new ThemeCatalog(new FileCatalog([AppPaths.Themes(home), AppPaths.Themes(root)])).Resolve(themeArgument);
        var localizer = Localizer.Load(new FileCatalog([AppPaths.Locales(home), AppPaths.Locales(root)]), language ?? "auto", ui);
        var layout = new LayoutCatalog(new FileCatalog([AppPaths.Layouts(home), AppPaths.Layouts(root)])).Resolve(language ?? "auto", ui);
        var geometry = new RingGeometry();

        var view = new RadialView(geometry)
        {
            Theme = theme,
            Page = layout.Pages[0],
            PageName = localizer.Get($"page.{layout.Pages[0].Id}", layout.Pages[0].Id),
            PageCount = layout.Pages.Count,
            Echo = "RadialKeys",
            Control = control,
            Hit = new Hit(HitKind.Key, 1, Slot.Right),
            Pointer = control == ControlMode.Stick
                ? geometry.Center + ((geometry.PetalCenter(1) - geometry.Center) * 0.85)
                : geometry.GlyphCenter(1, Slot.Right) + new Vec(14, 14),
            Labels = ViewLabels.From(localizer, control),
        };
        var size = new Size(geometry.Width, geometry.Height);
        view.Measure(size);
        view.Arrange(new Rect(size));

        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var path = Path.GetFullPath(output ?? $"{theme.Id}.png");
        using (var file = File.Create(path))
            encoder.Save(file);

        Console.WriteLine(path);
        return 0;
    }
}
