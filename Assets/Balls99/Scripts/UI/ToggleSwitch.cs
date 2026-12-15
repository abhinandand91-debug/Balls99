using System;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    /// <summary>Pill switch with a sliding knob.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ToggleSwitch : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] RectTransform knob;
        [SerializeField] Color onColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField] Color offColor = new Color(0.45f, 0.4f, 0.55f);
        [SerializeField] float travel = 40f;

        public event Action<bool> Changed;
        public bool Value { get; private set; }

        float _pos;

        //--------- Unity Methods ------
        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => SetValue(!Value, false));
        }

        void Update()
        {
            float target = Value ? 1f : 0f;
            _pos = Mathf.MoveTowards(_pos, target, Time.unscaledDeltaTime * 8f);
            Apply();
            if (_pos == target)
            {
                enabled = false;
            }
        }

        //--------- Unity Methods ------
        public void SetValue(bool value, bool silent)
        {
            Value = value;
            if (silent)
            {
                _pos = value ? 1f : 0f;
                Apply();
            }
            enabled = true;
            if (!silent)
            {
                Changed?.Invoke(value);
            }
        }

        void Apply()
        {
            knob.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, _pos), 0f);
            background.color = Color.Lerp(offColor, onColor, _pos);
        }
    }
}
