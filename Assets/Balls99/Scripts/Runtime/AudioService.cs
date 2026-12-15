using System.Threading.Tasks;
using UnityEngine;

namespace Balls99.Runtime
{
    public enum Sfx { Hit, Break, PickupBall, PickupStar, Shoot, Click, Shift, GameOver, Buy, Combo, Perfect, Good }

    /// <summary>
    /// Synthwave sound: every effect is rendered by <see cref="Synth"/> at startup (no audio files shipped).
    /// Hits and breaks climb a pentatonic ladder during a volley, so combos literally sound higher.
    /// A procedural music loop renders on a worker thread and starts as soon as it is ready.
    /// A voice pool with per-sound throttling keeps a 100-ball volley from flooding the mixer.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        const int SampleRate = 44100;
        const int MusicRate = 22050;
        const int Voices = 10;
        static readonly int[] Ladder = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };

        [SerializeField, Range(0f, 1f)] float sfxVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.32f;

        AudioClip[] _clips;
        float[] _minGap;
        float[] _lastPlay;
        AudioSource[] _sources;
        AudioSource _music;
        AudioSource _metronome;
        AudioClip _tick;
        Task<float[]> _musicJob;
        int _next;
        bool _enabled = true;
        bool _musicEnabled = true;

        /// <summary>The beat grid everything rhythmic is judged against; the music loop is scheduled onto it.</summary>
        public BeatClock Clock => _clock ??= new BeatClock();
        BeatClock _clock;

        public bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        public bool MusicEnabled
        {
            get => _musicEnabled;
            set
            {
                _musicEnabled = value;
                if (_music == null)
                {
                    return;
                }

                if (value && _music.clip != null && !_music.isPlaying)
                {
                    _music.PlayScheduled(Clock.NextBarDsp());
                }
                else if (!value)
                {
                    _music.Stop();
                }
            }
        }

        //--------- Unity Methods ------
        void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // browsers have no worker threads for Task.Run: render on the main thread (the boot loader hides the cost)
            _musicJob = Task.FromResult(RenderMusic());
#else
            _musicJob = Task.Run(RenderMusic);
