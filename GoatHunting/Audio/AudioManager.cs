using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using GoatHunting.Config;
using static GoatHunting.Audio.WavSynth;

namespace GoatHunting.Audio
{
    /// <summary>
    /// The single, centralised audio manager the whole game talks to (Phase 6).
    ///
    /// Design notes:
    ///  - Every effect is procedurally synthesised, so there are no audio files to ship or
    ///    lose track of.
    ///  - SFX volume scales the synthesised amplitude (SoundPlayer has no volume API), so
    ///    changing volume rebuilds the cached players via <see cref="ApplySettings"/>.
    ///  - Each effect uses its own SoundPlayer so rapid sounds (e.g. shooting) overlap.
    ///  - Everything is wrapped in try/catch: a machine with no audio device must never crash
    ///    the game.
    /// </summary>
    public static class AudioManager
    {
        private static readonly Dictionary<string, SoundPlayer> _sfx =
            new Dictionary<string, SoundPlayer>();
        private static SoundPlayer _music;
        private static bool _initialised;

        public static void Initialize()
        {
            if (_initialised) return;
            _initialised = true;
            BuildSfx();
            BuildMusic();
        }

        public static void ApplySettings()
        {
            // Volumes are baked into the waveforms, so regenerate everything.
            BuildSfx();
            BuildMusic();
            if (_musicPlaying) StartMusic();
        }

        // ---- Public SFX API ----
        public static void Shoot() => Play("shoot");
        public static void Hit() => Play("hit");
        public static void Kill() => Play("kill");
        public static void Combo() => Play("combo");
        public static void Achievement() => Play("achievement");
        public static void UiClick() => Play("ui");
        public static void UiHover() => Play("hover");
        public static void GameOver() => Play("gameover");

        // ---- Music ----
        private static bool _musicPlaying;

        public static void StartMusic()
        {
            try
            {
                var s = GameSettings.Instance;
                if (!s.MusicEnabled || s.MusicVolume <= 0.001f) { StopMusic(); return; }
                _musicPlaying = true;
                _music?.PlayLooping();
            }
            catch (Exception ex) { Console.WriteLine($"[Audio] music: {ex.Message}"); }
        }

        public static void StopMusic()
        {
            try { _music?.Stop(); _musicPlaying = false; }
            catch { /* ignore */ }
        }

        private static void Play(string key)
        {
            try
            {
                var s = GameSettings.Instance;
                if (!s.SfxEnabled || s.SfxVolume <= 0.001f) return;
                if (_sfx.TryGetValue(key, out var player)) player.Play();
            }
            catch (Exception ex) { Console.WriteLine($"[Audio] sfx {key}: {ex.Message}"); }
        }

        private static SoundPlayer MakePlayer(byte[] wav)
        {
            var player = new SoundPlayer(new MemoryStream(wav));
            try { player.Load(); } catch { /* ignore */ }
            return player;
        }

        private static void BuildSfx()
        {
            try
            {
                float v = GameSettings.Instance.SfxVolume;
                _sfx["shoot"] = MakePlayer(BuildWav(Mix(
                    Sweep(900, 300, 0.10f, 0.35f * v, Wave.Square),
                    Tone(140, 0.08f, 0.25f * v, Wave.Noise))));

                _sfx["hit"] = MakePlayer(BuildWav(
                    Tone(220, 0.07f, 0.4f * v, Wave.Noise)));

                _sfx["kill"] = MakePlayer(BuildWav(Concat(
                    Sweep(500, 180, 0.10f, 0.4f * v, Wave.Square),
                    Tone(150, 0.10f, 0.3f * v, Wave.Noise))));

                _sfx["combo"] = MakePlayer(BuildWav(Concat(
                    Tone(660, 0.06f, 0.3f * v, Wave.Sine),
                    Tone(880, 0.08f, 0.3f * v, Wave.Sine))));

                _sfx["achievement"] = MakePlayer(BuildWav(Concat(
                    Tone(523, 0.10f, 0.3f * v, Wave.Sine),
                    Tone(659, 0.10f, 0.3f * v, Wave.Sine),
                    Tone(784, 0.16f, 0.32f * v, Wave.Sine))));

                _sfx["ui"] = MakePlayer(BuildWav(
                    Tone(440, 0.05f, 0.25f * v, Wave.Square)));

                _sfx["hover"] = MakePlayer(BuildWav(
                    Tone(680, 0.03f, 0.14f * v, Wave.Sine)));

                _sfx["gameover"] = MakePlayer(BuildWav(Concat(
                    Tone(330, 0.18f, 0.3f * v, Wave.Saw),
                    Tone(247, 0.18f, 0.3f * v, Wave.Saw),
                    Tone(165, 0.34f, 0.32f * v, Wave.Saw))));
            }
            catch (Exception ex) { Console.WriteLine($"[Audio] buildSfx: {ex.Message}"); }
        }

        private static void BuildMusic()
        {
            try
            {
                float v = GameSettings.Instance.MusicVolume * 0.5f;
                // A gentle 8-note arpeggio loop (A minor-ish) layered with a soft bass pulse.
                float[] notes = { 220, 262, 330, 262, 247, 294, 392, 294 };
                var parts = new List<float[]>();
                foreach (float f in notes)
                {
                    var lead = Tone(f, 0.32f, 0.18f * v, Wave.Sine, 0.02f, 0.10f);
                    var bass = Tone(f / 2f, 0.32f, 0.14f * v, Wave.Sine, 0.02f, 0.10f);
                    parts.Add(Mix(lead, bass));
                }
                _music = MakePlayer(BuildWav(Concat(parts.ToArray())));
            }
            catch (Exception ex) { Console.WriteLine($"[Audio] buildMusic: {ex.Message}"); }
        }
    }
}
