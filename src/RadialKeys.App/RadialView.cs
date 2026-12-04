using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed record ViewLabels(string Hint, string Outside, IReadOnlyDictionary<RingAction, string> Actions)
{
    public static ViewLabels From(Localizer localizer) => new(
        localizer["hint.main"],
        localizer["hint.outside"],
        Enum.GetValues<RingAction>().ToDictionary(a => a, a => localizer[$"action.{a.ToString().ToLowerInvariant()}"]));
}

internal sealed class RadialView : FrameworkElement
{
    private const int EchoVisible = 32;
    private const double SegmentInset = 8;
    private const double SegmentGapDegrees = 1.5;

    private readonly RingGeometry geometry;
    private readonly Dictionary<(string, double, Brush), FormattedText> texts = [];
    private readonly StreamGeometry[] segments;
    private Theme theme = new();
    private Palette palette;
    private Typeface typeface = new("Segoe UI");

    public RadialView(RingGeometry geometry)
    {
        this.geometry = geometry;
        segments = Enumerable.Range(0, LayoutParser.PetalCount).Select(Segment).ToArray();
        palette = new Palette(theme);
    }

    public Theme Theme
    {
        get => theme;
        set
        {
            theme = value;
            palette = new Palette(value);
            typeface = new Typeface(new FontFamily(value.FontFamily), FontStyles.Normal, ParseWeight(value.FontWeight), FontStretches.Normal);
            texts.Clear();
            Effect = value.Glow is null
                ? null
                : new DropShadowEffect { Color = Palette.ToColor(value.Glow.Color), BlurRadius = value.Glow.Radius, ShadowDepth = 0, Opacity = 0.9 };
            InvalidateVisual();
        }
    }

    public double Scale { get; set; } = 1;

    public double PixelScale => VisualTreeHelper.GetDpi(this).DpiScaleX * Scale;

    public LayoutPage? Page { get; set; }

    public string PageName { get; set; } = string.Empty;

    public int PageIndex { get; set; }

    public int PageCount { get; set; }

    public string Echo { get; set; } = string.Empty;

    public Hit Hit { get; set; } = Hit.None;

    public Vec Pointer { get; set; }

    public ViewLabels Labels { get; set; } = new(string.Empty, string.Empty, new Dictionary<RingAction, string>());

    protected override Size MeasureOverride(Size availableSize) => new(geometry.Width * Scale, geometry.Height * Scale);

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        texts.Clear();
        base.OnDpiChanged(oldDpi, newDpi);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var p = palette;
        var g = geometry;
        var center = Point(g.Center);
        dc.PushTransform(new ScaleTransform(Scale, Scale));

        if (p.Backdrop.Color.A > 0)
            dc.DrawRectangle(p.Backdrop, null, new Rect(0, 0, g.Width, g.Height));

        var echoRect = Rect(g.Echo);
        dc.DrawRoundedRectangle(p.Panel, p.PanelPen, echoRect, theme.CornerRadius, theme.CornerRadius);
        if (Echo.Length == 0)
            DrawText(dc, Labels.Hint, Point(g.Echo.Center), 14, p.Muted);
        else
            DrawText(dc, (Echo.Length > EchoVisible ? "…" + Echo[^EchoVisible..] : Echo) + "▏", Point(g.Echo.Center), 18, p.Text);

        dc.DrawEllipse(p.Disc, p.DiscPen, center, RingGeometry.DiscRadius, RingGeometry.DiscRadius);

        if (Page is not null)
        {
            for (var i = 0; i < LayoutParser.PetalCount; i++)
                DrawPetal(dc, i);
        }

