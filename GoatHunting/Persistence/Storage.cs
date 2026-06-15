using System;
using System.IO;
using System.Text.Json;

namespace GoatHunting.Persistence
{
    /// <summary>
    /// Centralised, machine-independent persistence helper.
    ///
    /// The original game saved its high score to a HARD-CODED absolute path:
    ///     C:\ITS\Semester 3\PBO\FP yang paling FP\GoatHunting\...\highscore.txt
    /// which only ever worked on the original author's PC. Every save file now lives under
    /// %LocalAppData%\GoatHunting so the game runs correctly on any Windows machine.
    /// </summary>
    public static class Storage
    {
        private static readonly string SaveDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoatHunting");

        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions { WriteIndented = true };

        public static string PathFor(string fileName)
        {
            Directory.CreateDirectory(SaveDirectory);
            return Path.Combine(SaveDirectory, fileName);
        }

        public static T ReadJson<T>(string fileName) where T : class
        {
            try
            {
                string path = PathFor(fileName);
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Storage] Failed to read {fileName}: {ex.Message}");
                return null;
            }
        }

        public static void WriteJson<T>(string fileName, T value)
        {
            try
            {
                string path = PathFor(fileName);
                File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOptions));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Storage] Failed to write {fileName}: {ex.Message}");
            }
        }
    }
}
