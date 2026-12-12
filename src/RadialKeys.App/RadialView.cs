using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed record ViewLabels(string Hint, string Outside, IReadOnlyDictionary<RingAction, string> Actions)
{
    public static ViewLabels From(Localizer localizer, ControlMode control, ButtonSettings buttons)
    {
        var stick = control == ControlMode.Stick;
        return new(
            localizer[stick ? "hint.stick" : "hint.main"],
            localizer["hint.outside"],
            Enum.GetValues<RingAction>().ToDictionary(a => a, a => stick ? StickLabel(localizer, buttons, a) : localizer[$"action.{a.ToString().ToLowerInvariant()}"]));
    }

    /// <summary>In joystick mode the bar is a legend: each label names the button that does it.</summary>
    private static string StickLabel(Localizer localizer, ButtonSettings buttons, RingAction action)
    {
        var key = $"stick.{action.ToString().ToLowerInvariant()}";
        return action switch
        {
            // At the center, right click deletes and left click types a space whatever the other buttons do.
            RingAction.Backspace => localizer.Format(key, localizer["button.right"]),
            RingAction.Space => localizer.Format(key, Button(ButtonAction.Space) ?? localizer["button.left"]),
            RingAction.Enter => localizer.Format(key, Button(ButtonAction.Enter) ?? localizer["button.none"]),
            _ => localizer[key],
        };

        string? Button(ButtonAction wanted) => buttons.ButtonFor(wanted) is { } name ? localizer[$"button.{name}"] : null;
    }
}

internal sealed class RadialView : FrameworkElement
{
    private const int EchoVisible = 32;
    private const double SegmentInset = 8;
    private const double SegmentGapDegrees = 1.5;
    private const double MouseHintOffset = 14;
    private const double StickGlyphOffset = 36;
    private const double TextPadding = 12;
    private const double StickGlyphClearance = 11;
    private const double OutsideLabelSize = 14;
    private const double OutsideLabelPadding = 8;
    private const double BarLabelSize = 16;

    private static readonly Slot[] Slots = Enum.GetValues<Slot>();

    private readonly RingGeometry geometry;
    private readonly Dictionary<(string, double, Brush), (FormattedText Text, Vector Ink)> texts = [];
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

    /// <summary>The page a borrowed one gives way to again; its dot is outlined.</summary>
    public int? ReturnPage { get; set; }

    public int PageCount { get; set; }

    public ControlMode Control { get; set; }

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
        var echoWidth = g.Echo.Width - (2 * TextPadding);
        if (Echo.Length == 0)
            DrawText(dc, Labels.Hint, Point(g.Echo.Center), 14, p.Muted, maxWidth: echoWidth);
        else
            DrawText(dc, (Echo.Length > EchoVisible ? "…" + Echo[^EchoVisible..] : Echo) + "\u2009▏", Point(g.Echo.Center), 18, p.Text, cache: false, maxWidth: echoWidth);

        dc.DrawEllipse(p.Disc, p.DiscPen, center, RingGeometry.DiscRadius, RingGeometry.DiscRadius);

        if (Page is not null)
        {
            for (var i = 0; i < LayoutParser.PetalCount; i++)
                DrawPetal(dc, i);
        }

        var hubHover = Hit.Kind == HitKind.Hub;
        dc.DrawEllipse(hubHover ? p.PetalHover : p.Hub, hubHover ? p.AccentPen : p.DiscPen, center, RingGeometry.HubRadius, RingGeometry.HubRadius);
        DrawText(dc, PageName, center + new Vector(0, -11), 20, p.HubText, ink: true);
        for (var i = 0; i < PageCount; i++)
        {
            var dot = center + new Vector((i - ((PageCount - 1) / 2.0)) * 11, 15);
            var current = i == PageIndex;
            if (current)
                dc.DrawEllipse(p.Accent, null, dot, 3.5, 3.5);
            else if (i == ReturnPage)
                dc.DrawEllipse(null, p.ReturnPen, dot, 3, 3);
            else
                dc.DrawEllipse(p.Muted, null, dot, 2.5, 2.5);
        }

        // One size for the whole row: a single label shrunk to fit would look out of place next to the others.
        var barScale = 1.0;
        foreach (var (action, box) in g.Actions)
        {
            var label = Labels.Actions.GetValueOrDefault(action, action.ToString());
            if (label.Length > 0)
                barScale = Math.Min(barScale, (box.Width - TextPadding) / Layout(label, BarLabelSize, action == RingAction.Close ? p.Close : p.ButtonText, ink: false, cache: true).Text.Width);
        }

