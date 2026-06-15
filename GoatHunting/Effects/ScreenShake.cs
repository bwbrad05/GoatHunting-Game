using System;
using System.Drawing;
using GoatHunting.Core;

namespace GoatHunting.Effects
{
    /// <summary>
    /// Trauma-based screen shake. Events add "trauma" (0..1); the offset each frame is
    /// proportional to trauma squared, which gives a punchy hit that settles quickly. The
    /// renderer translates the whole scene by <see cref="Offset"/>. Adds game-feel to hits,
    /// kills and taking damage (Phase 3).
    /// </summary>
    public sealed class ScreenShake
    {
        private float _trauma;
        private float _time;
        private const float MaxOffset = 16f;
        private const float Decay = 1.6f;

        public void Add(float amount)
        {
            _trauma = Math.Min(1f, _trauma + amount);
        }

        public void Update(float dt)
        {
            _time += dt;
            _trauma = Math.Max(0f, _trauma - Decay * dt);
        }

        public PointF Offset
        {
            get
            {
                if (_trauma <= 0f) return PointF.Empty;
                float magnitude = _trauma * _trauma * MaxOffset;
                float ox = (float)Math.Sin(_time * 47f) * magnitude;
                float oy = (float)Math.Cos(_time * 41f) * magnitude;
                return new PointF(ox, oy);
            }
        }

        public void Reset() { _trauma = 0; }
    }
}
