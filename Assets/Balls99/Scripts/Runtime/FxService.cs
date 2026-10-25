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

        void Awake()
        {
            _emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            if (screenFlash != null) screenFlash.enabled = false;
        }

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
            if (screenFlash == null) return;
            _flashColor = color;
            _flash = Mathf.Max(_flash, strength);
            screenFlash.enabled = true;
        }

        public void FloatText(Vector3 position, string value, Color color, float scale = 1f)
        {
            var t = _pool.Count > 0 ? _pool.Pop() : Instantiate(floatingTextPrefab, transform);
            t.gameObject.SetActive(true);
            t.text = value;
            t.color = color;
            t.transform.SetPositionAndRotation(position, CameraRig.Facing);
            t.transform.localScale = Vector3.one * scale;
            _active.Add(new Floating { text = t, start = position, color = color, scale = scale });
        }

        public void ClearTexts()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Recycle(i);
        }

        void Emit(ParticleSystem system, Vector3 position, Color color, int count)
        {
            _emit.position = position;
            _emit.startColor = color;
            system.Emit(_emit, count);
        }

        static Color Bright(Color c) => Color.Lerp(c, Color.white, 0.55f);

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var f = _active[i];
                f.age += dt;
                float t = f.age / textLifetime;
                if (t >= 1f) { Recycle(i); continue; }
                f.text.transform.position = f.start + Vector3.up * (textRise * (1f - (1f - t) * (1f - t)));
                float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) * 4f);
                f.text.transform.localScale = Vector3.one * (f.scale * pop);
                var c = f.color;
                c.a = 1f - t * t;
                f.text.color = c;
                _active[i] = f;
            }

            if (_flash > 0f)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 3f);
                var c = _flashColor;
                c.a = _flash;
                screenFlash.color = c;
                if (_flash <= 0f) screenFlash.enabled = false;
            }
        }

        void Recycle(int i)
        {
            var t = _active[i].text;
            t.gameObject.SetActive(false);
            _pool.Push(t);
            _active.RemoveAt(i);
        }
    }
}
