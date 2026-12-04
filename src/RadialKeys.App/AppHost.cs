using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed class AppHost(Application app) : IDisposable
{
    private readonly string home = AppPaths.ResolveHome();
    private readonly string root = AppContext.BaseDirectory;
    private PipeServer? pipe;
    private KeyboardController? keyboard;
    private HotkeyListener? hotkey;
    private TrayIcon? tray;
    private AppSettings settings = new();

    public void Start(string? command)
    {
        FileLog.Init(AppPaths.Log(home));
        FileLog.Info($"Starting {typeof(AppHost).Assembly.GetName().Version} from {root}, home {home}");

        pipe = new PipeServer(Protocol.PipeName, line => app.Dispatcher.BeginInvoke(() => Execute(line)));
        keyboard = new KeyboardController(app.Dispatcher, name => pipe.Broadcast(Protocol.HapticPrefix + name));
        hotkey = new HotkeyListener();
        hotkey.Pressed += keyboard.Toggle;
        tray = new TrayIcon();
        tray.LayoutRequested += ChangeLayout;
        tray.SettingsRequested += () => Process.Start(new ProcessStartInfo(home) { UseShellExecute = true });
        tray.ReloadRequested += () => Reload();
        tray.ExitRequested += app.Shutdown;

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
                app.Shutdown();
                break;
            default:
                FileLog.Info($"Ignored command \"{command}\"");
                break;
        }
    }

    private void ChangeLayout(string id)
    {
        settings.Layout = id;
        SettingsStore.Save(AppPaths.Settings(home), settings);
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

        var ui = CultureInfo.CurrentUICulture;
        var localizer = Localizer.Load(new FileCatalog([AppPaths.Locales(home), AppPaths.Locales(root)]), settings.Language, ui);
        if (settingsError is not null)
            Warn(localizer.Format("error.settings", settingsError));

        var layouts = new LayoutCatalog(new FileCatalog([AppPaths.Layouts(home), AppPaths.Layouts(root)]));
        var layout = layouts.Resolve(settings.Layout, ui, (id, ex) => Warn(localizer.Format("error.layout", id, ex.Message)));
        keyboard!.Configure(settings, layout, localizer);

        var registered = HotkeySpec.TryParse(settings.Hotkey, out var spec) && hotkey!.Register(spec);
        var hotkeyText = registered ? spec.ToString() : settings.Hotkey;
        if (!registered)
            Warn(localizer.Format("error.hotkey", settings.Hotkey));

        tray!.Build(localizer, hotkeyText, layouts.List(), layout.Id);
        FileLog.Info($"Language {localizer.Language}, layout {layout.Id}, hotkey {hotkeyText} ({(registered ? "registered" : "failed")})");
        return (localizer, hotkeyText);
    }

    private void Warn(string message)
    {
        FileLog.Error(message);
        tray?.Notify(message, warning: true);
    }
}
