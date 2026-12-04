using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.Versioning;
using Controlify.Core.Pairing;
using QRCoder;

namespace Controlify.Agent.UI;

/// <summary>Shows the pairing QR code, the manual code and the PC fingerprint, then confirms success.</summary>
[SupportedOSPlatform("windows")]
internal sealed class PairingForm : ControlifyWindow
{
    private enum State
    {
        Waiting,
        Paired,
        Expired,
    }

    private readonly AgentHost _host;
    private readonly System.Windows.Forms.Timer _ticker = new() { Interval = 250 };
    private readonly PillButton _primary = new("Fermer", PillStyle.Secondary);
    private PairingWindow _window = null!;
    private bool[,] _qr = new bool[0, 0];
    private State _state;
    private string _message = string.Empty;

    public PairingForm(AgentHost host) : base(new Size(440, 650))
    {
        _host = host;
        Text = "Associer une tablette — Controlify";
        _primary.SetBounds(140, 584, 160, 42);
        _primary.Click += (_, _) =>
        {
            if (_state == State.Expired)
            {
                Restart();
            }
            else
            {
                Close();
            }
        };
        Controls.Add(_primary);

        _ticker.Tick += (_, _) => OnTick();
        _host.Runtime.Pairing.DevicePaired += OnDevicePaired;
        _host.Runtime.Pairing.StateChanged += OnPairingStateChanged;
        Restart();
    }

    private void Restart()
    {
        var (window, uri) = _host.OpenPairing();
        _window = window;
        _qr = BuildMatrix(uri);
        _state = State.Waiting;
        _primary.Text = "Fermer";
        _primary.Style = PillStyle.Secondary;
        _ticker.Start();
        Invalidate();
        _primary.Invalidate();
    }

    private static bool[,] BuildMatrix(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var rows = data.ModuleMatrix;
        var matrix = new bool[rows.Count, rows.Count];
        for (var y = 0; y < rows.Count; y++)
        {
            for (var x = 0; x < rows.Count; x++)
            {
                matrix[y, x] = rows[y][x];
            }
        }

        return matrix;
    }

    private void OnTick()
    {
        if (_state == State.Waiting && _host.Runtime.Pairing.Current is null)
        {
            Expire("Le code a expiré.");
        }

        Invalidate(new Rectangle(0, (int)Dp(540), Width, (int)Dp(36)));
    }

    private void Expire(string message)
    {
        _state = State.Expired;
        _message = message;
        _ticker.Stop();
        _primary.Text = "Nouveau code";
        _primary.Style = PillStyle.Primary;
        _primary.Invalidate();
        Invalidate();
    }

    private void OnPairingStateChanged(object? sender, EventArgs e) => BeginInvokeSafe(() =>
    {
        if (_state == State.Waiting && _host.Runtime.Pairing.Current is null)
        {
            Expire("Trop de tentatives ou code expiré.");
        }
    });

    private void OnDevicePaired(object? sender, string deviceName) => BeginInvokeSafe(() =>
    {
        _state = State.Paired;
        _message = deviceName;
        _ticker.Stop();
        _primary.Text = "Terminé";
        _primary.Style = PillStyle.Primary;
        _primary.Invalidate();
        Invalidate();
    });

    private void BeginInvokeSafe(Action action)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(action);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.HighQuality(g);
        float w = ClientSize.Width;

        using (var title = Theme.Display(17f))
        {
            DrawCenteredText(g, _state == State.Paired ? "Tablette associée" : "Associer une tablette", title, Theme.Text, new RectangleF(0, Dp(28), w, Dp(40)));
        }

        using var body = Theme.Body(10f);
        var subtitle = _state switch
        {
            State.Paired => "Elle se reconnectera automatiquement.",
            State.Expired => _message,
            _ => "Ouvrez Controlify sur la tablette et scannez ce code.",
        };
        DrawCenteredText(g, subtitle, body, Theme.TextSecondary, new RectangleF(Dp(24), Dp(66), w - Dp(48), Dp(26)));

        var card = new RectangleF((w - Dp(300)) / 2, Dp(112), Dp(300), Dp(300));
        if (_state == State.Paired)
        {
            DrawSuccess(g, card);
            return;
        }

        DrawQrCard(g, card, dimmed: _state == State.Expired);

        using (var label = Theme.Body(9.5f))
        {
            DrawCenteredText(g, "ou saisissez ce code", label, Theme.TextSecondary, new RectangleF(0, Dp(426), w, Dp(22)));
        }

