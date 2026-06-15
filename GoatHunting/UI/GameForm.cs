using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GoatHunting.Audio;
using GoatHunting.Config;
using GoatHunting.Core;
using GoatHunting.Persistence;

namespace GoatHunting.UI
{
    /// <summary>
    /// Hosts the running game. Compared with the original 400-line GameForm "god class", this
    /// form is deliberately thin: it owns the window, the fixed-timestep-ish delta loop, the
    /// high-level state machine (Playing / Paused / Settings / GameOver) and the painted
    /// overlays. ALL gameplay lives in <see cref="GameWorld"/>. This is the Single
    /// Responsibility Principle applied at the screen level.
    /// </summary>
    public sealed class GameForm : Form
    {
        private enum PlayState { Playing, Paused, Settings, GameOver }

        private readonly GameSurface _surface;
        private readonly System.Windows.Forms.Timer _loop;
        private readonly Stopwatch _watch = new Stopwatch();
        private readonly GameWorld _world;
        private readonly InputState _input = new InputState();

        private PlayState _state = PlayState.Playing;
        private PointF _mouse;

        private readonly List<PaintedButton> _pauseButtons = new();
        private readonly List<PaintedButton> _settingsButtons = new();
        private readonly List<PaintedButton> _gameOverButtons = new();

        // Game-over / leaderboard.
        private bool _runFinalised;
        private int _accuracyBonus;
        private bool _scoreQualifies;
        private bool _scoreSaved;
        private string _nameEntry = "";

        // Achievement toasts.
        private sealed class Toast { public string Title; public string Desc; public float Life; }
        private readonly List<Toast> _toasts = new();

        public GameForm()
        {
            Text = "Goat Hunting";
            ClientSize = GameConfig.WindowSize;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            KeyPreview = true;
            BackColor = Color.Black;

            _surface = new GameSurface { Dock = DockStyle.Fill };
            _surface.Paint += OnSurfacePaint;
            _surface.MouseMove += (s, e) => _mouse = e.Location;
            _surface.MouseDown += OnSurfaceMouseDown;
            Controls.Add(_surface);

            _world = new GameWorld(GameConfig.WindowSize);
            _world.GameOver += OnGameOver;
            _world.AchievementUnlocked += OnAchievementUnlocked;

            BuildOverlayButtons();

            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
            KeyPress += OnKeyPress;
            FormClosed += (s, e) => { _loop.Stop(); AudioManager.StopMusic(); };

            _world.Start();
            AudioManager.StartMusic();

            _loop = new System.Windows.Forms.Timer { Interval = 1000 / GameConfig.TargetFps };
            _loop.Tick += OnTick;
            _watch.Start();
            _loop.Start();
        }

        // ------------------------------------------------------------- GAME LOOP
        private void OnTick(object sender, EventArgs e)
        {
            float dt = (float)_watch.Elapsed.TotalSeconds;
            _watch.Restart();
            if (dt > 0.05f) dt = 0.05f; // clamp after stalls / alt-tab

            if (_state == PlayState.Playing)
                _world.Update(dt, _input);

            UpdateToasts(dt);
            UpdateActiveButtons(dt);
            _surface.Invalidate();
        }

        private void UpdateActiveButtons(float dt)
        {
            var list = CurrentButtons();
            if (list == null) return;
            foreach (var b in list) b.Update(dt, _mouse);
        }

        private List<PaintedButton> CurrentButtons()
        {
            switch (_state)
            {
                case PlayState.Paused: return _pauseButtons;
                case PlayState.Settings: return _settingsButtons;
                case PlayState.GameOver: return _gameOverButtons;
                default: return null;
            }
        }

