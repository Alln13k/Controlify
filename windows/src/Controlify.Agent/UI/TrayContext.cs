using System.Diagnostics;
using System.Runtime.Versioning;
using Controlify.Agent.Platform;

namespace Controlify.Agent.UI;

/// <summary>The agent's only permanent UI: an optional tray icon with a compact dark menu.</summary>
[SupportedOSPlatform("windows")]
internal sealed class TrayContext : ApplicationContext
{
    private readonly AgentHost _host;
    private readonly NotifyIcon? _tray;
    private readonly ToolStripMenuItem _status = new() { Enabled = false };
    private readonly Control _dispatcher;
    private PairingForm? _pairing;
    private DevicesForm? _devices;
    private DashboardForm? _dashboard;
    internal AgentUpdater Updater { get; } = new();
    private readonly System.Windows.Forms.Timer _updateTimer = new() { Interval = 10000 };

    public TrayContext(AgentHost host, bool showTray, bool openPairing)
    {
        _host = host;
        Current = this;
        _dispatcher = new Control();
        _ = _dispatcher.Handle;
        _updateTimer.Tick += async (_, _) => { _updateTimer.Interval = 6 * 60 * 60 * 1000; await Updater.CheckAsync(); };
        _updateTimer.Start();

        if (showTray)
        {
            _tray = new NotifyIcon
            {
                Icon = TrayIcon,
                Visible = true,
                ContextMenuStrip = BuildMenu(),
            };
            _tray.MouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    ShowDashboard();
                }
            };
            _host.Runtime.Sessions.Changed += (_, _) => Post(UpdateStatus);
            UpdateStatus();
        }

        if (openPairing || (showTray && _host.Runtime.Devices.All.Count == 0))
        {
            ShowPairing();
        }
        else if (showTray) ShowDashboard();
    }

    public static TrayContext? Current { get; private set; }

    public static Icon AppIcon { get; } = LoadIcon("Controlify.ico");

    private static Icon TrayIcon { get; } = LoadIcon("ControlifyTray.ico");

    private static Icon LoadIcon(string name)
    {
        using var stream = typeof(TrayContext).Assembly.GetManifestResourceStream(name);
        return stream is null ? SystemIcons.Application : new Icon(stream);
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            Font = Theme.Body(9.5f),
            Padding = new Padding(4, 6, 4, 6),
        };

        var header = new ToolStripMenuItem($"Controlify  ·  {_host.Runtime.Info.Name}") { Enabled = false, Font = Theme.Body(9.5f, FontStyle.Bold) };
        var autostart = new ToolStripMenuItem("Lancer au démarrage de Windows") { Checked = StartupShortcut.IsEnabled, CheckOnClick = true };
        autostart.CheckedChanged += (_, _) =>
        {
            try
            {
                StartupShortcut.Set(autostart.Checked);
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                MessageBox.Show($"Impossible de modifier le démarrage automatique :\n{ex.Message}", "Controlify", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        menu.Items.AddRange(
        [
            header,
            _status,
            new ToolStripMenuItem("Ouvrir Controlify", null, (_, _) => ShowDashboard()),
            new ToolStripSeparator(),
            new ToolStripMenuItem("Associer une tablette…", null, (_, _) => ShowPairing()),
            new ToolStripMenuItem("Appareils associés…", null, (_, _) => ShowDevices()),
            new ToolStripSeparator(),
            autostart,
            new ToolStripMenuItem("Ouvrir les journaux", null, (_, _) => OpenLogs()),
            new ToolStripSeparator(),
            new ToolStripMenuItem("Quitter Controlify", null, (_, _) => ExitThread()),
        ]);
        return menu;
    }

    private void UpdateStatus()
    {
        var count = _host.Runtime.Sessions.Active.Count;
        var text = count switch
        {
            0 => "Aucune tablette connectée",
            1 => "● 1 tablette connectée",
            _ => $"● {count} tablettes connectées",
        };
        _status.Text = text;
        if (_tray is not null)
        {
            _tray.Text = $"Controlify — {text.TrimStart('●', ' ')}";
        }
    }

    public void ShowPairing()
    {
        if (_pairing is { IsDisposed: false })
        {
            _pairing.Activate();
            return;
        }

        _pairing = new PairingForm(_host);
        _pairing.Show();
        _pairing.Activate();
    }

    public void ShowDashboard()
    {
        if (_dashboard is null || _dashboard.IsDisposed) _dashboard = new DashboardForm(_host);
        _dashboard.Show();
        if (_dashboard.WindowState == FormWindowState.Minimized) _dashboard.WindowState = FormWindowState.Normal;
        _dashboard.Activate();
    }

    public void ShowDevices()
    {
        if (_devices is { IsDisposed: false })
        {
            _devices.Activate();
            return;
        }

        _devices = new DevicesForm(_host);
        _devices.Show();
        _devices.Activate();
    }

    /// <summary>Thread-safe entry for signals coming from another process (e.g. <c>--pair</c>).</summary>
    public void Post(Action action)
    {
        if (!_dispatcher.IsDisposed && _dispatcher.IsHandleCreated)
        {
            try { _dispatcher.BeginInvoke(action); }
            catch (InvalidOperationException) { }
        }
    }

    private void OpenLogs()
    {
        Process.Start(new ProcessStartInfo { FileName = _host.Runtime.Paths.LogsDirectory, UseShellExecute = true });
    }

    protected override void ExitThreadCore()
    {
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        _pairing?.Close();
        _devices?.Close();
        _dashboard?.Close();
        _dispatcher.Dispose();
        base.ExitThreadCore();
    }

    private sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColors()) => RoundedEdges = true;

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextSecondary;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Theme.HighQuality(e.Graphics);
            var r = e.ImageRectangle;
            using var pen = new Pen(Theme.Accent, 2f);
            e.Graphics.DrawLines(pen, [new PointF(r.Left + 3, r.Top + r.Height / 2f), new PointF(r.Left + r.Width / 2.5f, r.Bottom - 4), new PointF(r.Right - 3, r.Top + 4)]);
        }
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color MenuBorder => Theme.SurfaceHigh;
        public override Color MenuItemBorder => Theme.SurfaceHigh;
        public override Color MenuItemSelected => Theme.SurfaceHigh;
        public override Color MenuItemSelectedGradientBegin => Theme.SurfaceHigh;
        public override Color MenuItemSelectedGradientEnd => Theme.SurfaceHigh;
        public override Color SeparatorDark => Theme.SurfaceHigh;
        public override Color SeparatorLight => Theme.SurfaceHigh;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color CheckBackground => Theme.Surface;
        public override Color CheckSelectedBackground => Theme.SurfaceHigh;
        public override Color CheckPressedBackground => Theme.SurfaceHigh;
    }
}
