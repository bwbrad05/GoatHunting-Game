using System.Collections.Generic;
using System.Linq;
using GoatHunting.Core;
using GoatHunting.Persistence;

namespace GoatHunting.Persistence
{
    public sealed class Achievement
    {
        public string Id;
        public string Title;
        public string Description;
        public bool Unlocked;

        public Achievement(string id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }
    }

    /// <summary>
    /// Defines and tracks achievements (Phase 8). The unlock conditions are evaluated against
    /// the current session and lifetime stats. Unlocked IDs are persisted so progress sticks.
    /// New achievements can be added to <see cref="Definitions"/> without changing game logic.
    /// </summary>
    public static class AchievementManager
    {
        private const string FileName = "achievements.json";

        private sealed class Save { public List<string> Unlocked { get; set; } = new(); }

        public static readonly List<Achievement> Definitions = new()
        {
            new Achievement("first_blood", "First Blood", "Hunt your first goat"),
            new Achievement("goat_hunter", "Goat Hunter", "Hunt 25 goats in a single run"),
            new Achievement("sharpshooter", "Sharpshooter", "Finish a run with 80%+ accuracy (10+ shots)"),
            new Achievement("combo_master", "Combo Master", "Reach a x5 combo"),
            new Achievement("headhunter", "Headhunter", "Land 10 headshots in one run"),
            new Achievement("survivor", "Survivor", "Survive for 60 seconds"),
            new Achievement("centurion", "Centurion", "Hunt 100 goats all-time"),
        };

        private static HashSet<string> _unlocked;

        private static HashSet<string> Unlocked
        {
            get
            {
                if (_unlocked == null)
                {
                    var save = Storage.ReadJson<Save>(FileName) ?? new Save();
                    _unlocked = new HashSet<string>(save.Unlocked);
                    foreach (var a in Definitions) a.Unlocked = _unlocked.Contains(a.Id);
                }
                return _unlocked;
            }
        }

        /// <summary>
        /// Evaluates all conditions and returns achievements unlocked for the FIRST time this
        /// call (so the caller can show a toast). Safe to call repeatedly during play.
        /// </summary>
        public static List<Achievement> Evaluate(SessionStats session)
        {
            var lifetime = StatisticsManager.Current;
            var newly = new List<Achievement>();

            void Check(string id, bool condition)
            {
                if (!condition || Unlocked.Contains(id)) return;
                Unlocked.Add(id);
                var def = Definitions.First(a => a.Id == id);
                def.Unlocked = true;
                newly.Add(def);
            }

            Check("first_blood", session.GoatsKilled >= 1);
            Check("goat_hunter", session.GoatsKilled >= 25);
            Check("sharpshooter", session.ShotsFired >= 10 && session.Accuracy >= 0.8f);
            Check("combo_master", session.BestCombo >= 5);
            Check("headhunter", session.Headshots >= 10);
            Check("survivor", session.TimeSurvived >= 60f);
            Check("centurion", lifetime.TotalGoats + session.GoatsKilled >= 100);

            if (newly.Count > 0) Persist();
            return newly;
        }

        private static void Persist()
        {
            Storage.WriteJson(FileName, new Save { Unlocked = Unlocked.ToList() });
        }
    }
}
