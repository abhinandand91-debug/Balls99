using UnityEngine;

namespace Balls99.UI
{
    /// <summary>Insets a RectTransform to Screen.safeArea (notches, punch holes, gesture bar).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _applied;
        Vector2Int _size;

        //--------- Unity Methods ------
        void OnEnable()
        {
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != _applied || _size.x != Screen.width || _size.y != Screen.height)
            {
                Apply();
            }
        }

        //--------- Unity Methods ------
        void Apply()
        {
            var safe = Screen.safeArea;
            _applied = safe;
            _size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
