namespace RadialKeys.Core;

/// <summary>
/// Which page of the layout shows. Turning pages moves there for good. A button can also borrow a page the way
/// Shift works with Sticky Keys: held down, the page lasts until the button is released; pressed and released
/// without typing, it lasts for the next key, so nobody has to hold a button while aiming.
/// </summary>
public sealed class PageSwitch
{
    private int count = 1;
    private int? borrowed;
    private int? holder;
    private bool used;

    /// <summary>The page reached by turning, which a borrowed page gives way to again.</summary>
    public int Turned { get; private set; }

    public int Current => borrowed ?? Turned;

    public bool IsBorrowed => borrowed is not null;

    public void Reset(int pages)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pages, 1);
        count = pages;
        Turned = 0;
        Drop();
    }

    public void Turn(int delta)
    {
        Turned = (((Current + delta) % count) + count) % count;
        Drop();
    }

    /// <summary>
    /// Shows <paramref name="page"/> for a while. Asking for the page already turned to gives the first page
    /// instead, as Shift types lower case under Caps Lock. A button pressed again for a page waiting for its key
    /// takes it back; the horizontal wheel does not, because one push of it arrives as several.
    /// </summary>
    /// <param name="button">The button that stays down, or null for an input with no release, such as the horizontal wheel.</param>
    /// <returns>Whether the page that shows changed.</returns>
    public bool Borrow(int page, int? button = null)
    {
        var before = Current;
        if (page == Turned)
            page = 0;

        if (page == Turned || (borrowed == page && holder is null && button is not null))
        {
            Drop();
        }
        else
        {
            borrowed = page;
            holder = button;
            used = false;
        }

        return Current != before;
    }

    /// <returns>Whether the page that shows changed.</returns>
    public bool Release(int button)
    {
        if (holder != button)
            return false;

        holder = null;
        if (!used)
            return false;

        Drop();
        return true;
    }

    /// <summary>
    /// Tells that a key was typed. Any key uses up a page held with a button, so releasing it goes back;
    /// only a key of the ring spends a page waiting for its key.
    /// </summary>
    public void Typed(bool fromRing)
    {
        if (holder is not null)
            used = true;
        else if (fromRing)
            Drop();
    }

    private void Drop()
    {
        borrowed = null;
        holder = null;
        used = false;
    }
}
