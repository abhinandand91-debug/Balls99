using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class PausePanel : UIPanel
    {
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button homeButton;

        public void Init(UIManager ui)
        {
            resumeButton.onClick.AddListener(ui.ClosePause);
            restartButton.onClick.AddListener(ui.Restart);
            homeButton.onClick.AddListener(ui.Home);
        }
    }
}
