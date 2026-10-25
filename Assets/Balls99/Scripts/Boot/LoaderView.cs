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
        [SerializeField] string[] tips =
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

        void Awake()
        {
            _ringAHome = ringA.anchoredPosition;
            if (ringB != null) _ringBHome = ringB.anchoredPosition;
            _history = new Vector2[trail.Length];
            fader.color = new Color(0f, 0f, 0f, 0f);
            NextTip();
            Apply();
        }

        public void SetProgress(float p)
        {
            _progress = p;
            percent.SetText("{0}%", Mathf.RoundToInt(p * 100f));
        }

        public IEnumerator Outro()
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                fader.color = new Color(0f, 0f, 0f, t / 0.35f);
                yield return null;
            }
            fader.color = Color.black;
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            _tipTime += Time.unscaledDeltaTime;
            if (_tipTime > 2.6f) NextTip();
            Apply();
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
            float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, _progress);
            float phase = _time * hopRate % 1f;
            float y = 4f * phase * (1f - phase) * hopHeight; // parabola hop
            runner.anchoredPosition = new Vector2(x, y);
            float squash = phase < 0.08f || phase > 0.92f ? 0.82f : 1f;
            runner.localScale = new Vector3(2f - squash, squash, 1f);

            _historyTimer += Time.unscaledDeltaTime;
            if (_historyTimer > 0.035f)
            {
                _historyTimer = 0f;
                for (int i = _history.Length - 1; i > 0; i--) _history[i] = _history[i - 1];
                _history[0] = runner.anchoredPosition;
            }
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i].rectTransform.anchoredPosition = _history[i];
                var c = trail[i].color;
                c.a = 0.5f * (1f - (float)i / trail.Length);
                trail[i].color = c;
                trail[i].rectTransform.localScale = Vector3.one * (1f - 0.1f * i);
            }

            // tip fade in/out
            float a = Mathf.Clamp01(_tipTime / 0.3f) * Mathf.Clamp01((2.6f - _tipTime) / 0.3f);
            tip.alpha = a;
        }

        void NextTip()
        {
            _tipTime = 0f;
            _tip = (_tip + 1) % tips.Length;
            tip.SetText(tips[_tip]);
        }

        static float Drop(float t)
        {
            if (t < 0f) return 900f;
            const float d = 0.6f;
            if (t >= d) return 0f;
            return (1f - BounceOut(t / d)) * 900f;
        }

        static Vector3 Squash(float t)
        {
            // brief squash on each bounce contact of the drop
            float s = t > 0f && t < 0.75f ? 1f - 0.12f * Mathf.Abs(Mathf.Sin(t * 14f)) * (1f - t / 0.75f) : 1f;
            return new Vector3(2f - s, s, 1f);
        }

        static float Bob(float t, float offset) => t < 0.7f ? 0f : Mathf.Sin((t - 0.7f) * 2.4f + offset) * 10f;

        static float BackOut(float t)
        {
            const float s = 1.7f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        static float BounceOut(float t)
        {
            if (t < 1f / 2.75f) return 7.5625f * t * t;
            if (t < 2f / 2.75f) { t -= 1.5f / 2.75f; return 7.5625f * t * t + 0.75f; }
            if (t < 2.5f / 2.75f) { t -= 2.25f / 2.75f; return 7.5625f * t * t + 0.9375f; }
            t -= 2.625f / 2.75f;
            return 7.5625f * t * t + 0.984375f;
        }
    }
}