        // --------------------------------------------------------------- INPUT
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_state == PlayState.Playing) EnterPause();
                else if (_state == PlayState.Paused) ResumeGame();
                else if (_state == PlayState.Settings) { _state = PlayState.Paused; }
                e.Handled = true;
                return;
            }

            if (_state == PlayState.Playing)
            {
                _input.Press(e.KeyCode);
                // Stop arrow keys from moving focus / scrolling.
                if (IsGameKey(e.KeyCode)) e.Handled = true;
            }
            else if (_state == PlayState.GameOver && e.KeyCode == Keys.Enter)
            {
                SaveScoreIfNeeded();
                Restart();
            }
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (_state == PlayState.Playing) _input.Release(e.KeyCode);
        }

        private void OnKeyPress(object sender, KeyPressEventArgs e)
        {
            if (_state != PlayState.GameOver || !_scoreQualifies || _scoreSaved) return;

            if (char.IsLetterOrDigit(e.KeyChar) || e.KeyChar == ' ')
            {
                if (_nameEntry.Length < 12) _nameEntry += e.KeyChar;
            }
            else if (e.KeyChar == '\b' && _nameEntry.Length > 0)
            {
                _nameEntry = _nameEntry.Substring(0, _nameEntry.Length - 1);
            }
        }

        private static bool IsGameKey(Keys k) =>
            k is Keys.Left or Keys.Right or Keys.Up or Keys.Down
              or Keys.A or Keys.W or Keys.S or Keys.D or Keys.Space;

        private void OnSurfaceMouseDown(object sender, MouseEventArgs e)
        {
            var list = CurrentButtons();
            if (list == null) return;
            foreach (var b in list)
            {
                if (b.HitTest(e.Location)) { b.Click(); break; }
            }
        }

        // ------------------------------------------------------------- STATE
        private void EnterPause()
        {
            _state = PlayState.Paused;
            _input.Clear();
        }

        private void ResumeGame()
        {
            _state = PlayState.Playing;
            _watch.Restart();
        }

        private void Restart()
        {
            _runFinalised = false;
            _accuracyBonus = 0;
            _scoreQualifies = false;
            _scoreSaved = false;
            _nameEntry = "";
            _toasts.Clear();
            _input.Clear();
            _world.Start();
            AudioManager.StartMusic();
            _state = PlayState.Playing;
            _watch.Restart();
        }

        private void GoToMainMenu()
        {
            Close();
        }

        private void OnGameOver()
        {
            if (_runFinalised) return;
            _runFinalised = true;

            _accuracyBonus = _world.FinalizeRun();
            StatisticsManager.RecordGame(_world.Session);
            _scoreQualifies = HighScoreManager.Qualifies(_world.Session.Score);
            _nameEntry = "";
            _state = PlayState.GameOver;
            AudioManager.StopMusic();
        }

        private void SaveScoreIfNeeded()
        {
            if (_scoreQualifies && !_scoreSaved)
            {
                string name = string.IsNullOrWhiteSpace(_nameEntry) ? "Hunter" : _nameEntry;
                HighScoreManager.Add(name, _world.Session.Score);
                _scoreSaved = true;
            }
        }

        private void OnAchievementUnlocked(Achievement a)
        {
            _toasts.Add(new Toast { Title = a.Title, Desc = a.Description, Life = 3.2f });
        }

        private void UpdateToasts(float dt)
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toasts[i].Life -= dt;
                if (_toasts[i].Life <= 0) _toasts.RemoveAt(i);
            }
        }

        // --------------------------------------------------------------- BUTTONS
        private void BuildOverlayButtons()
        {
            float cx = GameConfig.WindowWidth / 2f;
            float w = 260, h = 52, gap = 14;

            // Pause menu.
            float y = 250;
            _pauseButtons.Add(new PaintedButton("Resume", Centered(cx, y, w, h), ResumeGame));
            _pauseButtons.Add(new PaintedButton("Restart", Centered(cx, y += h + gap, w, h), Restart));
            _pauseButtons.Add(new PaintedButton("Settings", Centered(cx, y += h + gap, w, h),
                () => _state = PlayState.Settings));
            _pauseButtons.Add(new PaintedButton("Main Menu", Centered(cx, y += h + gap, w, h), GoToMainMenu));
            _pauseButtons.Add(new PaintedButton("Quit", Centered(cx, y += h + gap, w, h),
                () => Application.Exit(), UiTheme.Danger));

            // Settings overlay.
            BuildSettingsButtons(cx);

            // Game over.
            float gy = 430;
            _gameOverButtons.Add(new PaintedButton("Play Again",
                new RectangleF(cx - w - 8, gy, w, h), () => { SaveScoreIfNeeded(); Restart(); }));
            _gameOverButtons.Add(new PaintedButton("Main Menu",
                new RectangleF(cx + 8, gy, w, h), () => { SaveScoreIfNeeded(); GoToMainMenu(); }));
        }

        private void BuildSettingsButtons(float cx)
        {
            var s = GameSettings.Instance;
            float w = 56, h = 44;
            float rowMusic = 250, rowSfx = 330;
            float minus = cx + 40, plus = cx + 150;

            _settingsButtons.Add(new PaintedButton("-", new RectangleF(minus, rowMusic, w, h), () =>
            {
                s.MusicVolume = Clamp01(s.MusicVolume - 0.1f); ApplyAudio();
            }));
            _settingsButtons.Add(new PaintedButton("+", new RectangleF(plus, rowMusic, w, h), () =>
            {
                s.MusicVolume = Clamp01(s.MusicVolume + 0.1f); ApplyAudio();
            }));
            _settingsButtons.Add(new PaintedButton("-", new RectangleF(minus, rowSfx, w, h), () =>
            {
                s.SfxVolume = Clamp01(s.SfxVolume - 0.1f); ApplyAudio();
            }));
            _settingsButtons.Add(new PaintedButton("+", new RectangleF(plus, rowSfx, w, h), () =>
            {
                s.SfxVolume = Clamp01(s.SfxVolume + 0.1f); ApplyAudio();
            }));
            _settingsButtons.Add(new PaintedButton("Back",
                Centered(cx, 430, 220, 50), () => _state = PlayState.Paused));
        }

        private void ApplyAudio()
        {
            GameSettings.Instance.Save();
            AudioManager.ApplySettings();
            if (_state != PlayState.GameOver) AudioManager.StartMusic();
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        private static RectangleF Centered(float cx, float y, float w, float h)
            => new RectangleF(cx - w / 2f, y, w, h);

        // --------------------------------------------------------------- RENDER
        private void OnSurfacePaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            _world.Draw(g);

            switch (_state)
            {
                case PlayState.Paused: DrawPause(g); break;
                case PlayState.Settings: DrawSettings(g); break;
                case PlayState.GameOver: DrawGameOver(g); break;
            }

            DrawToasts(g);
        }

        private void Dim(Graphics g, int alpha = 170)
        {
            using var b = new SolidBrush(Color.FromArgb(alpha, 8, 12, 10));
            g.FillRectangle(b, 0, 0, GameConfig.WindowWidth, GameConfig.WindowHeight);
        }

        private void DrawPause(Graphics g)
        {
            Dim(g);
            UiTheme.CenterText(g, "PAUSED", UiTheme.Title, UiTheme.TextPrimary,
                new RectangleF(0, 130, GameConfig.WindowWidth, 80));
            foreach (var b in _pauseButtons) b.Draw(g);
        }

        private void DrawSettings(Graphics g)
        {
            Dim(g);
            var s = GameSettings.Instance;
            UiTheme.CenterText(g, "SETTINGS", UiTheme.Title, UiTheme.TextPrimary,
                new RectangleF(0, 120, GameConfig.WindowWidth, 80));

            float cx = GameConfig.WindowWidth / 2f;
            DrawVolumeRow(g, "Music", s.MusicVolume, 250, cx);
            DrawVolumeRow(g, "SFX", s.SfxVolume, 330, cx);

            foreach (var b in _settingsButtons) b.Draw(g);
        }

        private void DrawVolumeRow(Graphics g, string label, float value, float y, float cx)
        {
            UiTheme.TextShadow(g, label, UiTheme.Subheading, UiTheme.TextPrimary, cx - 240, y + 8);

            // Level bar between the - and + buttons.
            var bar = new RectangleF(cx - 170, y + 14, 200, 16);
            UiTheme.FillRounded(g, bar, 8, Color.FromArgb(160, 0, 0, 0));
            var fill = new RectangleF(bar.X + 2, bar.Y + 2, (bar.Width - 4) * value, bar.Height - 4);
            UiTheme.FillRounded(g, fill, 6, UiTheme.Leaf);
            UiTheme.TextShadow(g, $"{(int)(value * 100)}%", UiTheme.Small, UiTheme.TextDim,
                cx + 215, y + 12);
        }

        private void DrawGameOver(Graphics g)
        {
            Dim(g, 195);
            var stats = _world.Session;
            int w = GameConfig.WindowWidth;

            UiTheme.CenterText(g, "GAME OVER", UiTheme.Title, UiTheme.Danger,
                new RectangleF(0, 60, w, 70));

            // Final score.
            UiTheme.CenterText(g, $"{stats.Score:n0}", UiTheme.HudBig, UiTheme.Accent,
                new RectangleF(0, 140, w, 36));
            UiTheme.CenterText(g, "FINAL SCORE", UiTheme.Small, UiTheme.TextDim,
                new RectangleF(0, 176, w, 18));

            // Stat grid.
            string[,] rows =
            {
                { "Goats Hunted", $"{stats.GoatsKilled}" },
                { "Accuracy", $"{stats.AccuracyPercent}%  ({stats.ShotsHit}/{stats.ShotsFired})" },
                { "Best Combo", $"x{stats.BestCombo}" },
                { "Headshots", $"{stats.Headshots}" },
                { "Time Survived", $"{stats.TimeSurvived:0}s" },
                { "Accuracy Bonus", $"+{_accuracyBonus:n0}" },
            };
            float y = 210;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                UiTheme.TextShadow(g, rows[i, 0], UiTheme.Body, UiTheme.TextDim, w / 2f - 200, y);
                var valSize = g.MeasureString(rows[i, 1], UiTheme.BodyBold);
                UiTheme.TextShadow(g, rows[i, 1], UiTheme.BodyBold, UiTheme.TextPrimary,
                    w / 2f + 200 - valSize.Width, y);
                y += 28;
            }

            // High-score name entry.
            if (_scoreQualifies && !_scoreSaved)
            {
                UiTheme.CenterText(g, "NEW HIGH SCORE!  Type your name + Enter", UiTheme.Small,
                    UiTheme.Accent, new RectangleF(0, y + 4, w, 18));
                var box = new RectangleF(w / 2f - 130, y + 26, 260, 34);
                UiTheme.FillRounded(g, box, 8, Color.FromArgb(200, 0, 0, 0));
                UiTheme.DrawRounded(g, box, 8, UiTheme.Accent);
                string shown = _nameEntry + ((DateTime.Now.Millisecond / 500) % 2 == 0 ? "|" : "");
                UiTheme.CenterText(g, shown.Length == 0 ? "Hunter" : shown, UiTheme.Subheading,
                    UiTheme.TextPrimary, box);
            }
            else if (_scoreSaved)
            {
                UiTheme.CenterText(g, "Score saved to leaderboard!", UiTheme.Small,
                    UiTheme.Leaf, new RectangleF(0, y + 8, w, 18));
            }

            foreach (var b in _gameOverButtons) b.Draw(g);
        }

        private void DrawToasts(Graphics g)
        {
            float y = 70;
            foreach (var t in _toasts)
            {
                float alpha = Math.Min(1f, t.Life) * Math.Min(1f, (3.2f - t.Life) * 4f);
                int a = (int)(230 * Math.Max(0f, alpha));
                var r = new RectangleF(GameConfig.WindowWidth - 320, y, 300, 60);
                UiTheme.FillRounded(g, r, 10, Color.FromArgb(a, 24, 34, 28));
                UiTheme.DrawRounded(g, r, 10, Color.FromArgb(a, UiTheme.Accent), 1.5f);
                using (var br = new SolidBrush(Color.FromArgb(a, UiTheme.Accent)))
                    g.DrawString("ACHIEVEMENT  -  " + t.Title, UiTheme.BodyBold, br, r.X + 12, r.Y + 8);
                using (var br = new SolidBrush(Color.FromArgb(a, UiTheme.TextDim)))
                    g.DrawString(t.Desc, UiTheme.Small, br, r.X + 12, r.Y + 32);
                y += 70;
            }
        }
    }
}
