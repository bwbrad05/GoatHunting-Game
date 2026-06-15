using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using GoatHunting.Config;
using GoatHunting.Core;

namespace GoatHunting.Entities
{
    /// <summary>
    /// The hunter the player controls.
    ///
    /// Key improvements over the original Player:
    ///  - Delta-time movement in px/sec (frame-rate independent).
    ///  - The sprite sheet is drawn directly from the cached bitmap via a source rectangle,
    ///    so we no longer allocate a brand-new <see cref="Bitmap"/> every single frame.
    ///  - Shooting cooldown lives here and is expressed in seconds via <see cref="GameConfig"/>.
    ///  - No knowledge of the form or of bullets: it just reports where/which way it fired.
    /// </summary>
    public sealed class Player : Entity
    {
        private readonly Bitmap _sheet;
        private readonly int _frameW;
        private readonly int _frameH;

        private Direction _facing = Direction.Down;
        private int _frame;
        private float _animTimer;
        private float _shootTimer;
        private float _hurtFlash;   // brief red flash when damaged

        public int Health { get; private set; } = GameConfig.PlayerMaxHealth;
        public Direction Facing => _facing;
        public bool IsDead => Health <= 0;

        public event Action<int> HealthChanged;

        public Player(Vec2 position)
            : base(position, GameConfig.PlayerWidth, GameConfig.PlayerHeight)
        {
            _sheet = AssetManager.PlayerSheet;
            _frameW = _sheet.Width / GameConfig.PlayerSpriteColumns;
            _frameH = _sheet.Height / GameConfig.PlayerSpriteRows;
        }

        public void Update(float dt, InputState input, Size worldSize)
        {
            _shootTimer -= dt;
            if (_hurtFlash > 0) _hurtFlash -= dt;

            var move = new Vec2(0, 0);
            if (input.Left) { move.X -= 1; _facing = Direction.Left; }
            if (input.Right) { move.X += 1; _facing = Direction.Right; }
            if (input.Up) { move.Y -= 1; _facing = Direction.Up; }
            if (input.Down) { move.Y += 1; _facing = Direction.Down; }

            bool walking = move.Length() > 0;
            if (walking)
            {
                // Normalising prevents the classic "faster on the diagonal" bug.
                Vec2 step = move.Normalized() * (GameConfig.PlayerSpeed * dt);
                Position += step;
                ClampToWorld(worldSize);

                _animTimer += dt;
                if (_animTimer >= 1f / GameConfig.PlayerAnimationFps)
                {
                    _animTimer = 0f;
                    _frame = (_frame + 1) % GameConfig.PlayerSpriteColumns;
                }
            }
            else
            {
                _frame = 0;
            }
        }

        private void ClampToWorld(Size worldSize)
        {
            if (Position.X < 0) Position.X = 0;
            if (Position.Y < 0) Position.Y = 0;
            if (Position.X + Width > worldSize.Width) Position.X = worldSize.Width - Width;
            if (Position.Y + Height > worldSize.Height) Position.Y = worldSize.Height - Height;
        }

        /// <summary>Attempts to fire. Returns false if still on cooldown.</summary>
        public bool TryFire(out Vec2 origin, out Vec2 direction)
        {
            origin = Center;
            direction = _facing.ToVector();
            if (_shootTimer > 0) return false;
            _shootTimer = GameConfig.ShootCooldownSeconds;
            return true;
        }

        public void TakeDamage(int amount)
        {
            if (IsDead) return;
            Health = Math.Max(0, Health - amount);
            _hurtFlash = 0.25f;
            HealthChanged?.Invoke(Health);
        }

        public override void Draw(Graphics g)
        {
            var src = new Rectangle(_frame * _frameW, (int)_facing * _frameH, _frameW, _frameH);
            var dest = new Rectangle((int)Position.X, (int)Position.Y, Width, Height);

            // Soft contact shadow grounds the sprite.
            using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                g.FillEllipse(shadow, dest.X + 8, dest.Bottom - 12, Width - 16, 14);

            g.DrawImage(_sheet, dest, src, GraphicsUnit.Pixel);

            if (_hurtFlash > 0)
            {
                int alpha = (int)(120 * (_hurtFlash / 0.25f));
                using var flash = new SolidBrush(Color.FromArgb(Math.Max(0, alpha), 255, 40, 40));
                g.FillRectangle(flash, dest);
            }
        }
    }
}
