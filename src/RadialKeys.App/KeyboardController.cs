using System.Text;
using System.Windows;
using System.Windows.Threading;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

/// <summary>
/// The real cursor stays put while open, so a game underneath never sees it move. In pointer mode the
/// mouse drives a pointer drawn inside the keyboard and clicks act on what it is over; in stick mode the
/// motion is a virtual analog stick that selects a group, and the button pressed selects the key.
/// </summary>
internal sealed class KeyboardController : IDisposable
{
    private const int EchoLength = 64;
    private const uint VkEscape = 0x1B;
    private const long EraseHapticSpacingMs = 80;

    private readonly RingGeometry geometry = new();
    private readonly RadialView view;
    private readonly RadialWindow window;
    private readonly MouseCapture capture;
    private readonly KeySender sender = new();
    private readonly HotkeyListener hotkeys;
    private readonly Action<string> haptic;
    private readonly Action<string> notify;
    private readonly StringBuilder echo = new();
    private readonly DispatcherTimer repeat;
    private AppSettings settings = new();
    private Layout? layout;
    private readonly PageSwitch pages = new();
    private Localizer? localizer;
    private Vec pointer;
    private Hit hit = Hit.None;
    private RadialSelector selector = new();
    private MouseAction? held;
    private long lastEraseHaptic;

    public KeyboardController(Dispatcher dispatcher, HotkeyListener hotkeys, Action<string> haptic, Action<string> notify)
    {
        this.hotkeys = hotkeys;
        this.haptic = haptic;
        this.notify = notify;
        view = new RadialView(geometry);
        window = new RadialWindow(view, geometry);
        capture = new MouseCapture(dispatcher);
        capture.Moved += OnMoved;
        capture.Acted += OnAction;
        capture.Released += OnReleased;
        repeat = new DispatcherTimer(DispatcherPriority.Input, dispatcher);
        repeat.Tick += OnRepeat;
    }

    public bool IsOpen { get; private set; }

    private LayoutPage CurrentPage => layout!.Pages[pages.Current];