        foreach (var (action, box) in g.Actions)
        {
            var hover = Hit.Kind == HitKind.Action && Hit.Action == action;
            var isClose = action == RingAction.Close;
            var pen = hover ? (isClose ? p.ClosePen : p.AccentPen) : p.PanelPen;
            dc.DrawRoundedRectangle(hover ? p.ButtonHover : p.Button, pen, Rect(box), theme.CornerRadius, theme.CornerRadius);
            DrawText(dc, Labels.Actions.GetValueOrDefault(action, action.ToString()), Point(box.Center), BarLabelSize, isClose ? p.Close : p.ButtonText, scale: barScale);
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

        var stick = Control == ControlMode.Stick;
        var circle = theme.Shape == ThemeShape.Petals;
        foreach (var slot in Slots)
        {
            var label = Page![petal, slot].Label;
            if (label.Length == 0)
                continue;

            var glyph = Point(geometry.GlyphCenter(petal, slot));
            if (hovered && stick)
            {
                // The chosen group spreads its keys out to fit a hint between each key and the middle.
                // Inside a circle they must also stay clear of its outline.
                var center = geometry.PetalCenter(petal);
                var direction = (geometry.GlyphCenter(petal, slot) - center) * (1 / RingGeometry.GlyphOffset);
                var spread = circle
                    ? Math.Clamp(RingGeometry.PetalRadius - theme.HoverBorderWidth - StickGlyphClearance, RingGeometry.GlyphOffset, StickGlyphOffset)
                    : StickGlyphOffset;
                DrawText(dc, label, Point(center + (direction * spread)), circle ? theme.FontSize : theme.FontSize + 2, p.Key, ink: true);
                DrawMouseHint(dc, Point(center + (direction * MouseHintOffset)), slot);
            }
            else if (hovered && Hit.Slot == slot)
            {
                var radius = Math.Min(theme.HoverFontSize * 0.75, RingGeometry.GlyphOffset * 0.8);
                if (circle)
                    radius = Math.Clamp(RingGeometry.PetalRadius - RingGeometry.GlyphOffset - theme.HoverBorderWidth, 0, radius);
                dc.DrawEllipse(p.KeyHoverBackground, null, glyph, radius, radius);
                DrawText(dc, label, glyph, theme.HoverFontSize, p.KeyHover, ink: true);
            }
            else
            {
                DrawText(dc, label, glyph, theme.FontSize, p.Key, ink: true);
            }
        }
    }

    /// <summary>A tiny mouse with the part that types this key filled in: left or right button, or the wheel with an arrow.</summary>
    private void DrawMouseHint(DrawingContext dc, Point at, Slot slot)
    {
        const double width = 12, height = 17, split = 7;
        var p = palette;
        var body = new Rect(at.X - (width / 2), at.Y - (height / 2), width, height);
        var buttons = body.Top + split;

        if (slot is Slot.Left or Slot.Right)
            dc.DrawRoundedRectangle(p.Accent, null, new Rect(slot == Slot.Left ? body.Left : at.X, body.Top, width / 2, split), 2, 2);

        dc.DrawRoundedRectangle(null, p.HintPen, body, 5, 5);
        dc.DrawLine(p.HintPen, new Point(body.Left, buttons), new Point(body.Right, buttons));
        dc.DrawLine(p.HintPen, new Point(at.X, body.Top), new Point(at.X, buttons));

        if (slot is Slot.Up or Slot.Down)
        {
            dc.DrawRoundedRectangle(p.Accent, null, new Rect(at.X - 1.5, body.Top + 1, 3, split - 1.5), 1.5, 1.5);
            var up = slot == Slot.Up;
            var tip = up ? buttons + 2.5 : body.Bottom - 2.5;
            var baseline = up ? buttons + 7.5 : body.Bottom - 7.5;
            var arrow = new StreamGeometry();
            using (var ctx = arrow.Open())
            {
                ctx.BeginFigure(new Point(at.X, tip), isFilled: true, isClosed: true);
                ctx.LineTo(new Point(at.X + 3.5, baseline), false, false);
                ctx.LineTo(new Point(at.X - 3.5, baseline), false, false);
            }

            dc.DrawGeometry(p.Accent, null, arrow);
        }
    }

