using System.Diagnostics;
using System.IO.Pipes;
using RadialKeys.Core;

namespace Loupedeck.RadialKeysPlugin;

/// <summary>
/// Keeps a pipe open to the RadialKeys app, starting it when it is not running, and turns its
/// "haptic" lines into plugin events that the MX Master 4 plays.
/// </summary>
internal sealed class AppConnection(string appPath, Action<string> raiseEvent, PluginLogFile log) : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan LaunchCooldown = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan QuitTimeout = TimeSpan.FromSeconds(5);

    private readonly string processName = Path.GetFileNameWithoutExtension(appPath);
    private readonly CancellationTokenSource cts = new();
    private readonly Lock gate = new();
    private StreamWriter? writer;
    private DateTime lastLaunch = DateTime.MinValue;
    private volatile bool autoStart = true;

    /// <summary>
    /// Asks the app to exit and waits for it: while it runs, its files cannot be replaced or removed,
    /// and without the plugin nothing would tell the user it is still there.
    /// </summary>
    public static void QuitApp(string processName)
    {
        if (!SessionProcesses.IsRunning(processName))
            return;

        Protocol.TrySend(Protocol.Quit);
        SessionProcesses.WaitForExit(processName, QuitTimeout);
    }

    public void Start() => _ = Task.Run(RunAsync);

    public void Send(string command)
    {
        autoStart = true;
        lock (gate)
        {
            if (writer is not null)
            {
                try
                {
                    writer.WriteLine(command);
                    return;
                }
                catch (IOException)
                {
                    writer = null;
                }
            }
        }

        Launch(command);
    }

    public void Dispose()
    {
        cts.Cancel();
        cts.Dispose();
        QuitApp(processName);
    }

    private async Task RunAsync()
    {
        while (!cts.IsCancellationRequested)
        {
            using var pipe = new NamedPipeClientStream(".", Protocol.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.ConnectAsync((int)RetryDelay.TotalMilliseconds, cts.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
            {
                EnsureRunning();
                await Delay();
                continue;
            }

            log.Info("Connected to RadialKeys app");
            autoStart = true;
            lock (gate)
                writer = new StreamWriter(pipe, Protocol.Encoding, leaveOpen: true) { AutoFlush = true };

            try
            {
                using var reader = new StreamReader(pipe, Protocol.Encoding, false, 1024, leaveOpen: true);
                while (await reader.ReadLineAsync(cts.Token) is { } line)
                {
                    if (line.StartsWith(Protocol.HapticPrefix, StringComparison.Ordinal))
                        raiseEvent(line[Protocol.HapticPrefix.Length..].Trim());
                    else if (line == Protocol.Quit)
                        autoStart = false;
                }
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
            {
            }
            finally
            {
                lock (gate)
                    writer = null;
            }

            log.Info("Disconnected from RadialKeys app");
            await Delay();
        }
    }

    private void EnsureRunning()
    {
        if (autoStart && !cts.IsCancellationRequested && !SessionProcesses.IsRunning(processName))
            Launch(null);
    }

    private void Launch(string? command)
    {
        if (command is null && DateTime.UtcNow - lastLaunch < LaunchCooldown)
            return;

        lastLaunch = DateTime.UtcNow;
        if (!File.Exists(appPath))
        {
            log.Warning($"RadialKeys app not found at {appPath}");
            return;
        }

        try
        {
            var start = new ProcessStartInfo(appPath) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(appPath)! };
            if (command is not null)
                start.ArgumentList.Add("--" + command);
            if (Process.Start(start) is not { } process)
                return;

            process.Exited += (_, _) =>
            {
                // An app that fails to start keeps failing; starting it again every few seconds would only
                // repeat its error message. The next press of the button tries again.
                if (process.ExitCode != 0)
                {
                    autoStart = false;
                    log.Warning($"The RadialKeys app exited with code {process.ExitCode}");
                }

                process.Dispose();
            };
            process.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log.Error(ex, "Could not start the RadialKeys app");
        }
    }

    private async Task Delay()
    {
        try
        {
            await Task.Delay(RetryDelay, cts.Token);
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
        {
        }
    }
}
