using System.Windows;
using RadialKeys.Core;

namespace RadialKeys.App;

internal static class Program
{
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
            return command is null || Protocol.TrySend(command) && (command != Protocol.Quit || WaitForExit(instance)) ? 0 : 1;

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
            instance.WaitOne(TimeSpan.FromSeconds(5));
        }
        catch (AbandonedMutexException)
        {
        }

        using var self = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var other in System.Diagnostics.Process.GetProcessesByName(self.ProcessName).Where(p => p.Id != self.Id))
        {
            using (other)
                other.WaitForExit(TimeSpan.FromSeconds(5));
        }

        return true;
    }
}
