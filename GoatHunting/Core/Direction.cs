using System;

namespace GoatHunting.Core
{
    /// <summary>
    /// Facing direction. The integer values intentionally match the rows of the player
    /// sprite sheet (Down=0, Left=1, Right=2, Up=3) exactly as the original art expects,
    /// replacing the old "magic" _currentRow integers with something readable.
    /// </summary>
    public enum Direction
    {
        Down = 0,
        Left = 1,
        Right = 2,
        Up = 3
    }

    public static class DirectionExtensions
    {
        public static Vec2 ToVector(this Direction d)
        {
            switch (d)
            {
                case Direction.Down: return new Vec2(0, 1);
                case Direction.Left: return new Vec2(-1, 0);
                case Direction.Right: return new Vec2(1, 0);
                case Direction.Up: return new Vec2(0, -1);
                default: return new Vec2(0, 1);
            }
        }
    }

    /// <summary>A single shared Random instance to avoid the common bug of many
    /// short-lived Random objects seeded with the same clock tick.</summary>
    public static class Rng
    {
        public static readonly Random Shared = new Random();

        public static float NextFloat(float min, float max)
            => (float)(Shared.NextDouble() * (max - min) + min);

        public static float NextFloat() => (float)Shared.NextDouble();
    }
}
