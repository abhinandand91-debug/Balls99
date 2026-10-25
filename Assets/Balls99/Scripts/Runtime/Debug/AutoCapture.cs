#if BALLS_CAPTURE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Balls99.Runtime.DebugTools
{
    /// <summary>Capture-only build helper (BALLS_CAPTURE define): plays a few turns, saves screenshots, quits.</summary>
    public sealed class AutoCapture : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string dir = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shots") dir = args[i + 1];
            if (dir == null) return;
            Directory.CreateDirectory(dir);
            Application.runInBackground = true; // keep rendering when the capture window is not focused
            new GameObject("AutoCapture").AddComponent<AutoCapture>()._dir = dir;
        }

        string _dir;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            SaveService.DeleteAll();
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("0_loading");
            GameController game = null;
            while (game == null) { game = FindAnyObjectByType<GameController>(); yield return null; }
            var aim = FindAnyObjectByType<AimController>(FindObjectsInactive.Include);
            var ui = FindAnyObjectByType<Balls99.UI.UIManager>();
            yield return new WaitForSeconds(1f);
            yield return Shot("1_menu");

            game.StartGame();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("2_aim");

            for (int i = 0; i < 7; i++)
            {
                while (game.State != GameState.Aiming) yield return null;
                Fire(aim, i % 2 == 0 ? -30f : 25f);
                Time.timeScale = 3f;
                if (i == 5)
                {
                    Time.timeScale = 1f;
                    yield return new WaitForSeconds(0.45f);
                    yield return Shot("4_shooting");
                }
            }
            Time.timeScale = 1f;
            while (game.State != GameState.Aiming) yield return null;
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
            game.StartGame();
            yield return new WaitForSeconds(0.5f);
            Fire(aim, 30f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("7_flat_shooting");
            game.SetView(ViewMode.Tilted);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("8_tilted");
            game.SetView(ViewMode.Flat);
            Application.Quit();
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
