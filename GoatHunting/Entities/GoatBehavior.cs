using System;
using GoatHunting.Core;

namespace GoatHunting.Entities
{
    /// <summary>
    /// Strategy interface for goat movement. Extracting the AI behind an interface
    /// (Open/Closed Principle) lets us add new movement styles without touching the Goat
    /// class, and lets the spawner mix behaviours so the herd no longer marches in a single
    /// boring straight line toward the player.
    /// </summary>
    public interface IGoatBehavior
    {
        void Move(Goat goat, Vec2 playerCenter, float dt);
        string Name { get; }
    }

    /// <summary>Direct pursuit — the original behaviour, kept as the baseline.</summary>
    public sealed class HomingBehavior : IGoatBehavior
    {
        public string Name => "Homing";

        public void Move(Goat goat, Vec2 playerCenter, float dt)
        {
            Vec2 toPlayer = playerCenter - goat.Center;
            float dist = toPlayer.Length();
            if (dist <= GoatHunting.Config.GameConfig.GoatStopDistance) return;
            goat.Position += toPlayer.Normalized() * (goat.Speed * dt);
        }
    }

    /// <summary>Pursues the player but weaves with a sine wave, giving organic path variation.</summary>
    public sealed class WanderingBehavior : IGoatBehavior
    {
        public string Name => "Wandering";

        public void Move(Goat goat, Vec2 playerCenter, float dt)
        {
            Vec2 toPlayer = playerCenter - goat.Center;
            float dist = toPlayer.Length();
            if (dist <= GoatHunting.Config.GameConfig.GoatStopDistance) return;

            Vec2 dir = toPlayer.Normalized();
            // Perpendicular weave that fades out as the goat closes in.
            Vec2 perp = new Vec2(-dir.Y, dir.X);
            goat.WanderPhase += dt * goat.WanderSpeed;
            float weave = (float)Math.Sin(goat.WanderPhase) * 0.55f;

            Vec2 heading = (dir + perp * weave).Normalized();
            goat.Position += heading * (goat.Speed * dt);
        }
    }

    /// <summary>Curves in from the side before committing — a faster, trickier hunter.</summary>
    public sealed class FlankingBehavior : IGoatBehavior
    {
        public string Name => "Flanking";

        public void Move(Goat goat, Vec2 playerCenter, float dt)
        {
            Vec2 toPlayer = playerCenter - goat.Center;
            float dist = toPlayer.Length();
            if (dist <= GoatHunting.Config.GameConfig.GoatStopDistance) return;

            Vec2 dir = toPlayer.Normalized();
            Vec2 perp = new Vec2(-dir.Y, dir.X) * goat.FlankSide;
            // Strong sideways bias far away that straightens out up close.
            float bias = Math.Min(1f, dist / 260f);
            Vec2 heading = (dir + perp * bias * 0.8f).Normalized();
            goat.Position += heading * (goat.Speed * 1.08f * dt);
        }
    }
}
