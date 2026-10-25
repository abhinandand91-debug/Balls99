using System;
using Balls99.Core;
using Balls99.Data;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>
    /// "Slide to shoot": dragging sideways rotates the aim, releasing fires. Input arrives from
    /// <see cref="AimInputZone"/> (a UI surface behind the HUD, so buttons naturally block it).
    /// Draws the dotted trajectory with one bounce while aiming.
    /// </summary>
    public sealed class AimController : MonoBehaviour
    {
        [Tooltip("Aim rotation in degrees for a drag across the full screen width.")]
        [SerializeField] float sensitivity = 170f;
        [SerializeField] float dotSpacing = 0.38f;
        [SerializeField] float dotSize = 0.1f;
        [SerializeField] float bounceLength = 2.4f;
        [SerializeField] int maxDots = 48;

        public event Action<float> Fired;
        public event Action AimStarted;

        public float Angle { get; private set; }
        public bool Active { get; set; }
        public bool IsDragging => _pointerId != NoPointer;

        const int NoPointer = int.MinValue;

        BallSimulation _sim;
        BoardRules _rules;
        InstancedBatch _dots;
        int _pointerId = NoPointer;
        float _startX, _startAngle;

        public void Init(GameConfig config, BallSimulation sim)
        {
            _sim = sim;
            _rules = config.board;
            _dots = new InstancedBatch(config.ballMesh, config.aimDotMaterial, maxDots);
        }

        public void ResetAim() => Angle = 0f;

        public void PointerDown(int id, Vector2 screen)
        {
            if (!Active || _pointerId != NoPointer) return;
            _pointerId = id;
            _startX = screen.x;
            _startAngle = Angle;
            AimStarted?.Invoke();
        }

        public void PointerDrag(int id, Vector2 screen)
        {
            if (id != _pointerId || !Active) return;
            float dx = (screen.x - _startX) / Mathf.Max(1, Screen.width);
            Angle = Mathf.Clamp(_startAngle + dx * sensitivity, -_rules.maxAimAngle, _rules.maxAimAngle);
        }

        public void PointerUp(int id)
        {
            if (id != _pointerId) return;
            _pointerId = NoPointer;
            if (Active) Fired?.Invoke(Angle);
        }

        public void Cancel() => _pointerId = NoPointer;

        void LateUpdate()
        {
            if (!Active || _sim == null) return;
            _dots.Clear();

            Vector2 origin = new Vector2(_sim.LaunchX, _rules.LaunchZ);
            Vector2 dir = _rules.AimDirection(Angle);
            float reach = _rules.TopZ * 2f;
            float hit = _sim.CastBall(origin, dir, reach, out Vector2 normal);

            int budget = maxDots;
            float y = _rules.ballRadius;
            // first dot starts a bit ahead of the ball; dots shrink with distance like the original
            for (float d = dotSpacing * 1.6f; d < hit && budget > 0; d += dotSpacing, budget--)
                AddDot(origin + dir * d, y, d);

            if (normal != Vector2.zero && budget > 0)
            {
                Vector2 bounceOrigin = origin + dir * hit;
                Vector2 bounceDir = Vector2.Reflect(dir, normal);
                float len = _sim.CastBall(bounceOrigin + bounceDir * 0.001f, bounceDir, bounceLength, out _);
                for (float d = dotSpacing * 0.5f; d < len && budget > 0; d += dotSpacing, budget--)
                    AddDot(bounceOrigin + bounceDir * d, y, hit + d);
            }

            _dots.Draw();
        }

        void AddDot(Vector2 p, float y, float travelled)
        {
            float s = dotSize * Mathf.Lerp(1.15f, 0.7f, Mathf.Clamp01(travelled / 10f));
            _dots.Add(Matrix4x4.TRS(new Vector3(p.x, y, p.y), Quaternion.identity, new Vector3(s, s * 0.6f, s)));
        }
    }
}
