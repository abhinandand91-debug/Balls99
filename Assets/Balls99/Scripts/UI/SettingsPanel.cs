using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class SettingsPanel : UIPanel
    {
        [SerializeField] ToggleSwitch sound;
        [SerializeField] ToggleSwitch music;
        [SerializeField] ToggleSwitch haptics;
        [SerializeField] ToggleSwitch tiltedView;
        [SerializeField] Button closeButton;
        [SerializeField] Button calibrateButton;
        [SerializeField] TMPro.TMP_Text offsetValue;

        UIManager _ui;

        public void Init(UIManager ui)
        {
            _ui = ui;
            closeButton.onClick.AddListener(Hide);
            calibrateButton.onClick.AddListener(ui.OpenCalibration);
            ui.Game.Save.Changed += RefreshOffset;
            sound.Changed += on =>
            {
                ui.Game.Save.Data.sound = on;
                ui.Game.Audio.Enabled = on;
                ui.Game.Save.Save();
            };
            music.Changed += on =>
            {
                ui.Game.Save.Data.music = on;
                ui.Game.Audio.MusicEnabled = on;
                ui.Game.Save.Save();
            };
            tiltedView.Changed += on => ui.Game.SetView(on ? Balls99.Runtime.ViewMode.Tilted : Balls99.Runtime.ViewMode.Flat);
            haptics.Changed += on =>
            {
                ui.Game.Save.Data.haptics = on;
                ui.Game.Haptics.Enabled = on;
                ui.Game.Save.Save();
            };
        }

        protected override void OnShow()
        {
            sound.SetValue(_ui.Game.Save.Data.sound, true);
            music.SetValue(_ui.Game.Save.Data.music, true);
            haptics.SetValue(_ui.Game.Save.Data.haptics, true);
            tiltedView.SetValue(_ui.Game.Save.Data.tiltedView, true);
            RefreshOffset();
        }

        void RefreshOffset()
        {
            int ms = _ui.Game.Save.Data.audioOffsetMs;
            offsetValue.text = ms == 0 ? "0 MS" : $"{ms:+0;-0} MS";
        }
    }
}
