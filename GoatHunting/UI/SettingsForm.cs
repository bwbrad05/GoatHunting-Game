using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GoatHunting.Audio;
using GoatHunting.Config;

namespace GoatHunting.UI
{
    /// <summary>
    /// Standalone settings screen reachable from the main menu (Phase 4). Adjusts music and SFX
    /// volume and lets the player mute either channel. Changes are saved immediately and applied
    /// to the <see cref="AudioManager"/> live. The in-game pause menu offers the same controls
    /// so settings are reachable both before and during a run.
    /// </summary>
    public sealed class SettingsForm : Form
    {
        private readonly GameSurface _surface = new();
        private readonly System.Windows.Forms.Timer _timer = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<PaintedButton> _buttons = new();
        private PointF _mouse;
        private long _lastTicks;

        public SettingsForm()
        {
            Text = "Goat Hunting - Settings";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(GameConfig.WindowWidth, GameConfig.WindowHeight);
            BackColor = UiTheme.Bg0;
            DoubleBuffered = true;

            _surface.Dock = DockStyle.Fill;
            _surface.Paint += OnPaintSurface;
            _surface.MouseMove += (s, e) => _mouse = e.Location;
            _surface.MouseClick += (s, e) =>
            {
                foreach (var b in _buttons) if (b.HitTest(e.Location)) { b.Click(); return; }
            };
            Controls.Add(_surface);

            BuildButtons();

            _timer.Interval = 1000 / 60;
            _timer.Tick += OnTick;
            _timer.Start();
            FormClosed += (s, e) => { _timer.Stop(); GameSettings.Instance.Save(); };

            AudioManager.StartMusic();
        }

        private void BuildButtons()
        {
            var s = GameSettings.Instance;
            float cx = GameConfig.WindowWidth / 2f;
            float bw = 56, bh = 46;
            float musicY = 220, sfxY = 330;
            float minusX = cx + 60, plusX = cx + 190;

            _buttons.Add(new PaintedButton("-", new RectangleF(minusX, musicY, bw, bh), () =>
            { s.MusicVolume = Clamp01(s.MusicVolume - 0.1f); Apply(true); }));
            _buttons.Add(new PaintedButton("+", new RectangleF(plusX, musicY, bw, bh), () =>
            { s.MusicVolume = Clamp01(s.MusicVolume + 0.1f); Apply(true); }));

            _buttons.Add(new PaintedButton("-", new RectangleF(minusX, sfxY, bw, bh), () =>
            { s.SfxVolume = Clamp01(s.SfxVolume - 0.1f); Apply(false); }));
            _buttons.Add(new PaintedButton("+", new RectangleF(plusX, sfxY, bw, bh), () =>
            { s.SfxVolume = Clamp01(s.SfxVolume + 0.1f); Apply(false); }));

            _buttons.Add(new PaintedButton("Music: On", new RectangleF(cx - 320, musicY, 150, bh), null));
            _buttons.Add(new PaintedButton("SFX: On", new RectangleF(cx - 320, sfxY, 150, bh), null));
            // Toggle actions assigned after creation so the label can be refreshed.
            _buttons[4].OnClick = () => { s.MusicEnabled = !s.MusicEnabled; _buttons[4].Text = "Music: " + (s.MusicEnabled ? "On" : "Off"); Apply(true); };
            _buttons[5].OnClick = () => { s.SfxEnabled = !s.SfxEnabled; _buttons[5].Text = "SFX: " + (s.SfxEnabled ? "On" : "Off"); Apply(false); };
            _buttons[4].Text = "Music: " + (s.MusicEnabled ? "On" : "Off");
            _buttons[5].Text = "SFX: " + (s.SfxEnabled ? "On" : "Off");

            _buttons.Add(new PaintedButton("Back",
                new RectangleF(cx - 110, 470, 220, 52), () => Close()));
        }

        private void Apply(bool isMusic)
        {
            GameSettings.Instance.Save();
            AudioManager.ApplySettings();
            AudioManager.StartMusic();
            if (!isMusic) AudioManager.UiClick();
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));

        private void OnTick(object sender, EventArgs e)
        {
            long now = _clock.ElapsedTicks;
            float dt = _lastTicks == 0 ? 0f : (now - _lastTicks) / (float)Stopwatch.Frequency;
            _lastTicks = now;
            foreach (var b in _buttons) b.Update(dt, _mouse);
            _surface.Invalidate();
        }

        private void OnPaintSurface(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int w = GameConfig.WindowWidth;
            var s = GameSettings.Instance;

            UiTheme.VerticalGradient(g, new Rectangle(0, 0, w, GameConfig.WindowHeight),
                UiTheme.Bg1, UiTheme.Bg0);
            UiTheme.CenterText(g, "SETTINGS", UiTheme.Title, UiTheme.Accent,
                new RectangleF(0, 70, w, 64));

            float cx = w / 2f;
            DrawVolumeBar(g, "MUSIC VOLUME", s.MusicVolume, 220, cx, s.MusicEnabled);
            DrawVolumeBar(g, "SFX VOLUME", s.SfxVolume, 330, cx, s.SfxEnabled);

            foreach (var b in _buttons) b.Draw(g);
        }

        private void DrawVolumeBar(Graphics g, string label, float value, float y, float cx, bool enabled)
        {
            UiTheme.TextShadow(g, label, UiTheme.Subheading, UiTheme.TextPrimary, cx - 320, y - 34);

            var bar = new RectangleF(cx + 130, y + 8, 240, 28);
            UiTheme.FillRounded(g, bar, 10, Color.FromArgb(160, 0, 0, 0));
            if (enabled)
            {
                var fill = new RectangleF(bar.X + 3, bar.Y + 3, (bar.Width - 6) * value, bar.Height - 6);
                UiTheme.FillRounded(g, fill, 8, UiTheme.Leaf);
            }
            UiTheme.DrawRounded(g, bar, 10, UiTheme.PanelBorder);
            string pct = enabled ? $"{(int)(value * 100)}%" : "muted";
            UiTheme.TextShadow(g, pct, UiTheme.Body, UiTheme.TextDim, bar.Right + 12, y + 10);
        }
    }
}
