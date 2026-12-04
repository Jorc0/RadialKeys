using System.Globalization;
using System.Windows;
using System.Windows.Media;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed class RadialView : FrameworkElement
{
    public const double BaseWidth = 400;
    public const double EchoHeight = 40;
    public const double RingSize = 380;
    public const double HintsHeight = 56;
    public const double BaseHeight = EchoHeight + RingSize + HintsHeight;
    public const double RingCenterRatio = (EchoHeight + (RingSize / 2)) / BaseHeight;

    private const double PetalDistance = 128;
    private const double PetalRadius = 48;
    private const double HubRadius = 46;
    private const double GlyphOffset = 23;
    private const int EchoVisible = 30;

    private static readonly Typeface Face = new(new FontFamily("Segoe UI, Segoe UI Symbol"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Disc = Frozen(Color.FromArgb(0xE6, 0x14, 0x18, 0x1E));
    private static readonly Brush Petal = Frozen(Color.FromArgb(0xFF, 0x25, 0x2B, 0x35));
    private static readonly Brush PetalActive = Frozen(Color.FromArgb(0xFF, 0x2D, 0x5B, 0x9A));
    private static readonly Brush Hub = Frozen(Color.FromArgb(0xFF, 0x1C, 0x21, 0x29));
    private static readonly Brush Accent = Frozen(Color.FromArgb(0xFF, 0x5A, 0xA9, 0xFF));
    private static readonly Brush Text = Frozen(Colors.White);
    private static readonly Brush Muted = Frozen(Color.FromArgb(0xB4, 0xFF, 0xFF, 0xFF));
    private static readonly Pen Border = FrozenPen(Color.FromArgb(0x50, 0xFF, 0xFF, 0xFF), 1);
    private static readonly Pen AccentPen = FrozenPen(Color.FromArgb(0xFF, 0x5A, 0xA9, 0xFF), 2.5);

    public LayoutPage? Page { get; set; }

    public string PageName { get; set; } = string.Empty;

    public int PageIndex { get; set; }

    public int PageCount { get; set; }

    public int Sector { get; set; } = RadialSelector.Center;

    public double StickX { get; set; }

    public double StickY { get; set; }

    public string Echo { get; set; } = string.Empty;

    public IReadOnlyList<string> Hints { get; set; } = [];

    public double Scale { get; set; } = 1;

    protected override Size MeasureOverride(Size availableSize) => new(BaseWidth * Scale, BaseHeight * Scale);

    protected override void OnRender(DrawingContext dc)
    {
        var ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        dc.PushTransform(new ScaleTransform(Scale, Scale));

        var echo = Echo.Length > EchoVisible ? "…" + Echo[^EchoVisible..] : Echo;
        dc.DrawRoundedRectangle(Disc, Border, new Rect(24, 4, BaseWidth - 48, EchoHeight - 10), 15, 15);
        DrawText(dc, echo + "▏", new Point(BaseWidth / 2, 4 + ((EchoHeight - 10) / 2)), 15, Text, ppd);

        var center = new Point(BaseWidth / 2, EchoHeight + (RingSize / 2));
        dc.DrawEllipse(Disc, Border, center, (RingSize / 2) - 4, (RingSize / 2) - 4);

        if (Page is not null)
        {
            for (var i = 0; i < LayoutParser.PetalCount; i++)
            {
                var angle = i * 2 * Math.PI / LayoutParser.PetalCount;
                var petal = center + new Vector(PetalDistance * Math.Sin(angle), -PetalDistance * Math.Cos(angle));
                var active = i == Sector;
                dc.DrawEllipse(active ? PetalActive : Petal, active ? AccentPen : Border, petal, PetalRadius, PetalRadius);

                var size = active ? 22 : 18;
                DrawText(dc, Page[i, Slot.Left].Label, petal + new Vector(-GlyphOffset, 0), size, Text, ppd);
                DrawText(dc, Page[i, Slot.Right].Label, petal + new Vector(GlyphOffset, 0), size, Text, ppd);
                DrawText(dc, Page[i, Slot.Up].Label, petal + new Vector(0, -GlyphOffset), size, Text, ppd);
                DrawText(dc, Page[i, Slot.Down].Label, petal + new Vector(0, GlyphOffset), size, Text, ppd);
            }
        }

        dc.DrawEllipse(Hub, Sector == RadialSelector.Center ? AccentPen : Border, center, HubRadius, HubRadius);
        DrawText(dc, PageName, center + new Vector(0, -7), 18, Text, ppd);
        for (var i = 0; i < PageCount; i++)
        {
            var dot = center + new Vector((i - ((PageCount - 1) / 2.0)) * 10, 17);
            dc.DrawEllipse(i == PageIndex ? Accent : Muted, null, dot, i == PageIndex ? 3 : 2, i == PageIndex ? 3 : 2);
        }

        dc.DrawEllipse(Accent, null, center + new Vector(StickX * PetalDistance, StickY * PetalDistance), 5, 5);

        var y = EchoHeight + RingSize + 8;
        foreach (var hint in Hints)
        {
            DrawText(dc, hint, new Point(BaseWidth / 2, y), 11.5, Muted, ppd);
            y += 16;
        }

        dc.Pop();
    }

    private static void DrawText(DrawingContext dc, string text, Point center, double size, Brush brush, double ppd)
    {
        if (text.Length == 0)
            return;

        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Face, size, brush, ppd);
        dc.DrawText(formatted, new Point(center.X - (formatted.Width / 2), center.Y - (formatted.Height / 2)));
    }

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen FrozenPen(Color color, double thickness)
    {
        var pen = new Pen(Frozen(color), thickness);
        pen.Freeze();
        return pen;
    }
}
