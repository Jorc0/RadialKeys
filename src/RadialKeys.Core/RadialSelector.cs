namespace RadialKeys.Core;

/// <summary>
/// Turns relative mouse motion into a virtual analog stick: motion accumulates into a vector clamped
/// to <c>travel</c>, and the vector's direction picks one of <c>sectors</c> (0 = up, clockwise).
/// Hysteresis on both the angle and the dead zone keeps the selection from flickering on boundaries.
/// </summary>
public sealed class RadialSelector
{
    public const int Center = -1;

    private const double DeadzoneRelease = 0.8;

    private readonly int sectors;
    private readonly double travel;
    private readonly double deadzone;
    private readonly double hysteresis;
    private double x;
    private double y;

    public RadialSelector(int sectors = 8, double travel = 140, double deadzone = 0.35, double hysteresisDegrees = 6)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sectors, 2);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(travel);
        this.sectors = sectors;
        this.travel = travel;
        this.deadzone = Math.Clamp(deadzone, 0, 0.95);
        hysteresis = Math.Clamp(hysteresisDegrees, 0, 180.0 / sectors);
    }

    public int Sector { get; private set; } = Center;

    public double X => x / travel;

    public double Y => y / travel;

    public bool Move(double dx, double dy)
    {
        x += dx;
        y += dy;
        var length = Math.Sqrt((x * x) + (y * y));
        if (length > travel)
        {
            x *= travel / length;
            y *= travel / length;
            length = travel;
        }

        var next = Classify(length / travel);
        if (next == Sector)
            return false;

        Sector = next;
        return true;
    }

    public void Reset()
    {
        x = 0;
        y = 0;
        Sector = Center;
    }

    private int Classify(double magnitude)
    {
        var threshold = Sector == Center ? deadzone : deadzone * DeadzoneRelease;
        if (magnitude < threshold)
            return Center;

        var width = 360.0 / sectors;
        var angle = Math.Atan2(x, -y) * 180 / Math.PI;
        if (angle < 0)
            angle += 360;

        if (Sector != Center && AngularDistance(angle, Sector * width) <= (width / 2) + hysteresis)
            return Sector;

        return (int)Math.Floor((angle + (width / 2)) / width) % sectors;
    }

    private static double AngularDistance(double a, double b)
    {
        var d = Math.Abs(a - b) % 360;
        return d > 180 ? 360 - d : d;
    }
}