        using (var code = Theme.Display(30f, FontStyle.Bold))
        {
            var text = _window.Code.Insert(3, " ");
            DrawCenteredText(g, text, code, _state == State.Expired ? Theme.TextSecondary : Theme.Text, new RectangleF(0, Dp(448), w, Dp(56)));
        }

        using (var small = Theme.Body(9f))
        {
            DrawCenteredText(g, $"Empreinte du PC  ·  {_host.ShortFingerprint}", small, Theme.TextSecondary, new RectangleF(0, Dp(506), w, Dp(22)));
        }

        if (_state == State.Waiting)
        {
            DrawCountdown(g, w);
        }
    }

    private void DrawQrCard(Graphics g, RectangleF card, bool dimmed)
    {
        using (var path = Theme.RoundedRect(card, Dp(28)))
        using (var white = new SolidBrush(dimmed ? Color.FromArgb(120, 255, 255, 255) : Color.White))
        {
            g.FillPath(white, path);
        }

        var n = _qr.GetLength(0);
        if (n == 0)
        {
            return;
        }

        var inner = RectangleF.Inflate(card, -Dp(14), -Dp(14));
        var cell = inner.Width / n;
        using var dark = new SolidBrush(Color.FromArgb(dimmed ? 90 : 255, 12, 13, 20));
        for (var y = 0; y < n; y++)
        {
            for (var x = 0; x < n; x++)
            {
                if (!_qr[y, x])
                {
                    continue;
                }

                var r = new RectangleF(inner.X + x * cell, inner.Y + y * cell, cell, cell);
                r.Inflate(-cell * 0.06f, -cell * 0.06f);
                using var dot = Theme.RoundedRect(r, cell * 0.32f);
                g.FillPath(dark, dot);
            }
        }
    }

    private void DrawSuccess(Graphics g, RectangleF card)
    {
        var circle = new RectangleF(card.X + card.Width / 2 - Dp(64), card.Y + Dp(40), Dp(128), Dp(128));
        using (var fill = new SolidBrush(Color.FromArgb(40, Theme.Success)))
        {
            g.FillEllipse(fill, circle);
        }

        using (var pen = new Pen(Theme.Success, Dp(7)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            var cx = circle.X + circle.Width / 2;
            var cy = circle.Y + circle.Height / 2;
            g.DrawLines(pen, [new PointF(cx - Dp(26), cy + Dp(2)), new PointF(cx - Dp(6), cy + Dp(22)), new PointF(cx + Dp(30), cy - Dp(18))]);
        }

        using var name = Theme.Display(16f);
        DrawCenteredText(g, _message, name, Theme.Text, new RectangleF(0, circle.Bottom + Dp(28), ClientSize.Width, Dp(32)));
    }

    private void DrawCountdown(Graphics g, float w)
    {
        var remaining = _window.ExpiresAt - _host.Runtime.Time.GetUtcNow();
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        var fraction = (float)(remaining / PairingService.DefaultDuration);
        var track = new RectangleF((w - Dp(220)) / 2, Dp(546), Dp(220), Dp(4));
        using (var trackPath = Theme.RoundedRect(track, Dp(2)))
        using (var trackBrush = new SolidBrush(Theme.Surface))
        {
            g.FillPath(trackBrush, trackPath);
        }

        if (fraction > 0)
        {
            var bar = track with { Width = Math.Max(track.Height, track.Width * Math.Clamp(fraction, 0, 1)) };
            using var barPath = Theme.RoundedRect(bar, Dp(2));
            using var barBrush = Theme.AccentBrush(track);
            g.FillPath(barBrush, barPath);
        }

        using var small = Theme.Body(8.5f);
        DrawCenteredText(g, string.Create(CultureInfo.InvariantCulture, $"Expire dans {(int)remaining.TotalMinutes}:{remaining.Seconds:00}"), small, Theme.TextSecondary, new RectangleF(0, Dp(554), w, Dp(20)));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _ticker.Stop();
        _host.Runtime.Pairing.DevicePaired -= OnDevicePaired;
        _host.Runtime.Pairing.StateChanged -= OnPairingStateChanged;
        if (_state == State.Waiting)
        {
            _host.Runtime.Pairing.Close();
        }

        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ticker.Dispose();
        }

        base.Dispose(disposing);
    }
}
