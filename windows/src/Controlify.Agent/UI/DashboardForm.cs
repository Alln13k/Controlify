using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Controlify.Core.Hosting;
using Controlify.Agent.Platform;
using Controlify.Modules.Audio;
using Controlify.Modules.System;

namespace Controlify.Agent.UI;

internal sealed class DashboardForm : ControlifyWindow
{
    private readonly AgentHost _host;
    private readonly WindowsSystemMetricsProvider _metrics = new();
    private readonly WindowsAudioController _audio = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private readonly Panel _workspace = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly Label _title = new() { Dock = DockStyle.Top, Height = 50, Font = Theme.Display(25, FontStyle.Regular), Padding = new Padding(28, 8, 0, 0) };
    private readonly Label _subtitle = new() { Dock = DockStyle.Top, Height = 36, ForeColor = Theme.TextSecondary, Padding = new Padding(30, 0, 0, 0) };
    private readonly Label _status = new() { Dock = DockStyle.Right, Width = 260, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 28, 0), ForeColor = Theme.Success };
    private readonly Label _notice = new() { Dock = DockStyle.Bottom, Height = 32, ForeColor = Theme.TextSecondary, Padding = new Padding(28, 0, 0, 0) };
    private readonly SystemCanvas _system = new();
    private readonly FlowLayoutPanel _mixer = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(28), BackColor = Theme.Background };
    private readonly Dictionary<string, AudioFader> _faders = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PillButton> _nav = new(StringComparer.Ordinal);
    private readonly List<string> _activity = [];
    private int _connected = -1;
    private string _page = "Accueil";
    private bool _refreshing;
    private bool _applying;

    public DashboardForm(AgentHost host) : base(new Size(1180, 820))
    {
        _host = host;
        Text = "Controlify"; MinimumSize = new Size(960, 720); Font = Theme.Body(10);
        var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.BackgroundTop };
        top.MouseDown += (_, e) => OnMouseDown(e); top.DoubleClick += (_, _) => ToggleMaximized();
        AddDot(top, Color.FromArgb(240, 98, 91), 24, "Fermer", Close);
        AddDot(top, Color.FromArgb(241, 190, 70), 54, "Réduire", () => WindowState = FormWindowState.Minimized);
        AddDot(top, Color.FromArgb(76, 195, 110), 84, "Agrandir ou restaurer", ToggleMaximized);
        top.Controls.Add(new Label { Text = "◈  CONTROLIFY", Font = Theme.Body(11, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Location = new Point(152, 22) });
        top.Controls.Add(_status);
        var sidebar = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 212, Padding = new Padding(16, 25, 16, 12), FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.BackgroundTop };
        AddGroup(sidebar, "PRINCIPAL");
        foreach (var (name, icon) in new[] { ("Accueil", "⌂"), ("Audio", "≋"), ("Stream Deck", "▦"), ("Monitoring", "⌁"), ("Média", "▷") }) AddNav(sidebar, name, icon);
        AddGroup(sidebar, "OUTILS"); AddNav(sidebar, "AI Monitor", "✧"); AddNav(sidebar, "Nettoyage", "◫");
        AddGroup(sidebar, "APPLICATION"); AddNav(sidebar, "Paramètres", "⚙");
        var content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        content.Controls.Add(_workspace); content.Controls.Add(_notice); content.Controls.Add(_subtitle); content.Controls.Add(_title);
        Controls.Add(content); Controls.Add(sidebar); Controls.Add(top);
        _timer.Tick += async (_, _) => await RefreshAsync();
        Shown += async (_, _) => { Navigate("Accueil"); _timer.Start(); await RefreshAsync(); };
    }
    private void ToggleMaximized()
    {
        MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
    }
    private static void AddDot(Control parent, Color color, int x, string label, Action action)
    {
        var button = new WindowDot(color) { Location = new Point(x, 21), AccessibleName = label };
        button.Click += (_, _) => action(); parent.Controls.Add(button);
    }
    private static void AddGroup(Control parent, string text) => parent.Controls.Add(new Label { Text = text, ForeColor = Theme.TextSecondary, Font = Theme.Body(8, FontStyle.Bold), Size = new Size(180, 34), Padding = new Padding(12, 14, 0, 0) });
    private void AddNav(Control parent, string name, string icon)
    {
        var button = new PillButton($"{icon}    {name}") { Size = new Size(180, 42), Margin = new Padding(0, 3, 0, 3), AccessibleName = name };
        button.Click += (_, _) => Navigate(name); _nav.Add(name, button); parent.Controls.Add(button);
    }
    private void Navigate(string page)
    {
        _page = page; _title.Text = page == "Accueil" ? _host.Runtime.Info.Name : page;
        _subtitle.Text = page switch { "Accueil" => "Votre ordinateur. Tout simplement.", "Audio" => "Un mixeur, toutes vos applications.", "Monitoring" => "Les ressources de votre PC, en direct.", "Paramètres" => "Votre espace, vos préférences.", _ => "Ce module n’est pas encore disponible dans cette version." };
        foreach (var (name, button) in _nav) { button.Style = name == page ? PillStyle.Primary : PillStyle.Secondary; button.Invalidate(); }
        var old = _workspace.Controls.Cast<Control>().Where(c => c != _system && c != _mixer).ToArray();
        _workspace.Controls.Clear(); foreach (var child in old) child.Dispose();
        if (page is "Accueil" or "Monitoring") _workspace.Controls.Add(_system);
        else if (page == "Audio") _workspace.Controls.Add(_mixer);
        else if (page == "Paramètres") BuildSettings();
        else { var panel = PageColumn(); Paragraph(panel, $"{page}\n\nCe module est prévu, mais son fonctionnement n’est pas encore implémenté.\nAucune donnée de démonstration n’est affichée."); ActionButton(panel, "Revenir à l’accueil", () => Navigate("Accueil")); }
        _notice.Text = "Local · Chiffré · Sans compte";
    }
    private FlowLayoutPanel PageColumn()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(30, 24, 30, 24), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Background };
        _workspace.Controls.Add(panel); return panel;
    }
    private static void Paragraph(Control parent, string text) => parent.Controls.Add(new Label { Text = text, ForeColor = Theme.TextSecondary, AutoSize = true, MaximumSize = new Size(620, 0), Margin = new Padding(0, 0, 0, 24), Font = Theme.Body(11) });
    private static void ActionButton(Control parent, string text, Action action)
    {
        var button = new PillButton(text) { Width = 260, Height = 44, Margin = new Padding(0, 0, 0, 12) };
        button.Click += (_, _) => action(); parent.Controls.Add(button);
    }
    private void BuildSettings()
    {
        var panel = PageColumn();
        Paragraph(panel, $"CONTROLIFY {_host.Runtime.Info.Version}\n\nAgent actif sur le port {_host.Server.Port}.\n{string.Join(", ", NetworkAddresses.GetLanIPv4())}\n\nFermer cette fenêtre conserve l’agent dans la zone de notification.");
        ActionButton(panel, "Associer une tablette", () => TrayContext.Current?.ShowPairing());
        ActionButton(panel, "Gérer les appareils", () => TrayContext.Current?.ShowDevices());
        var autostart = new CheckBox { Text = "Lancer avec Windows", Checked = StartupShortcut.IsEnabled, AutoSize = true, ForeColor = Theme.Text, Margin = new Padding(0, 14, 0, 24) };
        autostart.CheckedChanged += (_, _) =>
        {
            try { StartupShortcut.Set(autostart.Checked); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or COMException) { _notice.Text = "Démarrage automatique : " + ex.Message; }
        };
        panel.Controls.Add(autostart); ActionButton(panel, "Quitter l’agent", () => TrayContext.Current?.ExitThread());
    }
    private async Task RefreshAsync()
    {
        if (_refreshing || IsDisposed) return; _refreshing = true;
        try
        {
            var sample = await Task.Run(() => (_metrics.SampleCpuPercent(), _metrics.SampleMemory(), _audio.Snapshot()));
            if (IsDisposed) return;
            var count = _host.Runtime.Sessions.Active.Count;
            if (count != _connected) { _connected = count; _activity.Insert(0, $"{DateTime.Now:HH:mm} · {count} tablette(s) connectée(s)"); if (_activity.Count > 4) _activity.RemoveAt(4); }
            _status.Text = $"● Agent actif · {count} tablette(s)";
            _system.UpdateValues(sample.Item1, sample.Item2?.UsedBytes, sample.Item2?.TotalBytes,
                $"{_metrics.CpuName}\n{_metrics.OsName}\n\nGPU et températures : indisponibles\n\nACTIVITÉ DE CETTE SESSION\n{string.Join("\n", _activity)}");
            UpdateMixer(sample.Item3);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException) { if (!IsDisposed) _notice.Text = "Collecte indisponible : " + ex.Message; }
        finally { _refreshing = false; }
    }
    private void UpdateMixer(JsonObject data)
    {
        var live = new HashSet<string>(StringComparer.Ordinal);
        void Channel(string target, JsonObject? channel)
        {
            if (channel is null) return;
            var id = channel["id"]?.ToString(); var key = target + ":" + id;
            live.Add(key);
            if (!_faders.TryGetValue(key, out var fader))
            {
                fader = new AudioFader((volume, mute) => _ = ApplyAudioAsync(target, id, volume, mute));
                fader.Size = new Size((int)Dp(180), (int)Dp(310));
                _faders[key] = fader; _mixer.Controls.Add(fader);
            }
            fader.UpdateChannel(channel);
        }
        Channel("master", data["master"] as JsonObject); Channel("microphone", data["microphone"] as JsonObject);
        foreach (var channel in data["sessions"]?.AsArray() ?? []) Channel("session", channel as JsonObject);
        foreach (var key in _faders.Keys.Where(key => !live.Contains(key)).ToArray()) { _faders[key].Dispose(); _faders.Remove(key); }
        if (_page == "Audio") _notice.Text = live.Count == 0 ? "Aucun périphérique audio disponible." : "Sortie principale · Microphone · Sessions d’applications · Flèches et espace au clavier";
    }
    private async Task ApplyAudioAsync(string target, string? id, double? volume, bool? mute)
    {
        if (_applying) return; _applying = true;
        try { await Task.Run(() => _audio.Apply(target, id, volume, mute)); }
        catch (Exception ex) when (ex is Controlify.Protocol.ProtocolException or COMException) { if (!IsDisposed) _notice.Text = ex.Message; }
        finally { _applying = false; }
        await RefreshAsync();
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x84 || WindowState != FormWindowState.Normal) return;
        var packed = m.LParam.ToInt64(); var p = PointToClient(new Point((short)(packed & 0xffff), (short)((packed >> 16) & 0xffff)));
        var edge = (int)Dp(7); var left = p.X < edge; var right = p.X >= ClientSize.Width - edge; var top = p.Y < edge; var bottom = p.Y >= ClientSize.Height - edge;
        var hit = top && left ? 13 : top && right ? 14 : bottom && left ? 16 : bottom && right ? 17 : left ? 10 : right ? 11 : top ? 12 : bottom ? 15 : 0;
        if (hit != 0) m.Result = hit;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Stop(); _timer.Dispose(); _system.Dispose(); _mixer.Dispose(); }
        base.Dispose(disposing);
    }
}
