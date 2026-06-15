using System;
using System.Drawing;
using GoatHunting.Audio;

namespace GoatHunting.UI
{
    /// <summary>
    /// A lightweight, fully custom-painted button used by every menu and overlay. Because the
    /// menus are drawn onto a single surface (not built from WinForms <c>Button</c> controls),
    /// we get smooth hover animations, no flicker, and a consistent style. Replaces the old
    /// flat grey <c>Button</c> controls scattered across MainForm/GameForm/HighScoreForm.
    /// </summary>
    public sealed class PaintedButton
    {
        public RectangleF Bounds;
        public string Text;
        public bool Enabled = true;
        public Action OnClick;

        private float _hover;      // 0..1 animated hover amount
        private bool _wasHover;
        private Color _accent;

        public PaintedButton(string text, RectangleF bounds, Action onClick, Color? accent = null)
        {
            Text = text;
            Bounds = bounds;
            OnClick = onClick;
            _accent = accent ?? UiTheme.Accent;
        }

        public bool HitTest(PointF p) => Enabled && Bounds.Contains(p);

        /// <summary>Animates the hover state; plays a tick when the pointer first enters.</summary>
        public void Update(float dt, PointF mouse)
        {
            bool hovering = HitTest(mouse);
            if (hovering && !_wasHover) AudioManager.UiHover();
            _wasHover = hovering;

            float target = hovering ? 1f : 0f;
            float speed = 10f * dt;
            _hover += (target - _hover) * Math.Min(1f, speed);
        }

        public void Click()
        {
            if (!Enabled) return;
            AudioManager.UiClick();
            OnClick?.Invoke();
        }

        public void Draw(Graphics g)
        {
            // Grow slightly and brighten on hover.
            float grow = _hover * 4f;
            var r = new RectangleF(Bounds.X - grow, Bounds.Y - grow,
                                   Bounds.Width + grow * 2, Bounds.Height + grow * 2);

            Color fill = Enabled
                ? Lerp(Color.FromArgb(235, 34, 46, 38), Color.FromArgb(235, 54, 74, 54), _hover)
                : Color.FromArgb(200, 40, 40, 40);

            // Glow behind the button when hovered.
            if (_hover > 0.01f && Enabled)
            {
                using var glow = new SolidBrush(Color.FromArgb((int)(70 * _hover), _accent));
                using var gp = UiTheme.RoundedRect(new RectangleF(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8), 14);
                g.FillPath(glow, gp);
            }

            UiTheme.FillRounded(g, r, 12, fill);
            Color border = Enabled ? Lerp(UiTheme.PanelBorder, _accent, _hover) : UiTheme.PanelBorder;
            UiTheme.DrawRounded(g, r, 12, border, 1.5f + _hover);

            Color textColor = Enabled ? Lerp(UiTheme.TextPrimary, _accent, _hover * 0.6f) : UiTheme.TextDim;
            UiTheme.CenterText(g, Text, UiTheme.Subheading, textColor, r);
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
