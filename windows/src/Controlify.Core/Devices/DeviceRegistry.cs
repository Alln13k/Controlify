using Controlify.Core.Hosting;

namespace Controlify.Core.Devices;

public sealed record PairedDevice(
    string Id,
    string Name,
    string Platform,
    string PublicKey,
    DateTimeOffset PairedAt,
    DateTimeOffset? LastSeenAt);

/// <summary>Devices authorised to control this PC. Persisted in <c>devices.json</c>.</summary>
public sealed class DeviceRegistry
{
    private readonly Lock _gate = new();
    private readonly string _file;
    private readonly TimeProvider _time;
    private readonly Dictionary<string, PairedDevice> _devices;

    public DeviceRegistry(AgentPaths paths, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        _file = paths.DevicesFile;
        _time = time;
        var stored = JsonFile.Read<List<PairedDevice>>(_file) ?? [];
        _devices = stored.ToDictionary(d => d.Id, StringComparer.Ordinal);
    }

    /// <summary>Raised after a device was added, updated or removed.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when a device is revoked so its live sessions can be closed.</summary>
    public event EventHandler<string>? Revoked;

    public IReadOnlyList<PairedDevice> All
    {
        get
        {
            lock (_gate)
            {
                return _devices.Values.OrderBy(d => d.PairedAt).ToList();
            }
        }
    }

    public PairedDevice? Find(string deviceId)
    {
        lock (_gate)
        {
            return _devices.GetValueOrDefault(deviceId);
        }
    }

    /// <summary>Adds or re-pairs a device (a re-pair replaces the stored key).</summary>
    public PairedDevice Add(string id, string name, string platform, string publicKey)
    {
        var now = _time.GetUtcNow();
        var device = new PairedDevice(id, name, platform, publicKey, now, now);
        lock (_gate)
        {
            _devices[id] = device;
            Persist();
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return device;
    }

    public void MarkSeen(string deviceId)
    {
        lock (_gate)
        {
            if (!_devices.TryGetValue(deviceId, out var d))
            {
                return;
            }

            _devices[deviceId] = d with { LastSeenAt = _time.GetUtcNow() };
            Persist();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool Revoke(string deviceId)
    {
        lock (_gate)
        {
            if (!_devices.Remove(deviceId))
            {
                return false;
            }

            Persist();
        }

        Revoked?.Invoke(this, deviceId);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void Persist() => JsonFile.Write(_file, _devices.Values.ToList());
}
