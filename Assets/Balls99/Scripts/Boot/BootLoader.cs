using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Balls99.Boot
{
    /// <summary>
    /// First scene. Loads the game scene asynchronously while the loader animates, holds activation until the
    /// bar is full (with a short minimum so the intro can play), then fades out and switches scenes.
    /// </summary>
    public sealed class BootLoader : MonoBehaviour
    {
        [SerializeField] string gameScene = "Game";
        [SerializeField] LoaderView view;
        [Tooltip("Shortest time the loader stays on screen, so the intro animation reads.")]
        [SerializeField] float minimumDuration = 2.2f;
        [Tooltip("Where the synthwave horizon sits behind the loader (viewport height).")]
        [SerializeField, Range(0f, 1f)] float horizon = 0.46f;

        //--------- Unity Methods ------
        IEnumerator Start()
        {
            Balls99.Runtime.FrameRate.Apply();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Shader.SetGlobalFloat("_Balls99Flat", 0f);
            Shader.SetGlobalFloat("_Balls99Horizon", horizon);

            yield return null; // first frame renders the loader before the heavy load starts
            var op = SceneManager.LoadSceneAsync(gameScene);
            op.allowSceneActivation = false;

            float elapsed = 0f, shown = 0f;
            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float real = Mathf.Clamp01(op.progress / 0.9f); // 0.9 = loaded, waiting for activation
                float target = Mathf.Min(real, elapsed / minimumDuration);
                shown = Mathf.MoveTowards(shown, target, dt * 1.6f);
                view.SetProgress(shown);
                if (shown >= 1f && op.progress >= 0.9f)
                {
                    break;
                }

                yield return null;
            }

            yield return view.Outro();
            op.allowSceneActivation = true;
        }
        //--------- Unity Methods ------
    }
}
