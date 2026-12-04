using System.IO;
using System.IO.Pipes;
using System.Threading.Channels;
using RadialKeys.Core;

namespace RadialKeys.App;

internal sealed class PipeServer(string name, Action<string> onCommand) : IDisposable
{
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
        while (!cts.IsCancellationRequested)
        {
            var server = new NamedPipeServerStream(
                name,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await server.WaitForConnectionAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync();
                return;
            }
            catch (IOException ex)
            {
                FileLog.Error("Pipe connection failed", ex);
                await server.DisposeAsync();
                continue;
            }

            _ = Task.Run(() => ServeAsync(server));
        }
    }

    private async Task ServeAsync(NamedPipeServerStream pipe)
    {
        var outbox = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        lock (gate)
            clients.Add(outbox);
        var pump = PumpAsync(pipe, outbox.Reader);

        try
        {
            using var reader = new StreamReader(pipe, Protocol.Encoding, false, 1024, leaveOpen: true);
            while (await reader.ReadLineAsync(cts.Token) is { } line)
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
