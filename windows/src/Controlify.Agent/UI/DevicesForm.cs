using System.Globalization;
using System.Runtime.Versioning;
using Controlify.Core.Devices;

namespace Controlify.Agent.UI;

/// <summary>Lists paired tablets, their live status, and lets the user revoke them.</summary>
[SupportedOSPlatform("windows")]
internal sealed class DevicesForm : ControlifyWindow
{
    private const int RowHeight = 76;
    private const int ListTop = 96;

    private readonly AgentHost _host;
    private readonly List<PillButton> _revokeButtons = [];
    private readonly PillButton _pair = new("Associer une tablette", PillStyle.Primary);
    private readonly PillButton _close = new("Fermer");
    private IReadOnlyList<PairedDevice> _devices = [];

    public DevicesForm(AgentHost host) : base(new Size(520, 520))
    {
        _host = host;
        Text = "Appareils associés — Controlify";
        _pair.SetBounds(270, 452, 220, 42);
        _close.SetBounds(150, 452, 110, 42);
        _pair.Click += (_, _) => TrayContext.Current?.ShowPairing();
        _close.Click += (_, _) => Close();
        Controls.Add(_pair);
        Controls.Add(_close);
        _host.Runtime.Devices.Changed += OnChanged;
        _host.Runtime.Sessions.Changed += OnChanged;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e); // child controls are DPI-scaled by now; dynamic rows are scaled manually.
        Reload();
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(Reload);
        }
    }

    private void Reload()
    {
        _devices = _host.Runtime.Devices.All;
        foreach (var b in _revokeButtons)
        {
            Controls.Remove(b);
            b.Dispose();
        }

        _revokeButtons.Clear();
        for (var i = 0; i < _devices.Count && i < 4; i++)
        {
            var device = _devices[i];
            var button = new PillButton("Révoquer", PillStyle.Danger) { Font = Theme.Body(9f, FontStyle.Bold) };
            button.SetBounds(ScaleX(392), ScaleX(ListTop + i * RowHeight + 20), ScaleX(100), ScaleX(34));
            button.Click += (_, _) => Revoke(device);
            _revokeButtons.Add(button);
            Controls.Add(button);
        }

        Invalidate();
    }

    private int ScaleX(int value) => (int)Dp(value);

    private void Revoke(PairedDevice device)
    {
        var answer = MessageBox.Show(this,
            $"Révoquer « {device.Name} » ?\n\nLa tablette sera déconnectée et devra être associée à nouveau.",
            "Controlify", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer == DialogResult.OK)
        {
            _host.Runtime.Devices.Revoke(device.Id);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.HighQuality(g);
        var w = ClientSize.Width;

        using (var title = Theme.Display(17f))
        using (var brush = new SolidBrush(Theme.Text))
        {
            g.DrawString("Appareils associés", title, brush, Dp(28), Dp(28));
        }

        using var body = Theme.Body(9.5f);
        using var secondary = new SolidBrush(Theme.TextSecondary);
        g.DrawString(_devices.Count == 0 ? "Aucune tablette n'est associée à ce PC." : $"{_host.Runtime.Info.Name}  ·  empreinte {_host.ShortFingerprint}", body, secondary, Dp(30), Dp(64));

        using var name = Theme.Body(11f, FontStyle.Bold);
        using var text = new SolidBrush(Theme.Text);
        for (var i = 0; i < _devices.Count && i < 4; i++)
        {
            var d = _devices[i];
            var row = new RectangleF(Dp(20), Dp(ListTop + i * RowHeight), w - Dp(40), Dp(RowHeight - 8));
            using (var path = Theme.RoundedRect(row, Dp(18)))
            using (var fill = new SolidBrush(Theme.Surface))
            using (var stroke = new Pen(Theme.Stroke))
            {
                g.FillPath(fill, path);
                g.DrawPath(stroke, path);
            }

            var connected = _host.Runtime.Sessions.IsConnected(d.Id);
            using (var dot = new SolidBrush(connected ? Theme.Success : Theme.TextSecondary))
            {
                g.FillEllipse(dot, row.X + Dp(18), row.Y + Dp(30), Dp(9), Dp(9));
            }

            g.DrawString(d.Name, name, text, row.X + Dp(36), row.Y + Dp(13));
            var status = connected ? "Connectée" : d.LastSeenAt is { } seen ? $"Vue {Ago(seen)}" : "Jamais connectée";
            g.DrawString($"{status}  ·  associée le {d.PairedAt.ToLocalTime().ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}", body, secondary, row.X + Dp(36), row.Y + Dp(38));
        }

        if (_devices.Count > 4)
        {
            g.DrawString($"+ {_devices.Count - 4} autres appareils", body, secondary, Dp(30), Dp(ListTop + 4 * RowHeight));
        }
    }

    private string Ago(DateTimeOffset when)
    {
        var delta = _host.Runtime.Time.GetUtcNow() - when;
        return delta.TotalMinutes < 1 ? "à l'instant"
            : delta.TotalHours < 1 ? $"il y a {(int)delta.TotalMinutes} min"
            : delta.TotalDays < 1 ? $"il y a {(int)delta.TotalHours} h"
            : $"il y a {(int)delta.TotalDays} j";
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _host.Runtime.Devices.Changed -= OnChanged;
        _host.Runtime.Sessions.Changed -= OnChanged;
        base.OnFormClosed(e);
    }
}
