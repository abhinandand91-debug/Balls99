using Balls99.Runtime;
using UnityEngine;

namespace Balls99.UI
{
    /// <summary>Routes game state to screens. Screens talk to the game through the controller's public API.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] MenuScreen menu;
        [SerializeField] HudScreen hud;
        [SerializeField] PausePanel pause;
        [SerializeField] GameOverPanel gameOver;
        [SerializeField] ShopPanel shop;
        [SerializeField] SettingsPanel settings;
        [SerializeField] CalibrationPanel calibration;

        public GameController Game => game;

        //--------- Unity Methods ------
        void Awake()
        {
            menu.Init(this);
            hud.Init(this);
            pause.Init(this);
            gameOver.Init(this);
            shop.Init(this);
            settings.Init(this);
            calibration.Init(this);
            foreach (var uiPanel in new UIPanel[] { menu, hud, pause, gameOver, shop, settings, calibration })
            {
                uiPanel.Hide();
            }

            game.StateChanged += OnStateChanged;
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.StateChanged -= OnStateChanged;
            }
        }

#if UNITY_ANDROID || UNITY_EDITOR
        void Update()
        {
            // Android back button / Escape
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (calibration.IsVisible)
            {
                calibration.Close();
            }
            else if (shop.IsVisible)
            {
                shop.Hide();
            }
            else if (settings.IsVisible)
            {
                settings.Hide();
            }
            else if (pause.IsVisible)
            {
                ClosePause();
            }
            else if (game.State == GameState.Aiming || game.State == GameState.Shooting || game.State == GameState.Advancing)
            {
                OpenPause();
            }
            else if (game.State == GameState.GameOver)
            {
                Home();
            }
            else
            {
                Application.Quit();
            }
        }
#endif
        //--------- Unity Methods ------

        void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Menu:
                    hud.Hide();
                    pause.Hide();
                    gameOver.Hide();
                    menu.Show();
                    break;
                case GameState.GameOver:
                    gameOver.Show();
                    break;
                default:
                    menu.Hide();
                    gameOver.Hide();
                    if (calibration.IsVisible)
                    {
                        calibration.Close();
                    }
                    else if (shop.IsVisible)
                    {
                        shop.Hide();
                    }

                    if (settings.IsVisible)
                    {
                        settings.Hide();
                    }

                    if (!hud.IsVisible)
                    {
                        hud.Show();
                    }

                    break;
            }
        }

        public void OpenPause()
        {
            game.SetPaused(true);
            pause.Show();
        }
        public void ClosePause()
        {
            pause.Hide();
            game.SetPaused(false);
        }
        public void OpenShop() => shop.Show();
        public void OpenSettings() => settings.Show();
        public void OpenCalibration() => calibration.Show();

        public void Play(GameMode mode) => game.StartGame(mode);

        public void Restart()
        {
            pause.Hide();
            game.StartGame();
        }

        public void Home()
        {
            pause.Hide();
            game.GoToMenu();
        }
    }
}
