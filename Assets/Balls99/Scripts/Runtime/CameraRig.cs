using System;
using Balls99.Core;
using UnityEngine;

namespace Balls99.Runtime
{
    public enum ViewMode { Flat, Tilted }

    /// <summary>
    /// Frames the whole board on any portrait aspect ratio, in one of two views:
    /// <b>Flat</b> (default) looks straight down with a narrow lens, so the board reads like a clean 2D playfield
    /// while the pucks keep a hint of depth; <b>Tilted</b> is the original inclined 3D view.
    /// The fit solves camera distance so the board corners sit inside the safe viewport, then centres it between the HUD margins.
    /// On top of the fitted pose the rig adds the "alive" layer: it orbits slightly towards the aim (parallax that reveals
    /// the puck sides), punches the lens in on breaks and shakes on big hits. All of it is cosmetic and allocation free.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {

        //--------- Unity Methods ------
        void LateUpdate()
        {
            if (_rules == null)
            {
                return;
            }

            if (Screen.width != _width || Screen.height != _height)
            {
                Fit();
            }

            float dt = Time.unscaledDeltaTime;
            _lean = Mathf.Lerp(_lean, _leanTarget, 1f - Mathf.Exp(-dt * 4f));
            float breathe = Mathf.Sin(Time.unscaledTime * 0.7f) * 0.25f; // never fully static

            // orbit around the board centre: yaw for the lean, plus a tiny pitch breathing
            // orbiting around the camera's own up axis swings it sideways around the target in both views,
            // revealing the puck sides (around world up it would just spin a top-down board)
            var orbit = Quaternion.AngleAxis(-_lean * _view.lean, _baseRotation * Vector3.up) * Quaternion.AngleAxis(breathe, _baseRotation * Vector3.right);
            var rot = orbit * _baseRotation;
            Vector3 pos = _target - rot * Vector3.forward * _distance;

            if (_shake > 0f)
            {
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.6f);
                float shakeTime = Time.unscaledTime * 60f;
                pos += rot * new Vector3((Mathf.PerlinNoise(shakeTime, 0f) - 0.5f) * _shake, (Mathf.PerlinNoise(0f, shakeTime) - 0.5f) * _shake, 0f);
            }
            if (_punch > 0f)
            {
                _punch = Mathf.MoveTowards(_punch, 0f, dt * 3f);
            }

            _cam.fieldOfView = _view.fov * (1f - 0.035f * _punch * _punch);

