using Balls99.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Balls99.UI
{
    /// <summary>
    /// One component for all button motion so nothing fights over the transform:
    /// press squash with a springy release, an optional idle "breathe" of the whole button,
    /// and its glow pulsing in sync (brighter and wider on the in-breath, flaring on press).
    /// </summary>
    public sealed class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        static GameController _game;

        [SerializeField] float pressedScale = 0.9f;
        [Tooltip("Idle breathing amplitude of the whole button (0 = still).")]
        [SerializeField] float idleAmount;
        [SerializeField] float idleSpeed = 2.4f;
        [Tooltip("Optional glow behind the button, pulsed in sync with the breathing.")]
        [SerializeField] Graphic glow;
        [SerializeField] float glowPulse = 0.35f;

        Vector3 _base;
        Vector3 _glowBase;
        float _glowAlpha;
        float _target = 1f, _current = 1f, _velocity;
        float _flare;
        float _phase;

        bool Animated => idleAmount > 0f || glow != null;

        //--------- Unity Methods ------
        void Awake()
        {
            _base = transform.localScale;
            if (glow != null)
            {
                _glowBase = glow.rectTransform.localScale;
                _glowAlpha = glow.color.a;
            }
            _phase = Random.value * 6.28f; // buttons on the same screen don't breathe in lockstep
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // critically-under-damped spring: quick squash, small overshoot on release
            float accel = (_target - _current) * 420f - _velocity * 22f;
            _velocity += accel * dt;
            _current += _velocity * dt;

            float wave = Mathf.Sin(Time.unscaledTime * idleSpeed + _phase);
            float breathe = 1f + idleAmount * wave;
            transform.localScale = _base * (_current * breathe);

            if (glow != null)
            {
                _flare = Mathf.MoveTowards(_flare, 0f, dt * 3f);
                float glowAmount = 0.5f + 0.5f * wave;
                var glowColor = glow.color;
                glowColor.a = Mathf.Clamp01(_glowAlpha * (1f - glowPulse + glowPulse * 2f * glowAmount) + _flare * 0.4f);
                glow.color = glowColor;
                glow.rectTransform.localScale = _glowBase * (1f + 0.06f * glowAmount + 0.12f * _flare);
            }

            bool settled = Mathf.Abs(_current - _target) < 0.001f && Mathf.Abs(_velocity) < 0.01f;
            if (settled && !Animated)
            {
                _current = _target;
                transform.localScale = _base * _current;
                if (_target == 1f)
                {
                    enabled = false;
                }
            }
        }

        void OnDisable()
        {
            _current = _target = 1f;
            _velocity = 0f;
            transform.localScale = _base;
        }

        //--------- Unity Methods ------
        public void OnPointerDown(PointerEventData eventData)
        {
            _target = pressedScale;
            _flare = 1f;
            enabled = true;
            if (_game == null)
            {
                _game = FindAnyObjectByType<GameController>();
            }

            if (_game != null)
            {
                _game.Audio.Play(Sfx.Click);
                _game.Haptics.Light();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _target = 1f;
            enabled = true;
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            _target = 1f;
            enabled = true;
        }
    }
}
