using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GoatHunting.Audio;
using GoatHunting.Config;
using GoatHunting.Effects;
using GoatHunting.Entities;
using GoatHunting.Persistence;
using GoatHunting.UI;

namespace GoatHunting.Core
{
    /// <summary>
    /// The heart of the refactor. <c>GameWorld</c> owns the entire gameplay simulation and its
    /// rendering, separated cleanly from the WinForms host (GameForm) which now only deals with
    /// window/state/overlays.
    ///
    /// Responsibilities pulled together here from the old GameForm/Bullet/Goat/GoatSpawner mess:
    ///  - one update loop advances player, goats and a POOLED set of bullets,
    ///  - all collisions are resolved in a single pass (no per-bullet timers),
    ///  - scoring, difficulty, particles, floating text and screen shake are coordinated,
    ///  - everything is drawn onto one double-buffered surface in a single OnPaint.
    /// </summary>
    public sealed class GameWorld
    {
        private readonly Size _size;

        private Player _player;
        private readonly List<Goat> _goats = new List<Goat>();
        private readonly Bullet[] _bullets = new Bullet[GameConfig.BulletPoolSize];

        private readonly ParticleSystem _particles = new ParticleSystem();
        private readonly FloatingTextSystem _floaters = new FloatingTextSystem();
        private readonly ScreenShake _shake = new ScreenShake();

        private readonly SessionStats _session = new SessionStats();
        private ScoreManager _score;
        private readonly DifficultyManager _difficulty = new DifficultyManager();

        private float _spawnTimer;
        private float _achievementTimer;
        private bool _gameOverRaised;

        public SessionStats Session => _session;
        public DifficultyManager Difficulty => _difficulty;
        public bool IsPlayerDead => _player != null && _player.IsDead;

        /// <summary>
        /// Called once when the run ends; awards the accuracy bonus to the final score and
        /// returns the bonus amount so the game-over screen can show it.
        /// </summary>
        public int FinalizeRun() => _score?.FinishAndAwardAccuracyBonus() ?? 0;

        public event Action GameOver;
        public event Action<Achievement> AchievementUnlocked;

        public GameWorld(Size size)
        {
            _size = size;
            for (int i = 0; i < _bullets.Length; i++) _bullets[i] = new Bullet();
        }

        public void Start()
        {
            _session.Reset();
            _score = new ScoreManager(_session);
            _difficulty.Reset();
            _goats.Clear();
            foreach (var b in _bullets) b.Active = false;
            _particles.Clear();
            _floaters.Clear();
            _shake.Reset();
            _spawnTimer = 0.5f;
            _achievementTimer = 0f;
            _gameOverRaised = false;

            _player = new Player(new Vec2(_size.Width / 2f - GameConfig.PlayerWidth / 2f,
                                          _size.Height / 2f - GameConfig.PlayerHeight / 2f));

            for (int i = 0; i < GameConfig.InitialGoatCount; i++) SpawnGoat();
        }

        // ----------------------------------------------------------------- UPDATE
        public void Update(float dt, InputState input)
        {
            if (_gameOverRaised) return;

            _session.TimeSurvived += dt;
            _difficulty.Update(dt);
            _score.Update(dt);
            _player.Update(dt, input, _size);

            HandleShooting(input);
            UpdateBullets(dt);
            UpdateGoats(dt);
            HandleSpawning(dt);

            _particles.Update(dt);
            _floaters.Update(dt);
            _shake.Update(dt);

            PeriodicAchievementCheck(dt);

            if (_player.IsDead && !_gameOverRaised)
            {
                _gameOverRaised = true;
                AudioManager.GameOver();
                _shake.Add(0.8f);
                GameOver?.Invoke();
            }
        }

        private void HandleShooting(InputState input)
        {
            if (!input.IsDown(Keys.Space)) return;
            if (!_player.TryFire(out Vec2 origin, out Vec2 dir)) return;

            var bullet = GetPooledBullet();
            if (bullet == null) return;

            bullet.Launch(origin, dir);
            _score.RegisterShot();
            _particles.MuzzleFlash(origin, dir);
            _shake.Add(0.06f);
            AudioManager.Shoot();
        }

        private Bullet GetPooledBullet()
        {
            foreach (var b in _bullets)
                if (!b.Active) return b;
            return null;
        }

