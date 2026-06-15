using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GoatHunting.Config;
using GoatHunting.Persistence;

namespace GoatHunting.UI
{
    /// <summary>
    /// "Hall of Fame" screen (Phase 4 / Phase 8). The original HighScoreForm showed a single
    /// number ("Highest Kill Count: N") in a ListBox. This shows a real persistent top-10
    /// leaderboard alongside lifetime statistics and achievement progress, all in the game's
    /// painted style.
    /// </summary>
    public sealed class HighScoreForm : Form
    {
        private readonly GameSurface _surface = new();
        private readonly System.Windows.Forms.Timer _timer = new();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<PaintedButton> _buttons = new();
        private PointF _mouse;
        private long _lastTicks;

        private readonly List<ScoreEntry> _scores;
        private readonly LifetimeStats _stats;

        public HighScoreForm()
        {
            Text = "Goat Hunting - High Scores";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(GameConfig.WindowWidth, GameConfig.WindowHeight);
            BackColor = UiTheme.Bg0;
            DoubleBuffered = true;

            _scores = HighScoreManager.Load();
            _stats = StatisticsManager.Current;

            _surface.Dock = DockStyle.Fill;
            _surface.Paint += OnPaint2;
            _surface.MouseMove += (s, e) => _mouse = e.Location;
            _surface.MouseClick += (s, e) =>
            {
                foreach (var b in _buttons) if (b.HitTest(e.Location)) { b.Click(); return; }
            };
            Controls.Add(_surface);

            float w = 220, h = 52;
            _buttons.Add(new PaintedButton("Back",
                new RectangleF(GameConfig.WindowWidth / 2f - w / 2f, 568, w, h), () => Close()));

            _timer.Interval = 1000 / 60;
            _timer.Tick += OnTick;
            _timer.Start();
            FormClosed += (s, e) => _timer.Stop();
        }

        private void OnTick(object sender, EventArgs e)
        {
            long now = _clock.ElapsedTicks;
            float dt = _lastTicks == 0 ? 0f : (now - _lastTicks) / (float)Stopwatch.Frequency;
            _lastTicks = now;
            foreach (var b in _buttons) b.Update(dt, _mouse);
            _surface.Invalidate();
        }

        private void OnPaint2(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int w = GameConfig.WindowWidth;

            UiTheme.VerticalGradient(g, new Rectangle(0, 0, w, GameConfig.WindowHeight),
                UiTheme.Bg1, UiTheme.Bg0);
            UiTheme.CenterText(g, "HALL OF FAME", UiTheme.Title, UiTheme.Accent,
                new RectangleF(0, 30, w, 64));

            DrawLeaderboard(g, new RectangleF(40, 110, 400, 430));
            DrawStatsAndAchievements(g, new RectangleF(480, 110, 440, 430));

            foreach (var b in _buttons) b.Draw(g);
        }

        private void DrawLeaderboard(Graphics g, RectangleF panel)
        {
            UiTheme.FillRounded(g, panel, 14, UiTheme.Panel);
            UiTheme.DrawRounded(g, panel, 14, UiTheme.PanelBorder);
            UiTheme.TextShadow(g, "LEADERBOARD", UiTheme.Heading, UiTheme.TextPrimary,
                panel.X + 20, panel.Y + 14);

            float y = panel.Y + 64;
            if (_scores.Count == 0)
            {
                UiTheme.TextShadow(g, "No scores yet. Go hunting!", UiTheme.Body, UiTheme.TextDim,
                    panel.X + 20, y);
                return;
            }

            for (int i = 0; i < _scores.Count; i++)
            {
                var entry = _scores[i];
                Color rankColor = i == 0 ? UiTheme.Accent
                                : i == 1 ? Color.FromArgb(200, 200, 210)
                                : i == 2 ? Color.FromArgb(205, 140, 90)
                                : UiTheme.TextDim;

                UiTheme.TextShadow(g, $"{i + 1}.", UiTheme.BodyBold, rankColor, panel.X + 20, y);
                UiTheme.TextShadow(g, entry.Name, UiTheme.BodyBold, UiTheme.TextPrimary, panel.X + 58, y);
                string score = $"{entry.Score:n0}";
                var size = g.MeasureString(score, UiTheme.BodyBold);
                UiTheme.TextShadow(g, score, UiTheme.BodyBold, rankColor,
                    panel.Right - size.Width - 20, y);
                y += 34;
            }
        }

        private void DrawStatsAndAchievements(Graphics g, RectangleF panel)
        {
            UiTheme.FillRounded(g, panel, 14, UiTheme.Panel);
            UiTheme.DrawRounded(g, panel, 14, UiTheme.PanelBorder);

            UiTheme.TextShadow(g, "LIFETIME STATS", UiTheme.Heading, UiTheme.TextPrimary,
                panel.X + 20, panel.Y + 14);

            float y = panel.Y + 60;
            DrawStatRow(g, panel, "Goats Hunted", $"{_stats.TotalGoats:n0}", ref y);
            DrawStatRow(g, panel, "Lifetime Accuracy", $"{_stats.AccuracyPercent}%", ref y);
            DrawStatRow(g, panel, "Total Playtime", _stats.PlaytimeFormatted, ref y);
            DrawStatRow(g, panel, "Highest Score", $"{_stats.HighestScore:n0}", ref y);
            DrawStatRow(g, panel, "Games Played", $"{_stats.GamesPlayed}", ref y);

            y += 14;
            UiTheme.TextShadow(g, "ACHIEVEMENTS", UiTheme.Subheading, UiTheme.TextPrimary,
                panel.X + 20, y);
            y += 32;

            foreach (var a in AchievementManager.Definitions)
            {
                Color dot = a.Unlocked ? UiTheme.Leaf : Color.FromArgb(80, 90, 80);
                using (var br = new SolidBrush(dot))
                    g.FillEllipse(br, panel.X + 22, y + 4, 12, 12);

                Color titleColor = a.Unlocked ? UiTheme.TextPrimary : UiTheme.TextDim;
                UiTheme.TextShadow(g, a.Title, UiTheme.BodyBold, titleColor, panel.X + 44, y);
                string status = a.Unlocked ? "Unlocked" : "Locked";
                var size = g.MeasureString(status, UiTheme.Small);
                using (var br = new SolidBrush(a.Unlocked ? UiTheme.Leaf : UiTheme.TextDim))
                    g.DrawString(status, UiTheme.Small, br, panel.Right - size.Width - 20, y + 2);
                y += 22;
            }
        }

        private void DrawStatRow(Graphics g, RectangleF panel, string label, string value, ref float y)
        {
            UiTheme.TextShadow(g, label, UiTheme.Body, UiTheme.TextDim, panel.X + 22, y);
            var size = g.MeasureString(value, UiTheme.BodyBold);
            UiTheme.TextShadow(g, value, UiTheme.BodyBold, UiTheme.TextPrimary,
                panel.Right - size.Width - 22, y);
            y += 28;
        }
    }
}
