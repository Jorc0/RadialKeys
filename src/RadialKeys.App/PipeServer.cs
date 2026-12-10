using System.IO;
using System.IO.Pipes;
using System.Threading.Channels;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed class PipeServer(string name, Action<string> onCommand) : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private readonly CancellationTokenSource cts = new();
    private readonly Lock gate = new();
    private readonly List<Channel<string>> clients = [];

    public void Start() => _ = Task.Run(AcceptLoopAsync);

    public void Broadcast(string line)
    {
        lock (gate)
        {
            foreach (var client in clients)
                client.Writer.TryWrite(line);
        }
    }

    public void Dispose()
    {
        cts.Cancel();
        cts.Dispose();
    }

    private async Task AcceptLoopAsync()
    {
        var token = cts.Token;
        while (!token.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = new NamedPipeServerStream(
                    name,
                    PipeDirection.InOut,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(token);
            }
            catch (OperationCanceledException)
            {
                if (server is not null)
                    await server.DisposeAsync();
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Without a pause, a pipe that cannot be created would spin here and fill the log.
                FileLog.Error("Pipe connection failed", ex);
                if (server is not null)
                    await server.DisposeAsync();
                try
                {
                    await Task.Delay(RetryDelay, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                continue;
            }

            _ = Task.Run(() => ServeAsync(server, token));
        }
    }

    private async Task ServeAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        var outbox = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        lock (gate)
            clients.Add(outbox);
        var pump = PumpAsync(pipe, outbox.Reader);

        try
        {
            using var reader = new StreamReader(pipe, Protocol.Encoding, false, 1024, leaveOpen: true);
            while (await reader.ReadLineAsync(token) is { } line)
                onCommand(line.Trim());
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
        {
        }
        finally
        {
            lock (gate)
                clients.Remove(outbox);
            outbox.Writer.TryComplete();
            await pump;
            await pipe.DisposeAsync();
        }
    }

    private static async Task PumpAsync(Stream pipe, ChannelReader<string> reader)
    {
        try
        {
            await foreach (var line in reader.ReadAllAsync())
            {
                await pipe.WriteAsync(Protocol.Encoding.GetBytes(line + "\n"));
                await pipe.FlushAsync();
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }
}
