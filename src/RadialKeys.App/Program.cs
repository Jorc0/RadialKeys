using System.Windows;
using RadialKeys.Core;

namespace RadialKeys.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var command = args
            .Select(a => a.TrimStart('-', '/').ToLowerInvariant())
            .FirstOrDefault(Protocol.IsCommand);

        using var instance = new Mutex(true, $"Local\\{Protocol.PipeName}", out var isFirst);
        if (!isFirst)
            return command is null || Protocol.TrySend(command) ? 0 : 1;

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
}