            transform.SetPositionAndRotation(pos, rot);
        }
        //--------- Unity Methods ------
        [Serializable]
        struct ViewSettings
        {
            public float pitch;
            public float fov;
            [Tooltip("Max orbit (degrees) towards the aim direction.")]
            public float lean;
        }

        [SerializeField] ViewSettings flat = new ViewSettings { pitch = 90f, fov = 34f, lean = 2.5f };
        [SerializeField] ViewSettings tilted = new ViewSettings { pitch = 63f, fov = 50f, lean = 3f };
        [SerializeField, Range(0f, 0.2f)] float sideMargin = 0.035f;
        [SerializeField, Range(0f, 0.4f)] float topMargin = 0.12f;
        [SerializeField, Range(0f, 0.4f)] float bottomMargin = 0.05f;
        [SerializeField] float railWidth = 0.3f;
        [Tooltip("Board space kept visible below the launch line for the ball counter.")]
        [SerializeField] float belowLine = 1.1f;

        /// <summary>Rotation that faces the camera (without lean or shake). Billboards copy it.</summary>
        public static Quaternion Facing { get; private set; } = Quaternion.Euler(90f, 0f, 0f);
        public static event Action ViewChanged;

        static readonly int HorizonId = Shader.PropertyToID("_Balls99Horizon");
        static readonly int FlatId = Shader.PropertyToID("_Balls99Flat");

        Camera _cam;
        BoardRules _rules;
        ViewMode _mode = ViewMode.Flat;
        ViewSettings _view;
        Quaternion _baseRotation;
        Vector3 _target;
        float _distance;
        int _width, _height;
        bool _menuBackdrop;
        float _boardHorizon;
        const float MenuHorizon = 0.46f;
        float _shake, _punch;
        float _lean, _leanTarget;
        readonly Vector3[] _points = new Vector3[8];

        public ViewMode Mode => _mode;

        public void Init(BoardRules rules, ViewMode mode)
        {
            _cam = GetComponent<Camera>();
            _rules = rules;
            SetView(mode);
        }

        public void SetView(ViewMode mode)
        {
            _mode = mode;
            _view = mode == ViewMode.Flat ? flat : tilted;
            _cam.fieldOfView = _view.fov;
            Fit();
            ApplyBackdrop();
            ViewChanged?.Invoke();
        }

        /// <summary>The menu always shows the synthwave sunset; gameplay uses the backdrop of the active view.</summary>
        public void SetMenuBackdrop(bool menu)
        {
            _menuBackdrop = menu;
            ApplyBackdrop();
        }

        void ApplyBackdrop()
        {
            bool flatSky = _mode == ViewMode.Flat && !_menuBackdrop;
            Shader.SetGlobalFloat(FlatId, flatSky ? 1f : 0f);
            Shader.SetGlobalFloat(HorizonId, _menuBackdrop ? MenuHorizon : _boardHorizon);
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>Lens punch-in on impacts (0..1).</summary>
        public void Punch(float amount) => _punch = Mathf.Clamp01(Mathf.Max(_punch, amount));

        /// <summary>-1..1 aim direction; the camera orbits gently towards it.</summary>
        public void SetLean(float normalized) => _leanTarget = Mathf.Clamp(normalized, -1f, 1f);

        public void Fit()
        {
            _width = Screen.width;
            _height = Screen.height;

            float hw = _rules.HalfWidth + railWidth;
            float near = _rules.LaunchZ - belowLine, far = _rules.TopZ + railWidth;
            _points[0] = new Vector3(-hw, 0f, near);
            _points[1] = new Vector3(hw, 0f, near);
            _points[2] = new Vector3(-hw, 0f, far);
            _points[3] = new Vector3(hw, 0f, far);
            _points[4] = new Vector3(-hw, 0.4f, near);
            _points[5] = new Vector3(hw, 0.4f, near);
            _points[6] = new Vector3(-hw, 0.4f, far);
            _points[7] = new Vector3(hw, 0.4f, far);

            _cam.fieldOfView = _view.fov;
            _baseRotation = Quaternion.Euler(_view.pitch, 0f, 0f);
            transform.rotation = _baseRotation;
            Vector3 target = new Vector3(0f, 0f, (near + far) * 0.5f);
            Vector3 fwd = transform.forward;

            // keep a margin for the lean so the board never leaves the screen while orbiting
            float lean = 1f + _view.lean * 0.012f;
            float distance = 20f;
            for (int iteration = 0; iteration < 4; iteration++)
            {
                float lo = 1f, hi = 300f;
                for (int index = 0; index < 30; index++)
                {
                    float mid = (lo + hi) * 0.5f;
                    transform.position = target - fwd * mid;
                    if (Fits())
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                distance = hi * lean;
                transform.position = target - fwd * distance;

                // centre vertically inside the margins
                Bounds(out float minY, out float maxY);
                float wanted = (bottomMargin + 1f - topMargin) * 0.5f;
                float current = (minY + maxY) * 0.5f;
                float frustumHeight = 2f * distance * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                target += transform.up * ((current - wanted) * frustumHeight);
            }
            // the orbit pivots on the board plane point the camera looks at
            transform.position = target - fwd * distance;
            float toPlane = fwd.y < -1e-3f ? -transform.position.y / fwd.y : distance;
            _target = transform.position + fwd * toPlane;
            _distance = toPlane;
            Facing = _baseRotation;

            // the synthwave horizon in the background sits exactly on the board's far edge (tilted view only)
            _boardHorizon = _cam.WorldToViewportPoint(new Vector3(0f, 0f, far)).y;
            ApplyBackdrop();
        }

        bool Fits()
        {
            for (int pointIndex = 0; pointIndex < _points.Length; pointIndex++)
            {
                Vector3 viewportPoint = _cam.WorldToViewportPoint(_points[pointIndex]);
                if (viewportPoint.z <= 0f || viewportPoint.x < sideMargin || viewportPoint.x > 1f - sideMargin || viewportPoint.y < bottomMargin || viewportPoint.y > 1f - topMargin)
                {
                    return false;
                }
            }
            return true;
        }

        void Bounds(out float minY, out float maxY)
        {
            minY = float.MaxValue;
            maxY = float.MinValue;
            for (int pointIndex = 0; pointIndex < _points.Length; pointIndex++)
            {
                float yPosition = _cam.WorldToViewportPoint(_points[pointIndex]).y;
                minY = Mathf.Min(minY, yPosition);
                maxY = Mathf.Max(maxY, yPosition);
            }
        }
    }
}
