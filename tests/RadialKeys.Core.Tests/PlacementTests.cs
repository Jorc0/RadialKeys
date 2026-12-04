using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class PlacementTests
{
    private readonly RingGeometry geometry = new();

    public static TheoryData<int, int, double> Screens => new()
    {
        { 1280, 680, 1.0 },
        { 1366, 728, 1.25 },
        { 1280, 680, 1.5 },
        { 1920, 1040, 1.5 },
        { 1920, 1040, 2.0 },
        { 2560, 1400, 1.0 },
        { 3840, 2120, 2.0 },
        { 3840, 2120, 3.0 },
    };

    [Theory]
    [MemberData(nameof(Screens))]
    public void Visible_panel_always_fits_the_work_area(int width, int height, double dpi)
    {
        var work = new PixelRect(0, 0, width, height);
        foreach (var (x, y) in new[] { (0, 0), (width / 2, height / 2), (width - 1, height - 1), (width - 1, 0) })
        {
            var p = Placement.Compute(geometry, work, dpi, 1.0, x, y, centerOfMonitor: false);
            var margin = RingGeometry.Margin * p.Scale * dpi;
            Assert.True(p.X + margin >= work.Left - 1, $"left at {x},{y}");
            Assert.True(p.Y + margin >= work.Top - 1, $"top at {x},{y}");
            Assert.True(p.X + p.Width - margin <= work.Right + 1, $"right at {x},{y}");
            Assert.True(p.Y + p.Height - margin <= work.Bottom + 1, $"bottom at {x},{y}");
        }
    }

    [Fact]
    public void Large_screens_keep_the_requested_scale()
    {
        Assert.Equal(1.0, Placement.FitScale(geometry, 1.0, new PixelRect(0, 52, 2560, 1368), 1.0));
        Assert.Equal(1.5, Placement.FitScale(geometry, 1.5, new PixelRect(0, 52, 2560, 1368), 1.0));
    }

    [Fact]
    public void Small_or_heavily_scaled_screens_shrink_the_keyboard()
    {
        var scale = Placement.FitScale(geometry, 1.0, new PixelRect(0, 0, 1280, 680), 1.5);
        Assert.InRange(scale, Placement.MinScale, 0.99);
    }

    [Fact]
    public void Ring_center_lands_on_the_cursor_when_there_is_room()
    {
        var work = new PixelRect(0, 52, 2560, 1368);
        var p = Placement.Compute(geometry, work, 1.0, 1.0, 1200, 700, centerOfMonitor: false);
        Assert.Equal(1200, p.X + (int)Math.Round(geometry.Center.X));
        Assert.Equal(700, p.Y + (int)Math.Round(geometry.Center.Y));
    }

    [Fact]
    public void Monitors_left_of_and_above_the_primary_use_their_own_coordinates()
    {
        var work = new PixelRect(-1920, 208, 0, 1252);
        var p = Placement.Compute(geometry, work, 1.25, 1.0, -1900, 220, centerOfMonitor: false);
        var margin = RingGeometry.Margin * p.Scale * 1.25;
        Assert.True(p.X + margin >= work.Left - 1);
        Assert.True(p.Y + margin >= work.Top - 1);
        Assert.Equal(1.25 * geometry.Width * p.Scale, p.Width, 1);
    }

    [Fact]
    public void Center_anchor_uses_the_middle_of_the_work_area()
    {
        var work = new PixelRect(100, 0, 2100, 1000);
        var p = Placement.Compute(geometry, work, 1.0, 1.0, 0, 0, centerOfMonitor: true);
        Assert.Equal(1100, p.X + (int)Math.Round(geometry.Center.X));
    }
}
