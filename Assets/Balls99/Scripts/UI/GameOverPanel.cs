using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class GameOverPanel : UIPanel
    {
        [SerializeField] TMP_Text score;
        [SerializeField] TMP_Text best;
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
            score.SetText("{0}", game.Score);
            best.SetText("BEST {0}", game.Save.Data.best);
            newBest.SetActive(game.Score > 0 && game.Score >= game.Save.Data.best);
            reviveCost.SetText("{0}", game.Config.reviveCost);
            reviveButton.gameObject.SetActive(game.CanRevive);
        }
    }
}
