using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class RingGeometryTests
{
    private readonly RingGeometry geometry = new();

    [Fact]
    public void Every_glyph_center_hits_its_own_key()
    {
        for (var petal = 0; petal < LayoutParser.PetalCount; petal++)
        {
            foreach (var slot in Enum.GetValues<Slot>())
                Assert.Equal(new Hit(HitKind.Key, petal, slot), geometry.HitTest(geometry.GlyphCenter(petal, slot)));
        }
    }

    [Fact]
    public void Center_is_the_hub_and_only_the_margin_is_outside()
    {
        Assert.Equal(HitKind.Hub, geometry.HitTest(geometry.Center).Kind);
        Assert.Equal(HitKind.Outside, geometry.HitTest(new Vec(2, 2)).Kind);
        Assert.Equal(HitKind.Outside, geometry.HitTest(new Vec(geometry.Width - 2, geometry.Center.Y)).Kind);
        Assert.Equal(HitKind.None, geometry.HitTest(geometry.Echo.Center).Kind);
    }

    [Fact]
    public void A_near_miss_between_the_parts_of_the_panel_does_not_close()
    {
        var besideTheRing = geometry.Center + new Vec(RingGeometry.DiscRadius + 5, 0);
        var betweenTextBarAndRing = new Vec(RingGeometry.Margin + 5, geometry.Echo.Y + geometry.Echo.Height + (RingGeometry.Gap / 2));
        Assert.Equal(HitKind.None, geometry.HitTest(besideTheRing).Kind);
        Assert.Equal(HitKind.None, geometry.HitTest(betweenTextBarAndRing).Kind);
    }

    [Fact]
    public void Action_buttons_are_hit_and_do_not_overlap()
    {
        foreach (var (action, box) in geometry.Actions)
            Assert.Equal(new Hit(HitKind.Action, Action: action), geometry.HitTest(box.Center));

        var boxes = geometry.Actions.Select(a => a.Box).ToArray();
        for (var i = 1; i < boxes.Length; i++)
            Assert.True(boxes[i].X > boxes[i - 1].X + boxes[i - 1].Width);
        Assert.True(boxes[^1].X + boxes[^1].Width <= RingGeometry.Margin + RingGeometry.PanelWidth + 0.001);
    }

    [Fact]
    public void Ring_space_between_glyphs_still_picks_the_nearest_key()
    {
        var rim = geometry.Center + new Vec(0, -(RingGeometry.DiscRadius - 3));
        Assert.Equal(new Hit(HitKind.Key, 0, Slot.Up), geometry.HitTest(rim));

        var justOutsideHub = geometry.Center + new Vec(0, RingGeometry.HubRadius + 3);
        Assert.Equal(new Hit(HitKind.Key, 4, Slot.Up), geometry.HitTest(justOutsideHub));
    }

    [Fact]
    public void Petal_circles_do_not_overlap_and_stay_between_hub_and_rim()
    {
        var neighbours = (geometry.PetalCenter(0) - geometry.PetalCenter(1)).Length;
        Assert.True(neighbours > 2 * RingGeometry.PetalRadius);
        Assert.True(RingGeometry.PetalDistance + RingGeometry.PetalRadius <= RingGeometry.DiscRadius);
        Assert.True(RingGeometry.PetalDistance - RingGeometry.PetalRadius >= RingGeometry.HubRadius);
    }

    [Fact]
    public void Clamp_keeps_the_pointer_inside_the_window()
    {
        Assert.Equal(new Vec(0, geometry.Height), geometry.Clamp(new Vec(-50, geometry.Height + 50)));
    }
}
