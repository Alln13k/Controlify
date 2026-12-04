namespace Controlify.Protocol;

/// <summary>Constants of the Controlify wire protocol. See protocol/PROTOCOL.md.</summary>
public static class ProtocolConstants
{
    public const int Version = 1;
    public const int DefaultPort = 47821;
    public const string WebSocketPath = "/ws";
    public const int MaxFrameBytes = 1024 * 1024;
    public const string ServiceType = "_controlify._tcp";
    public const string UriScheme = "controlify";
    public static readonly TimeSpan AuthTimeout = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(15);
}

public static class Methods
{
    public const string Ping = "agent.ping";
    public const string Capabilities = "agent.capabilities";
    public const string PairComplete = "pair.complete";
    public const string AuthDevice = "auth.device";
    public const string Subscribe = "sub";
    public const string Unsubscribe = "unsub";
}

public static class ErrorCodes
{
    public const string BadRequest = "bad_request";
    public const string UnknownMethod = "unknown_method";
    public const string Unauthorized = "unauthorized";
    public const string UnknownTopic = "unknown_topic";
    public const string Internal = "internal";
    public const string Unavailable = "unavailable";
    public const string PairingClosed = "pairing_closed";
    public const string InvalidSecret = "invalid_secret";
    public const string TooManyAttempts = "too_many_attempts";
    public const string UnknownDevice = "unknown_device";
    public const string InvalidSignature = "invalid_signature";
}

public static class CloseCodes
{
    public const int Unauthorized = 4401;
    public const int Revoked = 4403;
    public const int Replaced = 4409;
    public const int GoingAway = 1001;
}
