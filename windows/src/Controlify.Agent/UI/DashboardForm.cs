using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Controlify.Modules.Audio;
using Controlify.Modules.System;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Controlify.Agent.UI;

/// <summary>Worket's shared React interface; native engines retain all PC privileges.</summary>
internal sealed class DashboardForm : ControlifyWindow
{
    private const string Origin = "https://app.controlify.local/";
    private readonly AgentHost _host;
    private readonly WebView2 _view = new() { Dock = DockStyle.Fill };
    private readonly WindowsAudioController _audio = new();
    private readonly WindowsSystemMetricsProvider _metrics = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private bool _ready;
    private bool _collecting;
    private int _tick;
    private JsonObject? _resources;
    private string? _error;

    public DashboardForm(AgentHost host) : base(new Size(1180, 820))
    {
        _host = host; Text = "Controlify"; MinimumSize = new Size(800, 600);
        Controls.Add(_view);
        Shown += async (_, _) => await InitializeAsync();
        _timer.Tick += async (_, _) => await RefreshAsync();
    }
    private async Task InitializeAsync()
    {
        try
        {
            var root = ExtractInterface();
            var profile = Path.Combine(_host.Runtime.Paths.DataDirectory, "WebView");
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: profile);
            if (IsDisposed) return;
            await _view.EnsureCoreWebView2Async(environment);
            var web = _view.CoreWebView2;
            web.Settings.AreDevToolsEnabled = false; web.Settings.AreDefaultContextMenusEnabled = false;
            web.Settings.AreHostObjectsAllowed = false; web.Settings.IsStatusBarEnabled = false;
            web.SetVirtualHostNameToFolderMapping("app.controlify.local", root, CoreWebView2HostResourceAccessKind.DenyCors);
            web.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith(Origin, StringComparison.Ordinal)) e.Cancel = true; };
            web.NewWindowRequested += (_, e) => e.Handled = true;
            web.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            web.WebMessageReceived += async (_, e) => await HandleAsync(e);
            web.Navigate(Origin + "index.html");
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or IOException or COMException or InvalidOperationException)
        {
            if (!IsDisposed) Controls.Add(new Label { Text = "L’interface n’a pas pu démarrer. Vérifiez que Microsoft Edge WebView2 Runtime est installé.\n\n" + ex.Message, Dock = DockStyle.Fill, Padding = new Padding(30), ForeColor = Theme.Text });
        }
    }
    private string ExtractInterface()
    {
        var assembly = typeof(DashboardForm).Assembly;
        var root = Path.Combine(_host.Runtime.Paths.DataDirectory, "interface", assembly.ManifestModule.ModuleVersionId.ToString("N"));
        Directory.CreateDirectory(root);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Controlify.Web.", StringComparison.Ordinal)))
        {
            var relative = name["Controlify.Web.".Length..].Replace('\\', '/');
            var path = Path.GetFullPath(Path.Combine(root, relative));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Invalid interface asset path.");
            if (File.Exists(path)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var input = assembly.GetManifestResourceStream(name)!;
            using var output = File.Create(path); input.CopyTo(output);
        }
        if (!File.Exists(Path.Combine(root, "index.html"))) throw new IOException("Build frontend/ before publishing the Windows agent.");
        return root;
    }
    private async Task HandleAsync(CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(Origin, StringComparison.Ordinal)) return;
        try
        {
            var message = JsonNode.Parse(e.WebMessageAsJson)?.AsObject() ?? throw new FormatException();
            var action = message["action"]?.GetValue<string>(); var p = message["payload"] as JsonObject ?? new();
            switch (action)
            {
                case "ready": _ready = true; SetWindowStyle((bool?)p["nativeControls"] ?? false); _timer.Start(); await RefreshAsync(); break;
                case "close": Close(); break;
                case "minimize": WindowState = FormWindowState.Minimized; break;
                case "maximize": MaximizedBounds = Screen.FromHandle(Handle).WorkingArea; WindowState = (bool?)p["value"] == true ? FormWindowState.Maximized : FormWindowState.Normal; break;
                case "windowStyle": SetWindowStyle((bool?)p["native"] ?? false); break;
                case "drag": OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0)); break;
                case "pair": TrayContext.Current?.ShowPairing(); break;
                case "devices": TrayContext.Current?.ShowDevices(); break;
                case "quit": TrayContext.Current?.ExitThread(); break;
                case "audio":
                    // Same validation/handler as the authenticated tablet protocol.
                    var method = _host.Runtime.Modules.FindMethod("audio.set")!;
                    await Task.Run(async () => await method(new Controlify.Core.Modules.MethodContext(null!, p), CancellationToken.None));
                    await RefreshAsync(); break;
            }
        }
        catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException or InvalidOperationException or Controlify.Protocol.ProtocolException or COMException)
        { _error = ex.Message; await RefreshAsync(); }
    }
    private void SetWindowStyle(bool native) => FormBorderStyle = native ? FormBorderStyle.Sizable : FormBorderStyle.None;
    private async Task RefreshAsync()
    {
        if (!_ready || _collecting || IsDisposed) return; _collecting = true;
        try
        {
            var resourcesDue = _tick++ % 5 == 0;
            var sample = await Task.Run(() => (_metrics.SampleCpuPercent(), _metrics.SampleMemory(), _audio.Snapshot(), resourcesDue ? ResourceSnapshot.Read() : null));
            if (IsDisposed || _view.CoreWebView2 is null) return;
            if (sample.Item4 is not null) _resources = sample.Item4;
            var state = new JsonObject { ["platform"] = "windows", ["connected"] = true, ["name"] = _host.Runtime.Info.Name, ["status"] = $"Agent actif · {_host.Runtime.Sessions.Active.Count} tablette(s)", ["version"] = _host.Runtime.Info.Version, ["cpu"] = sample.Item1, ["used"] = sample.Item2?.UsedBytes, ["total"] = sample.Item2?.TotalBytes, ["audio"] = sample.Item3, ["resources"] = _resources?.DeepClone(), ["os"] = _metrics.OsName, ["error"] = _error, ["fullscreen"] = WindowState == FormWindowState.Maximized, ["focused"] = ContainsFocus };
            await _view.CoreWebView2.ExecuteScriptAsync("window.controlifyReceive?.(" + state.ToJsonString() + ");");
            _error = null;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or ObjectDisposedException) { _error = ex.Message; }
        finally { _collecting = false; }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x84 || WindowState != FormWindowState.Normal || FormBorderStyle != FormBorderStyle.None) return;
        var packed = m.LParam.ToInt64(); var p = PointToClient(new Point((short)(packed & 0xffff), (short)((packed >> 16) & 0xffff)));
        var edge = (int)Dp(7); var left = p.X < edge; var right = p.X >= ClientSize.Width - edge; var top = p.Y < edge; var bottom = p.Y >= ClientSize.Height - edge;
        var hit = top && left ? 13 : top && right ? 14 : bottom && left ? 16 : bottom && right ? 17 : left ? 10 : right ? 11 : top ? 12 : bottom ? 15 : 0;
        if (hit != 0) m.Result = hit;
    }
    protected override void Dispose(bool disposing) { if (disposing) { _timer.Stop(); _timer.Dispose(); } base.Dispose(disposing); }
}
