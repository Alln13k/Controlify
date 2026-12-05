using System.Diagnostics;
using Controlify.Agent.Platform;
using Controlify.Core.Hosting;

namespace Controlify.Agent.UI;

/// <summary>Technical status only. All functional controls belong to Mobile.</summary>
internal sealed class DashboardForm : Form
{
    private readonly AgentHost _host;
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(480, 0) };
    private readonly Label _update = new() { AutoSize = true, MaximumSize = new Size(450, 0) };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    public DashboardForm(AgentHost host)
    {
        _host = host;
        Text = "Controlify Agent"; ClientSize = new Size(520, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(12, 18, 32); ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10);
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(24), AutoScroll = true };
        Controls.Add(layout);
        layout.Controls.Add(new Label { Text = "Controlify Agent", AutoSize = true, Font = new Font("Segoe UI", 20, FontStyle.Bold), Margin = new Padding(0, 0, 0, 14) });
        layout.Controls.Add(_status);
        layout.Controls.Add(_update);
        AddButton(layout, "Vérifier et mettre à jour", async () => { if (TrayContext.Current is { } tray) await tray.Updater.CheckAsync(); });
        AddButton(layout, "Associer une tablette", () => TrayContext.Current?.ShowPairing());
        AddButton(layout, "Appareils et autorisations", () => TrayContext.Current?.ShowDevices());
        var startup = new CheckBox { Text = "Démarrer à l'ouverture de session", AutoSize = true, Checked = StartupShortcut.IsEnabled, Margin = new Padding(0, 12, 0, 10) };
        startup.CheckedChanged += (_, _) => { try { StartupShortcut.Set(startup.Checked); } catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); } };
        layout.Controls.Add(startup);
        AddButton(layout, "Ouvrir les journaux", () => Process.Start(new ProcessStartInfo("explorer.exe", Path.GetDirectoryName(_host.LogFile)!) { UseShellExecute = true }));
        AddButton(layout, "Quitter l'agent", () => TrayContext.Current?.ExitThread());
        layout.Controls.Add(new Label { Text = "Les contrôles du PC sont disponibles sur votre tablette.\nFermer cette fenêtre laisse l'agent actif dans la zone de notification.", AutoSize = true, Margin = new Padding(0, 14, 0, 0), ForeColor = Color.LightSlateGray });
        _timer.Tick += (_, _) => { RefreshStatus(); _update.Text = TrayContext.Current?.Updater.Status; };
        Shown += (_, _) => { RefreshStatus(); _timer.Start(); };
    }
    private void RefreshStatus() => _status.Text = $"Serveur local actif · port {_host.Server.Port}\n{_host.Runtime.Sessions.Active.Count} connexion(s) · version {_host.Runtime.Info.Version}\n{string.Join(", ", NetworkAddresses.GetLanIPv4())}";
    private static void AddButton(Control parent, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(240, 32), FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 8, 0, 0) };
        button.Click += (_, _) => action(); parent.Controls.Add(button);
    }
    protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }
}
