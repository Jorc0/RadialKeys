using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace RadialKeys.Core;

/// <summary>
/// Line-based UTF-8 protocol over a per-session named pipe hosted by the app.
/// Clients send commands; the app broadcasts "haptic &lt;event&gt;" lines to every client.
/// </summary>
public static class Protocol
{
    public const string Toggle = "toggle";
    public const string Open = "open";
    public const string Close = "close";
    public const string Quit = "quit";
    public const string HapticPrefix = "haptic ";

    public static readonly UTF8Encoding Encoding = new(encoderShouldEmitUTF8Identifier: false);

    public static string PipeName { get; } = CreatePipeName();

    public static bool IsCommand(string? text) => text is Toggle or Open or Close or Quit;

    public static bool TrySend(string message, int timeoutMs = 1000)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
            pipe.Connect(timeoutMs);
            using var writer = new StreamWriter(pipe, Encoding);
            writer.WriteLine(message);
            writer.Flush();
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string CreatePipeName()
    {
        using var process = Process.GetCurrentProcess();
        return $"RadialKeys-{process.SessionId}";
    }
}

public static class HapticEvent
{
    public const string Open = "rk_open";
    public const string Close = "rk_close";
    public const string Hover = "rk_hover";
    public const string Type = "rk_type";
    public const string Erase = "rk_erase";
    public const string Page = "rk_page";
    public const string Send = "rk_send";
}

public static class FileLog
{
    private const long MaxBytes = 1_000_000;
    private static readonly Lock Gate = new();
    private static string? path;

    public static void Init(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        path = file;
    }

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string message, Exception? ex = null) => Write("ERROR", ex is null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        if (path is null)
            return;

        lock (Gate)
        {
            try
            {
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxBytes)
                    File.Move(path, path + ".1", overwrite: true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {message}{Environment.NewLine}");
            }
            catch (IOException)
            {
            }
        }
    }
}
