using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Potfilo.Tcp;

public sealed class TcpGameServer(IConfiguration config, ILogger<TcpGameServer> logger) : BackgroundService
{
    private const int MaxPayloadBytes = 4096;
    private static readonly byte[] Pong = "pong"u8.ToArray();
    private static readonly byte[] UnknownCommand = "unknownCommand"u8.ToArray();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var listener = new TcpListener(IPAddress.Loopback, config.GetValue("GameTcp:Port", 18081));
        listener.Start();
        logger.LogInformation("TCP listening on {Endpoint}", listener.LocalEndpoint);
        var connections = new HashSet<Task>();
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(stoppingToken);
                connections.RemoveWhere(task => task.IsCompletedSuccessfully);
                connections.Add(ProcessClientAsync(client, stoppingToken));
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Stop();
            await Task.WhenAll(connections);
        }
    }

    private async Task ProcessClientAsync(TcpClient client, CancellationToken cancellation)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var header = new byte[4];
                while (!cancellation.IsCancellationRequested)
                {
                    await stream.ReadExactlyAsync(header, cancellation);
                    var length = BinaryPrimitives.ReadInt32BigEndian(header);
                    if (length is < 1 or > MaxPayloadBytes)
                        return;

                    var payload = new byte[length];
                    await stream.ReadExactlyAsync(payload, cancellation);
                    var result = payload.AsSpan().SequenceEqual("ping"u8) ? Pong : UnknownCommand;
                    BinaryPrimitives.WriteInt32BigEndian(header, result.Length);
                    await stream.WriteAsync(header, cancellation);
                    await stream.WriteAsync(result, cancellation);
                }
            }
            catch (EndOfStreamException)
            {
                // The peer disconnected, possibly while sending a frame.
            }
            catch (IOException error)
            {
                logger.LogDebug(error, "TCP peer disconnected");
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }
        }
    }
}