        var hubHover = Hit.Kind == HitKind.Hub;
        dc.DrawEllipse(hubHover ? p.PetalHover : p.Hub, hubHover ? p.AccentPen : p.DiscPen, center, RingGeometry.HubRadius, RingGeometry.HubRadius);
        DrawText(dc, PageName, center + new Vector(0, -9), 20, p.HubText);
        for (var i = 0; i < PageCount; i++)
        {
            var dot = center + new Vector((i - ((PageCount - 1) / 2.0)) * 11, 17);
            var current = i == PageIndex;
            dc.DrawEllipse(current ? p.Accent : p.Muted, null, dot, current ? 3.5 : 2.5, current ? 3.5 : 2.5);
        }

        foreach (var (action, box) in g.Actions)
        {
            var hover = Hit.Kind == HitKind.Action && Hit.Action == action;
            var isClose = action == RingAction.Close;
            var pen = hover ? (isClose ? p.ClosePen : p.AccentPen) : p.PanelPen;
            dc.DrawRoundedRectangle(hover ? p.ButtonHover : p.Button, pen, Rect(box), theme.CornerRadius, theme.CornerRadius);
            DrawText(dc, Labels.Actions.GetValueOrDefault(action, action.ToString()), Point(box.Center), 16, isClose ? p.Close : p.ButtonText);
        }

