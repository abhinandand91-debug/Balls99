using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class MenuScreen : UIPanel
    {
        [SerializeField] Button playButton;
        [SerializeField] Button dailyButton;
        [SerializeField] TMP_Text dailyLabel;
        [SerializeField] Button shopButton;
        [SerializeField] Button settingsButton;
        [SerializeField] TMP_Text stars;
        [SerializeField] TMP_Text best;

        UIManager _ui;

        public void Init(UIManager ui)
        {
            _ui = ui;
            playButton.onClick.AddListener(() => ui.Play(GameMode.Endless));
            dailyButton.onClick.AddListener(() => ui.Play(GameMode.Daily));
            shopButton.onClick.AddListener(ui.OpenShop);
            settingsButton.onClick.AddListener(ui.OpenSettings);
            ui.Game.Save.Changed += Refresh;
        }

        protected override void OnShow() => Refresh();

        void Refresh()
        {
            var game = _ui.Game;
            stars.SetText("{0}", game.Save.Data.stars);
            best.SetText("{0}", game.Save.Data.best);
            int daily = game.DailyBest;
            string day = DailySeed.Label(DailySeed.TodayUtc);
            dailyLabel.text = daily > 0 ? $"DAILY  {day}  •  {daily}" : $"DAILY  {day}";
        }
    }
}
