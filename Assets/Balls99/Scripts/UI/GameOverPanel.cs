using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class GameOverPanel : UIPanel
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text score;
        [SerializeField] TMP_Text best;
        [SerializeField] TMP_Text stats;
        [SerializeField] GameObject newBest;
        [SerializeField] Button reviveButton;
        [SerializeField] TMP_Text reviveCost;
        [SerializeField] Button restartButton;
        [SerializeField] Button homeButton;

        UIManager _ui;

        public void Init(UIManager ui)
        {
            _ui = ui;
            restartButton.onClick.AddListener(ui.Restart);
            homeButton.onClick.AddListener(ui.Home);
            reviveButton.onClick.AddListener(() => ui.Game.Revive());
        }

        protected override void OnShow()
        {
            var game = _ui.Game;
            bool daily = game.Mode == GameMode.Daily;
            title.SetText(daily ? "DAILY  " + DailySeed.Label(DailySeed.TodayUtc) : "GAME OVER");
            score.SetText("{0}", game.Points);
            best.SetText(daily ? "TODAY'S BEST {0}" : "BEST {0}", game.BestForMode);
            stats.SetText("ROW {0}   •   {1} PERFECT", game.Score, game.Perfects);
            newBest.SetActive(game.Points > 0 && game.Points >= game.BestForMode);
            reviveCost.SetText("{0}", game.Config.reviveCost);
            reviveButton.gameObject.SetActive(game.CanRevive);
        }
    }
}
