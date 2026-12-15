using Balls99.Core;
using Balls99.Data;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>
    /// Draws every ball with GPU instancing straight from the simulation arrays: the glowing ball,
    /// an additive light pool under it and, while flying, a light streak stretched along its velocity.
    /// </summary>
    public sealed class BallsView : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] float trailLength = 0.9f;
        [SerializeField] float trailWidth = 0.22f;

        BallSimulation _sim;
        BoardRules _rules;
        InstancedBatch _balls;
        InstancedBatch _glows;
        InstancedBatch _trails;
        Material _ballMaterial, _glowMaterial, _trailMaterial;
        float _glowAlpha, _trailAlpha;

        //--------- Unity Methods ------
        void LateUpdate()
        {
            if (_sim == null || _sim.Count == 0)
            {
                return;
            }

            _balls.Clear();
            _glows.Clear();
            _trails.Clear();

            float radius = _rules.ballRadius;
            var ballScale = Vector3.one * (radius * 2f);
            var glowScale = Vector3.one * (radius * 5f);
            var flat = Quaternion.Euler(90f, 0f, 0f);
            float invSpeed = 1f / Mathf.Max(0.01f, _rules.ballSpeed);
            bool parkedDrawn = false;

            for (int simIndex = 0; simIndex < _sim.Count; simIndex++)
            {
                var state = _sim.GetState(simIndex);
                if (state == BallSimulation.BallState.Parked)
                {
                    if (parkedDrawn)
                    {
                        continue;
                        // parked balls share one spot, draw it once
                    }

                    parkedDrawn = true;
                }
                Vector2 position = _sim.GetPosition(simIndex);
                var pos = new Vector3(position.x, radius, position.y);
                _balls.Add(Matrix4x4.TRS(pos, Quaternion.identity, ballScale));
                _glows.Add(Matrix4x4.TRS(new Vector3(position.x, 0.006f, position.y), flat, glowScale));

                if (state == BallSimulation.BallState.Flying || state == BallSimulation.BallState.Returning)
                {
                    Vector2 velocity = _sim.GetVelocity(simIndex);
                    float len = trailLength * Mathf.Min(1.5f, velocity.magnitude * invSpeed);
                    Vector2 dir = velocity.normalized;
                    // quad lies flat (local Y -> world Z), its +Y edge at the ball, stretching backwards
                    var rot = Quaternion.LookRotation(Vector3.down, new Vector3(dir.x, 0f, dir.y));
                    var centre = new Vector3(position.x - dir.x * len * 0.5f, radius * 0.6f, position.y - dir.y * len * 0.5f);
                    _trails.Add(Matrix4x4.TRS(centre, rot, new Vector3(trailWidth, len, 1f)));
                }
            }

            _glows.Draw();
            _trails.Draw();
            _balls.Draw();
        }

        void OnDestroy()
        {
            if (_ballMaterial != null)
            {
                Destroy(_ballMaterial);
            }

            if (_glowMaterial != null)
            {
                Destroy(_glowMaterial);
            }

            if (_trailMaterial != null)
            {
                Destroy(_trailMaterial);
            }
        }

        //--------- Unity Methods ------
        public void Init(GameConfig config, BallSimulation sim)
        {
            _sim = sim;
            _rules = config.board;
            _ballMaterial = new Material(config.ballMaterial) { name = "Balls (runtime)" };
            _glowMaterial = new Material(config.shadowMaterial) { name = "Ball Glow (runtime)" };
            _trailMaterial = new Material(config.trailMaterial) { name = "Ball Trail (runtime)" };
            _glowAlpha = config.shadowMaterial.GetColor(ColorId).a;
            _trailAlpha = config.trailMaterial.GetColor(ColorId).a;
            _balls = new InstancedBatch(config.ballMesh, _ballMaterial);
            _glows = new InstancedBatch(config.quadMesh, _glowMaterial);
            _trails = new InstancedBatch(config.quadMesh, _trailMaterial);
        }

        public void SetColor(Color color)
        {
            _ballMaterial.SetColor(ColorId, color);
            _glowMaterial.SetColor(ColorId, new Color(color.r, color.g, color.b, _glowAlpha));
            _trailMaterial.SetColor(ColorId, new Color(color.r, color.g, color.b, _trailAlpha));
        }
    }
}
