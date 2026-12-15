using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.Boot
{
    /// <summary>
    /// Neon loading animation, all on unscaled time from one Update:
    /// the logo drops in with a bounce and then bobs (an optional second piece follows a beat later),
    /// the halo behind it pops in and breathes,
    /// a glowing ball hops along the progress bar leaving a fading trail, tips cycle underneath.
    /// </summary>
    public sealed class LoaderView : MonoBehaviour
    {
        [Tooltip("Main logo piece: drops in, then bobs.")]
        [SerializeField] RectTransform ringA;
        [Tooltip("Optional second piece that follows a beat later.")]
        [SerializeField] RectTransform ringB;
        [SerializeField] RectTransform title;
        [SerializeField] CanvasGroup titleGroup;
        [SerializeField] RectTransform barArea;
        [SerializeField] RectTransform fill;
        [SerializeField] RectTransform runner;
        [SerializeField] Image[] trail;
        [SerializeField] TMP_Text percent;
        [SerializeField] TMP_Text tip;
        [SerializeField] Image fader;
        [SerializeField] float hopHeight = 46f;
        [SerializeField] float hopRate = 2.6f;
        [SerializeField]
        string[] tips =
        {
            "BANK SHOTS OFF THE WALLS TO REACH THE BACK ROWS",
            "GRAB +1 RINGS EARLY - MORE BALLS, BIGGER COMBOS",
            "THE FIRST BALL TO LAND PICKS YOUR NEXT SPOT",
            "TAP THE ARROW TO CALL YOUR BALLS BACK",
            "STARS UNLOCK NEW NEON BALLS IN THE SHOP",
        };

        Vector2 _ringAHome, _ringBHome;
        float _time;
        float _progress;
        int _tip = -1;
        float _tipTime;
        Vector2[] _history;
        float _historyTimer;

        //--------- Unity Methods ------
        void Awake()
        {
            _ringAHome = ringA.anchoredPosition;
            if (ringB != null)
            {
                _ringBHome = ringB.anchoredPosition;
            }

            _history = new Vector2[trail.Length];
            fader.color = new Color(0f, 0f, 0f, 0f);
            NextTip();
            Apply();
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            _tipTime += Time.unscaledDeltaTime;
            if (_tipTime > 2.6f)
            {
                NextTip();
            }

            Apply();
        }

        //--------- Unity Methods ------
        public void SetProgress(float progress)
        {
            _progress = progress;
            percent.SetText("{0}%", Mathf.RoundToInt(progress * 100f));
        }

        public IEnumerator Outro()
        {
            for (float elapsed = 0f; elapsed < 0.35f; elapsed += Time.unscaledDeltaTime)
            {
                fader.color = new Color(0f, 0f, 0f, elapsed / 0.35f);
                yield return null;
            }
            fader.color = Color.black;
        }

        void Apply()
        {
            // rings: staggered drop with a bounce, then a gentle out-of-phase bob
            ringA.anchoredPosition = _ringAHome + Vector2.up * Drop(_time) + Vector2.up * Bob(_time, 0f);
            ringA.localScale = Squash(_time);
            if (ringB != null)
            {
                ringB.anchoredPosition = _ringBHome + Vector2.up * Drop(_time - 0.14f) + Vector2.up * Bob(_time, 1.7f);
                ringB.localScale = Squash(_time - 0.14f);
            }

            // title: pop in after the rings land, then breathe
            float tt = Mathf.Clamp01((_time - 0.45f) / 0.35f);
            titleGroup.alpha = tt;
            title.localScale = Vector3.one * (BackOut(tt) * (1f + 0.02f * Mathf.Sin(_time * 3f)));

            // bar + hopping ball
            fill.anchorMax = new Vector2(Mathf.Max(0.001f, _progress), 1f);
            float width = barArea.rect.width;
            float xPosition = Mathf.Lerp(-width * 0.5f, width * 0.5f, _progress);
            float phase = _time * hopRate % 1f;
            float yPosition = 4f * phase * (1f - phase) * hopHeight; // parabola hop
            runner.anchoredPosition = new Vector2(xPosition, yPosition);
            float squash = phase < 0.08f || phase > 0.92f ? 0.82f : 1f;
            runner.localScale = new Vector3(2f - squash, squash, 1f);

            _historyTimer += Time.unscaledDeltaTime;
            if (_historyTimer > 0.035f)
            {
                _historyTimer = 0f;
                for (int index = _history.Length - 1; index > 0; index--)
                {
                    _history[index] = _history[index - 1];
                }

                _history[0] = runner.anchoredPosition;
            }
            for (int trailIndex = 0; trailIndex < trail.Length; trailIndex++)
            {
                trail[trailIndex].rectTransform.anchoredPosition = _history[trailIndex];
                var trailColor = trail[trailIndex].color;
                trailColor.a = 0.5f * (1f - (float)trailIndex / trail.Length);
                trail[trailIndex].color = trailColor;
                trail[trailIndex].rectTransform.localScale = Vector3.one * (1f - 0.1f * trailIndex);
            }

            // tip fade in/out
            float tipAlpha = Mathf.Clamp01(_tipTime / 0.3f) * Mathf.Clamp01((2.6f - _tipTime) / 0.3f);
            tip.alpha = tipAlpha;
        }

        void NextTip()
        {
            _tipTime = 0f;
            _tip = (_tip + 1) % tips.Length;
            tip.SetText(tips[_tip]);
        }

        static float Drop(float time)
        {
            if (time < 0f)
            {
                return 900f;
            }

            const float dropDuration = 0.6f;
            if (time >= dropDuration)
            {
                return 0f;
            }

            return (1f - BounceOut(time / dropDuration)) * 900f;
        }

        static Vector3 Squash(float time)
        {
            // brief squash on each bounce contact of the drop
            float squash = time > 0f && time < 0.75f ? 1f - 0.12f * Mathf.Abs(Mathf.Sin(time * 14f)) * (1f - time / 0.75f) : 1f;
            return new Vector3(2f - squash, squash, 1f);
        }

        static float Bob(float time, float offset) => time < 0.7f ? 0f : Mathf.Sin((time - 0.7f) * 2.4f + offset) * 10f;

        static float BackOut(float progress)
        {
            const float overshoot = 1.7f;
            progress -= 1f;
            return progress * progress * ((overshoot + 1f) * progress + overshoot) + 1f;
        }

        static float BounceOut(float progress)
        {
            if (progress < 1f / 2.75f)
            {
                return 7.5625f * progress * progress;
            }

            if (progress < 2f / 2.75f)
            {
                progress -= 1.5f / 2.75f;
                return 7.5625f * progress * progress + 0.75f;
            }
            if (progress < 2.5f / 2.75f)
            {
                progress -= 2.25f / 2.75f;
                return 7.5625f * progress * progress + 0.9375f;
            }
            progress -= 2.625f / 2.75f;
            return 7.5625f * progress * progress + 0.984375f;
        }
    }
}
