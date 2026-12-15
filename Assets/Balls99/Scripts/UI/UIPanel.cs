using UnityEngine;

namespace Balls99.UI
{
    /// <summary>Fade + pop show/hide on unscaled time, so panels animate while the game is paused.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanel : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] float duration = 0.18f;

        CanvasGroup _group;
        float _t;
        bool _visible;

        public bool IsVisible => _visible;

        //--------- Unity Methods ------
        protected virtual void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        protected virtual void Update()
        {
            float target = _visible ? 1f : 0f;
            if (_t == target)
            {
                return;
            }

            _t = Mathf.MoveTowards(_t, target, Time.unscaledDeltaTime / duration);
            Apply();
            if (!_visible && _t == 0f)
            {
                gameObject.SetActive(false);
            }
        }

        //--------- Unity Methods ------
        public void Show()
        {
            if (_group == null)
            {
                Awake();
            }

            _visible = true;
            gameObject.SetActive(true);
            _group.blocksRaycasts = true;
            _group.interactable = true;
            OnShow();
        }

        public void Hide()
        {
            if (_group == null)
            {
                Awake();
            }

            _visible = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            if (!gameObject.activeInHierarchy || _t == 0f)
            {
                _t = 0f;
                Apply();
                gameObject.SetActive(false);
            }
        }

        protected virtual void OnShow()
        { }

        void Apply()
        {
            _group.alpha = _t;
            if (card != null)
            {
                // back-out overshoot on the way in
                float panelScale = _visible ? 1f + 0.1f * Mathf.Sin(_t * Mathf.PI) * (1f - _t * 0.5f) : 0.9f + 0.1f * _t;
                card.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, _t) * panelScale;
            }
        }
    }
}
