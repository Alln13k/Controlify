using System.Globalization;
using System.Text.Json.Nodes;
using Controlify.Core.Devices;
using Controlify.Core.Modules;
using Controlify.Core.Pairing;
using Controlify.Core.Security;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;

namespace Controlify.Core.Sessions;

/// <summary>Routes requests: authentication and pairing first, then core and module methods.</summary>
public sealed class RequestDispatcher
{
    private const int MaxFailedAuthPerSession = 5;

    private readonly AgentInfo _agent;
    private readonly string _fingerprint;
    private readonly DeviceRegistry _devices;
    private readonly PairingService _pairing;
    private readonly ModuleRegistry _modules;
    private readonly TopicHub _topics;
    private readonly SessionManager _sessions;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;

    public RequestDispatcher(
        AgentInfo agent,
        string fingerprint,
        DeviceRegistry devices,
        PairingService pairing,
        ModuleRegistry modules,
        TopicHub topics,
        SessionManager sessions,
        TimeProvider time,
        ILogger<RequestDispatcher> logger)
    {
        _agent = agent;
        _fingerprint = fingerprint;
        _devices = devices;
        _pairing = pairing;
        _modules = modules;
        _topics = topics;
        _sessions = sessions;
        _time = time;
        _logger = logger;
    }

    /// <summary>Handles a request and returns the <c>res</c> envelope to send back.</summary>
    public async Task<JsonObject> DispatchAsync(Session session, Request request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            var result = await HandleAsync(session, request, ct).ConfigureAwait(false);
            return Envelope.Result(request.Id, result);
        }
        catch (ProtocolException ex)
        {
            if (ex.Code is ErrorCodes.InvalidSignature or ErrorCodes.UnknownDevice or ErrorCodes.InvalidSecret
                && session.RegisterFailedAuth() >= MaxFailedAuthPerSession)
            {
                _ = session.CloseAsync(CloseCodes.Unauthorized, "Too many failed attempts.");
            }

            return Envelope.Error(request.Id, ex.Code, ex.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // Unexpected module failures are reported, not propagated.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _logger.LogError(ex, "Method {Method} failed.", request.Method);
            return Envelope.Error(request.Id, ErrorCodes.Internal, "Internal error.");
        }
    }

    private async ValueTask<JsonNode?> HandleAsync(Session session, Request request, CancellationToken ct)
    {
        switch (request.Method)
        {
            case Methods.Ping:
                return new JsonObject { ["time"] = _time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture) };
            case Methods.PairComplete:
                EnsureUnauthenticated(session);
                return Pair(session, request.Params);
            case Methods.AuthDevice:
                EnsureUnauthenticated(session);
                return Authenticate(session, request.Params);
        }

        if (!session.IsAuthenticated)
        {
            throw new ProtocolException(ErrorCodes.Unauthorized, "Authenticate first.");
        }

        switch (request.Method)
        {
            case Methods.Capabilities:
                return _modules.DescribeCapabilities();
            case Methods.Subscribe:
            {
                var topic = request.Params.RequireString("topic", 128);
                var interval = _topics.Subscribe(session, topic, request.Params.OptionalInt("intervalMs"));
                return new JsonObject { ["topic"] = topic, ["intervalMs"] = interval };
            }

            case Methods.Unsubscribe:
                _topics.Unsubscribe(session, request.Params.RequireString("topic", 128));
                return new JsonObject();
        }

        var handler = _modules.FindMethod(request.Method)
            ?? throw new ProtocolException(ErrorCodes.UnknownMethod, $"Unknown method '{request.Method}'.");
        return await handler(new MethodContext(session, request.Params), ct).ConfigureAwait(false);
    }

    private static void EnsureUnauthenticated(Session session)
    {
        if (session.IsAuthenticated)
        {
            throw new ProtocolException(ErrorCodes.BadRequest, "Session already authenticated.");
        }
    }

    private JsonObject Pair(Session session, JsonObject p)
    {
        var secret = p.RequireString("secret", 128);
        var deviceId = RequireDeviceId(p);
        var deviceName = p.RequireString("deviceName", 64).Trim();
        var platform = p.RequireString("platform", 32);
        var publicKey = p.RequireString("publicKey", 512);
        var signature = p.RequireString("sig", 256);

        if (!DeviceSignatures.IsValidPublicKey(publicKey))
        {
            throw new ProtocolException(ErrorCodes.BadRequest, "Public key must be an ECDSA P-256 SubjectPublicKeyInfo.");
        }

        var payload = SignedPayloads.Pair(session.Nonce, _agent.Id, deviceId, _fingerprint, secret);
        if (!DeviceSignatures.Verify(publicKey, payload, signature))
        {
            throw new ProtocolException(ErrorCodes.InvalidSignature, "Signature does not match.");
        }

        switch (_pairing.Consume(secret))
        {
            case PairingCheck.Closed:
                throw new ProtocolException(ErrorCodes.PairingClosed, "Pairing is not open on this PC.");
            case PairingCheck.Invalid:
                throw new ProtocolException(ErrorCodes.InvalidSecret, "Wrong pairing code.");
            case PairingCheck.TooManyAttempts:
                throw new ProtocolException(ErrorCodes.TooManyAttempts, "Too many attempts. Start pairing again on the PC.");
        }

        var device = _devices.Add(deviceId, deviceName, platform, publicKey);
        _logger.LogInformation("Paired new device {DeviceName} ({DeviceId}) from {Remote}.", device.Name, device.Id, session.Transport.RemoteAddress);
        var result = Establish(session, device);
        _pairing.NotifyPaired(device.Name);
        return result;
    }

    private JsonObject Authenticate(Session session, JsonObject p)
    {
        var deviceId = RequireDeviceId(p);
        var signature = p.RequireString("sig", 256);
        var device = _devices.Find(deviceId)
            ?? throw new ProtocolException(ErrorCodes.UnknownDevice, "This device is not paired with this PC.");

        var payload = SignedPayloads.Auth(session.Nonce, _agent.Id, deviceId, _fingerprint);
        if (!DeviceSignatures.Verify(device.PublicKey, payload, signature))
        {
            throw new ProtocolException(ErrorCodes.InvalidSignature, "Signature does not match.");
        }

        return Establish(session, device);
    }

    private JsonObject Establish(Session session, PairedDevice device)
    {
        if (session.IsAuthenticated && session.Device!.Id != device.Id)
        {
            throw new ProtocolException(ErrorCodes.BadRequest, "Session already authenticated.");
        }

        session.Device = device;
        _sessions.Register(session);
        _devices.MarkSeen(device.Id);
        return session.DescribeSession(_modules.DescribeCapabilities());
    }

    private static string RequireDeviceId(JsonObject p)
    {
        var id = p.RequireString("deviceId", 64);
        return Guid.TryParse(id, out var guid) ? guid.ToString() : throw new ProtocolException(ErrorCodes.BadRequest, "deviceId must be a UUID.");
    }
}
