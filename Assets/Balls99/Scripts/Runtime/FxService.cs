using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.Runtime
{
    /// <summary>
    /// All gameplay VFX. Every effect is a shared ParticleSystem driven with Emit (per-call colour, size and
    /// position, zero allocations): sparks, shards that bounce on the board, flat shockwave rings.
    /// Plus pooled world-space floating texts and a full-screen UI flash.
    /// </summary>
    public sealed class FxService : MonoBehaviour
    {
        [SerializeField] ParticleSystem sparks;
        [SerializeField] ParticleSystem shards;
        [SerializeField] ParticleSystem rings;
        [SerializeField] TextMeshPro floatingTextPrefab;
        [SerializeField] Image screenFlash;
        [SerializeField] float textRise = 1.2f;
        [SerializeField] float textLifetime = 0.7f;

        //--------- Unity Methods ------
        void Awake()
        {
            _emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            if (screenFlash != null)
            {
                screenFlash.enabled = false;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int index = _active.Count - 1; index >= 0; index--)
            {
                var active = _active[index];
                active.age += dt;
                float lifeProgress = active.age / textLifetime;
                if (lifeProgress >= 1f)
                {
                    Recycle(index);
                    continue;
                }
                active.text.transform.position = active.start + Vector3.up * (textRise * (1f - (1f - lifeProgress) * (1f - lifeProgress)));
                float pop = lifeProgress < 0.15f ? Mathf.Lerp(0.6f, 1.15f, lifeProgress / 0.15f) : Mathf.Lerp(1.15f, 1f, (lifeProgress - 0.15f) * 4f);
                active.text.transform.localScale = Vector3.one * (active.scale * pop);
                var textColor = active.color;
                textColor.a = 1f - lifeProgress * lifeProgress;
                active.text.color = textColor;
                _active[index] = active;
            }

            if (_flash > 0f)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 3f);
                var flashColor = _flashColor;
                flashColor.a = _flash;
                screenFlash.color = flashColor;
                if (_flash <= 0f)
                {
                    screenFlash.enabled = false;
                }
            }
        }

        //--------- Unity Methods ------
        struct Floating
        {
            public TextMeshPro text;
            public Vector3 start;
            public float age;
            public float scale;
            public Color color;
        }

        readonly List<Floating> _active = new List<Floating>(16);
        readonly Stack<TextMeshPro> _pool = new Stack<TextMeshPro>();
        ParticleSystem.EmitParams _emit;
        float _flash;
        Color _flashColor;

        /// <summary>Small spark spray where a ball touches a block.</summary>
        public void Hit(Vector3 contact, Color color) => Emit(sparks, contact, Bright(color), 4);

        /// <summary>Block destroyed: shards, sparks and an expanding ring. Bigger with the combo count.</summary>
        public void Break(Vector3 position, Color color, int combo)
        {
            var bright = Bright(color);
            Emit(shards, position, color, 10);
            Emit(sparks, position, bright, 14 + Mathf.Min(combo, 10) * 2);
            _emit.startSize = 1.4f + Mathf.Min(combo, 10) * 0.12f;
            Emit(rings, position + Vector3.up * 0.02f, color, 1);
            _emit.ResetStartSize();
        }

        public void Pickup(Vector3 position, Color color)
        {
            Emit(sparks, position, Bright(color), 10);
            _emit.startSize = 0.9f;
            Emit(rings, position, color, 1);
            _emit.ResetStartSize();
        }

        public void Muzzle(Vector3 position, Color color) => Emit(sparks, position, Bright(color), 2);

        public void Flash(Color color, float strength)
        {
            if (screenFlash == null)
            {
                return;
            }

            _flashColor = color;
            _flash = Mathf.Max(_flash, strength);
            screenFlash.enabled = true;
        }

        public void FloatText(Vector3 position, string value, Color color, float scale = 1f)
        {
            var textMeshPro = _pool.Count > 0 ? _pool.Pop() : Instantiate(floatingTextPrefab, transform);
            textMeshPro.gameObject.SetActive(true);
            textMeshPro.text = value;
            textMeshPro.color = color;
            textMeshPro.transform.SetPositionAndRotation(position, CameraRig.Facing);
            textMeshPro.transform.localScale = Vector3.one * scale;
            _active.Add(new Floating { text = textMeshPro, start = position, color = color, scale = scale });
        }

        public void ClearTexts()
        {
            for (int index = _active.Count - 1; index >= 0; index--)
            {
                Recycle(index);
            }
        }

        void Emit(ParticleSystem system, Vector3 position, Color color, int count)
        {
            _emit.position = position;
            _emit.startColor = color;
            system.Emit(_emit, count);
        }

        static Color Bright(Color baseColor) => Color.Lerp(baseColor, Color.white, 0.55f);

        void Recycle(int index)
        {
            var textMeshPro = _active[index].text;
            textMeshPro.gameObject.SetActive(false);
            _pool.Push(textMeshPro);
            _active.RemoveAt(index);
        }
    }
}
