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

        /// <summary>
        /// Player calibration (seconds, + means taps land late): covers what the buffer estimate can't see —
        /// Bluetooth headphones, OS mixers and touch-input delay. Set from Settings ▸ Audio Sync.
        /// </summary>
        public double UserOffset { get; set; }

        public BeatClock()
        {
            AudioSettings.GetDSPBufferSize(out int length, out int buffers);
            int rate = Mathf.Max(1, AudioSettings.outputSampleRate);
            _latency = Math.Min(0.25, (double)length * Math.Max(1, buffers) / rate);
            _origin = AudioSettings.dspTime + 0.25;
        }

        /// <summary>Audible time on the DSP clock, as the player perceives it.</summary>
        double Heard => AudioSettings.dspTime - _latency - UserOffset;

        /// <summary>Beats since the clock started (fractional).</summary>
        public double Beats => (Heard - _origin) / SecondsPerBeat;

        /// <summary>Signed seconds from the nearest beat ignoring <see cref="UserOffset"/> (what calibration measures).</summary>
        public float RawOffsetFromBeat()
        {
            double beats = (AudioSettings.dspTime - _latency - _origin) / SecondsPerBeat;
            double phase = beats - Math.Floor(beats);
            return (float)((phase < 0.5 ? phase : phase - 1.0) * SecondsPerBeat);
        }

        /// <summary>Index and DSP start time of the next beat at least <paramref name="lead"/> seconds away,
        /// for scheduling a click that will be heard exactly on that beat.</summary>
        public (int index, double dsp) NextBeat(double lead = 0.05)
        {
            double target = AudioSettings.dspTime + lead;
            int beatIndex = (int)Math.Ceiling((target - _origin) / SecondsPerBeat);
            return (beatIndex, _origin + beatIndex * SecondsPerBeat);
        }

        /// <summary>Median of tap offsets, clamped to a sane range; the new <see cref="UserOffset"/>.</summary>
        public static double CalibrationFromTaps(System.Collections.Generic.IList<float> rawOffsets)
        {
            if (rawOffsets == null || rawOffsets.Count == 0)
            {
                return 0;
            }

            var sorted = new System.Collections.Generic.List<float>(rawOffsets);
            sorted.Sort();
            int count = sorted.Count;
            double median = count % 2 == 1 ? sorted[count / 2] : (sorted[count / 2 - 1] + sorted[count / 2]) * 0.5;
            return Math.Max(-0.25, Math.Min(0.25, median));
        }

        public int BeatIndex => (int)Math.Floor(Beats);

        /// <summary>0 right on a beat, rising to 1 just before the next one.</summary>
        public float Phase
        {
            get
            {
                double beats = Beats;
                return (float)(beats - Math.Floor(beats));
            }
        }

        /// <summary>Signed seconds from the nearest beat (negative = early).</summary>
        public float OffsetFromBeat()
        {
            float phase = Phase;
            double off = phase < 0.5f ? phase : phase - 1f;
            return (float)(off * SecondsPerBeat);
        }

        public BeatJudgement JudgeNow() => Judge(OffsetFromBeat());

        public static BeatJudgement Judge(float offsetSeconds)
        {
            float absoluteOffset = Mathf.Abs(offsetSeconds);
            if (absoluteOffset <= PerfectWindow)
            {
                return BeatJudgement.Perfect;
            }

            if (absoluteOffset <= GoodWindow)
            {
                return BeatJudgement.Good;
            }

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
