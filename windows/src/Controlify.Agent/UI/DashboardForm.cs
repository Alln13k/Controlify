using System.Diagnostics;
using Controlify.Core.Hosting;
using Controlify.Modules.Audio;
using Controlify.Modules.System;

namespace Controlify.Agent.UI;

/// <summary>Local control surface; collection runs off the UI thread.</summary>
internal sealed class DashboardForm : ControlifyWindow
{
    private readonly AgentHost _host;
    private readonly WindowsSystemMetricsProvider _metrics = new();
    private readonly WindowsAudioController _audio = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1500 };
    private readonly Label _content = new() { AutoSize = false, Dock = DockStyle.Fill, Padding = new Padding(34), Font = Theme.Body(12), ForeColor = Theme.Text };
    private string _page = "Accueil";
    private bool _refreshing;

    public DashboardForm(AgentHost host) : base(new Size(1000, 660))
    {
        _host = host;
        Text = "Controlify";
        MinimumSize = new Size(800, 540);
        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Theme.Surface };
        header.MouseDown += (_, e) => OnMouseDown(e);
        var title = new Label { Text = "Controlify", AutoSize = true, Location = new Point(126, 17), Font = Theme.Body(11, FontStyle.Bold) };
        header.Controls.Add(title);
        AddWindowButton(header, "×", Color.FromArgb(240, 98, 91), 18, Close);
        AddWindowButton(header, "−", Color.FromArgb(241, 190, 70), 48, () => WindowState = FormWindowState.Minimized);
        AddWindowButton(header, "+", Color.FromArgb(76, 195, 110), 78, () => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized);
        var sidebar = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 210, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14, 24, 14, 0), BackColor = Theme.Surface };
        foreach (var page in new[] { "Accueil", "Audio", "Monitoring PC", "Paramètres" })
        {
            var button = new Button { Text = page, Size = new Size(178, 46), FlatStyle = FlatStyle.Flat, ForeColor = Theme.Text, BackColor = Theme.Surface, Margin = new Padding(0, 0, 0, 12) };
            button.FlatAppearance.BorderSize = 0;
            button.Click += async (_, _) => { _page = page; await RefreshAsync(); };
            sidebar.Controls.Add(button);
        }
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 68, Padding = new Padding(224, 8, 0, 0), BackColor = Theme.Surface };
        AddAction(actions, "Associer", () => TrayContext.Current?.ShowPairing());
        AddAction(actions, "Appareils", () => TrayContext.Current?.ShowDevices());
        AddAction(actions, "Mixeur Windows", () => Process.Start(new ProcessStartInfo("ms-settings:apps-volume") { UseShellExecute = true }));
        Controls.Add(_content);
        Controls.Add(sidebar);
        Controls.Add(actions);
        Controls.Add(header);
        _timer.Tick += async (_, _) => await RefreshAsync();
        Shown += async (_, _) => { _timer.Start(); await RefreshAsync(); };
    }

    private static void AddWindowButton(Control parent, string text, Color color, int x, Action action)
    {
        var button = new Button { Text = text, Location = new Point(x, 15), Size = new Size(24, 24), BackColor = color, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private static void AddAction(Control parent, string title, Action action)
    {
        var button = new Button { Text = title, AutoSize = true, Height = 40, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 12, 0), ForeColor = Theme.Text };
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || IsDisposed) return;
        _refreshing = true;
        var page = _page;
        try
        {
            var text = await Task.Run(() =>
            {
                if (page == "Audio")
                {
                    var state = _audio.Snapshot();
                    var output = state["master"];
                    var input = state["microphone"];
                    return $"AUDIO\n\nSortie : {output?["name"]?.ToString() ?? "Indisponible"}\nVolume : {Percent(output?["volume"])}\n\nMicrophone : {input?["name"]?.ToString() ?? "Indisponible"}\n\nLe mixeur tactile est disponible sur la tablette.\nUtilisez « Mixeur Windows » pour modifier le son sur ce PC.";
                }
                if (page == "Paramètres")
                    return $"PARAMÈTRES\n\nVersion : {_host.Runtime.Info.Version}\nPort local : {_host.Server.Port}\n\nFermer cette fenêtre conserve l’agent dans la zone de notification.\nPour arrêter le serveur : clic droit sur son icône → Quitter Controlify.\n\nLe menu de notification permet de configurer le démarrage Windows.";
                var cpu = _metrics.SampleCpuPercent();
                var memory = _metrics.SampleMemory();
                return $"{page.ToUpperInvariant()}\n\n{_host.Runtime.Info.Name}\n{_metrics.OsName}\n\nCPU : {(cpu is { } c ? $"{c:F1} %" : "Indisponible")}\n{_metrics.CpuName}\n\nRAM : {(memory is { } m ? $"{m.UsedBytes / 1073741824.0:F1} / {m.TotalBytes / 1073741824.0:F1} Go" : "Indisponible")}\n\nTablettes connectées : {_host.Runtime.Sessions.Active.Count}\nRéseau : {string.Join(", ", NetworkAddresses.GetLanIPv4())}\n\nGPU et températures : indisponibles";
            });
            if (!IsDisposed && page == _page) _content.Text = text;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException)
        { if (!IsDisposed) _content.Text = "Informations indisponibles : " + ex.Message; }
        finally { _refreshing = false; }
    }

    private static string Percent(System.Text.Json.Nodes.JsonNode? value) => value is null ? "Indisponible" : $"{(double)value * 100:F0} %";

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Stop(); _timer.Dispose(); }
        base.Dispose(disposing);
    }
}
