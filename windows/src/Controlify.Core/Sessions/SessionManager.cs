using System.Collections.Concurrent;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;

namespace Controlify.Core.Sessions;

/// <summary>Tracks authenticated sessions: one live session per device.</summary>
public sealed class SessionManager
{
    private readonly ConcurrentDictionary<string, Session> _byDevice = new(StringComparer.Ordinal);
    private readonly ILogger _logger;

    public SessionManager(ILogger<SessionManager> logger) => _logger = logger;

    public event EventHandler? Changed;

    public IReadOnlyCollection<Session> Active => _byDevice.Values.ToList();

    public bool IsConnected(string deviceId) => _byDevice.ContainsKey(deviceId);

    internal void Register(Session session)
    {
        var deviceId = session.Device!.Id;
        Session? previous = null;
        _byDevice.AddOrUpdate(deviceId, session, (_, old) =>
        {
            previous = old;
            return session;
        });

        if (previous is not null && !ReferenceEquals(previous, session))
        {
            _logger.LogInformation("Device {DeviceId} reconnected; closing its previous session.", deviceId);
            _ = previous.CloseAsync(CloseCodes.Replaced, "Replaced by a newer session.");
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Unregister(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.Device is { } device && _byDevice.TryRemove(new KeyValuePair<string, Session>(device.Id, session)))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public Task CloseDeviceAsync(string deviceId, int code, string reason) =>
        _byDevice.TryGetValue(deviceId, out var session) ? session.CloseAsync(code, reason) : Task.CompletedTask;

    public Task CloseAllAsync(int code, string reason) =>
        Task.WhenAll(_byDevice.Values.Select(s => s.CloseAsync(code, reason)));
}
