using System.Text;
using System.Windows.Threading;
using RadialKeys.Core;
using static RadialKeys.App.Native;

namespace RadialKeys.App;

/// <summary>
/// While open, mouse motion drives a pointer drawn inside the keyboard (the real cursor stays put, so a
/// game underneath never sees it move); clicking acts on whatever the pointer is over.
/// </summary>
internal sealed class KeyboardController : IDisposable
{
    private const int EchoLength = 64;
    private const uint VkEscape = 0x1B;

    private readonly RingGeometry geometry = new();
    private readonly RadialView view;
    private readonly RadialWindow window;
    private readonly MouseCapture capture;
    private readonly KeySender sender = new();
    private readonly HotkeyListener hotkeys;
    private readonly Action<string> haptic;
    private readonly StringBuilder echo = new();
    private AppSettings settings = new();
    private Layout? layout;
    private int page;
    private Localizer? localizer;
    private Vec pointer;
    private Hit hit = Hit.None;

    public KeyboardController(Dispatcher dispatcher, HotkeyListener hotkeys, Action<string> haptic)
    {
        this.hotkeys = hotkeys;
        this.haptic = haptic;
        view = new RadialView(geometry);
        window = new RadialWindow(view, geometry);
        capture = new MouseCapture(dispatcher);
        capture.Moved += OnMoved;
        capture.Acted += OnAction;
    }

    public bool IsOpen { get; private set; }

    private LayoutPage CurrentPage => layout!.Pages[page];

    public void Configure(AppSettings settings, Layout layout, Localizer localizer, Theme theme)
    {
        this.settings = settings;
        this.layout = layout;
        this.localizer = localizer;
        sender.Mode = settings.InputMode;
        view.Scale = settings.Scale;
        view.Theme = theme;
        view.Labels = ViewLabels.From(localizer);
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
        pointer = geometry.Center;
        hit = geometry.HitTest(pointer);
        Refresh();
        GetCursorPos(out var cursor);
        window.ShowAt(cursor, settings.Anchor == Anchor.Center);
        capture.Start();
        hotkeys.Register(HotkeyIds.Escape, 0, VkEscape);
        IsOpen = true;
        haptic(HapticEvent.Open);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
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
        pointer = geometry.Clamp(pointer + (new Vec(dx, dy) * (settings.PointerSpeed / view.PixelScale)));
        var next = geometry.HitTest(pointer);
        if (next != hit)
        {
            hit = next;
            if (next.Kind != HitKind.None)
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

        switch (action)
        {
            case MouseAction.Left:
                Activate(hit);
                break;
            case MouseAction.Right:
                Close();
                break;
            case MouseAction.WheelUp:
                ChangePage(-1);
                break;
            case MouseAction.WheelDown:
                ChangePage(1);
                break;
            case MouseAction.Middle:
                Emit(KeyToken.FromKey(NamedKey.Enter));
                break;
            case MouseAction.Back:
                Emit(KeyToken.FromKey(NamedKey.Backspace));
                break;
            case MouseAction.Forward:
                Emit(KeyToken.FromText(" "));
                break;
            case MouseAction.TiltLeft:
                Emit(KeyToken.FromKey(NamedKey.Left));
                break;
            case MouseAction.TiltRight:
                Emit(KeyToken.FromKey(NamedKey.Right));
                break;
        }
    }

    private void Activate(Hit target)
    {
        switch (target.Kind)
        {
            case HitKind.Key:
                var token = CurrentPage[target.Petal, target.Slot];
                if (!token.IsEmpty)
                    Emit(token);
                break;
            case HitKind.Hub:
                ChangePage(1);
                break;
            case HitKind.Action when target.Action == RingAction.Close:
            case HitKind.Outside:
                Close();
                break;
            case HitKind.Action:
                Emit(target.Action switch
                {
                    RingAction.Backspace => KeyToken.FromKey(NamedKey.Backspace),
                    RingAction.Enter => KeyToken.FromKey(NamedKey.Enter),
                    _ => KeyToken.FromText(" "),
                });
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
        view.Echo = echo.ToString();
        view.Hit = hit;
        view.Pointer = pointer;
        view.InvalidateVisual();
    }
}
