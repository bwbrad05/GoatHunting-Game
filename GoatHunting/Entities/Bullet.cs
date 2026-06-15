using System.Drawing;
using System.Drawing.Drawing2D;
using GoatHunting.Config;
using GoatHunting.Core;

namespace GoatHunting.Entities
{
    /// <summary>
    /// A projectile. The original Bullet owned a PictureBox AND its own
    /// <c>System.Windows.Forms.Timer</c> — so firing rapidly created a swarm of timers and
    /// controls. Bullets are now lightweight, pooled, advanced by the shared game loop, and
    /// drawn procedurally (a glowing tracer) so no extra art asset is needed.
    /// </summary>
    public sealed class Bullet : Entity
    {
        public Vec2 Velocity;

        public Bullet() : base(new Vec2(0, 0), GameConfig.BulletWidth, GameConfig.BulletHeight)
        {
            Active = false;
        }

        /// <summary>Re-arms a pooled bullet instead of allocating a new one.</summary>
        public void Launch(Vec2 origin, Vec2 direction)
        {
            Position = new Vec2(origin.X - Width / 2f, origin.Y - Height / 2f);
            Velocity = direction.Normalized() * GameConfig.BulletSpeed;
            Active = true;
        }

        public void Update(float dt, Size worldSize)
        {
            if (!Active) return;
            Position += Velocity * dt;

            if (Position.X + Width < 0 || Position.X > worldSize.Width ||
                Position.Y + Height < 0 || Position.Y > worldSize.Height)
            {
                Active = false;
            }
        }

        public override void Draw(Graphics g)
        {
            if (!Active) return;
            var c = Center;

            // Outer glow.
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(c.X - 9, c.Y - 9, 18, 18);
                using var glow = new PathGradientBrush(path)
                {
                    CenterColor = Color.FromArgb(180, 255, 230, 120),
                    SurroundColors = new[] { Color.FromArgb(0, 255, 200, 60) }
                };
                g.FillEllipse(glow, c.X - 9, c.Y - 9, 18, 18);
            }

            // Core.
            using var core = new SolidBrush(Color.FromArgb(255, 255, 245, 200));
            g.FillEllipse(core, c.X - 4, c.Y - 4, 8, 8);
        }
    }
}
