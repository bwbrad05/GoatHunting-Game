using System;
using System.Collections.Generic;
using System.Linq;
using GoatHunting.Persistence;

namespace GoatHunting.Persistence
{
    public sealed class ScoreEntry
    {
        public string Name { get; set; } = "Hunter";
        public int Score { get; set; }
        public string Date { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
    }

    /// <summary>
    /// A persistent top-10 leaderboard. This replaces the original HighScoreManager, which
    /// wrote a single integer to a hard-coded absolute path that only existed on one PC. Scores
    /// are stored as JSON under %LocalAppData%\GoatHunting\highscores.json.
    /// </summary>
    public static class HighScoreManager
    {
        private const int MaxEntries = 10;
        private const string FileName = "highscores.json";

        private sealed class Board { public List<ScoreEntry> Entries { get; set; } = new(); }

        public static List<ScoreEntry> Load()
        {
            var board = Storage.ReadJson<Board>(FileName) ?? new Board();
            return board.Entries
                        .OrderByDescending(e => e.Score)
                        .Take(MaxEntries)
                        .ToList();
        }

        public static int Best()
        {
            var list = Load();
            return list.Count > 0 ? list[0].Score : 0;
        }

        /// <summary>True if the score is good enough to make the board.</summary>
        public static bool Qualifies(int score)
        {
            if (score <= 0) return false;
            var list = Load();
            return list.Count < MaxEntries || score > list.Last().Score;
        }

        public static void Add(string name, int score)
        {
            if (score <= 0) return;
            var board = Storage.ReadJson<Board>(FileName) ?? new Board();
            board.Entries.Add(new ScoreEntry
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Hunter" : name.Trim(),
                Score = score,
                Date = DateTime.Now.ToString("yyyy-MM-dd")
            });
            board.Entries = board.Entries
                                 .OrderByDescending(e => e.Score)
                                 .Take(MaxEntries)
                                 .ToList();
            Storage.WriteJson(FileName, board);
        }
    }
}
