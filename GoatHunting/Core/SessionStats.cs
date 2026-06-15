namespace GoatHunting.Core
{
    /// <summary>
    /// Mutable counters for a single play-through. Populated during play and read by the
    /// game-over screen, the statistics tracker and the achievement checker. Keeping it as one
    /// small data object means every system reads run results from a single place.
    /// </summary>
    public sealed class SessionStats
    {
        public int Score;
        public int GoatsKilled;
        public int Headshots;
        public int ShotsFired;
        public int ShotsHit;
        public int BestCombo;       // highest combo COUNT reached
        public float TimeSurvived;  // seconds

        public float Accuracy => ShotsFired > 0 ? (float)ShotsHit / ShotsFired : 0f;
        public int AccuracyPercent => (int)(Accuracy * 100f);

        public void Reset()
        {
            Score = 0;
            GoatsKilled = 0;
            Headshots = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            BestCombo = 0;
            TimeSurvived = 0f;
        }
    }
}
