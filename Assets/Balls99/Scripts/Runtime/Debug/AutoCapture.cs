#if BALLS_CAPTURE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Balls99.Runtime.DebugTools
{
    /// <summary>Capture-only build helper (BALLS_CAPTURE define): plays a few turns, saves screenshots, quits.</summary>
    public sealed class AutoCapture : MonoBehaviour
    {

        //--------- Unity Methods ------
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            SaveService.DeleteAll();
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("0_loading");
            GameController game = null;
            while (game == null)
            {
                game = FindAnyObjectByType<GameController>();
                yield return null;
            }
            var aim = FindAnyObjectByType<AimController>(FindObjectsInactive.Include);
            var ui = FindAnyObjectByType<Balls99.UI.UIManager>();
            yield return new WaitForSeconds(1f);
            yield return Shot("1_menu");

            game.StartGame(GameMode.Daily);
            yield return new WaitForSeconds(0.6f);
            yield return WaitForPhase(game, 0.55f); // approach ring mid-flight
            yield return Shot("2_aim");

            for (int index = 0; index < 7; index++)
            {
                while (game.State != GameState.Aiming)
                {
                    yield return null;
                }

                if (index == 4)
                {
                    Time.timeScale = 1f;
                }

                yield return FireOnBeat(game, aim, index % 2 == 0 ? -30f : 25f);
                if (index == 4)
                {
                    yield return new WaitForSecondsRealtime(0.18f);
                    yield return Shot("4_perfect");
                }
                Time.timeScale = 3f;
            }
            Time.timeScale = 1f;
            while (game.State != GameState.Aiming)
            {
                yield return null;
            }

            aim.PointerDown(0, new Vector2(Screen.width * 0.5f, 100f));
            aim.PointerDrag(0, new Vector2(Screen.width * 0.32f, 100f));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("3_board");
            aim.Cancel();

            ui.OpenPause();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("5_pause");
            ui.ClosePause();

            game.Save.Data.stars = 120;
            ui.Home();
            yield return new WaitForSeconds(0.4f);
            ui.OpenShop();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("6_shop");

            ui.Home();
            yield return new WaitForSeconds(0.3f);
            ui.OpenSettings();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("9_settings");
            ui.OpenCalibration();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("10_calibration");
            FindAnyObjectByType<Balls99.UI.CalibrationPanel>().Close();
            FindAnyObjectByType<Balls99.UI.SettingsPanel>().Hide();
            yield return new WaitForSecondsRealtime(0.3f);
            game.StartGame(GameMode.Endless);
            yield return new WaitForSeconds(0.5f);
            yield return FireOnBeat(game, aim, 30f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("7_flat_shooting");
            game.SetView(ViewMode.Tilted);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("8_tilted");
            game.SetView(ViewMode.Flat);
            Application.Quit();
        }
        //--------- Unity Methods ------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string dir = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int index = 0; index < args.Length - 1; index++)
            {
                if (args[index] == "-shots")
                {
                    dir = args[index + 1];
                }
            }

            if (dir == null)
            {
                return;
            }

            Directory.CreateDirectory(dir);
            Application.runInBackground = true; // keep rendering when the capture window is not focused
            new GameObject("AutoCapture").AddComponent<AutoCapture>()._dir = dir;
        }

        string _dir;

        /// <summary>Waits for the beat (real time: the clock runs on the audio hardware) and releases on it.</summary>
        static IEnumerator FireOnBeat(GameController game, AimController aim, float angle)
        {
            while (true)
            {
                float beatPhase = game.Clock.Phase;
                if (beatPhase > 0.985f || beatPhase < 0.02f)
                {
                    break;
                }

                yield return null;
            }
            Fire(aim, angle);
        }

        static IEnumerator WaitForPhase(GameController game, float phase)
        {
            while (Mathf.Abs(game.Clock.Phase - phase) > 0.03f)
            {
                yield return null;
            }
        }

        static void Fire(AimController aim, float angle)
        {
            aim.ResetAim();
            aim.PointerDown(0, new Vector2(Screen.width * 0.5f, 100f));
            aim.PointerDrag(0, new Vector2(Screen.width * 0.5f + angle / 170f * Screen.width, 100f));
            aim.PointerUp(0);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
        }
    }
}
#endif
