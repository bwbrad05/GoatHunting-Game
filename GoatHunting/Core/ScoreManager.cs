using System;
using GoatHunting.Config;

namespace GoatHunting.Core
{
    /// <summary>Describes what happened on a kill so the world can show popups / play sounds.</summary>
    public struct ScoreResult
    {
        public int Points;
        public bool Headshot;
        public int ComboCount;
        public float Multiplier;
        public bool StreakBonus;
        public int StreakBonusPoints;
    }

    /// <summary>
    /// Owns all scoring rules (Phase 3): a combo multiplier that grows as you chain kills
    /// inside a time window, streak-milestone bonuses, and headshot bonuses. Accuracy is
    /// derived from the shot/hit counters on <see cref="SessionStats"/>. Pulling this out of
    /// GameForm keeps scoring testable and tunable from <see cref="GameConfig"/>.
    /// </summary>
    public sealed class ScoreManager
    {
        private readonly SessionStats _session;
        private float _comboTimer;

        public int ComboCount { get; private set; }
        public float Multiplier { get; private set; } = 1f;
        public float ComboTimeRemaining01 =>
            GameConfig.ComboWindowSeconds > 0 ? Math.Max(0f, _comboTimer / GameConfig.ComboWindowSeconds) : 0f;

        public ScoreManager(SessionStats session)
        {
            _session = session;
        }

        public void Update(float dt)
        {
            if (ComboCount <= 0) return;
            _comboTimer -= dt;
            if (_comboTimer <= 0)
            {
                ComboCount = 0;
                Multiplier = 1f;
            }
        }

        public void RegisterShot() => _session.ShotsFired++;

        public ScoreResult RegisterKill(bool headshot)
        {
            ComboCount++;
            _comboTimer = GameConfig.ComboWindowSeconds;

            Multiplier = Math.Min(GameConfig.ComboMultiplierMax,
                                  1f + GameConfig.ComboStep * (ComboCount - 1));

            int basePoints = (int)Math.Round(GameConfig.ScorePerKill * Multiplier);
            int headBonus = headshot ? GameConfig.HeadshotBonus : 0;
            int points = basePoints + headBonus;

            bool streak = ComboCount % GameConfig.StreakMilestone == 0;
            int streakPoints = streak ? GameConfig.StreakBonus : 0;

            _session.ShotsHit++;
            _session.GoatsKilled++;
            if (headshot) _session.Headshots++;
            _session.Score += points + streakPoints;
            if (ComboCount > _session.BestCombo) _session.BestCombo = ComboCount;

            return new ScoreResult
            {
                Points = points,
                Headshot = headshot,
                ComboCount = ComboCount,
                Multiplier = Multiplier,
                StreakBonus = streak,
                StreakBonusPoints = streakPoints
            };
        }

        /// <summary>Awarded once at game over, scaled by final accuracy.</summary>
        public int FinishAndAwardAccuracyBonus()
        {
            int bonus = (int)(GameConfig.AccuracyBonusMax * _session.Accuracy);
            _session.Score += bonus;
            return bonus;
        }
    }
}
