using System;
using System.Drawing;
using System.IO;

namespace GoatHunting.Core
{
    /// <summary>
    /// Loads embedded image resources once and caches the decoded <see cref="Bitmap"/>s.
    ///
    /// Previously every Goat constructor decoded the goat PNG from a fresh MemoryStream, and
    /// the Player rebuilt a Bitmap from the sprite sheet on every animation frame. With dozens
    /// of goats spawning that produced constant allocations and GC churn. Decoding each image
    /// exactly once here is the simplest, highest-impact memory optimisation in the project.
    /// </summary>
    public static class AssetManager
    {
        private static Bitmap _playerSheet;
        private static Bitmap _goat;
        private static Bitmap _background;

        public static Bitmap PlayerSheet => _playerSheet ??= FromBytes(Resource.shooter);
        public static Bitmap Goat => _goat ??= FromBytes(Resource.goatnobg);

        /// <summary>The grass/background image. Resource.background is already a Bitmap.</summary>
        public static Bitmap Background
        {
            get
            {
                if (_background == null)
                {
                    try { _background = Resource.background; }
                    catch { _background = null; }
                }
                return _background;
            }
        }

        private static Bitmap FromBytes(byte[] data)
        {
            try
            {
                using var ms = new MemoryStream(data);
                // Copy into a standalone Bitmap so we can dispose the stream safely.
                using var temp = Image.FromStream(ms);
                return new Bitmap(temp);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AssetManager] Failed to load image: {ex.Message}");
                // Fallback 1x1 bitmap so the game never crashes on a missing asset.
                return new Bitmap(1, 1);
            }
        }
    }
}
