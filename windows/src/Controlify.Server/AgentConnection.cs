using System.Buffers;
using System.Net.WebSockets;
using System.Text;
using Controlify.Core.Hosting;
using Controlify.Core.Sessions;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;

namespace Controlify.Server;

/// <summary>Runs one WebSocket connection: hello, auth watchdog, read loop and single writer loop.</summary>
internal sealed class AgentConnection : ISessionTransport, IDisposable
{
    private const int MaxConcurrentRequests = 8;

    private readonly AgentRuntime _runtime;
    private readonly WebSocket _socket;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _concurrency = new(MaxConcurrentRequests);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Lock _gate = new();
    private Session? _session;
    private (int Code, string Reason)? _close;

    public AgentConnection(AgentRuntime runtime, WebSocket socket, string remoteAddress, ILogger<AgentConnection> logger)
    {
        _runtime = runtime;
        _socket = socket;
        RemoteAddress = remoteAddress;
        _logger = logger;
    }

    public string RemoteAddress { get; }

    public Task CloseAsync(int closeCode, string reason)
    {
        lock (_gate)
        {
            _close ??= (closeCode, reason);
        }

        _session?.CompleteOutgoing();
        // If the client never acknowledges the close, cancelling the receive aborts the socket.
        try
        {
            _lifetime.CancelAfter(TimeSpan.FromSeconds(5));
        }
        catch (ObjectDisposedException)
        {
        }

        return Task.CompletedTask;
    }

    public async Task RunAsync(CancellationToken aborted)
    {
        var session = new Session(this, Session.NewNonce());
        _session = session;
        session.Send(Envelope.Hello(_runtime.Info, session.Nonce));

        using var registration = aborted.Register(_lifetime.Cancel);
        var cts = _lifetime;
        var writer = WriteLoopAsync(session, cts.Token);
        _ = AuthWatchdogAsync(session, cts.Token);
        try
        {
            await ReadLoopAsync(session, cts.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            _logger.LogDebug("Connection from {Remote} ended: {Reason}", RemoteAddress, ex.Message);
        }
        finally
        {
            session.CompleteOutgoing();
            _runtime.Topics.RemoveSession(session);
            _runtime.Sessions.Unregister(session);
            try
            {
                await writer.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or TimeoutException)
            {
                // The socket is going away anyway.
            }

            await cts.CancelAsync();
        }
    }

    private async Task AuthWatchdogAsync(Session session, CancellationToken ct)
    {
        try
        {
            await Task.Delay(ProtocolConstants.AuthTimeout, _runtime.Time, ct);
            if (!session.IsAuthenticated)
            {
                _logger.LogInformation("Closing unauthenticated connection from {Remote}.", RemoteAddress);
                await CloseAsync(CloseCodes.Unauthorized, "Authentication timeout.");
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task ReadLoopAsync(Session session, CancellationToken ct)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            using var message = new MemoryStream();
            while (_socket.State == WebSocketState.Open)
            {
                var result = await _socket.ReceiveAsync(buffer, ct);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await CloseAsync((int?)result.CloseStatus ?? (int)WebSocketCloseStatus.NormalClosure, "Bye.");
                    return;
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    await CloseAsync((int)WebSocketCloseStatus.InvalidMessageType, "Text frames only.");
                    return;
                }

                message.Write(buffer, 0, result.Count);
                if (message.Length > ProtocolConstants.MaxFrameBytes)
                {
                    await CloseAsync((int)WebSocketCloseStatus.MessageTooBig, "Frame too large.");
                    return;
                }

                if (!result.EndOfMessage)
                {
                    continue;
                }

                var json = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                message.SetLength(0);
                await HandleFrameAsync(session, json, ct);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task HandleFrameAsync(Session session, string json, CancellationToken ct)
    {
        if (!Request.TryParse(json, out var request, out var error))
        {
            session.Send(Envelope.Error(string.Empty, ErrorCodes.BadRequest, error!));
            return;
        }

        if (!session.IsAuthenticated)
        {
            // Pre-auth traffic is handled strictly in order.
            session.Send(await _runtime.Dispatcher.DispatchAsync(session, request!, ct));
            return;
        }

        await _concurrency.WaitAsync(ct);
        _ = Task.Run(async () =>
        {
            try
            {
                session.Send(await _runtime.Dispatcher.DispatchAsync(session, request!, ct));
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _concurrency.Release();
            }
        }, CancellationToken.None);
    }

    private async Task WriteLoopAsync(Session session, CancellationToken ct)
    {
        await foreach (var frame in session.Outgoing.ReadAllAsync(ct))
        {
            session.Dequeued(frame);
            if (_socket.State != WebSocketState.Open)
            {
                continue;
            }

            await _socket.SendAsync(Encoding.UTF8.GetBytes(frame.Json), WebSocketMessageType.Text, true, ct);
        }

        (int Code, string Reason)? close;
        lock (_gate)
        {
            close = _close;
        }

        if (close is { } c && _socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            await _socket.CloseOutputAsync((WebSocketCloseStatus)c.Code, c.Reason, ct);
        }
    }

    public void Dispose()
    {
        _lifetime.Dispose();
        _concurrency.Dispose();
    }
}
