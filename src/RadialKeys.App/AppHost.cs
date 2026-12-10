using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed class AppHost(Application app) : IDisposable
{
    private const int MaxLoggedCommand = 40;

    private readonly string home = AppPaths.ResolveHome();
    private readonly string root = AppContext.BaseDirectory;
    private PipeServer? pipe;
    private KeyboardController? keyboard;
    private HotkeyListener? hotkey;
    private TrayIcon? tray;
    private AppSettings settings = new();
    private bool settingsUnreadable;

    public void Start(string? command)
    {
        FileLog.Init(AppPaths.Log(home));
        FileLog.Info($"Starting {typeof(AppHost).Assembly.GetName().Version} from {root}, home {home}");

        pipe = new PipeServer(Protocol.PipeName, line => app.Dispatcher.BeginInvoke(() => Execute(line)));
        hotkey = new HotkeyListener();
        keyboard = new KeyboardController(app.Dispatcher, hotkey, name => pipe.Broadcast(Protocol.HapticPrefix + name), Notice);
        hotkey.Pressed += id =>
        {
            if (id == HotkeyIds.Toggle)
                keyboard.Toggle();
            else if (id == HotkeyIds.Escape)
                keyboard.Close();
        };
        tray = new TrayIcon();
        tray.SettingsRequested += () => Process.Start(new ProcessStartInfo(home) { UseShellExecute = true });
        tray.ReloadRequested += () => Reload();
        tray.ExitRequested += Quit;

        var firstRun = !File.Exists(AppPaths.Settings(home));
        var (localizer, hotkeyText) = Reload();
        pipe.Start();

        if (firstRun)
            tray.Notify(localizer.Format("notice.ready", hotkeyText));
        if (command is not null)
            Execute(command);
    }

    public void Dispose()
    {
        keyboard?.Dispose();
        hotkey?.Dispose();
        tray?.Dispose();
        pipe?.Dispose();
        FileLog.Info("Stopped");
    }

    private void Execute(string command)
    {
        switch (command)
        {
            case Protocol.Toggle:
                keyboard!.Toggle();
                break;
            case Protocol.Open:
                keyboard!.Open();
                break;
            case Protocol.Close:
                keyboard!.Close();
                break;
            case Protocol.Quit:
                Quit();
                break;
            default:
                FileLog.Info($"Ignored command \"{(command.Length > MaxLoggedCommand ? command[..MaxLoggedCommand] + "…" : command)}\"");
                break;
        }
    }

    /// <summary>Tells connected clients the exit is intentional, so the Logi plugin does not start the app again.</summary>
    private async void Quit()
    {
        pipe!.Broadcast(Protocol.Quit);
        await Task.Delay(200);
        app.Shutdown();
    }

    private void ChangeSetting(Action<AppSettings> change)
    {
        change(settings);
        var path = AppPaths.Settings(home);
        try
        {
            // The file could not be read, so what is about to replace it are the defaults: keep the user's copy.
            if (settingsUnreadable)
                File.Copy(path, path + ".bak", overwrite: true);
            SettingsStore.Save(path, settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            FileLog.Error("Could not save the settings", ex);
        }

        Reload();
    }

    private (Localizer Localizer, string Hotkey) Reload()
    {
        string? settingsError = null;
        try
        {
            settings = SettingsStore.Load(AppPaths.Settings(home));
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            settings = new AppSettings();
            settingsError = ex.Message;
        }

        settingsUnreadable = settingsError is not null;

        var ui = CultureInfo.CurrentUICulture;
        var localizer = Localizer.Load(new FileCatalog([AppPaths.Locales(home), AppPaths.Locales(root)]), settings.Language, ui);
        if (settingsError is not null)
            Warn(localizer.Format("error.settings", settingsError));

        var layouts = new LayoutCatalog(new FileCatalog([AppPaths.Layouts(home), AppPaths.Layouts(root)]));
        var layout = layouts.Resolve(settings.Layout, ui, (id, ex) => Warn(localizer.Format("error.layout", id, ex.Message)));

        var themes = new ThemeCatalog(new FileCatalog([AppPaths.Themes(home), AppPaths.Themes(root)]));
        var theme = themes.Resolve(settings.Theme, (id, ex) => Warn(localizer.Format("error.theme", id, ex.Message)));
        keyboard!.Configure(settings, layout, localizer, theme);

        var registered = HotkeySpec.TryParse(settings.Hotkey, out var spec) && hotkey!.Register(HotkeyIds.Toggle, spec);
        var hotkeyText = registered ? spec.ToString() : settings.Hotkey;
        if (!registered)
            Warn(localizer.Format("error.hotkey", settings.Hotkey));

        var controls = Enum.GetValues<ControlMode>()
            .Select(mode => (mode.ToString(), localizer[$"control.{mode.ToString().ToLowerInvariant()}"]))
            .ToArray();
        var themeNames = themes.List().Select(t => (t.Id, localizer.Get($"theme.{t.Id}", t.Name))).ToArray();
        tray!.Build(localizer, hotkeyText,
        [
            new ChoiceMenu(localizer["tray.control"], controls, settings.Control.ToString(), id => ChangeSetting(s => s.Control = Enum.Parse<ControlMode>(id))),
            new ChoiceMenu(localizer["tray.layout"], layouts.List(), layout.Id, id => ChangeSetting(s => s.Layout = id)),
            new ChoiceMenu(localizer["tray.theme"], themeNames, theme.Id, id => ChangeSetting(s => s.Theme = id)),
        ]);
        FileLog.Info($"Language {localizer.Language}, layout {layout.Id}, theme {theme.Id}, control {settings.Control}, hotkey {hotkeyText} ({(registered ? "registered" : "failed")})");
        return (localizer, hotkeyText);
    }

    private void Warn(string message)
    {
        FileLog.Error(message);
        tray?.Notify(message, warning: true);
    }

    /// <summary>Something the user should know that is not a fault of the app, so it stays out of the error log.</summary>
    private void Notice(string message)
    {
        FileLog.Info(message);
        tray?.Notify(message, warning: true);
    }
}
