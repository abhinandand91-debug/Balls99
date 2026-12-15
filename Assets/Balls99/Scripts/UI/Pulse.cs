using UnityEngine;

namespace Balls99.UI
{
    /// <summary>Idle "breathing" scale and optional sideways sway (play button glow, tutorial hand).</summary>
    public sealed class Pulse : MonoBehaviour
    {
        [SerializeField] float scaleAmount = 0.05f;
        [SerializeField] float scaleSpeed = 3f;
        [SerializeField] float swayDistance;
        [SerializeField] float swaySpeed = 2.2f;

        Vector3 _scale;
        Vector2 _pos;

        //--------- Unity Methods ------
        void Awake()
        {
            _scale = transform.localScale;
            _pos = ((RectTransform)transform).anchoredPosition;
        }

        void Update()
        {
            float time = Time.unscaledTime;
            transform.localScale = _scale * (1f + scaleAmount * Mathf.Sin(time * scaleSpeed));
            if (swayDistance != 0f)
            {
                ((RectTransform)transform).anchoredPosition = _pos + Vector2.right * (Mathf.Sin(time * swaySpeed) * swayDistance);
            }
        }
        //--------- Unity Methods ------
    }
}
