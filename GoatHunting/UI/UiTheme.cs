using System.Drawing;
using System.Drawing.Drawing2D;

namespace GoatHunting.UI
{
    /// <summary>
    /// Central place for the game's visual identity: colour palette, cached fonts and small
    /// GDI+ drawing helpers (rounded rectangles, vertical gradients, text with a shadow).
    /// Centralising this gives every screen a consistent, polished look (Phase 5) and stops
    /// fonts/brushes being re-allocated all over the codebase.
    /// </summary>
    public static class UiTheme
    {
        // Palette
        public static readonly Color Bg0 = Color.FromArgb(18, 24, 20);
        public static readonly Color Bg1 = Color.FromArgb(30, 42, 34);
        public static readonly Color Panel = Color.FromArgb(230, 24, 32, 28);
        public static readonly Color PanelBorder = Color.FromArgb(90, 120, 90);
        public static readonly Color Accent = Color.FromArgb(245, 200, 70);     // gold
        public static readonly Color AccentDim = Color.FromArgb(150, 120, 40);
        public static readonly Color Leaf = Color.FromArgb(120, 200, 110);      // green
        public static readonly Color TextPrimary = Color.FromArgb(245, 245, 235);
        public static readonly Color TextDim = Color.FromArgb(170, 180, 170);
        public static readonly Color Danger = Color.FromArgb(225, 80, 70);
        public static readonly Color HealthGood = Color.FromArgb(110, 200, 90);
        public static readonly Color HealthLow = Color.FromArgb(225, 90, 70);

        // Fonts (cached)
        public static readonly Font Title = new Font("Segoe UI", 44f, FontStyle.Bold);
        public static readonly Font Heading = new Font("Segoe UI", 26f, FontStyle.Bold);
        public static readonly Font Subheading = new Font("Segoe UI", 16f, FontStyle.Bold);
        public static readonly Font Body = new Font("Segoe UI", 13f, FontStyle.Regular);
        public static readonly Font BodyBold = new Font("Segoe UI", 13f, FontStyle.Bold);
        public static readonly Font Small = new Font("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font Hud = new Font("Segoe UI", 14f, FontStyle.Bold);
        public static readonly Font HudBig = new Font("Segoe UI", 22f, FontStyle.Bold);

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF r, float radius, Color color)
        {
            using var path = RoundedRect(r, radius);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }

        public static void DrawRounded(Graphics g, RectangleF r, float radius, Color color, float width = 1f)
        {
            using var path = RoundedRect(r, radius);
            using var pen = new Pen(color, width);
            g.DrawPath(pen, path);
        }

        public static void VerticalGradient(Graphics g, Rectangle area, Color top, Color bottom)
        {
            using var brush = new LinearGradientBrush(area, top, bottom, LinearGradientMode.Vertical);
            g.FillRectangle(brush, area);
        }

        public static void TextShadow(Graphics g, string text, Font font, Color color,
                                      float x, float y, Color? shadow = null)
        {
            using var sh = new SolidBrush(shadow ?? Color.FromArgb(140, 0, 0, 0));
            using var br = new SolidBrush(color);
            g.DrawString(text, font, sh, x + 2, y + 2);
            g.DrawString(text, font, br, x, y);
        }

        public static void CenterText(Graphics g, string text, Font font, Color color,
                                      RectangleF area, bool shadow = true)
        {
            var size = g.MeasureString(text, font);
            float x = area.X + (area.Width - size.Width) / 2f;
            float y = area.Y + (area.Height - size.Height) / 2f;
            if (shadow) TextShadow(g, text, font, color, x, y);
            else { using var br = new SolidBrush(color); g.DrawString(text, font, br, x, y); }
        }
    }
}
