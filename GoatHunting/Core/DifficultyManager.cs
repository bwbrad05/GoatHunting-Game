using System;
using GoatHunting.Config;
using GoatHunting.Core;
using GoatHunting.Entities;

namespace GoatHunting.Core
{
    /// <summary>
    /// Drives difficulty progression (Phase 3). The original game spawned a fixed THREE goats
    /// every THREE seconds forever, with no ramp and no cap — so it was both monotonous and a
    /// runaway memory hog. This class instead:
    ///  - starts easy and smoothly ramps the spawn rate and goat speed over time,
    ///  - caps the number of goats alive at once (scaling with difficulty),
    ///  - mixes in trickier movement behaviours as the run goes on,
    ///  - exposes a friendly level name for the HUD.
    /// </summary>
    public sealed class DifficultyManager
    {
        private float _elapsed;

        public float Elapsed => _elapsed;

        public void Reset() => _elapsed = 0f;

        public void Update(float dt) => _elapsed += dt;

        /// <summary>0 at the start, 1 once the hardest settings are reached.</summary>
        public float Progress01 => Math.Min(1f, _elapsed / GameConfig.SpawnRampSeconds);

        public float CurrentSpawnInterval =>
            Lerp(GameConfig.SpawnIntervalStartSeconds, GameConfig.SpawnIntervalMinSeconds, Progress01);

        public int MaxAliveGoats =>
            (int)Lerp(GameConfig.MaxAliveGoatsStart, GameConfig.MaxAliveGoatsEnd, Progress01);

        public float CurrentGoatSpeed =>
            GameConfig.GoatBaseSpeed + GameConfig.GoatSpeedRampMax * Progress01;

        public string LevelName
        {
            get
            {
                float p = Progress01;
                if (p < 0.25f) return "Newbie";
                if (p < 0.5f) return "Hunter";
                if (p < 0.8f) return "Veteran";
                return "Legend";
            }
        }

        /// <summary>Picks a behaviour, weighting toward trickier AI as difficulty climbs.</summary>
        public IGoatBehavior PickBehavior()
        {
            float p = Progress01;
            float roll = Rng.NextFloat();

            // Early: mostly plain homing. Later: more wandering and flanking.
            float homingChance = Lerp(0.8f, 0.3f, p);
            float wanderChance = Lerp(0.2f, 0.45f, p);

            if (roll < homingChance) return new HomingBehavior();
            if (roll < homingChance + wanderChance) return new WanderingBehavior();
            return new FlankingBehavior();
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
