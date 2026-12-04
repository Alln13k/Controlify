using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Controlify.Agent.UI;

/// <summary>Controlify design tokens for the (small) Windows surface. Mirrors the Android palette.</summary>
internal static partial class Theme
{
    public static readonly Color Background = Color.FromArgb(11, 12, 16);
    public static readonly Color BackgroundTop = Color.FromArgb(22, 24, 34);
    public static readonly Color Surface = Color.FromArgb(24, 25, 32);
    public static readonly Color SurfaceHigh = Color.FromArgb(36, 38, 48);
    public static readonly Color Stroke = Color.FromArgb(28, 255, 255, 255);
    public static readonly Color Text = Color.FromArgb(245, 245, 247);
    public static readonly Color TextSecondary = Color.FromArgb(150, 152, 166);
    public static readonly Color Accent = Color.FromArgb(94, 124, 255);
    public static readonly Color AccentEnd = Color.FromArgb(162, 108, 255);
    public static readonly Color Success = Color.FromArgb(52, 211, 153);
    public static readonly Color Danger = Color.FromArgb(255, 99, 99);

    private static readonly string DisplayFamily = Pick("Segoe UI Variable Display", "Segoe UI");
    private static readonly string TextFamily = Pick("Segoe UI Variable Text", "Segoe UI");

    public static Font Display(float size, FontStyle style = FontStyle.Bold) => new(DisplayFamily, size, style, GraphicsUnit.Point);

    public static Font Body(float size, FontStyle style = FontStyle.Regular) => new(TextFamily, size, style, GraphicsUnit.Point);

    public static Font Mono(float size) => new(Pick("Cascadia Mono", "Consolas"), size, FontStyle.Regular, GraphicsUnit.Point);

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void HighQuality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    public static Brush AccentBrush(RectangleF bounds) =>
        new LinearGradientBrush(bounds, Accent, AccentEnd, LinearGradientMode.ForwardDiagonal);

    /// <summary>Dark title bar and rounded corners on Windows 11 (no-op elsewhere).</summary>
    public static void ApplyWindowChrome(IntPtr hwnd)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        int dark = 1, round = 2;
        _ = DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));  // DWMWA_USE_IMMERSIVE_DARK_MODE
        _ = DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE = ROUND
    }

    private static string Pick(params string[] families)
    {
        using var installed = new InstalledFontCollection();
        return families.FirstOrDefault(f => installed.Families.Any(i => i.Name == f)) ?? "Segoe UI";
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