        private void UpdateBullets(float dt)
        {
            foreach (var bullet in _bullets)
            {
                if (!bullet.Active) continue;
                bullet.Update(dt, _size);
                if (!bullet.Active) continue;

                // Resolve collision with goats in the same pass.
                for (int i = 0; i < _goats.Count; i++)
                {
                    var goat = _goats[i];
                    if (!goat.Active) continue;
                    if (!bullet.Bounds.IntersectsWith(goat.Bounds)) continue;

                    bool headshot = bullet.Center.Y <= goat.HeadZone.Bottom;
                    KillGoat(goat, headshot);
                    bullet.Active = false;
                    break;
                }
            }
        }

        private void KillGoat(Goat goat, bool headshot)
        {
            goat.Active = false;
            var result = _score.RegisterKill(headshot);

            _particles.Hit(goat.Center);
            _particles.Death(goat.Center);
            _shake.Add(headshot ? GameConfig.ScreenShakeOnKill + 0.1f : GameConfig.ScreenShakeOnKill);

            AudioManager.Kill();
            if (result.StreakBonus) AudioManager.Combo();

            // Score popup.
            Color popColor = headshot ? UiTheme.Accent : UiTheme.TextPrimary;
            string label = headshot ? $"HEADSHOT +{result.Points}" : $"+{result.Points}";
            _floaters.Add(goat.Center, label, popColor, headshot ? 1.3f : 1f);

            if (result.ComboCount >= 2)
                _floaters.Add(new Vec2(goat.Center.X, goat.Center.Y - 22),
                              $"COMBO x{result.ComboCount}", UiTheme.Leaf, 0.9f, 0.8f);

            if (result.StreakBonus)
                _floaters.Add(new Vec2(goat.Center.X, goat.Center.Y - 44),
                              $"STREAK +{result.StreakBonusPoints}", UiTheme.Accent, 1.2f);

            CheckAchievements();
        }

        private void UpdateGoats(float dt)
        {
            Vec2 playerCenter = _player.Center;
            for (int i = _goats.Count - 1; i >= 0; i--)
            {
                var goat = _goats[i];
                if (!goat.Active) { _goats.RemoveAt(i); continue; }

                goat.Update(dt, playerCenter);

                int dmg = goat.TryContactDamage(_player);
                if (dmg > 0)
                {
                    _player.TakeDamage(dmg);
                    _shake.Add(GameConfig.ScreenShakeOnPlayerHurt);
                    AudioManager.Hit();
                }
            }
        }

        private void HandleSpawning(float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer > 0) return;
            _spawnTimer = _difficulty.CurrentSpawnInterval;

            if (CountAlive() >= _difficulty.MaxAliveGoats) return;
            SpawnGoat();
            // Occasionally spawn a pair once difficulty has ramped up.
            if (_difficulty.Progress01 > 0.4f && Rng.NextFloat() < 0.4f &&
                CountAlive() < _difficulty.MaxAliveGoats)
                SpawnGoat();
        }

        private int CountAlive()
        {
            int n = 0;
            foreach (var g in _goats) if (g.Active) n++;
            return n;
        }

        private void SpawnGoat()
        {
            Vec2 pos = RandomSpawnPosition();
            var goat = new Goat(pos, _difficulty.CurrentGoatSpeed, _difficulty.PickBehavior());
            _goats.Add(goat);
            _particles.Spawn(goat.Center);
        }

