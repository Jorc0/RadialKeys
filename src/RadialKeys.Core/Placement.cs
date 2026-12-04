namespace RadialKeys.Core;

public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;
}

public readonly record struct WindowPlacement(int X, int Y, int Width, int Height, double Scale);

/// <summary>
/// Where and how big the keyboard window goes on a monitor, in physical pixels. The visible panel is shrunk
/// below the requested scale when it would not fit the work area (small or heavily scaled screens) and is kept
/// inside it; only the transparent margin may hang off the edges.
/// </summary>
public static class Placement
{
    public const double MinScale = 0.4;

    public static double PanelWidth(RingGeometry g) => g.Width - (2 * RingGeometry.Margin);

    public static double PanelHeight(RingGeometry g) => g.Height - (2 * RingGeometry.Margin);

    public static double FitScale(RingGeometry g, double requested, PixelRect work, double dpiScale)
    {
        var fit = Math.Min(work.Width / (PanelWidth(g) * dpiScale), work.Height / (PanelHeight(g) * dpiScale));
        return Math.Max(MinScale, Math.Min(requested, fit));
    }

    public static WindowPlacement Compute(RingGeometry g, PixelRect work, double dpiScale, double requestedScale, int anchorX, int anchorY, bool centerOfMonitor)
    {
        var scale = FitScale(g, requestedScale, work, dpiScale);
        var unit = scale * dpiScale;
        var width = (int)Math.Ceiling(g.Width * unit);
        var height = (int)Math.Ceiling(g.Height * unit);
        var margin = (int)Math.Floor(RingGeometry.Margin * unit);

        var cx = centerOfMonitor ? work.Left + (work.Width / 2) : anchorX;
        var cy = centerOfMonitor ? work.Top + (work.Height / 2) : anchorY;
        var x = Clamp(cx - (int)Math.Round(g.Center.X * unit), work.Left - margin, work.Right - width + margin);
        var y = Clamp(cy - (int)Math.Round(g.Center.Y * unit), work.Top - margin, work.Bottom - height + margin);
        return new WindowPlacement(x, y, width, height, scale);
    }

    private static int Clamp(int value, int min, int max) => max < min ? min + ((max - min) / 2) : Math.Clamp(value, min, max);
}
