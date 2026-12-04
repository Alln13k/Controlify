using System.Drawing.Drawing2D;

namespace Controlify.Agent.UI;

internal enum PillStyle
{
    Primary,
    Secondary,
    Danger,
}

/// <summary>Rounded, custom-painted button with hover and press states.</summary>
internal sealed class PillButton : Control
{
    private bool _hover;
    private bool _pressed;

    public PillButton(string text, PillStyle style = PillStyle.Secondary)
    {
        Text = text;
        Style = style;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = Theme.Body(10f, FontStyle.Bold);
        Height = 40;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public PillStyle Style { get; set; }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }

    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }

    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.HighQuality(g);
        var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        if (_pressed)
        {
            r.Inflate(-1.5f, -1.5f);
        }

        using var path = Theme.RoundedRect(r, r.Height / 2);
        Brush fill = Style switch
        {
            PillStyle.Primary => Theme.AccentBrush(r),
            PillStyle.Danger => new SolidBrush(Color.FromArgb(_hover ? 60 : 38, Theme.Danger)),
            _ => new SolidBrush(_hover ? Theme.SurfaceHigh : Theme.Surface),
        };
        using (fill)
        {
            g.FillPath(fill, path);
        }

        if (Style == PillStyle.Primary && _hover)
        {
            using var sheen = new SolidBrush(Color.FromArgb(28, Color.White));
            g.FillPath(sheen, path);
        }

        using (var stroke = new Pen(Focused ? Theme.Accent : Theme.Stroke, 1f))
        {
            g.DrawPath(stroke, path);
        }

        var color = Style == PillStyle.Danger ? Theme.Danger : Style == PillStyle.Primary ? Theme.Background : Theme.Text;
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(Text, Font, brush, r, format);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
    }
}
