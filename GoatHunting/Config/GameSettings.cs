using System;
using GoatHunting.Persistence;

namespace GoatHunting.Config
{
    /// <summary>
    /// Runtime, user-adjustable settings (audio volumes). Persisted to disk so the
    /// player's preferences survive between sessions. Exposed as a lightweight singleton
    /// because virtually every system (audio, menus) needs read access.
    /// </summary>
    public sealed class GameSettings
    {
        private static GameSettings _instance;
        public static GameSettings Instance => _instance ??= Load();

        // Stored 0.0 - 1.0
        public float MusicVolume { get; set; } = 0.6f;
        public float SfxVolume { get; set; } = 0.8f;
        public bool MusicEnabled { get; set; } = true;
        public bool SfxEnabled { get; set; } = true;

        private GameSettings() { }

        private sealed class Dto
        {
            public float MusicVolume { get; set; }
            public float SfxVolume { get; set; }
            public bool MusicEnabled { get; set; }
            public bool SfxEnabled { get; set; }
        }

        private static GameSettings Load()
        {
            var settings = new GameSettings();
            var dto = Storage.ReadJson<Dto>("settings.json");
            if (dto != null)
            {
                settings.MusicVolume = Clamp01(dto.MusicVolume);
                settings.SfxVolume = Clamp01(dto.SfxVolume);
                settings.MusicEnabled = dto.MusicEnabled;
                settings.SfxEnabled = dto.SfxEnabled;
            }
            return settings;
        }

        public void Save()
        {
            Storage.WriteJson("settings.json", new Dto
            {
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                MusicEnabled = MusicEnabled,
                SfxEnabled = SfxEnabled
            });
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
    }
}
