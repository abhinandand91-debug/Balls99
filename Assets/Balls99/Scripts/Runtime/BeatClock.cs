using System;
using UnityEngine;

namespace Balls99.Runtime
{
    public enum BeatJudgement { Miss, Good, Perfect }

    /// <summary>
    /// The game's metronome. Driven by <see cref="AudioSettings.dspTime"/> (the audio hardware clock, not frame time) and
    /// shifted by the output buffer latency, so "on the beat" means what the player hears. The music loop is scheduled
    /// onto this grid, and the beat keeps ticking with music muted so the visual cues still work.
    /// </summary>
    public sealed class BeatClock
    {
        public const float Bpm = 100f;
        public const int BeatsPerBar = 4;
        public const float PerfectWindow = 0.075f; // seconds either side of the beat
        public const float GoodWindow = 0.15f;

        public static double SecondsPerBeat => 60.0 / Bpm;

        readonly double _origin;
        readonly double _latency;

        public BeatClock()
        {
            AudioSettings.GetDSPBufferSize(out int length, out int buffers);
            int rate = Mathf.Max(1, AudioSettings.outputSampleRate);
            _latency = Math.Min(0.25, (double)length * Math.Max(1, buffers) / rate);
            _origin = AudioSettings.dspTime + 0.25;
        }

        /// <summary>Audible time on the DSP clock.</summary>
        double Heard => AudioSettings.dspTime - _latency;

        /// <summary>Beats since the clock started (fractional).</summary>
        public double Beats => (Heard - _origin) / SecondsPerBeat;

        public int BeatIndex => (int)Math.Floor(Beats);

        /// <summary>0 right on a beat, rising to 1 just before the next one.</summary>
        public float Phase
        {
            get
            {
                double b = Beats;
                return (float)(b - Math.Floor(b));
            }
        }

        /// <summary>Signed seconds from the nearest beat (negative = early).</summary>
        public float OffsetFromBeat()
        {
            float p = Phase;
            double off = p < 0.5f ? p : p - 1f;
            return (float)(off * SecondsPerBeat);
        }

        public BeatJudgement JudgeNow() => Judge(OffsetFromBeat());

        public static BeatJudgement Judge(float offsetSeconds)
        {
            float a = Mathf.Abs(offsetSeconds);
            if (a <= PerfectWindow) return BeatJudgement.Perfect;
            if (a <= GoodWindow) return BeatJudgement.Good;
            return BeatJudgement.Miss;
        }

        /// <summary>DSP time of the next bar line at least <paramref name="lead"/> seconds away (for PlayScheduled).</summary>
        public double NextBarDsp(double lead = 0.1)
        {
            double bar = SecondsPerBeat * BeatsPerBar;
            double target = AudioSettings.dspTime + lead;
            double bars = Math.Ceiling((target - _origin) / bar);
            return _origin + Math.Max(0, bars) * bar;
        }
    }
}
