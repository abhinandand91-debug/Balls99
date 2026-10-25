using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class HudScreen : UIPanel
    {
        [SerializeField] TMP_Text score;
        [SerializeField] TMP_Text stars;
        [SerializeField] Button pauseButton;
        [SerializeField] Button recallButton;
        [SerializeField] GameObject speedBadge;
        [SerializeField] TMP_Text speedLabel;
        [SerializeField] GameObject tutorial;

        UIManager _ui;
        GameController _game;

        public void Init(UIManager ui)
        {
            _ui = ui;
            _game = ui.Game;
            pauseButton.onClick.AddListener(ui.OpenPause);
            recallButton.onClick.AddListener(_game.Recall);
            _game.ScoreChanged += s => score.SetText("{0}", s);
            _game.StarsChanged += s => stars.SetText("{0}", s);
            _game.SpeedChanged += OnSpeed;
            _game.StateChanged += OnState;
        }

        protected override void OnShow()
        {
            score.SetText("{0}", _game.Score);
            stars.SetText("{0}", _game.Save.Data.stars);
            OnSpeed(_game.Speed);
            OnState(_game.State);
        }

        void OnSpeed(float speed)
        {
            bool fast = speed > 1f;
            speedBadge.SetActive(fast);
            if (fast) speedLabel.SetText("x{0}", Mathf.RoundToInt(speed));
        }

        void OnState(GameState state)
        {
            recallButton.gameObject.SetActive(state == GameState.Shooting);
            tutorial.SetActive(state == GameState.Aiming && _game.Score == 0);
        }
    }
}
