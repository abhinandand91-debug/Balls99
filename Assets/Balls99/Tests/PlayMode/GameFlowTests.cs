using System.Collections;
using System.IO;
using Balls99.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Balls99.Tests
{
    public sealed class GameFlowTests
    {
        GameController _game;
        AimController _aim;

        IEnumerator Boot()
        {
            SaveService.DeleteAll();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<GameController>();
            _aim = Object.FindAnyObjectByType<AimController>(FindObjectsInactive.Include);
        }

        /// <summary>Drives the same entry points as the touch surface: press, slide, release.</summary>
        IEnumerator ShootAt(float angle)
        {
            while (_game.State != GameState.Aiming)
            {
                yield return null;
            }

            _aim.ResetAim();
            _aim.PointerDown(0, new Vector2(Screen.width * 0.5f, 200f));
            _aim.PointerDrag(0, new Vector2(Screen.width * 0.5f + angle / 170f * Screen.width, 200f));
            yield return null;
            _aim.PointerUp(0);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PlaysTurnsUntilGameOverAndRestarts()
        {
            yield return Boot();
            Assert.AreEqual(GameState.Menu, _game.State);
            _game.StartGame();
            Assert.AreEqual(GameState.Aiming, _game.State);

            Time.timeScale = 4f;
            float[] angles = { 0f, -40f, 35f, -15f, 60f, -65f };
            int turns = 0;
            while (_game.State != GameState.GameOver && turns < 60)
            {
                yield return ShootAt(angles[turns % angles.Length]);
                Assert.AreEqual(GameState.Shooting, _game.State);
                while (_game.State == GameState.Shooting || _game.State == GameState.Advancing)
                {
                    yield return null;
                }

                turns++;
                Assert.AreEqual(turns, _game.Score);
            }
            Time.timeScale = 1f;
            Assert.AreEqual(GameState.GameOver, _game.State, "rows keep coming, so a run must end");
            Assert.GreaterOrEqual(_game.Save.Data.best, _game.Score);

            _game.StartGame();
            Assert.AreEqual(0, _game.Score);
            Assert.AreEqual(1, _game.BallCount);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BootLoadsGameScene()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            float elapsed = 0f;
            while (Object.FindAnyObjectByType<GameController>() == null && elapsed < 15f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(Object.FindAnyObjectByType<GameController>(), "boot must hand over to the Game scene");
            yield return null;
            Assert.AreEqual("Game", SceneManager.GetActiveScene().name);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SwitchingViewsKeepsPlaying()
        {
            yield return Boot();
            _game.StartGame();
            _game.SetView(ViewMode.Tilted);
            yield return ShootAt(15f);
            _game.SetView(ViewMode.Flat);
            while (_game.State == GameState.Shooting || _game.State == GameState.Advancing)
            {
                yield return null;
            }

            Assert.AreEqual(1, _game.Score);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RecallEndsVolleyEarly()
        {
            yield return Boot();
            _game.StartGame();
            yield return ShootAt(10f);
            yield return null;
            _game.Recall();
            float elapsed = 0f;
            while (_game.State == GameState.Shooting && elapsed < 3f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            Assert.AreNotEqual(GameState.Shooting, _game.State);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CaptureScreens()
        {
            string dir = System.Environment.GetEnvironmentVariable("BALLS_SHOTS");
            Assume.That(dir, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(dir);
            yield return Boot();

            var cam = Camera.main;
            var rt = new RenderTexture(1080, 1920, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            Object.FindAnyObjectByType<CameraRig>().Fit();
            yield return new WaitForSeconds(0.5f);
            yield return Shot(cam, rt, dir, "1_menu");

            _game.StartGame();
            yield return new WaitForSeconds(0.4f);
            yield return Shot(cam, rt, dir, "2_aim");

            Time.timeScale = 3f;
            for (int index = 0; index < 6; index++)
            {
                yield return ShootAt(index % 2 == 0 ? -30f : 25f);
                while (_game.State != GameState.Aiming)
                {
                    yield return null;
                }
            }
            Time.timeScale = 1f;
            _aim.PointerDown(0, new Vector2(Screen.width * 0.5f, 200f));
            _aim.PointerDrag(0, new Vector2(Screen.width * 0.5f - Screen.width * 0.18f, 200f));
            yield return new WaitForSeconds(0.2f);
            yield return Shot(cam, rt, dir, "3_board");
            _aim.PointerUp(0);
            yield return new WaitForSeconds(0.25f);
            yield return Shot(cam, rt, dir, "4_shooting");

            Object.FindAnyObjectByType<Balls99.UI.UIManager>().OpenPause();
            yield return WaitUnscaled(0.4f);
            yield return Shot(cam, rt, dir, "5_pause");
            Object.FindAnyObjectByType<Balls99.UI.UIManager>().ClosePause();

            _game.Save.Data.stars = 120;
            Object.FindAnyObjectByType<Balls99.UI.UIManager>().Home();
            yield return new WaitForSeconds(0.3f);
            Object.FindAnyObjectByType<Balls99.UI.UIManager>().OpenShop();
            yield return new WaitForSeconds(0.4f);
            yield return Shot(cam, rt, dir, "6_shop");

            Time.timeScale = 1f;
            cam.targetTexture = null;
            rt.Release();
        }

        static IEnumerator WaitUnscaled(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
        }

        static IEnumerator Shot(Camera cam, RenderTexture rt, string dir, string name)
        {
            yield return new WaitForEndOfFrame();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
