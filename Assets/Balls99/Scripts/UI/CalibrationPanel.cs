using System.Collections.Generic;
using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Balls99.UI
{
    /// <summary>
    /// Settings ▸ Audio Sync. A metronome tick is scheduled on every beat of the game's clock; the player taps along
    /// and the median distance of their taps from the beat becomes <see cref="BeatClock.UserOffset"/>. This captures
    /// speaker/Bluetooth delay and touch latency together, which is exactly what release judging experiences.
    /// </summary>
    public sealed class CalibrationPanel : UIPanel, IPointerDownHandler
    {
        const int TapsNeeded = 8;

        [SerializeField] RectTransform pulseRing;
        [SerializeField] Image[] tapDots;
        [SerializeField] TMP_Text offsetLabel;
        [SerializeField] TMP_Text hint;
        [SerializeField] Button resetButton;
        [SerializeField] Button doneButton;
        [SerializeField] Color dotOn = new Color(0.2f, 1f, 0.6f);
        [SerializeField] Color dotOff = new Color(0.35f, 0.2f, 0.5f, 0.6f);

        UIManager _ui;
        readonly List<float> _taps = new List<float>(TapsNeeded);
        int _scheduled = int.MinValue;
        float _flash;

        BeatClock Clock => _ui.Game.Clock;

        //--------- Unity Methods ------
        protected override void Update()
        {
            base.Update();
            if (!IsVisible || _ui == null)
            {
                return;
            }

            // keep one tick queued ahead on the beat grid (sample-accurate, independent of frame rate)
            var (index, dsp) = Clock.NextBeat(0.05);
            if (index > _scheduled)
            {
                _ui.Game.Audio.ScheduleTick(dsp);
                _scheduled = index;
            }

            // the ring flashes on the calibrated beat, so after calibrating it should line up with the tick you hear
            float pulse = Mathf.Exp(-Clock.Phase * 7f);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 5f);
            pulseRing.localScale = Vector3.one * (1f + 0.35f * pulse + 0.15f * _flash);
        }

        //--------- Unity Methods ------
        public void Init(UIManager ui)
        {
            _ui = ui;
            resetButton.onClick.AddListener(() =>
            {
                Apply(0);
                hint.text = "RESET  -  TAP ALONG TO CALIBRATE AGAIN";
            });
            doneButton.onClick.AddListener(Close);
        }

        protected override void OnShow()
        {
            _taps.Clear();
            _scheduled = int.MinValue;
            RefreshDots();
            ShowOffset(_ui.Game.Save.Data.audioOffsetMs);
            hint.text = "TAP ANYWHERE ON EVERY CLICK";
            _ui.Game.Audio.DuckMusic(true);
        }

        public void Close()
        {
            _ui.Game.Audio.DuckMusic(false);
            Hide();
        }

        /// <summary>Taps anywhere on the card count (the buttons swallow their own presses).</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsVisible)
            {
                return;
            }

            _taps.Add(Clock.RawOffsetFromBeat());
            _flash = 1f;
            RefreshDots();
            if (_taps.Count < TapsNeeded)
            {
                return;
            }

            int ms = Mathf.RoundToInt((float)(BeatClock.CalibrationFromTaps(_taps) * 1000.0));
            Apply(ms);
            hint.text = "SAVED  -  TAP AGAIN TO REFINE, OR DONE";
            _taps.Clear();
        }

        void Apply(int ms)
        {
            var save = _ui.Game.Save;
            save.Data.audioOffsetMs = ms;
            save.Save();
            Clock.UserOffset = ms / 1000.0;
            ShowOffset(ms);
            RefreshDots();
        }

        void ShowOffset(int ms) => offsetLabel.text = ms == 0 ? "OFFSET  0 MS" : $"OFFSET  {ms:+0;-0} MS";

        void RefreshDots()
        {
            for (int tapDotIndex = 0; tapDotIndex < tapDots.Length; tapDotIndex++)
            {
                tapDots[tapDotIndex].color = tapDotIndex < _taps.Count ? dotOn : dotOff;
            }
        }
    }
}