        private Vec2 RandomSpawnPosition()
        {
            // Spawn anywhere, but not right on top of the player.
            Vec2 playerCenter = _player?.Center ?? new Vec2(_size.Width / 2f, _size.Height / 2f);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float x = Rng.NextFloat(0, _size.Width - GameConfig.GoatWidth);
                float y = Rng.NextFloat(0, _size.Height - GameConfig.GoatHeight);
                var pos = new Vec2(x, y);
                if (Vec2.Distance(pos, playerCenter) > 180f) return pos;
            }
            return new Vec2(Rng.NextFloat(0, _size.Width - GameConfig.GoatWidth), 0);
        }

        // ----------------------------------------------------------- ACHIEVEMENTS
        private void PeriodicAchievementCheck(float dt)
        {
            _achievementTimer += dt;
            if (_achievementTimer < 1f) return;
            _achievementTimer = 0f;
            CheckAchievements();
        }

        private void CheckAchievements()
        {
            var unlocked = AchievementManager.Evaluate(_session);
            foreach (var a in unlocked)
            {
                AudioManager.Achievement();
                AchievementUnlocked?.Invoke(a);
            }
        }

        // --------------------------------------------------------------- RENDER
        public void Draw(Graphics g)
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var state = g.Save();
            PointF shake = _shake.Offset;
            g.TranslateTransform(shake.X, shake.Y);

            DrawBackground(g);
            foreach (var goat in _goats) goat.Draw(g);
            foreach (var bullet in _bullets) bullet.Draw(g);
            _player?.Draw(g);
            _particles.Draw(g);
            _floaters.Draw(g);

            g.Restore(state); // HUD is drawn without shake so it stays readable.

            DrawHud(g);
        }

        private void DrawBackground(Graphics g)
        {
            var bg = AssetManager.Background;
            if (bg != null)
                g.DrawImage(bg, new Rectangle(0, 0, _size.Width, _size.Height));
            else
                UiTheme.VerticalGradient(g, new Rectangle(0, 0, _size.Width, _size.Height),
                                         UiTheme.Bg1, UiTheme.Bg0);

            // Subtle vignette for depth.
            using var vignette = new SolidBrush(Color.FromArgb(40, 0, 0, 0));
            g.FillRectangle(vignette, 0, 0, _size.Width, 60);
        }

        private void DrawHud(Graphics g)
        {
            // --- Health bar (top-left) ---
            var healthArea = new RectangleF(16, 14, 220, 22);
            UiTheme.FillRounded(g, healthArea, 8, Color.FromArgb(180, 20, 20, 20));
            float pct = Math.Max(0f, _player.Health / (float)GameConfig.PlayerMaxHealth);
            Color hc = pct > 0.35f ? UiTheme.HealthGood : UiTheme.HealthLow;
            if (pct > 0)
            {
                var fill = new RectangleF(healthArea.X + 2, healthArea.Y + 2,
                                          (healthArea.Width - 4) * pct, healthArea.Height - 4);
                UiTheme.FillRounded(g, fill, 6, hc);
            }
            UiTheme.DrawRounded(g, healthArea, 8, UiTheme.PanelBorder);
            UiTheme.TextShadow(g, $"HP {_player.Health}", UiTheme.Small, UiTheme.TextPrimary,
                               healthArea.X + 8, healthArea.Y + 3);

            // --- Score + kills (top-right) ---
            string score = $"{_session.Score:n0}";
            var scoreSize = g.MeasureString(score, UiTheme.HudBig);
            UiTheme.TextShadow(g, score, UiTheme.HudBig, UiTheme.Accent,
                               _size.Width - scoreSize.Width - 18, 10);
            string kills = $"Goats: {_session.GoatsKilled}   Acc: {_session.AccuracyPercent}%";
            var killSize = g.MeasureString(kills, UiTheme.Small);
            UiTheme.TextShadow(g, kills, UiTheme.Small, UiTheme.TextDim,
                               _size.Width - killSize.Width - 18, 44);

            // --- Level + time (top-center) ---
            string info = $"Level: {_difficulty.LevelName}   {_session.TimeSurvived:0}s";
            var infoSize = g.MeasureString(info, UiTheme.Small);
            UiTheme.TextShadow(g, info, UiTheme.Small, UiTheme.TextDim,
                               (_size.Width - infoSize.Width) / 2f, 16);

            // --- Combo meter (appears while a combo is live) ---
            if (_score != null && _score.ComboCount >= 2)
            {
                string combo = $"COMBO x{_score.ComboCount}  ({_score.Multiplier:0.0}×)";
                var cs = g.MeasureString(combo, UiTheme.Subheading);
                float cx = (_size.Width - cs.Width) / 2f;
                UiTheme.TextShadow(g, combo, UiTheme.Subheading, UiTheme.Leaf, cx, 40);

                var meter = new RectangleF(cx, 40 + cs.Height + 2, cs.Width, 6);
                UiTheme.FillRounded(g, meter, 3, Color.FromArgb(120, 0, 0, 0));
                var fill = new RectangleF(meter.X, meter.Y,
                                          meter.Width * _score.ComboTimeRemaining01, meter.Height);
                UiTheme.FillRounded(g, fill, 3, UiTheme.Leaf);
            }
        }
    }
}
