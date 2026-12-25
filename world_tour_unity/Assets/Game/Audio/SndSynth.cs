using System;

namespace WorldTour.Game.Audio
{
    /// <summary>
    /// SND1: short code-made sounds, mono 22.05 kHz, every one scaled to a peak of exactly 1 with soft edges (Snd sets how loud). Seeded: the same samples every time.
    /// Ringing things (bells, coins, cups) are sums of decaying sines and tend to sound fair; Page, Cloth and Puff are filtered noise and are off until someone has listened.
    /// No barks, pants or voices: code cannot make them sound real.
    /// </summary>
    public static class SndSynth
    {
        public const int Rate = 22050;

        static float[] Buf(float seconds) { return new float[(int)(seconds * Rate)]; }

        /// <summary>A decaying sine added at a time, with a 3 ms attack.</summary>
        static void Ring(float[] d, float at, float hz, float tau, float gain)
        {
            int s0 = (int)(at * Rate), attack = (int)(0.003f * Rate);
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double env = Math.Exp(-i / (double)(tau * Rate));
                if (env < 0.001) break;
                double a = i < attack ? i / (double)attack : 1.0;
                d[s0 + i] += (float)(Math.Sin(2.0 * Math.PI * hz * i / Rate) * env * a * gain);
            }
        }

        /// <summary>A short burst of noise between two cut-offs, rising and falling over its own length.</summary>
        static void Rustle(float[] d, float at, float len, float lowHz, float highHz, float gain, Random r)
        {
            int s0 = (int)(at * Rate), n = (int)(len * Rate);
            float kHi = 1f - (float)Math.Exp(-2.0 * Math.PI * highHz / Rate), kLo = 1f - (float)Math.Exp(-2.0 * Math.PI * lowHz / Rate);
            float a = 0f, b = 0f, low = 0f;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float x = (float)(r.NextDouble() * 2.0 - 1.0);
                a += (x - a) * kHi; b += (a - b) * kHi; low += (x - low) * kLo;
                float env = (float)Math.Sin(Math.PI * i / n);
                d[s0 + i] += (b - low) * env * env * gain;
            }
        }

        static float[] Finish(float[] d)
        {
            float p = 1e-4f;
            for (int i = 0; i < d.Length; i++) p = Math.Max(p, Math.Abs(d[i]));
            for (int i = 0; i < d.Length; i++) d[i] /= p;
            int edge = Math.Min(d.Length, (int)(0.01f * Rate));
            for (int i = 0; i < edge; i++) d[d.Length - 1 - i] *= i / (float)edge;
            return d;
        }

        public static float[] Right() { var d = Buf(0.7f); Ring(d, 0f, 1047f, 0.14f, 1f); Ring(d, 0.11f, 1568f, 0.18f, 0.8f); return Finish(d); }

        public static float[] Coin() { var d = Buf(0.45f); Ring(d, 0f, 1976f, 0.05f, 0.8f); Ring(d, 0.07f, 2637f, 0.1f, 1f); Ring(d, 0.07f, 5274f, 0.03f, 0.2f); return Finish(d); }

        public static float[] Till()
        {
            var d = Buf(0.8f);
            float[] hz = { 2637f, 2093f, 2794f };
            for (int i = 0; i < hz.Length; i++) { Ring(d, i * 0.08f, hz[i], 0.06f, 0.7f); Ring(d, i * 0.08f, hz[i] * 1.52f, 0.03f, 0.3f); }
            Ring(d, 0.3f, 1319f, 0.15f, 1f);
            return Finish(d);
        }

        public static float[] Sticker() { var d = Buf(0.9f); Ring(d, 0f, 784f, 0.12f, 0.8f); Ring(d, 0.09f, 988f, 0.12f, 0.8f); Ring(d, 0.18f, 1319f, 0.22f, 1f); return Finish(d); }

        public static float[] Done()
        {
            var d = Buf(1.3f);
            float[] hz = { 523f, 659f, 784f, 1047f };
            for (int i = 0; i < hz.Length; i++) { Ring(d, i * 0.12f, hz[i], 0.22f, 0.8f); Ring(d, i * 0.12f, hz[i] * 2f, 0.1f, 0.2f); }
            return Finish(d);
        }

        public static float[] Latch() { var d = Buf(0.3f); Ring(d, 0f, 1250f, 0.008f, 0.5f); Ring(d, 0f, 320f, 0.015f, 0.7f); Ring(d, 0.11f, 900f, 0.01f, 0.6f); Ring(d, 0.11f, 140f, 0.035f, 1f); return Finish(d); }

        public static float[] Page() { var d = Buf(0.35f); var r = new Random(31); Rustle(d, 0f, 0.16f, 900f, 4500f, 0.6f, r); Rustle(d, 0.12f, 0.2f, 700f, 3200f, 1f, r); return Finish(d); }

        public static float[] Cloth() { var d = Buf(0.35f); var r = new Random(47); Rustle(d, 0f, 0.2f, 250f, 1500f, 1f, r); Rustle(d, 0.15f, 0.18f, 300f, 1800f, 0.6f, r); return Finish(d); }

        public static float[] Cup()
        {
            var d = Buf(0.6f);
            Ring(d, 0f, 2150f, 0.07f, 1f); Ring(d, 0f, 3460f, 0.04f, 0.5f); Ring(d, 0f, 5150f, 0.015f, 0.25f);
            Ring(d, 0.14f, 2230f, 0.05f, 0.45f); Ring(d, 0.14f, 3600f, 0.025f, 0.2f);
            return Finish(d);
        }

        public static float[] Ding() { var d = Buf(1.2f); Ring(d, 0f, 1760f, 0.28f, 1f); Ring(d, 0f, 4850f, 0.06f, 0.25f); return Finish(d); }

        public static float[] Ping() { var d = Buf(0.25f); Ring(d, 0f, 1568f, 0.05f, 1f); Ring(d, 0f, 3136f, 0.02f, 0.2f); return Finish(d); }

        public static float[] Collar()
        {
            var d = Buf(0.45f);
            var r = new Random(59);
            for (int i = 0; i < 7; i++)
            {
                float at = 0.02f + i * 0.045f + (float)r.NextDouble() * 0.02f, hz = 3300f + (float)r.NextDouble() * 1800f;
                Ring(d, at, hz, 0.02f, 0.5f + (float)r.NextDouble() * 0.5f); Ring(d, at, hz * 1.47f, 0.01f, 0.25f);
            }
            return Finish(d);
        }

        public static float[] StationBell()
        {
            var d = Buf(1.8f);
            for (int k = 0; k < 2; k++)
            {
                float at = k * 0.38f;
                Ring(d, at, 660f, 0.42f, 1f); Ring(d, at, 1325f, 0.3f, 0.5f); Ring(d, at, 1590f, 0.22f, 0.3f); Ring(d, at, 1986f, 0.15f, 0.3f); Ring(d, at, 2790f, 0.08f, 0.2f);
            }
            return Finish(d);
        }

        public static float[] Gears()
        {
            var d = Buf(0.6f);
            for (int i = 0; i < 5; i++)
            {
                float at = i * 0.095f;
                Ring(d, at, 1450f + 60f * i, 0.008f, 0.8f); Ring(d, at, 2900f, 0.004f, 0.4f); Ring(d, at, 310f, 0.012f, i == 4 ? 1f : 0.6f);
            }
            return Finish(d);
        }

        public static float[] Puff() { var d = Buf(0.45f); var r = new Random(73); Rustle(d, 0f, 0.4f, 200f, 1400f, 1f, r); Ring(d, 0f, 95f, 0.07f, 0.12f); return Finish(d); }
    }
}
