using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class MenuScreen : UIPanel
    {
        [SerializeField] Button playButton;
        [SerializeField] Button shopButton;
        [SerializeField] Button settingsButton;
        [SerializeField] TMP_Text stars;
        [SerializeField] TMP_Text best;

        UIManager _ui;

        public void Init(UIManager ui)
        {
            _ui = ui;
            playButton.onClick.AddListener(ui.Play);
            shopButton.onClick.AddListener(ui.OpenShop);
            settingsButton.onClick.AddListener(ui.OpenSettings);
            ui.Game.Save.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        void Refresh()
        {
            var data = _ui.Game.Save.Data;
            stars.SetText("{0}", data.stars);
            best.SetText("{0}", data.best);
        }
    }
}
