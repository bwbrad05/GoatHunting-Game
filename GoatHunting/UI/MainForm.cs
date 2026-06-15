using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GoatHunting.Audio;
using GoatHunting.Config;
using GoatHunting.Core;
using GoatHunting.Persistence;

namespace GoatHunting.UI
{
    /// <summary>
    /// The polished landing screen. The original menu was three flat grey <c>Button</c> controls
    /// on a plain background; this version paints everything onto a single double-buffered
    /// surface so we get an animated title, hover-reactive buttons, a soft vignette and a live
    /// "best score" readout. All menus in the game share this same painted style for a
    /// consistent, professional look.
    /// </summary>
    public sealed class MainForm : Form
    {
        private readonly GameSurface _surface = new();
        private readonly System.Windows.Forms.Timer _timer = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<PaintedButton> _buttons = new();

        private PointF _mouse;
        private float _time;          // total seconds, used for idle animations
        private long _lastTicks;

        public MainForm()
        {
            Text = "Goat Hunting";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(GameConfig.WindowWidth, GameConfig.WindowHeight);
            BackColor = UiTheme.Bg0;
            DoubleBuffered = true;

            _surface.Dock = DockStyle.Fill;
            _surface.Paint += OnSurfacePaint;
            _surface.MouseMove += (s, e) => _mouse = e.Location;
            _surface.MouseClick += OnSurfaceClick;
            Controls.Add(_surface);

            BuildButtons();

            _timer.Interval = 1000 / GameConfig.TargetFps;
            _timer.Tick += OnTick;
            _timer.Start();

            // Start background music once we have a window up (honours saved settings).
            AudioManager.StartMusic();
        }

        private void BuildButtons()
        {
            float w = 280, h = 56, gap = 16;
            float cx = GameConfig.WindowWidth / 2f - w / 2f;
            float startY = 300;

            _buttons.Add(new PaintedButton("START HUNT",
                new RectangleF(cx, startY, w, h), StartGame, UiTheme.Accent));
            _buttons.Add(new PaintedButton("HIGH SCORES",
                new RectangleF(cx, startY + (h + gap), w, h), OpenHighScores, UiTheme.Leaf));
            _buttons.Add(new PaintedButton("SETTINGS",
                new RectangleF(cx, startY + (h + gap) * 2, w, h), OpenSettings, UiTheme.Leaf));
            _buttons.Add(new PaintedButton("EXIT",
                new RectangleF(cx, startY + (h + gap) * 3, w, h), () => Close(), UiTheme.Danger));
        }

        private void OnTick(object sender, EventArgs e)
        {
            long now = _clock.ElapsedTicks;
            float dt = _lastTicks == 0 ? 0f : (now - _lastTicks) / (float)Stopwatch.Frequency;
            _lastTicks = now;
            _time += dt;

            foreach (var b in _buttons) b.Update(dt, _mouse);
            _surface.Invalidate();
        }

        private void OnSurfaceClick(object sender, MouseEventArgs e)
        {
            foreach (var b in _buttons)
                if (b.HitTest(e.Location)) { b.Click(); return; }
        }

        private void StartGame()
        {
            _timer.Stop();
            using var game = new GameForm();
            Hide();
            game.ShowDialog(this);
            Show();
            // Returning from a run: refresh and resume menu animation/music.
            _lastTicks = 0;
            _timer.Start();
            AudioManager.StartMusic();
        }

        private void OpenHighScores()
        {
            using var f = new HighScoreForm();
            f.ShowDialog(this);
        }

        private void OpenSettings()
        {
            using var f = new SettingsForm();
            f.ShowDialog(this);
        }

        private void OnSurfacePaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = _surface.Width, h = _surface.Height;

            DrawBackdrop(g, w, h);

            // --- Animated title -------------------------------------------------
            float bob = (float)Math.Sin(_time * 1.8f) * 6f;
            var titleRect = new RectangleF(0, 120 + bob, w, 70);
            UiTheme.CenterText(g, "GOAT HUNTING", UiTheme.Title, UiTheme.Accent, titleRect);

            var subRect = new RectangleF(0, 195 + bob, w, 30);
            UiTheme.CenterText(g, "A Hunting Arcade Shooter", UiTheme.Subheading, UiTheme.TextDim, subRect);

            // --- Buttons --------------------------------------------------------
            foreach (var b in _buttons) b.Draw(g);

            // --- Footer: best score + version ----------------------------------
            int best = HighScoreManager.Best();
            string bestText = best > 0 ? $"Best Score: {best:N0}" : "No scores yet - be the first!";
            UiTheme.CenterText(g, bestText, UiTheme.Body, UiTheme.Leaf,
                new RectangleF(0, h - 70, w, 24));

            using var verBrush = new SolidBrush(UiTheme.TextDim);
            g.DrawString("v2.0", UiTheme.Small, verBrush, w - 42, h - 26);
            g.DrawString("Arrow Keys / WASD to move  -  Space to shoot",
                UiTheme.Small, verBrush, 14, h - 26);
        }

        private void DrawBackdrop(Graphics g, int w, int h)
        {
            // Try the in-game forest background, dimmed; fall back to a gradient.
            var bg = AssetManager.Background;
            if (bg != null)
            {
                g.DrawImage(bg, 0, 0, w, h);
                using var dim = new SolidBrush(Color.FromArgb(150, 12, 18, 14));
                g.FillRectangle(dim, 0, 0, w, h);
            }
            else
            {
                UiTheme.VerticalGradient(g, new Rectangle(0, 0, w, h), UiTheme.Bg1, UiTheme.Bg0);
            }

            // Vignette for focus.
            using var path = new GraphicsPath();
            path.AddEllipse(-w * 0.25f, -h * 0.25f, w * 1.5f, h * 1.5f);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(0, 0, 0, 0),
                SurroundColors = new[] { Color.FromArgb(170, 0, 0, 0) }
            };
            g.FillRectangle(pgb, 0, 0, w, h);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            AudioManager.StopMusic();
            base.OnFormClosed(e);
        }
    }
}
