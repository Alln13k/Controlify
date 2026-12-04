using System.Net.Sockets;
using System.Runtime.Versioning;
using Controlify.Agent;
using Controlify.Agent.UI;

[assembly: SupportedOSPlatform("windows")]

namespace Controlify.Agent;

/// <summary>
/// Entry point. Command line:
///   (none)      start the agent (single instance)
///   --pair      open the pairing window (in the running instance, or start one)
///   --no-tray   run without tray icon (overrides settings.json)
///   --stop      ask the running instance to quit
/// </summary>
internal static class Program
{
    private const string InstanceMutex = @"Local\Controlify.Agent";
    private const string StopEvent = @"Local\Controlify.Agent.Stop";
    private const string PairEvent = @"Local\Controlify.Agent.Pair";

    [STAThread]
    private static int Main(string[] args)
    {
        var pair = args.Contains("--pair");
        if (args.Contains("--stop"))
        {
            return Signal(StopEvent) ? 0 : 1;
        }

        using var mutex = new Mutex(true, InstanceMutex, out var firstInstance);
        if (!firstInstance)
        {
            Signal(PairEvent); // Second launch = the user wants to pair: bring the pairing window up.
            return 0;
        }

        ApplicationConfiguration.Initialize();

        AgentHost host;
        try
        {
            host = AgentHost.StartAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is IOException or SocketException || ex.InnerException is SocketException)
        {
            MessageBox.Show(
                $"Controlify n'a pas pu démarrer : le port réseau est déjà utilisé.\n\n{ex.Message}\n\nModifiez \"port\" dans settings.json (%LOCALAPPDATA%\\Controlify).",
                "Controlify", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        var showTray = host.Runtime.Settings.ShowTrayIcon && !args.Contains("--no-tray");
        using var context = new TrayContext(host, showTray, pair);
        using var stop = new EventWaitHandle(false, EventResetMode.AutoReset, StopEvent);
        using var pairSignal = new EventWaitHandle(false, EventResetMode.AutoReset, PairEvent);
        using var quit = new ManualResetEvent(false);
        var watcher = new Thread(() =>
        {
            while (true)
            {
                var index = WaitHandle.WaitAny([stop, pairSignal, quit]);
                if (index == 0)
                {
                    context.Post(context.ExitThread);
                    return;
                }

                if (index == 2)
                {
                    return;
                }

                context.Post(context.ShowPairing);
            }
        }) { IsBackground = true, Name = "Controlify signals" };
        watcher.Start();

        Application.Run(context);

        quit.Set();
        host.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(5));
        return 0;
    }

    private static bool Signal(string name)
    {
        if (!EventWaitHandle.TryOpenExisting(name, out var handle))
        {
            return false;
        }

        using (handle)
        {
            return handle.Set();
        }
    }
}
