using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class RadialSelectorTests
{
    [Theory]
    [InlineData(0, -100, 0)]
    [InlineData(100, -100, 1)]
    [InlineData(100, 0, 2)]
    [InlineData(100, 100, 3)]
    [InlineData(0, 100, 4)]
    [InlineData(-100, 100, 5)]
    [InlineData(-100, 0, 6)]
    [InlineData(-100, -100, 7)]
    public void Direction_picks_sector_clockwise_from_up(double dx, double dy, int expected)
    {
        var selector = new RadialSelector();
        selector.Move(dx, dy);
        Assert.Equal(expected, selector.Sector);
    }

    [Fact]
    public void Small_motion_stays_in_center()
    {
        var selector = new RadialSelector(travel: 100, deadzone: 0.35);
        Assert.False(selector.Move(20, 0));
        Assert.Equal(RadialSelector.Center, selector.Sector);
    }

    [Fact]
    public void Vector_is_clamped_to_travel()
    {
        var selector = new RadialSelector(travel: 100);
        selector.Move(1000, 0);
        Assert.Equal(1, selector.X, 6);
        selector.Move(-100, 0);
        Assert.Equal(0, selector.X, 6);
    }

    [Theory]
    [InlineData(26.5, 0)]
    [InlineData(30, 1)]
    public void Hysteresis_keeps_sector_just_past_the_boundary(double degrees, int expected)
    {
        var selector = new RadialSelector(travel: 100, hysteresisDegrees: 6);
        selector.Move(0, -100);
        var radians = degrees * Math.PI / 180;
        selector.Move(100 * Math.Sin(radians), 100 - (100 * Math.Cos(radians)));
        Assert.Equal(expected, selector.Sector);
    }

    [Fact]
    public void Leaving_a_sector_needs_to_cross_the_reduced_deadzone()
    {
        var selector = new RadialSelector(travel: 100, deadzone: 0.4);
        selector.Move(0, -100);
        selector.Move(0, 67);
        Assert.Equal(0, selector.Sector);
        selector.Move(0, 5);
        Assert.Equal(RadialSelector.Center, selector.Sector);
    }

    [Fact]
    public void Move_reports_only_changes()
    {
        var selector = new RadialSelector();
        Assert.True(selector.Move(0, -200));
        Assert.False(selector.Move(0, -10));
    }
}
