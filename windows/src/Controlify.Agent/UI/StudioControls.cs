using System.Drawing.Drawing2D;
using System.Text.Json.Nodes;

namespace Controlify.Agent.UI;

internal sealed class WindowDot : Button
{
    public WindowDot(Color color)
    {
        BackColor = color;
        Size = new Size(22, 22);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        TabStop = true;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        g.Clear(Parent?.BackColor ?? Theme.BackgroundTop);
        using var fill = new SolidBrush(BackColor);
        g.FillEllipse(fill, 2, 2, Width - 4, Height - 4);
        if (ClientRectangle.Contains(PointToClient(MousePosition)))
        {
            using var stroke = new Pen(Color.FromArgb(110, Color.Black));
            g.DrawEllipse(stroke, 5, 5, Width - 10, Height - 10);
        }
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        using var path = new GraphicsPath();
        path.AddEllipse(ClientRectangle);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }
}

/// <summary>One keyboard-accessible Core Audio fader, with live feedback and commit on release.</summary>
internal sealed class AudioFader : Control
{
    private double _volume;
    private bool _mute;
    private bool _dragging;
    private string _name = "";
    private readonly Action<double?, bool?> _apply;

    public AudioFader(Action<double?, bool?> apply)
    {
        _apply = apply;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(180, 310);
        Margin = new Padding(0, 0, 16, 16);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.Slider;
    }

    public void UpdateChannel(JsonObject channel)
    {
        _name = channel["name"]?.ToString() ?? "Audio";
        if (!_dragging) _volume = (double?)channel["volume"] ?? 0;
        _mute = (bool?)channel["mute"] ?? false;
        AccessibleName = _name;
        AccessibleDescription = $"Volume {_volume:P0}. Flèches pour régler, espace pour couper le son.";
        Invalidate();
    }

    private float DpiRatio => DeviceDpi / 96f;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        float s = DpiRatio, w = Width;
        using var panel = Theme.RoundedRect(new RectangleF(1, 1, w - 2, Height - 2), 20 * s);
        using var fill = new LinearGradientBrush(ClientRectangle, Theme.SurfaceHigh, Theme.Surface, 90f);
        g.FillPath(fill, panel);
        using var border = new Pen(Focused ? Theme.Accent : Theme.Stroke);
        g.DrawPath(border, panel);
        using var name = Theme.Body(10, FontStyle.Bold);
        using var value = Theme.Display(25, FontStyle.Regular);
        using var text = new SolidBrush(Theme.Text);
        using var muted = new SolidBrush(Theme.TextSecondary);
        using var format = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawString(_name, name, text, new RectangleF(12 * s, 20 * s, w - 24 * s, 46 * s), format);
        g.DrawString($"{_volume * 100:F0}", value, _mute ? muted : text, new RectangleF(0, 70 * s, w, 44 * s), format);
        var track = new RectangleF(w / 2 - 3 * s, 130 * s, 6 * s, 104 * s);
        using var trackBrush = new SolidBrush(Theme.SurfaceHigh);
        g.FillRectangle(trackBrush, track);
        using var accent = new SolidBrush(_mute ? Theme.TextSecondary : Theme.Accent);
        var y = track.Bottom - (float)_volume * track.Height;
        g.FillRectangle(accent, track.X, y, track.Width, track.Bottom - y);
        g.FillEllipse(accent, w / 2 - 10 * s, y - 10 * s, 20 * s, 20 * s);
        g.DrawString(_mute ? "SON COUPÉ" : "COUPER LE SON", name, _mute ? accent : muted, new RectangleF(0, Height - 40 * s, w, 28 * s), format);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        if (e.Y > Height - 56 * DpiRatio) { _apply(null, !_mute); return; }
        _dragging = true;
        Capture = true;
        SetFromPoint(e.Y);
    }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_dragging) SetFromPoint(e.Y); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging) return;
        _dragging = false; Capture = false; _apply(_volume, null);
    }
    private void SetFromPoint(int y) { _volume = Math.Clamp(1 - (y / DpiRatio - 130) / 104, 0, 1); Invalidate(); }
    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down or Keys.Left or Keys.Right || base.IsInputKey(keyData);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space) { _apply(null, !_mute); e.Handled = true; }
        else if (e.KeyCode is Keys.Up or Keys.Down or Keys.Left or Keys.Right)
        {
            _volume = Math.Clamp(_volume + (e.KeyCode is Keys.Up or Keys.Right ? 0.02 : -0.02), 0, 1);
            _apply(_volume, null); e.Handled = true; Invalidate();
        }
    }
}

