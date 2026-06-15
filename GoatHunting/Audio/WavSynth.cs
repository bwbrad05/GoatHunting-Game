using System;
using System.IO;

namespace GoatHunting.Audio
{
    /// <summary>
    /// Generates PCM WAV audio in memory. This lets the game ship with a full set of sound
    /// effects and background music WITHOUT bundling any .wav/.mp3 asset files — every sound is
    /// synthesised procedurally. Amplitude is baked in per-sound, which is how we implement
    /// independent music/SFX volume on top of <see cref="System.Media.SoundPlayer"/>
    /// (which has no built-in volume control).
    /// </summary>
    public static class WavSynth
    {
        public const int SampleRate = 22050;

        public enum Wave { Sine, Square, Saw, Noise }

        /// <summary>Wraps a float sample buffer (-1..1) into a 16-bit mono WAV byte array.</summary>
        public static byte[] BuildWav(float[] samples)
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            int dataSize = samples.Length * 2;

            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataSize);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);                 // fmt chunk size
            bw.Write((short)1);           // PCM
            bw.Write((short)1);           // mono
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);     // byte rate
            bw.Write((short)2);           // block align
            bw.Write((short)16);          // bits per sample
            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(dataSize);

            foreach (float s in samples)
            {
                float clamped = Math.Max(-1f, Math.Min(1f, s));
                bw.Write((short)(clamped * 32767));
            }

            bw.Flush();
            return ms.ToArray();
        }

        public static float[] Tone(float freq, float seconds, float volume, Wave wave,
                                   float attack = 0.005f, float release = 0.05f)
        {
            int n = (int)(seconds * SampleRate);
            var buf = new float[n];
            var rand = new Random();
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float phase = freq * t;
                float v;
                switch (wave)
                {
                    case Wave.Square: v = Math.Sin(2 * Math.PI * phase) >= 0 ? 1f : -1f; break;
                    case Wave.Saw: v = 2f * (phase - (float)Math.Floor(phase + 0.5f)); break;
                    case Wave.Noise: v = (float)(rand.NextDouble() * 2 - 1); break;
                    default: v = (float)Math.Sin(2 * Math.PI * phase); break;
                }
                buf[i] = v * volume * Envelope(t, seconds, attack, release);
            }
            return buf;
        }

        public static float[] Sweep(float startFreq, float endFreq, float seconds, float volume,
                                    Wave wave)
        {
            int n = (int)(seconds * SampleRate);
            var buf = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float prog = t / seconds;
                float freq = startFreq + (endFreq - startFreq) * prog;
                phase += 2 * Math.PI * freq / SampleRate;
                float v = wave == Wave.Square
                    ? (Math.Sin(phase) >= 0 ? 1f : -1f)
                    : (float)Math.Sin(phase);
                buf[i] = v * volume * Envelope(t, seconds, 0.005f, 0.06f);
            }
            return buf;
        }

        public static float[] Mix(params float[][] layers)
        {
            int len = 0;
            foreach (var l in layers) len = Math.Max(len, l.Length);
            var outBuf = new float[len];
            foreach (var l in layers)
                for (int i = 0; i < l.Length; i++)
                    outBuf[i] += l[i];
            return outBuf;
        }

        public static float[] Concat(params float[][] parts)
        {
            int len = 0;
            foreach (var p in parts) len += p.Length;
            var outBuf = new float[len];
            int o = 0;
            foreach (var p in parts)
            {
                Array.Copy(p, 0, outBuf, o, p.Length);
                o += p.Length;
            }
            return outBuf;
        }

        private static float Envelope(float t, float total, float attack, float release)
        {
            if (t < attack) return t / attack;
            if (t > total - release) return Math.Max(0f, (total - t) / release);
            return 1f;
        }
    }
}