    private void DrawPointer(DrawingContext dc)
    {
        var p = palette;
        var at = Point(Pointer);
        var r = theme.PointerRadius;
        if (Control == ControlMode.Stick)
        {
            dc.DrawEllipse(p.Accent, p.HintPen, at, r * 0.65, r * 0.65);
            return;
        }

        if (Hit.Kind == HitKind.Outside)
        {
            // Flinging the mouse outward pins the pointer to the window edge: the cross and its label stay whole
            // there, and the label gets a panel of its own, since whatever is behind the keyboard shows around it.
            var inset = r + 3;
            at = new Point(Math.Clamp(at.X, inset, geometry.Width - inset), Math.Clamp(at.Y, inset, geometry.Height - inset));
            dc.DrawLine(p.ClosePen, at + new Vector(-r, -r), at + new Vector(r, r));
            dc.DrawLine(p.ClosePen, at + new Vector(-r, r), at + new Vector(r, -r));
            if (Labels.Outside.Length == 0)
                return;

            var text = Layout(Labels.Outside, OutsideLabelSize, p.Close, ink: false, cache: true).Text;
            var width = Math.Min(text.Width, geometry.Width - (4 * TextPadding));
            var box = new Size(width + (2 * OutsideLabelPadding), text.Height + OutsideLabelPadding);
            var edge = (box.Width / 2) + 2;
            var offset = r + OutsideLabelPadding + (box.Height / 2);
            // On the side away from the keyboard, unless the window ends there.
            var reach = offset + (box.Height / 2) + 2;
            var below = at.Y >= geometry.Height / 2 ? at.Y + reach <= geometry.Height : at.Y - reach < 0;
            var label = new Point(Math.Clamp(at.X, edge, geometry.Width - edge), below ? at.Y + offset : at.Y - offset);
            var corner = Math.Min(theme.CornerRadius, box.Height / 2);
            dc.DrawRoundedRectangle(p.Panel, p.PanelPen, new Rect(label.X - (box.Width / 2), label.Y - (box.Height / 2), box.Width, box.Height), corner, corner);
            DrawText(dc, Labels.Outside, label, OutsideLabelSize, p.Close, maxWidth: width);
            return;
        }

        // A ring rather than a dot, so the key under the pointer stays readable.
        dc.DrawEllipse(null, p.PointerOutline, at, r, r);
        dc.DrawEllipse(null, p.PointerPen, at, r, r);
    }

    /// <summary>
    /// Centers text on <paramref name="center"/>. With <paramref name="ink"/>, by the drawn glyphs rather than the
    /// line box, which keeps single characters centered regardless of ascenders, descenders and side bearings.
    /// Text that changes constantly (the typed echo) is not cached. Text wider than <paramref name="maxWidth"/>
    /// is shrunk to fit, so a long translation never spills out of its box; <paramref name="scale"/> shrinks it
    /// by a given factor instead.
    /// </summary>
    private void DrawText(DrawingContext dc, string text, Point center, double size, Brush brush, bool ink = false, bool cache = true, double maxWidth = double.PositiveInfinity, double scale = 1)
    {
        if (text.Length == 0)
            return;

        var entry = Layout(text, size, brush, ink, cache);

        var offset = ink ? entry.Ink : new Vector(entry.Text.Width / 2, entry.Text.Height / 2);
        var fit = Math.Min(scale, maxWidth / entry.Text.Width);
        if (fit < 1)
            dc.PushTransform(new ScaleTransform(fit, fit, center.X, center.Y));
        dc.DrawText(entry.Text, center - offset);
        if (fit < 1)
            dc.Pop();
    }

    private (FormattedText Text, Vector Ink) Layout(string text, double size, Brush brush, bool ink, bool cache)
    {
        if (texts.TryGetValue((text, size, brush), out var entry))
            return entry;

        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var bounds = ink || cache ? formatted.BuildGeometry(new Point()).Bounds : System.Windows.Rect.Empty;
        var inkCenter = bounds.IsEmpty ? new Vector(formatted.Width / 2, formatted.Height / 2) : new Vector(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));
        entry = (formatted, inkCenter);
        if (cache)
            texts[(text, size, brush)] = entry;
        return entry;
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
        catch (Exception ex) when (ex is FormatException or NotSupportedException or ArgumentException)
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
            HintPen = Pen(c.Key, 1.3);
            ReturnPen = Pen(c.Accent, 1.3);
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

        public Pen HintPen { get; }

        public Pen ReturnPen { get; }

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
