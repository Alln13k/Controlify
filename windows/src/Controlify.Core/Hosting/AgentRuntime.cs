using Controlify.Core.Devices;
using Controlify.Core.Modules;
using Controlify.Core.Pairing;
using Controlify.Core.Security;
using Controlify.Core.Sessions;
using Controlify.Protocol;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Controlify.Core.Hosting;

public sealed class AgentRuntimeOptions
{
    public required AgentPaths Paths { get; init; }

    public required IReadOnlyList<IAgentModule> Modules { get; init; }

    public ISecretProtector Protector { get; init; } = new PlainSecretProtector();

    public TimeProvider Time { get; init; } = TimeProvider.System;

    public ILoggerFactory LoggerFactory { get; init; } = NullLoggerFactory.Instance;

    public string Version { get; init; } = "0.0.0";

    public string OsDescription { get; init; } = System.Runtime.InteropServices.RuntimeInformation.OSDescription;

    /// <summary>When set, used instead of <c>settings.json</c> (tests, dev host).</summary>
    public AgentSettings? Settings { get; init; }
}

/// <summary>Composition root of the agent core, independent of transport and UI.</summary>
public sealed class AgentRuntime : IAsyncDisposable
{
    private AgentRuntime(AgentRuntimeOptions options)
    {
        Paths = options.Paths;
        Time = options.Time;
        LoggerFactory = options.LoggerFactory;
        Settings = options.Settings ?? AgentSettingsStore.Load(Paths);
        Identity = AgentIdentity.LoadOrCreate(Paths, Time);
        Certificate = AgentCertificate.LoadOrCreate(Paths, Identity.Id, options.Protector, Time);
        var name = string.IsNullOrWhiteSpace(Settings.DisplayName) ? Environment.MachineName : Settings.DisplayName.Trim();
        Info = new AgentInfo(Identity.Id, name, options.Version, options.OsDescription);

        Devices = new DeviceRegistry(Paths, Time);
        Pairing = new PairingService(Time);
        Modules = new ModuleRegistry(options.Modules);
        Topics = new TopicHub(Modules, LoggerFactory.CreateLogger<TopicHub>(), Time);
        Sessions = new SessionManager(LoggerFactory.CreateLogger<SessionManager>());
        Dispatcher = new RequestDispatcher(Info, Certificate.Fingerprint, Devices, Pairing, Modules, Topics, Sessions, Time, LoggerFactory.CreateLogger<RequestDispatcher>());

        Devices.Revoked += (_, deviceId) => _ = Sessions.CloseDeviceAsync(deviceId, CloseCodes.Revoked, "Device revoked.");
    }

    public AgentPaths Paths { get; }
    public AgentSettings Settings { get; }
    public AgentIdentity Identity { get; }
    public AgentCertificate Certificate { get; }
    public AgentInfo Info { get; }
    public DeviceRegistry Devices { get; }
    public PairingService Pairing { get; }
    public ModuleRegistry Modules { get; }
    public TopicHub Topics { get; }
    public SessionManager Sessions { get; }
    public RequestDispatcher Dispatcher { get; }
    public TimeProvider Time { get; }
    public ILoggerFactory LoggerFactory { get; }

    public static AgentRuntime Create(AgentRuntimeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new AgentRuntime(options);
    }

    /// <summary>The QR payload for an open pairing window.</summary>
    public PairingUri CreatePairingUri(PairingWindow window, IReadOnlyList<string> hosts, int port)
    {
        ArgumentNullException.ThrowIfNull(window);
        return new PairingUri(Info.Id, Info.Name, hosts, port, Certificate.Fingerprint, window.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await Sessions.CloseAllAsync(CloseCodes.GoingAway, "Agent shutting down.").ConfigureAwait(false);
        await Topics.DisposeAsync().ConfigureAwait(false);
        foreach (var module in Modules.Modules)
        {
            if (module is IAsyncDisposable disposable)
            {
                await disposable.DisposeAsync().ConfigureAwait(false);
            }
        }

        Certificate.Dispose();
    }
}
