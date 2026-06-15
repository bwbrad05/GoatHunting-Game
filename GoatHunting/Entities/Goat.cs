using System;
using System.Drawing;
using GoatHunting.Config;
using GoatHunting.Core;

namespace GoatHunting.Entities
{
    /// <summary>
    /// An enemy goat. Compared with the original Goat class this version:
    ///  - Has no PictureBox and no per-goat WinForms timer (the world drives everything).
    ///  - Delegates movement to an <see cref="IGoatBehavior"/> strategy for varied AI.
    ///  - Tracks its own contact-damage cooldown with a simple float timer instead of a Timer.
    ///  - Exposes a head zone so the bullet logic can award headshot bonuses.
    /// </summary>
    public sealed class Goat : Entity
    {
        public float Speed;
        public IGoatBehavior Behavior;

        // Used by the wandering/flanking behaviours.
        public float WanderPhase;
        public float WanderSpeed;
        public float FlankSide;

        private float _contactCooldown;
        private float _spawnScale; // 0..1 grow-in animation when the goat appears

        public Goat(Vec2 position, float speed, IGoatBehavior behavior)
            : base(position, GameConfig.GoatWidth, GameConfig.GoatHeight)
        {
            Speed = speed;
            Behavior = behavior;
            WanderSpeed = Rng.NextFloat(3.5f, 6.0f);
            WanderPhase = Rng.NextFloat(0f, 6.28f);
            FlankSide = Rng.Shared.Next(2) == 0 ? -1f : 1f;
            _spawnScale = 0f;
        }

        /// <summary>The upper portion of the goat that counts as a headshot.</summary>
        public RectangleF HeadZone
        {
            get
            {
                float h = Height * GameConfig.HeadshotZoneRatio;
                return new RectangleF(Position.X, Position.Y, Width, h);
            }
        }

        public void Update(float dt, Vec2 playerCenter)
        {
            if (!Active) return;
            if (_spawnScale < 1f) _spawnScale = Math.Min(1f, _spawnScale + dt * 4f);
            if (_contactCooldown > 0) _contactCooldown -= dt;
            Behavior.Move(this, playerCenter, dt);
        }

        /// <summary>
        /// Returns the contact damage if the goat is currently touching the player and not on
        /// cooldown; otherwise 0. The cooldown stops a goat draining all health in one frame.
        /// </summary>
        public int TryContactDamage(Player player)
        {
            if (!Active || _contactCooldown > 0) return 0;
            if (!Bounds.IntersectsWith(player.Bounds)) return 0;
            _contactCooldown = GameConfig.GoatContactCooldownSeconds;
            return GameConfig.GoatContactDamage;
        }

        public override void Draw(Graphics g)
        {
            if (!Active) return;

            var bmp = AssetManager.Goat;

            // Spawn "pop-in" scaling for a little life.
            float scale = 0.6f + 0.4f * _spawnScale;
            int w = (int)(Width * scale);
            int h = (int)(Height * scale);
            int x = (int)(Position.X + (Width - w) / 2f);
            int y = (int)(Position.Y + (Height - h) / 2f);

            using (var shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                g.FillEllipse(shadow, x + 6, y + h - 10, w - 12, 10);

            g.DrawImage(bmp, new Rectangle(x, y, w, h));
        }
    }
}
