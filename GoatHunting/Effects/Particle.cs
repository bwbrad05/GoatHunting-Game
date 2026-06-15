using System;
using System.Drawing;
using GoatHunting.Config;
using GoatHunting.Core;

namespace GoatHunting.Effects
{
    /// <summary>One pooled particle. Plain struct-like class kept simple for readability.</summary>
    public sealed class Particle
    {
        public Vec2 Position;
        public Vec2 Velocity;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
        public bool Active;
        public float Gravity;
    }

    /// <summary>
    /// A fixed-size pool of particles that powers muzzle flashes, blood/impact bursts,
    /// goat-death puffs and spawn sparkles. Pooling means zero per-frame allocations no matter
    /// how much is happening on screen — important for the "stable FPS" goal.
    /// </summary>
    public sealed class ParticleSystem
    {
        private readonly Particle[] _pool;

        public ParticleSystem(int capacity = -1)
        {
            int size = capacity > 0 ? capacity : GameConfig.ParticlePoolSize;
            _pool = new Particle[size];
            for (int i = 0; i < size; i++) _pool[i] = new Particle();
        }

        private Particle Next()
        {
            for (int i = 0; i < _pool.Length; i++)
                if (!_pool[i].Active) return _pool[i];
            return null; // pool exhausted -> silently drop (keeps things bounded)
        }

        private void Spawn(Vec2 pos, Vec2 vel, float life, float size, Color color, float gravity = 0f)
        {
            var p = Next();
            if (p == null) return;
            p.Position = pos;
            p.Velocity = vel;
            p.Life = life;
            p.MaxLife = life;
            p.Size = size;
            p.Color = color;
            p.Gravity = gravity;
            p.Active = true;
        }

        public void MuzzleFlash(Vec2 origin, Vec2 direction)
        {
            for (int i = 0; i < 8; i++)
            {
                float spread = Rng.NextFloat(-0.5f, 0.5f);
                Vec2 dir = Rotate(direction.Normalized(), spread);
                Spawn(origin, dir * Rng.NextFloat(120, 260), Rng.NextFloat(0.08f, 0.18f),
                      Rng.NextFloat(3, 6), Color.FromArgb(255, 255, 220, 120));
            }
        }

        public void Hit(Vec2 pos)
        {
            for (int i = 0; i < 10; i++)
            {
                Vec2 dir = RandomDir();
                Spawn(pos, dir * Rng.NextFloat(60, 200), Rng.NextFloat(0.2f, 0.45f),
                      Rng.NextFloat(2, 5), Color.FromArgb(255, 230, 90, 70), 240f);
            }
        }

        public void Death(Vec2 pos)
        {
            for (int i = 0; i < 22; i++)
            {
                Vec2 dir = RandomDir();
                Color c = i % 3 == 0
                    ? Color.FromArgb(255, 220, 220, 220)
                    : Color.FromArgb(255, 200, 70, 60);
                Spawn(pos, dir * Rng.NextFloat(80, 320), Rng.NextFloat(0.3f, 0.7f),
                      Rng.NextFloat(3, 7), c, 320f);
            }
        }

        public void Spawn(Vec2 pos)
        {
            for (int i = 0; i < 12; i++)
            {
                Vec2 dir = RandomDir();
                Spawn(pos, dir * Rng.NextFloat(40, 120), Rng.NextFloat(0.25f, 0.5f),
                      Rng.NextFloat(2, 4), Color.FromArgb(255, 150, 220, 255));
            }
        }

        public void Update(float dt)
        {
            foreach (var p in _pool)
            {
                if (!p.Active) continue;
                p.Life -= dt;
                if (p.Life <= 0) { p.Active = false; continue; }
                p.Velocity.Y += p.Gravity * dt;
                p.Position += p.Velocity * dt;
            }
        }

        public void Draw(Graphics g)
        {
            foreach (var p in _pool)
            {
                if (!p.Active) continue;
                float t = Math.Max(0f, p.Life / p.MaxLife);
                int alpha = (int)(255 * t);
                using var brush = new SolidBrush(Color.FromArgb(alpha, p.Color));
                float s = p.Size * (0.5f + 0.5f * t);
                g.FillEllipse(brush, p.Position.X - s / 2, p.Position.Y - s / 2, s, s);
            }
        }

        public void Clear()
        {
            foreach (var p in _pool) p.Active = false;
        }

        private static Vec2 RandomDir()
        {
            double a = Rng.Shared.NextDouble() * Math.PI * 2;
            return new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
        }

        private static Vec2 Rotate(Vec2 v, float radians)
        {
            float cos = (float)Math.Cos(radians);
            float sin = (float)Math.Sin(radians);
            return new Vec2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
        }
    }
}
