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

        //--------- Unity Methods ------
        void Update()
        {
            if (_pulse > 0f || _danger != _dangerTarget)
            {
                _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 2.5f);
                _danger = Mathf.MoveTowards(_danger, _dangerTarget, Time.deltaTime * 2f);
                Shader.SetGlobalFloat(PulseId, _pulse);
                Shader.SetGlobalFloat(DangerId, _danger);
            }
            if (_shiftTime < 0f)
            {
                return;
            }

            _shiftTime += Time.deltaTime;
            float shiftProgress = Mathf.Clamp01(_shiftTime / _shiftDuration);
            float eased = 1f - (1f - shiftProgress) * (1f - shiftProgress) * (1f - shiftProgress); // ease out cubic
            content.localPosition = new Vector3(0f, 0f, Mathf.LerpUnclamped(_shiftFrom, _shiftTo, eased));
            if (shiftProgress >= 1f)
            {
                _shiftTime = -1f;
            }
        }

        void LateUpdate()
        {
            if (_model == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int bodyIndex = 0; bodyIndex < _bodies.Length; bodyIndex++)
            {
                _bodies[bodyIndex].Clear();
                _glows[bodyIndex].Clear();
            }
            _flashing.Clear();

            Vector3 offset = content.position;
            float blockDiameter = _rules.blockRadius * 2f;
            float half = puckHeight * 0.5f;
            var flat = Quaternion.Euler(90f, 0f, 0f);
            float beat = BeatPulse;
            float bump = 1f + 0.06f * beat;
            var glowScale = new Vector3(blockDiameter * 2.3f, blockDiameter * 2.3f, 1f) * (1f + 0.25f * beat);
            int cols = _model.Columns;

            for (int viewIndex = 0; viewIndex < _views.Length; viewIndex++)
            {
                ref Cell cell = ref _model[viewIndex / cols, viewIndex % cols];
                if (cell.kind != CellKind.Block)
                {
                    continue;
                }

                Vector3 cellPosition = CellWorld(viewIndex / cols, viewIndex % cols) + offset;
                float cellScale = bump;
                if (_punch[viewIndex] > 0f)
                {
                    _punch[viewIndex] -= dt;
                    float punchProgress = Mathf.Clamp01(_punch[viewIndex] / PunchDuration);
                    cellScale = bump * (1f - 0.14f * Mathf.Sin(punchProgress * Mathf.PI));
                }
                bool flashing = _flash[viewIndex] > 0f;
                if (flashing)
                {
                    _flash[viewIndex] -= dt;
                }

                float height = half * (2f - cellScale);
                var matrix = Matrix4x4.TRS(new Vector3(cellPosition.x, height, cellPosition.z), Quaternion.identity, new Vector3(blockDiameter * cellScale, height, blockDiameter * cellScale));
                int tier = _config.TierOf(cell.hp);
                if (flashing)
                {
                    _flashing.Add(matrix);
                }
                else
                {
                    _bodies[tier].Add(matrix);
                }

                _glows[tier].Add(Matrix4x4.TRS(new Vector3(cellPosition.x, 0.004f, cellPosition.z), flat, glowScale));
            }

            for (int bodyIndex = 0; bodyIndex < _bodies.Length; bodyIndex++)
            {
                _glows[bodyIndex].Draw();
                _bodies[bodyIndex].Draw();
            }
            _flashing.Draw();
        }

        void OnDestroy()
        {
            if (_tiers == null)
            {
                return;
            }

            foreach (var tier in _tiers)
            {
                Destroy(tier.body);
                Destroy(tier.glow);
            }
        }

        //--------- Unity Methods ------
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
            for (int tierIndex = 0; tierIndex < tiers; tierIndex++)
            {
                var paletteColor = config.blockPalette[tierIndex];
                var body = new Material(blockMaterial) { name = "Block Tier " + tierIndex };
                body.SetColor(colorId, paletteColor);
                var glow = new Material(blockGlowMaterial) { name = "Block Glow " + tierIndex };
                glow.SetColor(colorId, new Color(paletteColor.r, paletteColor.g, paletteColor.b, blockGlowMaterial.GetColor(colorId).a));
                _tiers[tierIndex] = new TierLook { body = body, glow = glow, color = paletteColor };
                _bodies[tierIndex] = new InstancedBatch(puckMesh, body, 32);
                _glows[tierIndex] = new InstancedBatch(_quad, glow, 32);
            }
            _flashing = new InstancedBatch(puckMesh, flashMaterial, 16);
            Shader.SetGlobalFloat(PulseId, 0f);
            Shader.SetGlobalFloat(DangerId, 0f);
        }

        /// <summary>Red warning glow while blocks sit in the last row.</summary>
        public void SetDanger(bool danger) => _dangerTarget = danger ? 1f : 0f;

        public static Vector3 ToWorld(Vector2 point, float yPosition = 0f) => new Vector3(point.x, yPosition, point.y);

        public Vector3 CellWorld(int row, int col) => ToWorld(_rules.CellCenter(row, col));

        TierLook Tier(int hp) => _tiers[_config.TierOf(hp)];

        public Color TierColor(int hp) => Tier(hp).color;

        /// <summary>Drops every view and recreates them from the model at rest.</summary>
        public void Rebuild()
        {
            for (int viewIndex = 0; viewIndex < _views.Length; viewIndex++)
            {
                Release(viewIndex);
            }

            System.Array.Clear(_punch, 0, _punch.Length);
            System.Array.Clear(_flash, 0, _flash.Length);
            for (int row = 0; row < _model.Rows; row++)
            {
                for (int column = 0; column < _model.Columns; column++)
                {
                    Spawn(row, column);
                }
            }

            _shiftTime = -1f;
            content.localPosition = Vector3.zero;
        }

        public void Clear()
        {
            for (int viewIndex = 0; viewIndex < _views.Length; viewIndex++)
            {
                Release(viewIndex);
            }

            _shiftTime = -1f;
            content.localPosition = Vector3.zero;
        }

        public void OnBlockHit(int row, int col, int hpLeft)
        {
            int index = row * _model.Columns + col;
            if (hpLeft <= 0)
            {
                Release(index);
                _punch[index] = _flash[index] = 0f;
                return;
            }
            _punch[index] = PunchDuration;
            _flash[index] = FlashDuration;
            if (_views[index] is BlockView label)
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
            for (int index = lastRow; index < lastRow + cols; index++)
            {
                Release(index);
            }

            System.Array.Copy(_views, 0, _views, cols, lastRow);
            System.Array.Copy(_punch, 0, _punch, cols, lastRow);
            System.Array.Copy(_flash, 0, _flash, cols, lastRow);
            System.Array.Clear(_views, 0, cols);
            System.Array.Clear(_punch, 0, cols);
            System.Array.Clear(_flash, 0, cols);
            for (int viewIndex = cols; viewIndex < _views.Length; viewIndex++)
            {
                if (_views[viewIndex] != null)
                {
                    _views[viewIndex].transform.localPosition = CellWorld(viewIndex / cols, viewIndex % cols);
                }
            }

            for (int column = 0; column < cols; column++)
            {
                Spawn(0, column);
            }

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

        void Spawn(int row, int col)
        {
            ref Cell cell = ref _model[row, col];
            if (cell.kind == CellKind.Empty)
            {
                return;
            }

            CellView view;
            switch (cell.kind)
            {
                case CellKind.Block:
                    view = Take(_labelPool, labelPrefab);
                    break;
                case CellKind.BallPickup:
                    view = Take(_ballPool, ballPickupPrefab);
                    break;
                default:
                    view = Take(_starPool, starPickupPrefab);
                    break;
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
            if (view == null)
            {
                return;
            }

            _views[index] = null;
            view.gameObject.SetActive(false);
            switch (view)
            {
                case BlockView blockView:
                    _labelPool.Push(blockView);
                    break;
                case PickupView pickupView when pickupView.Kind == CellKind.BallPickup:
                    _ballPool.Push(pickupView);
                    break;
                case PickupView pickupView:
                    _starPool.Push(pickupView);
                    break;
            }
        }
    }
}