#endif

            int count = System.Enum.GetValues(typeof(Sfx)).Length;
            _clips = new AudioClip[count];
            _minGap = new float[count];
            _lastPlay = new float[count];
            for (int index = 0; index < count; index++)
            {
                _lastPlay[index] = -1f;
            }

            _clips[(int)Sfx.Hit] = Make("hit", HitSound());
            _clips[(int)Sfx.Break] = Make("break", BreakSound());
            _clips[(int)Sfx.PickupBall] = Make("pickup", Arpeggio(new[] { 72, 76, 79, 84 }, 0.045f, Synth.Wave.Square, 0.2f));
            _clips[(int)Sfx.PickupStar] = Make("star", Bells(new[] { 88, 91, 96 }, 0.06f));
            _clips[(int)Sfx.Shoot] = Make("shoot", ShootSound());
            _clips[(int)Sfx.Click] = Make("click", Single(new Synth.Voice { wave = Synth.Wave.Triangle, startHz = 1800, endHz = 1500, duration = 0.04f, decay = 0.015f, volume = 0.35f }));
            _clips[(int)Sfx.Shift] = Make("shift", ShiftSound());
            _clips[(int)Sfx.GameOver] = Make("over", GameOverSound());
            _clips[(int)Sfx.Buy] = Make("buy", Arpeggio(new[] { 72, 76, 79, 84, 88 }, 0.06f, Synth.Wave.Square, 0.2f));
            _clips[(int)Sfx.Combo] = Make("combo", ComboSound());
            _clips[(int)Sfx.Perfect] = Make("perfect", Bells(new[] { 81, 88, 93 }, 0.025f));
            _clips[(int)Sfx.Good] = Make("good", Single(new Synth.Voice { wave = Synth.Wave.Triangle, startHz = Synth.Midi(84), endHz = Synth.Midi(84), duration = 0.18f, decay = 0.07f, volume = 0.3f }));

            _minGap[(int)Sfx.Hit] = 0.035f;
            _minGap[(int)Sfx.Break] = 0.045f;
            _minGap[(int)Sfx.Shoot] = 0.06f;
            _minGap[(int)Sfx.PickupBall] = 0.05f;
            _minGap[(int)Sfx.Combo] = 0.3f;

            _sources = new AudioSource[Voices];
            for (int index = 0; index < Voices; index++)
            {
                var audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.volume = sfxVolume;
                _sources[index] = audioSource;
            }
            _tick = Make("tick", Single(new Synth.Voice { wave = Synth.Wave.Triangle, startHz = 1760f, endHz = 1500f, duration = 0.05f, decay = 0.018f, volume = 0.5f }));
            _metronome = gameObject.AddComponent<AudioSource>();
            _metronome.playOnAwake = false;
            _metronome.clip = _tick;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = musicVolume;
            _music.priority = 0;
        }

        void Update()
        {
            if (_musicJob == null || !_musicJob.IsCompleted)
            {
                return;
            }

            if (_musicJob.Status == TaskStatus.RanToCompletion)
            {
                var data = _musicJob.Result;
                var clip = AudioClip.Create("music", data.Length, 1, MusicRate, false);
                clip.SetData(data, 0);
                _music.clip = clip;
                // the loop is exactly 4 bars at the clock's tempo, so starting on a bar line keeps it on the grid forever
                if (_musicEnabled)
                {
                    _music.PlayScheduled(Clock.NextBarDsp());
                }
            }
            else
            {
                Debug.LogWarning("Music render failed: " + _musicJob.Exception);
            }

            _musicJob = null;
            enabled = false;
        }

        //--------- Unity Methods ------
        /// <summary>Plays the calibration tick so it is heard exactly at <paramref name="dsp"/> on the beat grid.</summary>
        public void ScheduleTick(double dsp)
        {
            if (!_enabled)
            {
                return;
            }

            _metronome.PlayScheduled(dsp);
        }

        /// <summary>Music drops right down while calibrating so the ticks are clear.</summary>
        public void DuckMusic(bool duck)
        {
            if (_music != null)
            {
                _music.volume = duck ? musicVolume * 0.15f : musicVolume;
            }
        }

        public void Play(Sfx sfx, float pitch = 1f)
        {
            if (!_enabled)
            {
                return;
            }

            int id = (int)sfx;
            float now = Time.unscaledTime;
            if (now - _lastPlay[id] < _minGap[id])
            {
                return;
            }

            _lastPlay[id] = now;

            var src = _sources[_next];
            _next = (_next + 1) % Voices;
            src.pitch = pitch;
            src.PlayOneShot(_clips[id]);
        }

        /// <summary>Block hit number <paramref name="index"/> of this volley: climbs the scale every two hits.</summary>
        public void PlayHit(int index) => Play(Sfx.Hit, Step(index / 2));

        /// <summary>Break number <paramref name="combo"/> (1-based) of this volley.</summary>
        public void PlayBreak(int combo) => Play(Sfx.Break, Step(Mathf.Min(combo - 1, 5)));

        static float Step(int ladderStep) => Mathf.Pow(2f, Ladder[Mathf.Clamp(ladderStep, 0, Ladder.Length - 1)] / 12f);

        // ------------------------------------------------------------------ sound design

        static float[] HitSound()
        {
            var buffer = Synth.Buffer(0.22f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Square, startHz = 523f, endHz = 523f, duration = 0.12f, decay = 0.045f, volume = 0.22f, cutoffStart = 6000f, cutoffEnd = 1500f });
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 1046f, endHz = 1046f, duration = 0.1f, decay = 0.04f, volume = 0.25f });
            Synth.Echo(buffer, SampleRate, 0.07f, 0.25f, 0.3f);
            return buffer;
        }

        static float[] BreakSound()
        {
            var buffer = Synth.Buffer(0.5f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 170f, endHz = 42f, glide = 0.04f, duration = 0.25f, decay = 0.12f, volume = 0.9f });
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.05f, decay = 0.012f, volume = 0.45f, cutoffStart = 9000f, cutoffEnd = 3000f }, 7u);
            foreach (int note in new[] { 69, 76, 81 })
            {
                Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Saw, startHz = Synth.Midi(note), endHz = Synth.Midi(note), detune = 14f, duration = 0.3f, decay = 0.11f, volume = 0.14f, cutoffStart = 5000f, cutoffEnd = 700f });
            }

            Synth.Echo(buffer, SampleRate, 0.11f, 0.3f, 0.35f);
            return buffer;
        }

        static float[] ShootSound()
        {
            var buffer = Synth.Buffer(0.09f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 1700f, endHz = 650f, glide = 0.018f, duration = 0.08f, decay = 0.03f, volume = 0.2f });
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.03f, decay = 0.008f, volume = 0.06f, cutoffStart = 8000f, cutoffEnd = 8000f }, 3u);
            return buffer;
        }

        static float[] ShiftSound()
        {
            var buffer = Synth.Buffer(0.45f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.4f, attack = 0.14f, decay = 0.12f, volume = 0.22f, cutoffStart = 300f, cutoffEnd = 2600f }, 11u);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 70f, endHz = 42f, duration = 0.35f, attack = 0.02f, decay = 0.15f, volume = 0.4f });
            return buffer;
        }

        static float[] GameOverSound()
        {
            var buffer = Synth.Buffer(1.6f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Saw, startHz = 330f, endHz = 55f, detune = 20f, duration = 1.1f, attack = 0.01f, decay = 0.6f, volume = 0.3f, cutoffStart = 3500f, cutoffEnd = 150f });
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 120f, endHz = 30f, glide = 0.1f, duration = 0.6f, decay = 0.3f, volume = 0.7f });
            Synth.Echo(buffer, SampleRate, 0.18f, 0.35f, 0.4f);
            return buffer;
        }

        static float[] ComboSound()
        {
            var buffer = Synth.Buffer(0.8f, SampleRate);
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Saw, startHz = 300f, endHz = 1400f, detune = 18f, duration = 0.32f, attack = 0.25f, decay = 0.08f, volume = 0.16f, cutoffStart = 800f, cutoffEnd = 7000f });
            Synth.Render(buffer, 0, SampleRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.32f, attack = 0.26f, decay = 0.06f, volume = 0.08f, cutoffStart = 1000f, cutoffEnd = 9000f }, 5u);
            int off = (int)(0.3f * SampleRate);
            foreach (int note in new[] { 84, 88, 91, 96 })
            {
                Synth.Render(buffer, off, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = Synth.Midi(note), endHz = Synth.Midi(note), duration = 0.4f, decay = 0.18f, volume = 0.12f });
            }

            Synth.Echo(buffer, SampleRate, 0.12f, 0.3f, 0.35f);
            return buffer;
        }

        static float[] Arpeggio(int[] notes, float step, Synth.Wave wave, float volume)
        {
            var buffer = Synth.Buffer(step * notes.Length + 0.35f, SampleRate);
            for (int noteIndex = 0; noteIndex < notes.Length; noteIndex++)
            {
                Synth.Render(buffer, (int)(noteIndex * step * SampleRate), SampleRate, new Synth.Voice { wave = wave, startHz = Synth.Midi(notes[noteIndex]), endHz = Synth.Midi(notes[noteIndex]), duration = 0.14f, decay = 0.06f, volume = volume, cutoffStart = 6000f, cutoffEnd = 2500f });
            }

            Synth.Echo(buffer, SampleRate, 0.11f, 0.3f, 0.35f);
            return buffer;
        }

        static float[] Bells(int[] notes, float step)
        {
            var buffer = Synth.Buffer(step * notes.Length + 0.6f, SampleRate);
            for (int noteIndex = 0; noteIndex < notes.Length; noteIndex++)
            {
                int off = (int)(noteIndex * step * SampleRate);
                float hz = Synth.Midi(notes[noteIndex]);
                Synth.Render(buffer, off, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = hz, endHz = hz, duration = 0.5f, decay = 0.2f, volume = 0.22f });
                Synth.Render(buffer, off, SampleRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = hz * 2.76f, endHz = hz * 2.76f, duration = 0.2f, decay = 0.06f, volume = 0.07f });
            }
            Synth.Echo(buffer, SampleRate, 0.13f, 0.3f, 0.35f);
            return buffer;
        }

        static float[] Single(Synth.Voice voice)
        {
            var buffer = Synth.Buffer(voice.duration, SampleRate);
            Synth.Render(buffer, 0, SampleRate, voice);
            return buffer;
        }

        /// <summary>Four-bar original synthwave loop at 100 BPM: kick/snare/hats, saw bass, detuned pad, echoing arp.</summary>
        static float[] RenderMusic()
        {
            const float bpm = BeatClock.Bpm;
            float beat = 60f / bpm;
            float sixteenth = beat / 4f;
            int[] roots = { 45, 41, 48, 43 };      // A, F, C, G
            bool[] minor = { true, false, false, false };
            float bar = beat * 4f;

            var drums = Synth.Buffer(bar * 4f, MusicRate);
            var bass = Synth.Buffer(bar * 4f, MusicRate);
            var space = Synth.Buffer(bar * 4f, MusicRate); // pad + arp, gets the echo

            for (int index = 0; index < 4; index++)
            {
                float barStart = index * bar;
                int root = roots[index];
                int third = root + (minor[index] ? 3 : 4);
                int fifth = root + 7;

                for (int quarterIndex = 0; quarterIndex < 4; quarterIndex++)
                {
                    int at = (int)((barStart + quarterIndex * beat) * MusicRate);
                    Synth.Render(drums, at, MusicRate, new Synth.Voice { wave = Synth.Wave.Sine, startHz = 130f, endHz = 45f, glide = 0.03f, duration = 0.3f, decay = 0.14f, volume = 0.75f });
                    if (quarterIndex % 2 == 1)
                    {
                        Synth.Render(drums, at, MusicRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.22f, decay = 0.07f, volume = 0.3f, cutoffStart = 6000f, cutoffEnd = 2500f }, (uint)(index * 31 + quarterIndex));
                        Synth.Render(drums, at, MusicRate, new Synth.Voice { wave = Synth.Wave.Triangle, startHz = 220f, endHz = 160f, duration = 0.1f, decay = 0.04f, volume = 0.2f });
                    }
                    int hat = (int)((barStart + quarterIndex * beat + beat * 0.5f) * MusicRate);
                    Synth.Render(drums, hat, MusicRate, new Synth.Voice { wave = Synth.Wave.Noise, duration = 0.05f, decay = 0.015f, volume = 0.07f }, (uint)(index * 17 + quarterIndex + 99));
                }

                for (int eighthIndex = 0; eighthIndex < 8; eighthIndex++)
                {
                    int note = (eighthIndex % 2 == 0 ? root : root + 12) - 12;
                    Synth.Render(bass, (int)((barStart + eighthIndex * beat * 0.5f) * MusicRate), MusicRate, new Synth.Voice { wave = Synth.Wave.Saw, startHz = Synth.Midi(note), endHz = Synth.Midi(note), duration = beat * 0.48f, decay = 0.16f, volume = 0.32f, cutoffStart = 900f, cutoffEnd = 350f });
                }

                foreach (int count in new[] { root + 12, third + 12, fifth + 12 })
                {
                    Synth.Render(space, (int)(barStart * MusicRate), MusicRate, new Synth.Voice { wave = Synth.Wave.Saw, startHz = Synth.Midi(count), endHz = Synth.Midi(count), detune = 12f, duration = bar, attack = 0.35f, decay = 2.2f, volume = 0.07f, cutoffStart = 1100f, cutoffEnd = 2000f });
                }

                int[] arp = { root + 24, third + 24, fifth + 24, third + 36 };
                for (int step = 0; step < 16; step++)
                {
                    int count = arp[step % arp.Length];
                    Synth.Render(space, (int)((barStart + step * sixteenth) * MusicRate), MusicRate, new Synth.Voice { wave = Synth.Wave.Square, startHz = Synth.Midi(count), endHz = Synth.Midi(count), duration = sixteenth * 0.9f, decay = 0.05f, volume = 0.045f, cutoffStart = 3500f, cutoffEnd = 1800f });
                }
            }

            Synth.Echo(space, MusicRate, beat * 0.75f, 0.4f, 0.55f, wrap: true);
            var mix = new float[drums.Length];
            for (int mixIndex = 0; mixIndex < mix.Length; mixIndex++)
            {
                mix[mixIndex] = drums[mixIndex] + bass[mixIndex] + space[mixIndex];
            }

            Synth.Master(mix, 1.1f);
            return mix;
        }

        static AudioClip Make(string name, float[] data)
        {
            Synth.Master(data, 1.2f);
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