internal sealed class SystemCanvas : Control
{
    private double? _cpu;
    private double? _ram;
    private string _memory = "Indisponible";
    private string _detail = "";
    private readonly Queue<double?> _history = new();
    public SystemCanvas()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
    }
    public void UpdateValues(double? cpu, long? used, long? total, string detail)
    {
        _cpu = cpu; _ram = total > 0 ? used * 100.0 / total : null;
        _memory = used is { } u && total is { } t ? $"{u / 1073741824.0:F1} / {t / 1073741824.0:F1} Go" : "Indisponible";
        _detail = detail;
        _history.Enqueue(cpu); while (_history.Count > 60) _history.Dequeue();
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; Theme.HighQuality(g);
        float s = DeviceDpi / 96f, pad = 28 * s, w = Width - pad * 2;
        if (w < 100) return;
        var cardHeight = Math.Clamp(Height - 430 * s, 180 * s, 250 * s);
        using var card = Theme.RoundedRect(new RectangleF(pad, pad, w, cardHeight), 24 * s);
        using var fill = new LinearGradientBrush(new RectangleF(pad, pad, w, cardHeight), Theme.SurfaceHigh, Theme.Surface, 90f);
        g.FillPath(fill, card);
        using var border = new Pen(Theme.Stroke); g.DrawPath(border, card);
        using var title = Theme.Body(10, FontStyle.Bold);
        using var big = Theme.Display(35, FontStyle.Regular);
        using var body = Theme.Body(10);
        using var text = new SolidBrush(Theme.Text);
        using var muted = new SolidBrush(Theme.TextSecondary);
        g.DrawString("PROCESSEUR", title, muted, pad + 24 * s, pad + 22 * s);
        g.DrawString(_cpu is { } c ? $"{c:F1} %" : "Indisponible", big, text, pad + 24 * s, pad + 52 * s);
        var points = _history.ToArray();
        using var line = new Pen(Theme.Accent, 2 * s);
        float gx = pad + 24 * s, gy = pad + 120 * s, gw = w - 48 * s, gh = cardHeight - 144 * s;
        for (var i = 0; i <= 3; i++) g.DrawLine(border, gx, gy + gh * i / 3, gx + gw, gy + gh * i / 3);
        for (var i = 1; i < points.Length; i++)
            if (points[i - 1] is { } a && points[i] is { } b)
                g.DrawLine(line, gx + gw * (i - 1) / 59, gy + gh * (1 - (float)a / 100), gx + gw * i / 59, gy + gh * (1 - (float)b / 100));
        var cy = pad + cardHeight + 40 * s;
        using var ring = new Pen(Theme.SurfaceHigh, 10 * s);
        var circle = new RectangleF(pad + 12 * s, cy, 94 * s, 94 * s);
        g.DrawArc(ring, circle, -90, 360);
        using var arc = new Pen(Theme.Accent, 10 * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        if (_ram is { } r) g.DrawArc(arc, circle, -90, (float)r * 3.6f);
        g.DrawString("MÉMOIRE", title, muted, pad + 136 * s, cy + 10 * s);
        using var medium = Theme.Display(22, FontStyle.Regular);
        g.DrawString(_memory, medium, text, pad + 136 * s, cy + 40 * s);
        g.DrawString(_detail, body, muted, new RectangleF(pad, cy + 130 * s, w, Math.Max(100, Height - cy - 140 * s)));
    }
}
