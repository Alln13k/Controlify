using System.Runtime.Versioning;
using Controlify.Agent.Platform;
using Controlify.Core.Hosting;
using Controlify.Core.Pairing;
using Controlify.Modules.System;
using Controlify.Modules.Audio;
using Controlify.Protocol;
using Controlify.Server;
using Microsoft.Extensions.Logging;

namespace Controlify.Agent;

/// <summary>Owns the agent runtime, the WebSocket server and discovery. UI-independent.</summary>
[SupportedOSPlatform("windows")]
internal sealed class AgentHost : IAsyncDisposable
{
    private readonly FileLoggerProvider _logProvider;
    private MdnsAdvertiser? _mdns;

    private AgentHost(AgentRuntime runtime, AgentServer server, ILoggerFactory loggerFactory, FileLoggerProvider logProvider)
    {
        Runtime = runtime;
        Server = server;
        LoggerFactory = loggerFactory;
        _logProvider = logProvider;
    }

    public AgentRuntime Runtime { get; }

    public AgentServer Server { get; }

    public ILoggerFactory LoggerFactory { get; }

    public string LogFile => _logProvider.FilePath;

    public static async Task<AgentHost> StartAsync()
    {
        var paths = new AgentPaths(AgentPaths.DefaultDataDirectory());
        var logProvider = new FileLoggerProvider(paths.LogsDirectory, LogLevel.Information);
        var loggerFactory = Microsoft.Extensions.Logging.LoggerFactory.Create(b => b
            .AddProvider(logProvider)
            .SetMinimumLevel(LogLevel.Information)
            .AddFilter("Microsoft", LogLevel.Warning));

        var runtime = AgentRuntime.Create(new AgentRuntimeOptions
        {
            Paths = paths,
            Modules = [new SystemModule(new WindowsSystemMetricsProvider()), new AudioModule(new WindowsAudioController()), new Platform.RemoteControlsModule()],
            Protector = new DpapiSecretProtector(),
            LoggerFactory = loggerFactory,
            Version = typeof(AgentHost).Assembly.GetName().Version?.ToString(3) ?? "0.1.0",
            OsDescription = new WindowsSystemMetricsProvider().OsName,
        });

        try
        {
            var server = await AgentServer.StartAsync(runtime, runtime.Settings.Port);
            var host = new AgentHost(runtime, server, loggerFactory, logProvider);
            if (runtime.Settings.EnableDiscovery)
            {
                host._mdns = new MdnsAdvertiser(loggerFactory.CreateLogger<MdnsAdvertiser>());
                host._mdns.Start(runtime.Info.Name, runtime.Info.Id, runtime.Certificate.Fingerprint, server.Port, NetworkAddresses.GetLanIPv4() is [var first, ..] ? first : null);
            }

            return host;
        }
        catch
        {
            await runtime.DisposeAsync();
            loggerFactory.Dispose();
            throw;
        }
    }

    /// <summary>Opens a pairing window and returns what the pairing screen must display.</summary>
    public (PairingWindow Window, string Uri) OpenPairing()
    {
        var window = Runtime.Pairing.Open();
        var uri = Runtime.CreatePairingUri(window, NetworkAddresses.GetLanIPv4(), Server.Port).ToString();
        return (window, uri);
    }

    public string ShortFingerprint => Fingerprints.ShortForm(Runtime.Certificate.Fingerprint);

    public async ValueTask DisposeAsync()
    {
        _mdns?.Dispose();
        await Runtime.DisposeAsync();
        await Server.DisposeAsync();
        LoggerFactory.Dispose();
    }
}
