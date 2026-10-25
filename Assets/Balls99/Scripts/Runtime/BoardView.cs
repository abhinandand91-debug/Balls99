using System.Collections.Generic;
using Balls99.Core;
using Balls99.Data;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>
    /// Mirrors <see cref="BoardModel"/>. Block bodies and their light pools are not GameObjects: they are drawn every
    /// frame straight from the model with GPU instancing (one draw per hp tier, plus one for flashing blocks), so a full
    /// board costs ~17 draw calls instead of ~140 renderers. Only the number labels and the few pickups are pooled views.
    /// Animates the per-turn row shift by sliding one shared content transform.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] BlockView labelPrefab;
        [SerializeField] PickupView ballPickupPrefab;
        [SerializeField] PickupView starPickupPrefab;
        [SerializeField] Mesh puckMesh;
        [SerializeField] Material blockMaterial;
        [SerializeField] Material blockGlowMaterial;
        [SerializeField] Material flashMaterial;
        [SerializeField] Transform content;
        [SerializeField] float puckHeight = 0.28f;

        const float PunchDuration = 0.14f;
        const float FlashDuration = 0.05f;

        static readonly int PulseId = Shader.PropertyToID("_Balls99GridPulse");
        static readonly int DangerId = Shader.PropertyToID("_Balls99Danger");

        GameConfig _config;
        BoardRules _rules;
        BoardModel _model;
        CellView[] _views;      // label for blocks, pickup view otherwise
        float[] _punch;
        float[] _flash;
        TierLook[] _tiers;
        InstancedBatch[] _bodies;
        InstancedBatch[] _glows;
        InstancedBatch _flashing;
        Mesh _quad;

        readonly Stack<BlockView> _labelPool = new Stack<BlockView>();
        readonly Stack<PickupView> _ballPool = new Stack<PickupView>();
        readonly Stack<PickupView> _starPool = new Stack<PickupView>();

        float _shiftTime = -1f;
        float _shiftDuration;
        float _shiftFrom, _shiftTo;
        float _pulse;
        float _danger, _dangerTarget;

        public bool IsShifting => _shiftTime >= 0f;

        /// <summary>1 on the beat, decaying to 0; pucks bump and their light pools swell with the music.</summary>
        public float BeatPulse { get; set; }

        public void Init(GameConfig config, BoardModel model)
        {
            _config = config;
            _rules = config.board;
            _model = model;
            int cells = model.Rows * model.Columns;
            _views = new CellView[cells];
            _punch = new float[cells];
            _flash = new float[cells];
            _quad = config.quadMesh;

            int colorId = Shader.PropertyToID("_Color");
            int tiers = config.blockPalette.Length;
            _tiers = new TierLook[tiers];
            _bodies = new InstancedBatch[tiers];
            _glows = new InstancedBatch[tiers];
            for (int i = 0; i < tiers; i++)
            {
                var c = config.blockPalette[i];
                var body = new Material(blockMaterial) { name = "Block Tier " + i };
                body.SetColor(colorId, c);
                var glow = new Material(blockGlowMaterial) { name = "Block Glow " + i };
                glow.SetColor(colorId, new Color(c.r, c.g, c.b, blockGlowMaterial.GetColor(colorId).a));
                _tiers[i] = new TierLook { body = body, glow = glow, color = c };
                _bodies[i] = new InstancedBatch(puckMesh, body, 32);
                _glows[i] = new InstancedBatch(_quad, glow, 32);
            }
            _flashing = new InstancedBatch(puckMesh, flashMaterial, 16);
            Shader.SetGlobalFloat(PulseId, 0f);
            Shader.SetGlobalFloat(DangerId, 0f);
        }

        /// <summary>Red warning glow while blocks sit in the last row.</summary>
        public void SetDanger(bool danger) => _dangerTarget = danger ? 1f : 0f;

        public static Vector3 ToWorld(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);

        public Vector3 CellWorld(int row, int col) => ToWorld(_rules.CellCenter(row, col));

        TierLook Tier(int hp) => _tiers[_config.TierOf(hp)];

        public Color TierColor(int hp) => Tier(hp).color;

        /// <summary>Drops every view and recreates them from the model at rest.</summary>
        public void Rebuild()
        {
            for (int i = 0; i < _views.Length; i++) Release(i);
            System.Array.Clear(_punch, 0, _punch.Length);
            System.Array.Clear(_flash, 0, _flash.Length);
            for (int r = 0; r < _model.Rows; r++)
            for (int c = 0; c < _model.Columns; c++)
                Spawn(r, c);
            _shiftTime = -1f;
            content.localPosition = Vector3.zero;
        }

        public void Clear()
        {
            for (int i = 0; i < _views.Length; i++) Release(i);
            _shiftTime = -1f;
            content.localPosition = Vector3.zero;
        }

        public void OnBlockHit(int row, int col, int hpLeft)
        {
            int i = row * _model.Columns + col;
            if (hpLeft <= 0)
            {
                Release(i);
                _punch[i] = _flash[i] = 0f;
                return;
            }
            _punch[i] = PunchDuration;
            _flash[i] = FlashDuration;
            if (_views[i] is BlockView label)
            {
                label.SetHp(hpLeft);
                label.Punch();
            }
        }

        public void RemoveAt(int row, int col) => Release(row * _model.Columns + col);

        /// <summary>The model has shifted down one row and filled row 0: move views to match and slide everything in.</summary>
        public void ShiftDownAndSpawnTop()
        {
            int cols = _model.Columns;
            int lastRow = (_model.Rows - 1) * cols;
            for (int i = lastRow; i < lastRow + cols; i++) Release(i);
            System.Array.Copy(_views, 0, _views, cols, lastRow);
            System.Array.Copy(_punch, 0, _punch, cols, lastRow);
            System.Array.Copy(_flash, 0, _flash, cols, lastRow);
            System.Array.Clear(_views, 0, cols);
            System.Array.Clear(_punch, 0, cols);
            System.Array.Clear(_flash, 0, cols);
            for (int i = cols; i < _views.Length; i++)
                if (_views[i] != null) _views[i].transform.localPosition = CellWorld(i / cols, i % cols);
            for (int c = 0; c < cols; c++) Spawn(0, c);

            // views now sit at their new cells; start the shared content transform one row up and slide down
            StartSlide(_rules.cellSize, 0f);
            _pulse = 1f;
        }

        /// <summary>Game over: slide the whole board one row further so the bottom blocks visibly cross the line.</summary>
        public void SlideOverflow() => StartSlide(0f, -_rules.cellSize);

        void StartSlide(float fromZ, float toZ)
        {
            _shiftFrom = fromZ;
            _shiftTo = toZ;
            _shiftDuration = Mathf.Max(0.01f, _config.rowShiftDuration);
            _shiftTime = 0f;
            content.localPosition = new Vector3(0f, 0f, fromZ);
        }

        void Update()
        {
            if (_pulse > 0f || _danger != _dangerTarget)
            {
                _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 2.5f);
                _danger = Mathf.MoveTowards(_danger, _dangerTarget, Time.deltaTime * 2f);
                Shader.SetGlobalFloat(PulseId, _pulse);
                Shader.SetGlobalFloat(DangerId, _danger);
            }
            if (_shiftTime < 0f) return;
            _shiftTime += Time.deltaTime;
            float t = Mathf.Clamp01(_shiftTime / _shiftDuration);
            float e = 1f - (1f - t) * (1f - t) * (1f - t); // ease out cubic
            content.localPosition = new Vector3(0f, 0f, Mathf.LerpUnclamped(_shiftFrom, _shiftTo, e));
            if (t >= 1f) _shiftTime = -1f;
        }

        void LateUpdate()
        {
            if (_model == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < _bodies.Length; i++) { _bodies[i].Clear(); _glows[i].Clear(); }
            _flashing.Clear();

            Vector3 offset = content.position;
            float d = _rules.blockRadius * 2f;
            float half = puckHeight * 0.5f;
            var flat = Quaternion.Euler(90f, 0f, 0f);
            float beat = BeatPulse;
            float bump = 1f + 0.06f * beat;
            var glowScale = new Vector3(d * 2.3f, d * 2.3f, 1f) * (1f + 0.25f * beat);
            int cols = _model.Columns;

            for (int i = 0; i < _views.Length; i++)
            {
                ref Cell cell = ref _model[i / cols, i % cols];
                if (cell.kind != CellKind.Block) continue;

                Vector3 p = CellWorld(i / cols, i % cols) + offset;
                float s = bump;
                if (_punch[i] > 0f)
                {
                    _punch[i] -= dt;
                    float k = Mathf.Clamp01(_punch[i] / PunchDuration);
                    s = bump * (1f - 0.14f * Mathf.Sin(k * Mathf.PI));
                }
                bool flashing = _flash[i] > 0f;
                if (flashing) _flash[i] -= dt;

                float h = half * (2f - s);
                var m = Matrix4x4.TRS(new Vector3(p.x, h, p.z), Quaternion.identity, new Vector3(d * s, h, d * s));
                int tier = _config.TierOf(cell.hp);
                if (flashing) _flashing.Add(m);
                else _bodies[tier].Add(m);
                _glows[tier].Add(Matrix4x4.TRS(new Vector3(p.x, 0.004f, p.z), flat, glowScale));
            }

            for (int i = 0; i < _bodies.Length; i++) { _glows[i].Draw(); _bodies[i].Draw(); }
            _flashing.Draw();
        }

        void Spawn(int row, int col)
        {
            ref Cell cell = ref _model[row, col];
            if (cell.kind == CellKind.Empty) return;

            CellView view;
            switch (cell.kind)
            {
                case CellKind.Block: view = Take(_labelPool, labelPrefab); break;
                case CellKind.BallPickup: view = Take(_ballPool, ballPickupPrefab); break;
                default: view = Take(_starPool, starPickupPrefab); break;
            }
            view.transform.localPosition = CellWorld(row, col);
            view.Bind(cell, cell.kind == CellKind.Block ? Tier(cell.hp) : null);
            view.gameObject.SetActive(true);
            _views[row * _model.Columns + col] = view;
        }

        T Take<T>(Stack<T> pool, T prefab) where T : CellView =>
            pool.Count > 0 ? pool.Pop() : Instantiate(prefab, content);

        void Release(int index)
        {
            var view = _views[index];
            if (view == null) return;
            _views[index] = null;
            view.gameObject.SetActive(false);
            switch (view)
            {
                case BlockView b: _labelPool.Push(b); break;
                case PickupView p when p.Kind == CellKind.BallPickup: _ballPool.Push(p); break;
                case PickupView p: _starPool.Push(p); break;
            }
        }

        void OnDestroy()
        {
            if (_tiers == null) return;
            foreach (var t in _tiers) { Destroy(t.body); Destroy(t.glow); }
        }
    }
}
