using System.Text;
using System.Windows.Threading;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

internal sealed class KeyboardController : IDisposable
{
    private const int EchoLength = 64;

    private readonly RadialView view = new();
    private readonly RadialWindow window;
    private readonly MouseCapture capture;
    private readonly KeySender sender = new();
    private readonly Action<string> haptic;
    private readonly StringBuilder echo = new();
    private AppSettings settings = new();
    private Layout? layout;
    private Localizer? localizer;
    private RadialSelector selector = new();
    private int page;

    public KeyboardController(Dispatcher dispatcher, Action<string> haptic)
    {
        this.haptic = haptic;
        window = new RadialWindow(view);
        capture = new MouseCapture(dispatcher);
        capture.Moved += OnMoved;
        capture.Acted += OnAction;
    }

    public bool IsOpen { get; private set; }

    private LayoutPage CurrentPage => layout!.Pages[page];

    public void Configure(AppSettings settings, Layout layout, Localizer localizer)
    {
        this.settings = settings;
        this.layout = layout;
        this.localizer = localizer;
        selector = new RadialSelector(LayoutParser.PetalCount, settings.Travel, settings.Deadzone);
        sender.Mode = settings.InputMode;
        view.Scale = settings.Scale;
        view.Hints = [localizer["hint.petal"], localizer["hint.center"], localizer["hint.buttons"]];
        page = 0;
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

        page = 0;
        selector.Reset();
        Refresh();
        GetCursorPos(out var cursor);
        window.ShowAt(cursor, settings.Anchor == Anchor.Center);
        capture.Start();
        IsOpen = true;
        haptic(HapticEvent.Open);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        capture.Stop();
        window.Hide();
        haptic(HapticEvent.Close);
    }

    public void Dispose()
    {
        capture.Dispose();
        window.Close();
    }

    private void OnMoved(int dx, int dy)
    {
        var changed = selector.Move(dx, dy);
        view.StickX = selector.X;
        view.StickY = selector.Y;
        view.Sector = selector.Sector;
        view.InvalidateVisual();
        if (changed && selector.Sector != RadialSelector.Center)
            haptic(HapticEvent.Hover);
    }

    private void OnAction(MouseAction action)
    {
        if (!IsOpen)
            return;

        switch (action)
        {
            case MouseAction.Middle:
                Emit(KeyToken.FromKey(NamedKey.Enter));
                return;
            case MouseAction.Back:
                Emit(KeyToken.FromKey(NamedKey.Backspace));
                return;
            case MouseAction.Forward:
                Emit(KeyToken.FromText(" "));
                return;
            case MouseAction.TiltLeft:
                Emit(KeyToken.FromKey(NamedKey.Left));
                return;
            case MouseAction.TiltRight:
                Emit(KeyToken.FromKey(NamedKey.Right));
                return;
        }

        var slot = action switch
        {
            MouseAction.Left => Slot.Left,
            MouseAction.Right => Slot.Right,
            MouseAction.WheelUp => Slot.Up,
            _ => Slot.Down,
        };

        if (selector.Sector != RadialSelector.Center)
        {
            var token = CurrentPage[selector.Sector, slot];
            if (!token.IsEmpty)
                Emit(token);
            return;
        }

        switch (slot)
        {
            case Slot.Left:
                Emit(KeyToken.FromText(" "));
                break;
            case Slot.Right:
                Close();
                break;
            case Slot.Up:
                ChangePage(-1);
                break;
            case Slot.Down:
                ChangePage(1);
                break;
        }
    }

    private void Emit(KeyToken token)
    {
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
            sender.SendKey(key);
            switch (key)
            {
                case NamedKey.Backspace:
                    if (echo.Length > 0)
                        echo.Remove(echo.Length - 1, 1);
                    haptic(HapticEvent.Erase);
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
        var count = layout!.Pages.Count;
        page = (((page + delta) % count) + count) % count;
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
        view.PageIndex = page;
        view.PageCount = layout.Pages.Count;
        view.Sector = selector.Sector;
        view.StickX = selector.X;
        view.StickY = selector.Y;
        view.Echo = echo.ToString();
        view.InvalidateVisual();
    }
}
