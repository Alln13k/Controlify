using System.Text.Json.Nodes;
using System.Threading.Channels;
using Controlify.Core.Devices;
using Controlify.Protocol;

namespace Controlify.Core.Sessions;

public readonly record struct OutgoingFrame(string Json, bool IsEvent);

/// <summary>Transport-side operations a session needs (implemented by the WebSocket server).</summary>
public interface ISessionTransport
{
    string RemoteAddress { get; }

    /// <summary>Requests a graceful close after the queued frames are sent.</summary>
    Task CloseAsync(int closeCode, string reason);
}

/// <summary>One client connection. Outgoing frames go through a single queue (WebSocket sends are not concurrent).</summary>
public sealed class Session
{
    private const int MaxQueuedEvents = 64;

    private readonly Channel<OutgoingFrame> _outgoing = Channel.CreateUnbounded<OutgoingFrame>(new UnboundedChannelOptions { SingleReader = true });
    private int _queuedEvents;
    private int _failedAuthAttempts;

    public Session(ISessionTransport transport, string nonce)
    {
        Transport = transport;
        Nonce = nonce;
    }

    public string Id { get; } = Guid.NewGuid().ToString("N");

    public ISessionTransport Transport { get; }

    /// <summary>Random challenge sent in <c>hello</c>; signed by the device to authenticate.</summary>
    public string Nonce { get; }

    public PairedDevice? Device { get; internal set; }

    public bool IsAuthenticated => Device is not null;

    public ChannelReader<OutgoingFrame> Outgoing => _outgoing.Reader;

    public void Send(JsonNode envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        _outgoing.Writer.TryWrite(new OutgoingFrame(envelope.ToJsonString(), IsEvent: false));
    }

    /// <summary>Queues an event unless the client is too slow, in which case the sample is dropped.</summary>
    public bool TrySendEvent(JsonNode envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (Interlocked.Increment(ref _queuedEvents) > MaxQueuedEvents)
        {
            Interlocked.Decrement(ref _queuedEvents);
            return false;
        }

        if (!_outgoing.Writer.TryWrite(new OutgoingFrame(envelope.ToJsonString(), IsEvent: true)))
        {
            Interlocked.Decrement(ref _queuedEvents);
            return false;
        }

        return true;
    }

    /// <summary>Called by the transport after it dequeued a frame.</summary>
    public void Dequeued(OutgoingFrame frame)
    {
        if (frame.IsEvent)
        {
            Interlocked.Decrement(ref _queuedEvents);
        }
    }

    public void CompleteOutgoing() => _outgoing.Writer.TryComplete();

    internal int RegisterFailedAuth() => Interlocked.Increment(ref _failedAuthAttempts);

    /// <summary>Flushes queued frames, then closes the connection with <paramref name="code"/>.</summary>
    public Task CloseAsync(int code, string reason) => Transport.CloseAsync(code, reason);

    internal JsonObject DescribeSession(JsonObject capabilities) => new()
    {
        ["deviceId"] = Device!.Id,
        ["deviceName"] = Device.Name,
        ["capabilities"] = capabilities,
    };

    public static string NewNonce() => Base64Url.Encode(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
}
