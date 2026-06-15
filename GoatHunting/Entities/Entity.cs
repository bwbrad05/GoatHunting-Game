using System.Drawing;
using GoatHunting.Core;

namespace GoatHunting.Entities
{
    /// <summary>
    /// Shared base for everything that lives in the play field. Replaces the old model where
    /// each entity owned a heavyweight WinForms <c>PictureBox</c> control. Entities are now
    /// plain objects with a float position; a single surface draws them all in one pass.
    /// </summary>
    public abstract class Entity
    {
        public Vec2 Position;
        public int Width;
        public int Height;
        public bool Active = true;

        protected Entity(Vec2 position, int width, int height)
        {
            Position = position;
            Width = width;
            Height = height;
        }

        public Vec2 Center => new Vec2(Position.X + Width / 2f, Position.Y + Height / 2f);

        public RectangleF Bounds => new RectangleF(Position.X, Position.Y, Width, Height);

        public abstract void Draw(Graphics g);

        protected bool Intersects(Entity other) => Bounds.IntersectsWith(other.Bounds);
    }
}
