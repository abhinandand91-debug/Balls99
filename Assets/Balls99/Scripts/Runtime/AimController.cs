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
        InstancedBatch _rings;
        BeatClock _clock;
        float _pulse;
        int _pointerId = NoPointer;
        float _startX, _startAngle;

        //--------- Unity Methods ------
        void LateUpdate()
        {
            if (!Active || _sim == null)
            {
                return;
            }

            _dots.Clear();

            Vector2 origin = new Vector2(_sim.LaunchX, _rules.LaunchZ);
            DrawBeatRings(origin);
            Vector2 dir = _rules.AimDirection(Angle);
            float reach = _rules.TopZ * 2f;
            float hit = _sim.CastBall(origin, dir, reach, out Vector2 normal);

            int budget = maxDots;
            float yPosition = _rules.ballRadius;
            // first dot starts a bit ahead of the ball; dots shrink with distance like the original
            for (float elapsed = dotSpacing * 1.6f; elapsed < hit && budget > 0; elapsed += dotSpacing, budget--)
            {
                AddDot(origin + dir * elapsed, yPosition, elapsed);
            }

            if (normal != Vector2.zero && budget > 0)
            {
                Vector2 bounceOrigin = origin + dir * hit;
                Vector2 bounceDir = Vector2.Reflect(dir, normal);
                float len = _sim.CastBall(bounceOrigin + bounceDir * 0.001f, bounceDir, bounceLength, out _);
                for (float elapsed = dotSpacing * 0.5f; elapsed < len && budget > 0; elapsed += dotSpacing, budget--)
                {
                    AddDot(bounceOrigin + bounceDir * elapsed, yPosition, hit + elapsed);
                }
            }

            _dots.Draw();
        }

        //--------- Unity Methods ------
        public void Init(GameConfig config, BallSimulation sim, BeatClock clock)
        {
            _sim = sim;
            _rules = config.board;
            _clock = clock;
            _dots = new InstancedBatch(config.ballMesh, config.aimDotMaterial, maxDots);
            if (config.beatRingMaterial != null)
            {
                _rings = new InstancedBatch(config.quadMesh, config.beatRingMaterial, 4);
            }
        }

        public void ResetAim() => Angle = 0f;

        public void PointerDown(int id, Vector2 screen)
        {
            if (!Active || _pointerId != NoPointer)
            {
                return;
            }

            _pointerId = id;
            _startX = screen.x;
            _startAngle = Angle;
            AimStarted?.Invoke();
        }

        public void PointerDrag(int id, Vector2 screen)
        {
            if (id != _pointerId || !Active)
            {
                return;
            }

            float dx = (screen.x - _startX) / Mathf.Max(1, Screen.width);
            Angle = Mathf.Clamp(_startAngle + dx * sensitivity, -_rules.maxAimAngle, _rules.maxAimAngle);
        }

        public void PointerUp(int id)
        {
            if (id != _pointerId)
            {
                return;
            }

            _pointerId = NoPointer;
            if (Active)
            {
                Fired?.Invoke(Angle);
            }
        }

        public void Cancel() => _pointerId = NoPointer;

        /// <summary>
        /// Approach ring: shrinks onto the launch ball and lands exactly on the beat (release then for PERFECT),
        /// while a target ring around the ball flashes on every beat.
        /// </summary>
        void DrawBeatRings(Vector2 origin)
        {
            if (_rings == null || _clock == null)
            {
                return;
            }

            float phase = _clock.Phase;
            _pulse = Mathf.Exp(-phase * 7f);
            _rings.Clear();
            var flat = Quaternion.Euler(90f, 0f, 0f);
            var at = new Vector3(origin.x, 0.02f, origin.y);
            float approach = Mathf.Lerp(2.6f, 0.62f, phase * phase);
            _rings.Add(Matrix4x4.TRS(at, flat, Vector3.one * approach));
            _rings.Add(Matrix4x4.TRS(at, flat, Vector3.one * (0.62f * (1f + 0.45f * _pulse))));
            _rings.Draw();
        }

        void AddDot(Vector2 position, float yPosition, float travelled)
        {
            float dotScale = dotSize * Mathf.Lerp(1.15f, 0.7f, Mathf.Clamp01(travelled / 10f)) * (1f + 0.4f * _pulse);
            _dots.Add(Matrix4x4.TRS(new Vector3(position.x, yPosition, position.y), Quaternion.identity, new Vector3(dotScale, dotScale * 0.6f, dotScale)));
        }
    }
}
