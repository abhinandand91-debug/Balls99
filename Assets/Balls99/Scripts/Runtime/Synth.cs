using System;

namespace Balls99.Runtime
{
    /// <summary>
    /// Tiny offline synthesiser used to render every sound effect and the music loop into float buffers.
    /// Thread-safe (no Unity API), so the music can render on a worker thread at startup.
    /// </summary>
    public static class Synth
    {
        public enum Wave { Sine, Saw, Square, Triangle, Noise }

        public const float TwoPi = 6.2831853f;

        public static float Midi(float note) => 440f * MathF.Pow(2f, (note - 69f) / 12f);

        /// <summary>Band-limited-ish oscillator sample for a phase in cycles [0,1).</summary>
        public static float Osc(Wave wave, float phase, ref uint seed)
        {
            switch (wave)
            {
                case Wave.Sine:
                    return MathF.Sin(phase * TwoPi);
                case Wave.Saw:
                    return 2f * phase - 1f;
                case Wave.Square:
                    return phase < 0.5f ? 1f : -1f;
                case Wave.Triangle:
                    return 1f - 4f * MathF.Abs(phase - 0.5f);
                default:
                    seed = seed * 1664525u + 1013904223u;
                    return (seed >> 8) / 8388608f - 1f;
            }
        }

        /// <summary>Attack / exponential-decay envelope.</summary>
        public static float Env(float elapsed, float attack, float decay)
        {
            if (elapsed < 0f)
            {
                return 0f;
            }

            if (elapsed < attack)
            {
                return elapsed / attack;
            }

            return MathF.Exp(-(elapsed - attack) / MathF.Max(decay, 1e-4f));
        }

        public sealed class Voice
        {
            public Wave wave = Wave.Sine;
            public float startHz = 440f, endHz = 440f;
            /// <summary>Pitch glide time constant (seconds); 0 = linear over the whole duration.</summary>
            public float glide;
            public float duration = 0.2f;
            public float attack = 0.002f, decay = 0.08f;
            public float volume = 0.5f;
            public float cutoffStart = 20000f, cutoffEnd = 20000f;
            public float detune; // cents, adds a second oscillator
            public float delayTime, delayFeedback; // simple echo
        }

        /// <summary>Renders one voice additively into <paramref name="buffer"/> at <paramref name="offset"/>.</summary>
        public static void Render(float[] buffer, int offset, int sampleRate, Voice voice, uint seed = 1u)
        {
            int count = (int)(voice.duration * sampleRate);
            float p1 = 0f, p2 = 0f, lp = 0f;
            float detuneRatio = MathF.Pow(2f, voice.detune / 1200f);
            for (int index = 0; index < count; index++)
            {
                int idx = offset + index;
                if (idx >= buffer.Length)
                {
                    break;
                }

                float time = (float)index / sampleRate;
                float progress = (float)index / count;
                float hz = voice.glide > 0f
                    ? voice.endHz + (voice.startHz - voice.endHz) * MathF.Exp(-time / voice.glide)
                    : voice.startHz + (voice.endHz - voice.startHz) * progress;
                p1 += hz / sampleRate;
                p1 -= MathF.Floor(p1);
                float sample = Osc(voice.wave, p1, ref seed);
                if (voice.detune != 0f)
                {
                    p2 += hz * detuneRatio / sampleRate;
                    p2 -= MathF.Floor(p2);
                    sample = 0.5f * (sample + Osc(voice.wave, p2, ref seed));
                }
                float cutoff = voice.cutoffStart + (voice.cutoffEnd - voice.cutoffStart) * progress;
                float smoothing = 1f - MathF.Exp(-TwoPi * cutoff / sampleRate);
                lp += (sample - lp) * smoothing;
                float fade = MathF.Min(1f, (count - index) / (sampleRate * 0.004f)); // de-click tail
                buffer[idx] += lp * Env(time, voice.attack, voice.decay) * voice.volume * fade;
            }
        }

        /// <summary>Feedback echo applied in place (wraps around for loops when <paramref name="wrap"/> is set).</summary>
        public static void Echo(float[] buffer, int sampleRate, float time, float feedback, float mix, bool wrap = false)
        {
            int delaySamples = (int)(time * sampleRate);
            if (delaySamples <= 0)
            {
                return;
            }

            int passes = wrap ? 2 : 1;
            var wet = new float[buffer.Length];
            for (int pass = 0; pass < passes; pass++)
            {
                for (int bufferIndex = 0; bufferIndex < buffer.Length; bufferIndex++)
                {
                    int index = bufferIndex - delaySamples;
                    if (index < 0)
                    {
                        if (!wrap)
                        {
                            continue;
                        }

                        index += buffer.Length;
                    }
                    wet[bufferIndex] = (buffer[index] + wet[index]) * feedback;
                }
            }

            for (int bufferIndex = 0; bufferIndex < buffer.Length; bufferIndex++)
            {
                buffer[bufferIndex] += wet[bufferIndex] * mix;
            }
        }

        /// <summary>Soft clip + gain so stacked voices never hard clip.</summary>
        public static void Master(float[] buffer, float gain)
        {
            for (int bufferIndex = 0; bufferIndex < buffer.Length; bufferIndex++)
            {
                float xPosition = buffer[bufferIndex] * gain;
                buffer[bufferIndex] = xPosition / (1f + MathF.Abs(xPosition));
            }
        }

        public static float[] Buffer(float seconds, int sampleRate) => new float[(int)(seconds * sampleRate)];
    }
}