    public void Configure(AppSettings settings, Layout layout, Localizer localizer, Theme theme)
    {
        this.settings = settings;
        this.layout = layout;
        this.localizer = localizer;
        sender.Mode = settings.InputMode;
        selector = new RadialSelector(LayoutParser.PetalCount, settings.Travel, settings.Deadzone);
        view.Control = settings.Control;
        view.Scale = settings.Scale;
        view.Theme = theme;
        view.Labels = ViewLabels.From(localizer, settings.Control, settings.Buttons);
        pages.Reset(layout.Pages.Count);
        view.InvalidateMeasure();
        Refresh();
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    public void Open()
    {
        if (IsOpen || layout is null)
            return;

        if (Elevation.ForegroundIsOutOfReach())
        {
            notify(localizer!["notice.elevated"]);
            return;
        }

        pages.Reset(layout.Pages.Count);
        selector.Reset();
        pointer = geometry.Center;
        hit = settings.Control == ControlMode.Stick ? new Hit(HitKind.Hub) : geometry.HitTest(pointer);
        Refresh();
        GetCursorPos(out var cursor);
        try
        {
            window.ShowAt(cursor, settings.Anchor == Anchor.Center, settings.Scale);
            capture.Start();
        }
        catch
        {
            // Half open is the worst state: a window on top that the mouse cannot reach.
            capture.Stop();
            window.Hide();
            throw;
        }

        hotkeys.Register(HotkeyIds.Escape, 0, VkEscape);
        IsOpen = true;
        haptic(HapticEvent.Open);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        StopRepeat();
        echo.Clear();
        hotkeys.Unregister(HotkeyIds.Escape);
        capture.Stop();
        window.Hide();
        haptic(HapticEvent.Close);
    }

    public void Dispose()
    {
        hotkeys.Unregister(HotkeyIds.Escape);
        capture.Dispose();
        window.Close();
    }

    private void OnMoved(int dx, int dy)
    {
        Hit next;
        if (settings.Control == ControlMode.Stick)
        {
            selector.Move(dx, dy);
            pointer = geometry.Center + (new Vec(selector.X, selector.Y) * RingGeometry.StickDotReach);
            next = selector.Sector == RadialSelector.Center ? new Hit(HitKind.Hub) : new Hit(HitKind.Key, selector.Sector);
        }
        else
        {
            pointer = geometry.Clamp(pointer + (new Vec(dx, dy) * (settings.PointerSpeed / view.PixelScale)));
            next = geometry.HitTest(pointer);
        }

        if (next == hit && pointer == view.Pointer)
            return;

        if (next != hit)
        {
            hit = next;
            // Deleting with a click belongs to what was under the pointer; on a side button it does not.
            if (held == MouseAction.Left || (held == MouseAction.Right && settings.Control == ControlMode.Stick))
                StopRepeat();
            if (next.Kind != HitKind.None && !(settings.Control == ControlMode.Stick && next.Kind == HitKind.Hub))
                haptic(HapticEvent.Hover);
        }

        view.Pointer = pointer;
        view.Hit = hit;
        view.InvalidateVisual();
    }

    private void OnAction(MouseAction action)
    {
        if (!IsOpen)
            return;

        if (settings.Control == ControlMode.Stick && StickSlot(action) is { } slot)
        {
            PressStick(slot, action);
            return;
        }

        switch (action)
        {
            case MouseAction.Left:
                Activate(hit);
                break;
            case MouseAction.WheelUp:
                ChangePage(-1);
                break;
            case MouseAction.WheelDown:
                ChangePage(1);
                break;
            default:
                Run(Binding(action), action);
                break;
        }
    }

    private ButtonBinding Binding(MouseAction button) => button switch
    {
        MouseAction.Right => settings.Buttons.Right,
        MouseAction.Middle => settings.Buttons.Middle,
        MouseAction.Back => settings.Buttons.Back,
        MouseAction.Forward => settings.Buttons.Forward,
        MouseAction.TiltLeft => settings.Buttons.WheelLeft,
        MouseAction.TiltRight => settings.Buttons.WheelRight,
        _ => ButtonAction.None,
    };

    private void Run(ButtonBinding binding, MouseAction button)
    {
        // Tilting the wheel has no release to wait for, so there every action is a single press.
        var holds = button is not (MouseAction.TiltLeft or MouseAction.TiltRight);
        switch (binding.Action)
        {
            case ButtonAction.Enter:
                Emit(KeyToken.FromKey(NamedKey.Enter));
                break;
            case ButtonAction.Backspace when holds:
                HoldBackspace(button);
                break;
            case ButtonAction.Backspace:
                Emit(KeyToken.FromKey(NamedKey.Backspace));
                break;
            case ButtonAction.Space:
                Emit(KeyToken.FromText(" "));
                break;
            case ButtonAction.Left:
                Emit(KeyToken.FromKey(NamedKey.Left));
                break;
            case ButtonAction.Right:
                Emit(KeyToken.FromKey(NamedKey.Right));
                break;
            case ButtonAction.NextPage:
                ChangePage(1);
                break;
            case ButtonAction.PreviousPage:
                ChangePage(-1);
                break;
            case ButtonAction.Close:
                Close();
                break;
            case ButtonAction.Page:
                BorrowPage(binding.Page, holds ? (int)button : null);
                break;
        }
    }

    /// <summary>A layout without that page leaves the button with nothing to do.</summary>
    private void BorrowPage(string? id, int? button)
    {
        var all = layout!.Pages;
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Id != id)
                continue;

            if (pages.Borrow(i, button))
            {
                haptic(HapticEvent.Page);
                Refresh();
            }

            return;
        }
    }

    private static Slot? StickSlot(MouseAction action) => action switch
    {
        MouseAction.Left => Slot.Left,
        MouseAction.Right => Slot.Right,
        MouseAction.WheelUp => Slot.Up,
        MouseAction.WheelDown => Slot.Down,
        _ => null,
    };

    /// <summary>
    /// Deletes once and keeps deleting while <paramref name="button"/> stays down, with the delay and rate of the
    /// Windows keyboard repeat settings, so it behaves like holding the Backspace key.
    /// </summary>
    private void HoldBackspace(MouseAction button)
    {
        Emit(KeyToken.FromKey(NamedKey.Backspace));
        held = button;
        repeat.Interval = TimeSpan.FromMilliseconds((SystemParameters.KeyboardDelay + 1) * 250);
        repeat.Start();
    }

    private void OnRepeat(object? sender, EventArgs e)
    {
        repeat.Interval = TimeSpan.FromMilliseconds(1000 / (2.5 + (SystemParameters.KeyboardSpeed * 27.5 / 31)));
        Emit(KeyToken.FromKey(NamedKey.Backspace));
    }

    private void OnReleased(MouseAction button)
    {
        if (held == button)
            StopRepeat();
        if (pages.Release((int)button))
            Refresh();
    }

    private void StopRepeat()
    {
        repeat.Stop();
        held = null;
    }

    /// <summary>
    /// In stick mode the button picks a key of the selected group; at the center it types a space, deletes or
    /// turns the page. Deleting lives here rather than only on a side button because mouse software often remaps those.
    /// </summary>
    private void PressStick(Slot slot, MouseAction button)
    {
        if (selector.Sector != RadialSelector.Center)
        {
            PressKey(selector.Sector, slot);
            return;
        }

        switch (slot)
        {
            case Slot.Left:
                Emit(KeyToken.FromText(" "));
                break;
            case Slot.Right:
                HoldBackspace(button);
                break;
            case Slot.Up:
                ChangePage(-1);
                break;
            case Slot.Down:
                ChangePage(1);
                break;
        }
    }

    private void Activate(Hit target)
    {
        switch (target.Kind)
        {
            case HitKind.Key:
                PressKey(target.Petal, target.Slot);
                break;
            case HitKind.Hub:
                ChangePage(1);
                break;
            case HitKind.Action when target.Action == RingAction.Close:
            case HitKind.Outside:
                Close();
                break;
            case HitKind.Action when target.Action == RingAction.Backspace:
                HoldBackspace(MouseAction.Left);
                break;
            case HitKind.Action:
                Emit(target.Action == RingAction.Enter ? KeyToken.FromKey(NamedKey.Enter) : KeyToken.FromText(" "));
                break;
        }
    }

    private void PressKey(int petal, Slot slot)
    {
        var token = CurrentPage[petal, slot];
        if (token.IsEmpty)
            return;

        Emit(token, fromRing: true);
    }

    private void Emit(KeyToken token, bool fromRing = false)
    {
        pages.Typed(fromRing);
        if (token.Text is { } text)
        {
            sender.SendText(text);
            echo.Append(text);
            if (echo.Length > EchoLength)
                echo.Remove(0, echo.Length - EchoLength);
            haptic(HapticEvent.Type);
        }
        else if (token.Key is { } key)
        {
            if (key == NamedKey.Escape)
            {
                // Our own Esc hotkey would swallow the key and close the keyboard instead of typing it.
                hotkeys.Unregister(HotkeyIds.Escape);
                sender.SendKey(key);
                hotkeys.Register(HotkeyIds.Escape, 0, VkEscape);
            }
            else
            {
                sender.SendKey(key);
            }

            switch (key)
            {
                case NamedKey.Backspace:
                    if (echo.Length > 0)
                        echo.Remove(echo.Length - 1, 1);
                    if (Environment.TickCount64 - lastEraseHaptic >= EraseHapticSpacingMs)
                    {
                        lastEraseHaptic = Environment.TickCount64;
                        haptic(HapticEvent.Erase);
                    }

                    break;
                case NamedKey.Enter:
                    echo.Clear();
                    haptic(HapticEvent.Send);
                    if (settings.CloseAfterEnter)
                    {
                        Refresh();
                        Close();
                        return;
                    }

                    break;
                default:
                    haptic(HapticEvent.Type);
                    break;
            }
        }

        Refresh();
    }

    private void ChangePage(int delta)
    {
        pages.Turn(delta);
        haptic(HapticEvent.Page);
        Refresh();
    }

    private void Refresh()
    {
        if (layout is null || localizer is null)
            return;

        var current = CurrentPage;
        view.Page = current;
        view.PageName = localizer.Get($"page.{current.Id}", current.Id);
        view.PageIndex = pages.Current;
        view.ReturnPage = pages.IsBorrowed ? pages.Turned : null;
        view.PageCount = layout.Pages.Count;
        view.Echo = echo.ToString();
        view.Hit = hit;
        view.Pointer = pointer;
        view.InvalidateVisual();
    }
}
