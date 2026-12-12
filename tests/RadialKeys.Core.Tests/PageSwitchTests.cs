using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public class PageSwitchTests
{
    private const int Upper = 1;
    private const int Symbols = 2;
    private const int Button = 7;

    private static PageSwitch Pages()
    {
        var pages = new PageSwitch();
        pages.Reset(3);
        return pages;
    }

    [Fact]
    public void Held_page_lasts_for_every_key_until_release()
    {
        var pages = Pages();
        Assert.True(pages.Borrow(Upper, Button));
        pages.Typed(fromRing: true);
        pages.Typed(fromRing: true);
        Assert.Equal(Upper, pages.Current);
        Assert.True(pages.Release(Button));
        Assert.Equal(0, pages.Current);
    }

    [Fact]
    public void Tapped_page_lasts_for_one_key()
    {
        var pages = Pages();
        pages.Borrow(Upper, Button);
        Assert.False(pages.Release(Button));
        Assert.Equal(Upper, pages.Current);
        pages.Typed(fromRing: true);
        Assert.Equal(0, pages.Current);
    }

    [Fact]
    public void Key_outside_the_ring_uses_up_a_held_page_but_not_a_tapped_one()
    {
        var pages = Pages();
        pages.Borrow(Upper, Button);
        pages.Typed(fromRing: false);
        Assert.True(pages.Release(Button));
        Assert.Equal(0, pages.Current);

        pages.Borrow(Upper, Button);
        pages.Release(Button);
        pages.Typed(fromRing: false);
        Assert.Equal(Upper, pages.Current);
    }

    [Fact]
    public void Input_without_release_counts_as_a_tap()
    {
        var pages = Pages();
        pages.Borrow(Symbols);
        Assert.Equal(Symbols, pages.Current);
        pages.Typed(fromRing: true);
        Assert.Equal(0, pages.Current);
    }

    [Fact]
    public void Second_tap_takes_the_page_back()
    {
        var pages = Pages();
        pages.Borrow(Upper, Button);
        pages.Release(Button);
        Assert.True(pages.Borrow(Upper, Button));
        Assert.Equal(0, pages.Current);
        Assert.False(pages.IsBorrowed);
    }

    [Fact]
    public void Repeated_input_without_release_keeps_the_page()
    {
        var pages = Pages();
        pages.Borrow(Upper);
        Assert.False(pages.Borrow(Upper));
        Assert.Equal(Upper, pages.Current);
    }

    [Fact]
    public void Reset_forgets_the_page_and_the_button_holding_it()
    {
        var pages = Pages();
        pages.Borrow(Upper, Button);
        pages.Reset(3);
        Assert.Equal(0, pages.Current);
        Assert.False(pages.IsBorrowed);
        Assert.False(pages.Release(Button));
    }

    [Fact]
    public void Borrowing_the_page_turned_to_gives_the_first_one()
    {
        var pages = Pages();
        pages.Turn(1);
        Assert.True(pages.Borrow(Upper, Button));
        Assert.Equal(0, pages.Current);
        pages.Typed(fromRing: true);
        pages.Release(Button);
        Assert.Equal(Upper, pages.Current);
    }

    [Fact]
    public void Borrowing_the_first_page_while_on_it_does_nothing()
    {
        var pages = Pages();
        Assert.False(pages.Borrow(0, Button));
        Assert.False(pages.IsBorrowed);
    }

    [Fact]
    public void Another_button_takes_over_and_the_first_release_is_ignored()
    {
        var pages = Pages();
        pages.Borrow(Upper, Button);
        pages.Borrow(Symbols, Button + 1);
        Assert.False(pages.Release(Button));
        Assert.Equal(Symbols, pages.Current);
        pages.Typed(fromRing: true);
        Assert.True(pages.Release(Button + 1));
        Assert.Equal(0, pages.Current);
    }

    [Fact]
    public void Turning_keeps_the_page_reached_from_the_one_showing()
    {
        var pages = Pages();
        pages.Borrow(Upper);
        pages.Turn(1);
        Assert.Equal(Symbols, pages.Current);
        Assert.False(pages.IsBorrowed);
        pages.Typed(fromRing: true);
        Assert.Equal(Symbols, pages.Current);
        pages.Turn(1);
        Assert.Equal(0, pages.Current);
        pages.Turn(-1);
        Assert.Equal(Symbols, pages.Current);
    }
}
