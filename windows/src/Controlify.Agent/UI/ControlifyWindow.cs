using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Controlify.Agent.UI;

/// <summary>Borderless, draggable, dark window with a soft gradient — base of every agent window.</summary>
internal partial class ControlifyWindow : Form
{
    protected ControlifyWindow(Size size)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        DoubleBuffered = true;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = size;
        KeyPreview = true;
        Icon = TrayContext.AppIcon;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindowChrome(Handle);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Close();
        }

        base.OnKeyDown(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _ = ReleaseCapture();
            _ = SendMessage(Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN, HTCAPTION
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new LinearGradientBrush(ClientRectangle, Theme.BackgroundTop, Theme.Background, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);

        // Soft accent glow in the top corner, like light catching glass.
        using var glow = new GraphicsPath();
        var r = new RectangleF(-Width * 0.3f, -Height * 0.45f, Width * 1.1f, Height * 0.8f);
        glow.AddEllipse(r);
        using var glowBrush = new PathGradientBrush(glow)
        {
            CenterColor = Color.FromArgb(38, Theme.Accent),
            SurroundColors = [Color.FromArgb(0, Theme.Accent)],
        };
        e.Graphics.FillPath(glowBrush, glow);
    }

    protected static void DrawCenteredText(Graphics g, string text, Font font, Color color, RectangleF bounds)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawString(text, font, brush, bounds, format);
    }

    protected float Dp(float value) => value * DeviceDpi / 96f;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReleaseCapture();

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial IntPtr SendMessage(IntPtr hwnd, int msg, int wParam, int lParam);
}
