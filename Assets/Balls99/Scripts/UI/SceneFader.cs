using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    /// <summary>Fades the scene in from black on start (picks up where the boot loader's fade-out ended).</summary>
    [RequireComponent(typeof(Image))]
    public sealed class SceneFader : MonoBehaviour
    {
        [SerializeField] float duration = 0.45f;

        Image _image;
        float _t;

        //--------- Unity Methods ------
        void Awake()
        {
            _image = GetComponent<Image>();
            _image.color = Color.black;
            _image.raycastTarget = false;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime / duration;
            _image.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, _t));
            if (_t >= 1f)
            {
                gameObject.SetActive(false);
            }
        }
        //--------- Unity Methods ------
    }
}
