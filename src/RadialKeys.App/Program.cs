using System.Diagnostics;
using System.Windows;
using RadialKeys.Core;

namespace RadialKeys.App;

internal static class Program
{
    private const int SendTimeoutMs = 5000;
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(5);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--preview", var theme, ..])
        {
            var control = Enum.TryParse<ControlMode>(args.ElementAtOrDefault(4), ignoreCase: true, out var mode) ? mode : ControlMode.Pointer;
            return ThemePreview.Render(theme, args.ElementAtOrDefault(2), args.ElementAtOrDefault(3), control);
        }

        var command = args
            .Select(a => a.TrimStart('-', '/').ToLowerInvariant())
            .FirstOrDefault(Protocol.IsCommand);

        using var instance = new Mutex(true, $"Local\\{Protocol.PipeName}", out var isFirst);
        if (!isFirst)
            return command is null || (Protocol.TrySend(command, SendTimeoutMs) && (command != Protocol.Quit || WaitForExit(instance))) ? 0 : 1;

        // Nothing is running, so there is nothing to close or quit; starting just to stop again would flash the tray icon.
        if (command is Protocol.Quit or Protocol.Close)
            return 0;

        AppDomain.CurrentDomain.UnhandledException += (_, e) => FileLog.Error("Fatal exception", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            FileLog.Error("Unobserved task exception", e.Exception);
            e.SetObserved();
        };

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var host = new AppHost(app);
        app.DispatcherUnhandledException += (_, e) =>
        {
            FileLog.Error("Unhandled exception", e.Exception);
            e.Handled = true;
        };
        app.Startup += (_, _) =>
        {
            try
            {
                host.Start(command);
            }
            catch (Exception ex)
            {
                FileLog.Error("Startup failed", ex);
                MessageBox.Show(ex.Message, "RadialKeys", MessageBoxButton.OK, MessageBoxImage.Error);
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    /// <summary>Waits until the running instance has fully exited, so a build can overwrite its files right away.</summary>
    private static bool WaitForExit(Mutex instance)
    {
        try
        {
            instance.WaitOne(ExitTimeout);
        }
        catch (AbandonedMutexException)
        {
        }

        using var self = Process.GetCurrentProcess();
        return SessionProcesses.WaitForExit(self.ProcessName, ExitTimeout);
    }
}