        DrawPointer(dc);
        dc.Pop();
    }

    private void DrawPetal(DrawingContext dc, int petal)
    {
        var p = palette;
        var hovered = Hit.Kind == HitKind.Key && Hit.Petal == petal;
        var fill = hovered ? p.PetalHover : p.Petal;
        var pen = hovered ? p.AccentPen : p.PetalPen;
        if (theme.Shape == ThemeShape.Segments)
            dc.DrawGeometry(fill, pen, segments[petal]);
        else
            dc.DrawEllipse(fill, pen, Point(geometry.PetalCenter(petal)), RingGeometry.PetalRadius, RingGeometry.PetalRadius);

        foreach (var slot in Enum.GetValues<Slot>())
        {
            var label = Page![petal, slot].Label;
            if (label.Length == 0)
                continue;

            var glyph = Point(geometry.GlyphCenter(petal, slot));
            if (hovered && Hit.Slot == slot)
            {
                var radius = Math.Min(theme.HoverFontSize * 0.75, RingGeometry.GlyphOffset * 0.8);
                dc.DrawEllipse(p.KeyHoverBackground, null, glyph, radius, radius);
                DrawText(dc, label, glyph, theme.HoverFontSize, p.KeyHover);
            }
            else
            {
                DrawText(dc, label, glyph, theme.FontSize, p.Key);
            }
        }
    }

    private void DrawPointer(DrawingContext dc)
    {
        var p = palette;
        var at = Point(Pointer);
        var r = theme.PointerRadius;
        if (Hit.Kind == HitKind.Outside)
        {
            dc.DrawLine(p.ClosePen, at + new Vector(-r, -r), at + new Vector(r, r));
            dc.DrawLine(p.ClosePen, at + new Vector(-r, r), at + new Vector(r, -r));
            DrawText(dc, Labels.Outside, at + new Vector(0, r + 14), 14, p.Close);
            return;
        }

        // A ring rather than a dot, so the key under the pointer stays readable.
        dc.DrawEllipse(null, p.PointerOutline, at, r, r);
        dc.DrawEllipse(null, p.PointerPen, at, r, r);
    }

    private void DrawText(DrawingContext dc, string text, Point center, double size, Brush brush)
    {
        if (text.Length == 0)
            return;

        if (!texts.TryGetValue((text, size, brush), out var formatted))
        {
            formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            texts[(text, size, brush)] = formatted;
        }

        dc.DrawText(formatted, new Point(center.X - (formatted.Width / 2), center.Y - (formatted.Height / 2)));
    }

    private StreamGeometry Segment(int petal)
    {
        var half = (180.0 / LayoutParser.PetalCount) - SegmentGapDegrees;
        var middle = RingGeometry.PetalAngle(petal) * 180 / Math.PI;
        var inner = RingGeometry.HubRadius + SegmentInset;
        var outer = RingGeometry.DiscRadius - SegmentInset;

        Point At(double radius, double degrees)
        {
            var radians = degrees * Math.PI / 180;
            return Point(geometry.Center + new Vec(radius * Math.Sin(radians), -radius * Math.Cos(radians)));
        }

        var shape = new StreamGeometry();
        using (var ctx = shape.Open())
        {
            ctx.BeginFigure(At(outer, middle - half), isFilled: true, isClosed: true);
            ctx.ArcTo(At(outer, middle + half), new Size(outer, outer), 0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(At(inner, middle + half), true, false);
            ctx.ArcTo(At(inner, middle - half), new Size(inner, inner), 0, false, SweepDirection.Counterclockwise, true, false);
        }

        shape.Freeze();
        return shape;
    }

    private static FontWeight ParseWeight(string name)
    {
        try
        {
            return (FontWeight)new FontWeightConverter().ConvertFromInvariantString(name)!;
        }
        catch (FormatException)
        {
            return FontWeights.Normal;
        }
    }

    private static Point Point(Vec v) => new(v.X, v.Y);

    private static Rect Rect(Box b) => new(b.X, b.Y, b.Width, b.Height);

    private sealed class Palette
    {
        public Palette(Theme theme)
        {
            var c = theme.Colors;
            Backdrop = Brush(c.Backdrop);
            Panel = Brush(c.Panel);
            Text = Brush(c.Text);
            Muted = Brush(c.Muted);
            Disc = Brush(c.Disc);
            Petal = Brush(c.Petal);
            PetalHover = Brush(c.PetalHover);
            Key = Brush(c.Key);
            KeyHover = Brush(c.KeyHover);
            KeyHoverBackground = Brush(c.KeyHoverBackground);
            Hub = Brush(c.Hub);
            HubText = Brush(c.HubText);
            Accent = Brush(c.Accent);
            Button = Brush(c.Button);
            ButtonHover = Brush(c.ButtonHover);
            ButtonText = Brush(c.ButtonText);
            Close = Brush(c.Close);
            PanelPen = Pen(c.PanelBorder, theme.BorderWidth);
            DiscPen = Pen(c.DiscBorder, theme.BorderWidth);
            PetalPen = Pen(c.PetalBorder, theme.BorderWidth);
            AccentPen = Pen(c.Accent, theme.HoverBorderWidth);
            ClosePen = Pen(c.Close, Math.Max(theme.HoverBorderWidth, 2.5));
            PointerPen = Pen(c.Pointer, 3);
            PointerOutline = Pen(c.PointerBorder, 6);
        }

        public SolidColorBrush Backdrop { get; }

        public SolidColorBrush Panel { get; }

        public SolidColorBrush Text { get; }

        public SolidColorBrush Muted { get; }

        public SolidColorBrush Disc { get; }

        public SolidColorBrush Petal { get; }

        public SolidColorBrush PetalHover { get; }

        public SolidColorBrush Key { get; }

        public SolidColorBrush KeyHover { get; }

        public SolidColorBrush KeyHoverBackground { get; }

        public SolidColorBrush Hub { get; }

        public SolidColorBrush HubText { get; }

        public SolidColorBrush Accent { get; }

        public SolidColorBrush Button { get; }

        public SolidColorBrush ButtonHover { get; }

        public SolidColorBrush ButtonText { get; }

        public SolidColorBrush Close { get; }

        public Pen? PanelPen { get; }

        public Pen? DiscPen { get; }

        public Pen? PetalPen { get; }

        public Pen? AccentPen { get; }

        public Pen ClosePen { get; }

        public Pen PointerPen { get; }

        public Pen PointerOutline { get; }

        public static Color ToColor(string text)
        {
            Theme.TryParseColor(text, out var argb);
            return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
        }

        private static SolidColorBrush Brush(string text)
        {
            var brush = new SolidColorBrush(ToColor(text));
            brush.Freeze();
            return brush;
        }

        private static Pen Pen(string text, double width)
        {
            var pen = new Pen(Brush(text), width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            return pen;
        }
    }
}
