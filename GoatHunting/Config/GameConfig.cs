using System.Drawing;

namespace GoatHunting.Config
{
    /// <summary>
    /// Single source of truth for every tunable gameplay value.
    ///
    /// Before the refactor these numbers were scattered as "magic numbers" across
    /// Player, Goat, Bullet, GoatSpawner and GameForm. Centralising them here means a
    /// designer can re-balance the whole game from one file without hunting through logic.
    ///
    /// NOTE: All speeds are expressed in pixels PER SECOND. The old code used
    /// pixels-per-frame which silently coupled game speed to the timer interval; the new
    /// loop is delta-time based, so speeds are now frame-rate independent.
    /// </summary>
    public static class GameConfig
    {
        // ---- Window / world ----
        public const int WindowWidth = 960;
        public const int WindowHeight = 640;
        public const int TargetFps = 60;

        // ---- Player ----
        public const int PlayerWidth = 70;
        public const int PlayerHeight = 85;
        public const float PlayerSpeed = 280f;        // px/sec  (was 10 px/frame)
        public const int PlayerMaxHealth = 100;
        public const float PlayerAnimationFps = 10f;  // sprite cycling speed
        public const float ShootCooldownSeconds = 0.18f;
        public const int PlayerSpriteColumns = 4;
        public const int PlayerSpriteRows = 4;

        // ---- Goat ----
        public const int GoatWidth = 60;
        public const int GoatHeight = 75;
        public const float GoatBaseSpeed = 95f;        // px/sec  (was 5 px/frame)
        public const int GoatContactDamage = 10;
        public const float GoatContactCooldownSeconds = 1.0f;
        public const float GoatStopDistance = 48f;     // keeps goats from stacking on the player
        public const float HeadshotZoneRatio = 0.38f;  // top fraction of the goat counts as a head

        // ---- Bullet ----
        public const int BulletWidth = 16;
        public const int BulletHeight = 16;
        public const float BulletSpeed = 760f;         // px/sec  (was 24 px/frame)

        // ---- Spawning / difficulty ----
        public const int InitialGoatCount = 3;
        public const float SpawnIntervalStartSeconds = 2.4f;
        public const float SpawnIntervalMinSeconds = 0.65f;
        public const float SpawnRampSeconds = 90f;     // time taken to reach the hardest spawn rate
        public const int MaxAliveGoatsStart = 5;
        public const int MaxAliveGoatsEnd = 16;
        public const float GoatSpeedRampMax = 55f;     // extra px/sec added at full difficulty

        // ---- Scoring ----
        public const int ScorePerKill = 100;
        public const int HeadshotBonus = 75;
        public const float ComboWindowSeconds = 2.5f;  // time to chain kills before combo resets
        public const float ComboStep = 0.25f;          // each chained kill adds this to the multiplier
        public const float ComboMultiplierMax = 5f;
        public const int StreakMilestone = 5;          // every N hits without missing -> streak bonus
        public const int StreakBonus = 150;
        public const int AccuracyBonusMax = 1000;      // awarded at game over, scaled by accuracy

        // ---- Effects ----
        public const float ScreenShakeOnHit = 0.18f;
        public const float ScreenShakeOnKill = 0.30f;
        public const float ScreenShakeOnPlayerHurt = 0.55f;

        // ---- Pooling ----
        public const int BulletPoolSize = 64;
        public const int ParticlePoolSize = 512;

        // Convenience
        public static Size WindowSize => new Size(WindowWidth, WindowHeight);
    }
}
