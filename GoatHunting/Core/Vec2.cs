using System;

namespace GoatHunting.Core
{
    /// <summary>
    /// Minimal 2D vector of floats. Entities now hold sub-pixel float positions so that
    /// slow movement and diagonal motion stay smooth; the renderer rounds to ints only when
    /// drawing. (The original stored positions as the integer Left/Top of a WinForms control,
    /// which caused jittery diagonal movement.)
    /// </summary>
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length() => (float)Math.Sqrt(X * X + Y * Y);

        public Vec2 Normalized()
        {
            float len = Length();
            return len > 0.0001f ? new Vec2(X / len, Y / len) : new Vec2(0, 0);
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);

        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length();
    }
}
