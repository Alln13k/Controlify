// Headless agent for development and end-to-end tests on any OS.
// The real Windows agent (tray, DPAPI, mDNS) lives in src/Controlify.Agent.
using System.Net;
using System.Text.Json;
using Controlify.Core.Hosting;
using Controlify.Modules.System;
using Controlify.Protocol;
using Controlify.Server;
using Microsoft.Extensions.Logging;

var options = DevOptions.Parse(args);
using var loggerFactory = LoggerFactory.Create(b => b
    .AddSimpleConsole(o => { o.SingleLine = true; o.TimestampFormat = "HH:mm:ss "; })
    .SetMinimumLevel(LogLevel.Information)
    .AddFilter("Microsoft", LogLevel.Warning));

await using var runtime = AgentRuntime.Create(new AgentRuntimeOptions
{
    Paths = new AgentPaths(Path.GetFullPath(options.DataDirectory)),
    Modules = [new SystemModule(SystemMetricsProviders.ForCurrentPlatform())],
    LoggerFactory = loggerFactory,
    Version = "0.1.0-dev",
    Settings = new AgentSettings { Port = options.Port, DisplayName = options.Name },
});
await using var server = await AgentServer.StartAsync(runtime, options.Port, options.Bind);
var hosts = options.Hosts ?? NetworkAddresses.GetLanIPv4();

void OpenPairing()
{
    var window = runtime.Pairing.Open(TimeSpan.FromSeconds(options.PairSeconds));
    var uri = runtime.CreatePairingUri(window, hosts, server.Port).ToString();
    Console.WriteLine($"PAIRING uri={uri}");
    Console.WriteLine($"PAIRING code={window.Code} fingerprint={Fingerprints.ShortForm(runtime.Certificate.Fingerprint)}");
    if (options.PairingFile is { } file)
    {
        File.WriteAllText(file, JsonSerializer.Serialize(new { uri, code = window.Code, fingerprint = runtime.Certificate.Fingerprint }));
    }
}

runtime.Pairing.DevicePaired += (_, name) => Console.WriteLine($"PAIRED {name}");
Console.WriteLine($"READY port={server.Port} id={runtime.Info.Id} fingerprint={runtime.Certificate.Fingerprint}");
if (options.Pair)
{
    OpenPairing();
}

using var stop = new CancellationTokenSource();
using var sigterm = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGTERM, ctx => { ctx.Cancel = true; stop.Cancel(); });
using var sigint = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGINT, ctx => { ctx.Cancel = true; stop.Cancel(); });
_ = Task.Run(() =>
{
    while (Console.ReadLine() is { } line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        switch (parts.FirstOrDefault())
        {
            case "pair": OpenPairing(); break;
            case "devices":
                foreach (var d in runtime.Devices.All)
                {
                    Console.WriteLine($"{d.Id}  {d.Name}  {d.Platform}  connected={runtime.Sessions.IsConnected(d.Id)}");
                }

                break;
            case "revoke" when parts.Length == 2: Console.WriteLine(runtime.Devices.Revoke(parts[1]) ? "revoked" : "unknown"); break;
            case "quit": stop.Cancel(); return;
            default: Console.WriteLine("commands: pair | devices | revoke <id> | quit"); break;
        }
    }
});

try
{
    await Task.Delay(Timeout.Infinite, stop.Token);
}
catch (OperationCanceledException)
{
}

internal sealed record DevOptions(string DataDirectory, int Port, IPAddress? Bind, IReadOnlyList<string>? Hosts, bool Pair, int PairSeconds, string? PairingFile, string? Name)
{
    public static DevOptions Parse(string[] args)
    {
        string Value(string name, string fallback)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        var hosts = Value("--host", string.Empty);
        var bind = Value("--bind", string.Empty);
        var pairingFile = Value("--pairing-file", string.Empty);
        var name = Value("--name", string.Empty);
        return new DevOptions(
            Value("--data", ".devagent"),
            int.Parse(Value("--port", ProtocolConstants.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture),
            bind.Length > 0 ? IPAddress.Parse(bind) : null,
            hosts.Length > 0 ? hosts.Split(',') : null,
            args.Contains("--pair"),
            int.Parse(Value("--pair-seconds", "120"), System.Globalization.CultureInfo.InvariantCulture),
            pairingFile.Length > 0 ? pairingFile : null,
            name.Length > 0 ? name : null);
    }
}
