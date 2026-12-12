using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RadialKeys.Core;

namespace RadialKeys.App;

/// <summary>
/// <c>RadialKeys.exe --preview &lt;theme file name or .json path&gt; [output.png] [language] [pointer|stick]</c> renders
/// the keyboard with a selected key and some typed text, so theme authors can check their work without opening it.
/// A theme that does not load is reported instead of drawn with the default one.
/// </summary>
internal static class ThemePreview
{
    private const int PixelsPerUnit = 2;

    public static int Render(string themeArgument, string? output, string? language, ControlMode control)
    {
        var home = AppPaths.ResolveHome();
        var root = AppContext.BaseDirectory;
        var ui = CultureInfo.CurrentUICulture;

        Theme theme;
        string name;
        try
        {
            if (File.Exists(themeArgument))
            {
                theme = ThemeParser.Parse(File.ReadAllText(themeArgument));
                name = Path.GetFileNameWithoutExtension(themeArgument);
            }
            else
            {
                Exception? failure = null;
                theme = new ThemeCatalog(new FileCatalog([AppPaths.Themes(home), AppPaths.Themes(root)])).Resolve(themeArgument, (_, ex) => failure ??= ex);
                if (failure is not null)
                    throw failure;
                name = theme.Id;
            }
        }
        catch (Exception ex) when (ex is ThemeException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"{themeArgument}: {ex.Message}");
            return 1;
        }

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
                ? geometry.Center + ((geometry.PetalCenter(1) - geometry.Center) * (RingGeometry.StickDotReach / RingGeometry.PetalDistance))
                : geometry.GlyphCenter(1, Slot.Right) + new Vec(14, 14),
            Labels = ViewLabels.From(localizer, control, new ButtonSettings()),
        };
        var size = new Size(geometry.Width, geometry.Height);
        view.Measure(size);
        view.Arrange(new Rect(size));

        // Twice the size on screen: sharp on high-DPI displays and when zoomed in to check details.
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * PixelsPerUnit), (int)Math.Ceiling(size.Height * PixelsPerUnit), 96 * PixelsPerUnit, 96 * PixelsPerUnit, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var path = Path.GetFullPath(output ?? $"{name}.png");
        using (var file = File.Create(path))
            encoder.Save(file);

        Console.WriteLine(path);
        return 0;
    }
}
