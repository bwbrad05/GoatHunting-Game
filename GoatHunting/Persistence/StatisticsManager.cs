using GoatHunting.Core;
using GoatHunting.Persistence;

namespace GoatHunting.Persistence
{
    /// <summary>
    /// Tracks lifetime player statistics across every session (Phase 8): total goats hunted,
    /// lifetime accuracy, total playtime, highest score and games played. Persisted as JSON.
    /// </summary>
    public sealed class LifetimeStats
    {
        public long TotalGoats { get; set; }
        public long TotalShotsFired { get; set; }
        public long TotalShotsHit { get; set; }
        public double TotalPlaytimeSeconds { get; set; }
        public int HighestScore { get; set; }
        public int GamesPlayed { get; set; }

        public int AccuracyPercent =>
            TotalShotsFired > 0 ? (int)(100.0 * TotalShotsHit / TotalShotsFired) : 0;

        public string PlaytimeFormatted
        {
            get
            {
                int total = (int)TotalPlaytimeSeconds;
                int h = total / 3600;
                int m = (total % 3600) / 60;
                int s = total % 60;
                return h > 0 ? $"{h}h {m}m {s}s" : $"{m}m {s}s";
            }
        }
    }

    public static class StatisticsManager
    {
        private const string FileName = "statistics.json";
        private static LifetimeStats _cached;

        public static LifetimeStats Current => _cached ??= Storage.ReadJson<LifetimeStats>(FileName) ?? new LifetimeStats();

        public static void RecordGame(SessionStats session)
        {
            var s = Current;
            s.TotalGoats += session.GoatsKilled;
            s.TotalShotsFired += session.ShotsFired;
            s.TotalShotsHit += session.ShotsHit;
            s.TotalPlaytimeSeconds += session.TimeSurvived;
            s.GamesPlayed += 1;
            if (session.Score > s.HighestScore) s.HighestScore = session.Score;
            Storage.WriteJson(FileName, s);
        }
    }
}
