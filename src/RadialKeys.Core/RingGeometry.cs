namespace RadialKeys.Core;

public readonly record struct Vec(double X, double Y)
{
    public double Length => Math.Sqrt((X * X) + (Y * Y));

    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y);

    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y);

    public static Vec operator *(Vec a, double k) => new(a.X * k, a.Y * k);
}

public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public Vec Center => new(X + (Width / 2), Y + (Height / 2));

    public bool Contains(Vec p) => p.X >= X && p.X <= X + Width && p.Y >= Y && p.Y <= Y + Height;
}

public enum HitKind
{
    None,
    Key,
    Hub,
    Action,
    Outside,
}

public enum RingAction
{
    Backspace,
    Space,
    Enter,
    Close,
}

public readonly record struct Hit(HitKind Kind, int Petal = -1, Slot Slot = Slot.Left, RingAction Action = RingAction.Backspace)
{
    public static Hit None => new(HitKind.None);
}

/// <summary>
/// Layout of the keyboard in unscaled units, shared by rendering and hit-testing. The panel (text bar,
/// ring, action bar) sits inside a transparent margin: pointing there means "outside", which closes.
/// The gaps between the parts of the panel are nothing at all, so a near miss does not close the keyboard.
/// Every point of the ring between hub and rim belongs to a key — the nearest of its petal's four —
/// so targets are as large as the ring allows.
/// </summary>
public sealed class RingGeometry
{
    public const double Margin = 64;
    public const double PanelWidth = 440;
    public const double EchoHeight = 44;
    public const double Gap = 12;
    public const double DiscRadius = 200;
    public const double HubRadius = 56;
    public const double PetalDistance = 138;
    public const double PetalRadius = 48;
    public const double GlyphOffset = 26;
    public const double BarHeight = 52;
    public const double ButtonGap = 8;

    /// <summary>
    /// How far from the center the joystick dot sits at full push: between the hub and the keys of the chosen
    /// group, whose middle is taken by the mouse hints.
    /// </summary>
    public const double StickDotReach = 74;

    private static readonly Slot[] Slots = Enum.GetValues<Slot>();

    private static readonly (RingAction Action, double Weight)[] ActionWeights =
    [
        (RingAction.Backspace, 1),
        (RingAction.Space, 2),
        (RingAction.Enter, 1),
        (RingAction.Close, 1),
    ];

    public RingGeometry()
    {
        Center = new Vec(Margin + (PanelWidth / 2), Margin + EchoHeight + Gap + DiscRadius);
        Echo = new Box(Margin, Margin, PanelWidth, EchoHeight);
        Panel = new Box(Margin, Margin, PanelWidth, EchoHeight + Gap + (2 * DiscRadius) + Gap + BarHeight);
        var bar = new Box(Margin, Center.Y + DiscRadius + Gap, PanelWidth, BarHeight);
        Width = PanelWidth + (2 * Margin);
        Height = bar.Y + BarHeight + Margin;

        var unit = (PanelWidth - (ButtonGap * (ActionWeights.Length - 1))) / ActionWeights.Sum(a => a.Weight);
        var x = bar.X;
        var actions = new List<(RingAction, Box)>();
        foreach (var (action, weight) in ActionWeights)
        {
            actions.Add((action, new Box(x, bar.Y, unit * weight, BarHeight)));
            x += (unit * weight) + ButtonGap;
        }

        Actions = actions;
    }

    public double Width { get; }

    public double Height { get; }

    public Vec Center { get; }

    public Box Echo { get; }

    public Box Panel { get; }

    public IReadOnlyList<(RingAction Action, Box Box)> Actions { get; }

    public static double PetalAngle(int petal) => petal * 2 * Math.PI / LayoutParser.PetalCount;

    public Vec PetalCenter(int petal)
    {
        var angle = PetalAngle(petal);
        return Center + new Vec(PetalDistance * Math.Sin(angle), -PetalDistance * Math.Cos(angle));
    }

    public Vec GlyphCenter(int petal, Slot slot) => PetalCenter(petal) + slot switch
    {
        Slot.Left => new Vec(-GlyphOffset, 0),
        Slot.Right => new Vec(GlyphOffset, 0),
        Slot.Up => new Vec(0, -GlyphOffset),
        _ => new Vec(0, GlyphOffset),
    };

    public Vec Clamp(Vec p) => new(Math.Clamp(p.X, 0, Width), Math.Clamp(p.Y, 0, Height));

    public Hit HitTest(Vec p)
    {
        foreach (var (action, box) in Actions)
        {
            if (box.Contains(p))
                return new Hit(HitKind.Action, Action: action);
        }

        var offset = p - Center;
        var distance = offset.Length;
        if (distance <= HubRadius)
            return new Hit(HitKind.Hub);

        if (distance <= DiscRadius)
        {
            var angle = Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI;
            if (angle < 0)
                angle += 360;
            var width = 360.0 / LayoutParser.PetalCount;
            var petal = (int)Math.Floor((angle + (width / 2)) / width) % LayoutParser.PetalCount;
            var slot = Slots.MinBy(s => (GlyphCenter(petal, s) - p).Length);
            return new Hit(HitKind.Key, petal, slot);
        }

        return Panel.Contains(p) ? Hit.None : new Hit(HitKind.Outside);
    }
}
