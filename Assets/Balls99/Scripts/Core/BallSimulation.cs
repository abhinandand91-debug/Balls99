using System;
using UnityEngine;

namespace Balls99.Core
{
    public interface ISimulationListener
    {
        /// <summary>A ball hit a block. hpLeft == 0 means the block was destroyed (the cell is already empty).
        /// <paramref name="damage"/> is the hp actually removed.</summary>
        void OnBlockHit(int row, int col, int hpLeft, int damage, Vector2 contact);
        void OnPickup(int row, int col, CellKind kind);
        void OnBallLanded(int ball, bool first);
    }

    /// <summary>
    /// Deterministic arcade ball physics on the board plane: constant speed, no gravity, mirror reflection
    /// off walls and round blocks. Sub-stepped so a ball never moves more than a fraction of its radius,
    /// and block lookups only touch the 3x3 grid cells around the ball, so cost is O(balls) per step.
    /// </summary>
    public sealed class BallSimulation
    {
        public enum BallState : byte { Parked, Flying, Returning, Landed }

        const float RecallSpeedMultiplier = 2.5f;
        const int MaxSubSteps = 256;

        readonly BoardRules _rules;
        readonly BoardModel _board;
        readonly ISimulationListener _listener;

        Vector2[] _pos = new Vector2[64];
        Vector2[] _vel = new Vector2[64];
        BallState[] _state = new BallState[64];
        bool _recalling;

        public int Count { get; private set; }
        public int LaunchedCount { get; private set; }
        public int InFlightCount { get; private set; }
        public float LaunchX { get; private set; }
        /// <summary>X of the first ball to land this turn; where the next turn launches from.</summary>
        public float GatherX { get; private set; }
        public bool HasGatherX { get; private set; }
        public bool AllLaunched => LaunchedCount == Count;
        public bool IsTurnComplete { get; private set; }
        /// <summary>Hit points each ball impact removes (2 for an on-beat volley).</summary>
        public int HitDamage { get; set; } = 1;

        public BallSimulation(BoardRules rules, BoardModel board, ISimulationListener listener)
        {
            _rules = rules;
            _board = board;
            _listener = listener;
        }

        public Vector2 GetPosition(int i) => _pos[i];
        public Vector2 GetVelocity(int i) => _vel[i];
        public BallState GetState(int i) => _state[i];

        /// <summary>Parks <paramref name="count"/> balls at the launch point, ready for a new turn.</summary>
        public void Reset(int count, float launchX)
        {
            EnsureCapacity(count);
            Count = count;
            LaunchX = _rules.ClampLaunchX(launchX);
            LaunchedCount = 0;
            InFlightCount = 0;
            HasGatherX = false;
            GatherX = LaunchX;
            IsTurnComplete = count == 0;
            _recalling = false;
            var home = new Vector2(LaunchX, _rules.LaunchZ);
            for (int i = 0; i < count; i++)
            {
                _pos[i] = home;
                _vel[i] = Vector2.zero;
                _state[i] = BallState.Parked;
            }
        }

        public bool LaunchNext(Vector2 direction)
        {
            if (AllLaunched) return false;
            int i = LaunchedCount++;
            _state[i] = BallState.Flying;
            _pos[i] = new Vector2(LaunchX, _rules.LaunchZ);
            _vel[i] = EnforceMinVertical(direction.normalized * _rules.ballSpeed);
            InFlightCount++;
            return true;
        }

        /// <summary>Cancels unlaunched balls and drops every flying ball straight to the launch line.</summary>
        public void RecallAll()
        {
            if (!HasGatherX)
            {
                HasGatherX = true;
                GatherX = LaunchX;
            }
            for (int i = LaunchedCount; i < Count; i++) _state[i] = BallState.Landed;
            LaunchedCount = Count;
            _recalling = true;
            for (int i = 0; i < Count; i++)
            {
                if (_state[i] != BallState.Flying) continue;
                _state[i] = BallState.Returning;
                _vel[i] = new Vector2(0f, -_rules.ballSpeed * RecallSpeedMultiplier);
            }
        }

        public void Step(float dt)
        {
            if (dt <= 0f || Count == 0) return;

            if (InFlightCount > 0)
            {
                float maxMove = _rules.ballRadius * 0.75f;
                float fastest = _rules.ballSpeed * (_recalling ? RecallSpeedMultiplier : 1f);
                int steps = Mathf.Clamp(Mathf.CeilToInt(fastest * dt / maxMove), 1, MaxSubSteps);
                float h = dt / steps;
                for (int s = 0; s < steps && InFlightCount > 0; s++)
                {
                    for (int i = 0; i < LaunchedCount; i++)
                    {
                        var st = _state[i];
                        if (st == BallState.Flying) AdvanceFlying(i, h);
                        else if (st == BallState.Returning) AdvanceReturning(i, h);
                    }
                }
            }

            Gather(dt);
        }

        void AdvanceFlying(int i, float h)
        {
            float r = _rules.ballRadius;
            float minX = -_rules.HalfWidth + r, maxX = _rules.HalfWidth - r, maxZ = _rules.TopZ - r;
            Vector2 v = _vel[i];
            Vector2 p = _pos[i] + v * h;
            bool bounced = false;

            if (p.x < minX) { p.x = 2f * minX - p.x; v.x = Mathf.Abs(v.x); bounced = true; }
            else if (p.x > maxX) { p.x = 2f * maxX - p.x; v.x = -Mathf.Abs(v.x); bounced = true; }
            if (p.y > maxZ) { p.y = 2f * maxZ - p.y; v.y = -Mathf.Abs(v.y); bounced = true; }

            _rules.PointToCell(p, out int row, out int col);
            float blockR = _rules.blockRadius + r, blockR2 = blockR * blockR;
            float pickR = _rules.pickupRadius + r, pickR2 = pickR * pickR;

            for (int rr = row - 1; rr <= row + 1; rr++)
            {
                if ((uint)rr >= (uint)_board.Rows) continue;
                for (int cc = col - 1; cc <= col + 1; cc++)
                {
                    if ((uint)cc >= (uint)_board.Columns) continue;
                    ref Cell cell = ref _board[rr, cc];
                    if (cell.kind == CellKind.Empty) continue;

                    Vector2 center = _rules.CellCenter(rr, cc);
                    Vector2 d = p - center;
                    float d2 = d.sqrMagnitude;

                    if (cell.kind == CellKind.Block)
                    {
                        if (d2 >= blockR2) continue;
                        float dist = Mathf.Sqrt(d2);
                        Vector2 n = dist > 1e-5f ? d / dist : -v.normalized;
                        p = center + n * blockR;
                        float vn = Vector2.Dot(v, n);
                        if (vn >= 0f) continue; // already separating, no new impact
                        v -= 2f * vn * n;
                        bounced = true;
                        int dealt = Mathf.Min(HitDamage, cell.hp);
                        int hp = cell.hp -= dealt;
                        if (hp <= 0) cell = default;
                        _listener?.OnBlockHit(rr, cc, Mathf.Max(hp, 0), dealt, center + n * _rules.blockRadius);
                    }
                    else if (d2 < pickR2)
                    {
                        var kind = cell.kind;
                        cell = default;
                        _listener?.OnPickup(rr, cc, kind);
                    }
                }
            }

            if (bounced) v = EnforceMinVertical(v);

            if (p.y <= _rules.LaunchZ && v.y < 0f)
            {
                p.y = _rules.LaunchZ;
                p.x = _rules.ClampLaunchX(p.x);
                _pos[i] = p;
                Land(i);
                return;
            }

            _pos[i] = p;
            _vel[i] = v;
        }

        void AdvanceReturning(int i, float h)
        {
            Vector2 p = _pos[i] + _vel[i] * h;
            if (p.y <= _rules.LaunchZ)
            {
                p.y = _rules.LaunchZ;
                _pos[i] = p;
                Land(i);
                return;
            }
            _pos[i] = p;
        }

        void Land(int i)
        {
            _state[i] = BallState.Landed;
            _vel[i] = Vector2.zero;
            InFlightCount--;
            bool first = !HasGatherX;
            if (first)
            {
                HasGatherX = true;
                GatherX = _rules.ClampLaunchX(_pos[i].x);
            }
            _listener?.OnBallLanded(i, first);
        }

        void Gather(float dt)
        {
            bool done = AllLaunched && InFlightCount == 0;
            if (HasGatherX)
            {
                float step = _rules.gatherSpeed * dt;
                for (int i = 0; i < Count; i++)
                {
                    if (_state[i] != BallState.Landed) continue;
                    float x = _pos[i].x;
                    if (x == GatherX) continue;
                    x = Mathf.MoveTowards(x, GatherX, step);
                    _pos[i].x = x;
                    if (x != GatherX) done = false;
                }
            }
            IsTurnComplete = done;
        }

        Vector2 EnforceMinVertical(Vector2 v)
        {
            float speed = _rules.ballSpeed;
            float minVz = speed * _rules.minVerticalRatio;
            if (Mathf.Abs(v.y) < minVz)
            {
                float sy = v.y > 0f ? 1f : -1f; // a dead-flat ball is nudged downwards so it returns
                float sx = v.x >= 0f ? 1f : -1f;
                v = new Vector2(sx * Mathf.Sqrt(speed * speed - minVz * minVz), sy * minVz);
                return v;
            }
            return v.normalized * speed; // kill float drift
        }

        /// <summary>
        /// Sweeps a ball-sized circle from <paramref name="origin"/> along <paramref name="dir"/> against walls and blocks.
        /// Returns the travel distance to the first contact (or maxDist) and the contact normal. Used by the aim preview.
        /// </summary>
        public float CastBall(Vector2 origin, Vector2 dir, float maxDist, out Vector2 normal)
        {
            float r = _rules.ballRadius;
            float minX = -_rules.HalfWidth + r, maxX = _rules.HalfWidth - r, maxZ = _rules.TopZ - r;
            float best = maxDist;
            normal = Vector2.zero;

            if (dir.x < -1e-6f) TryPlane((minX - origin.x) / dir.x, Vector2.right, ref best, ref normal);
            else if (dir.x > 1e-6f) TryPlane((maxX - origin.x) / dir.x, Vector2.left, ref best, ref normal);
            if (dir.y > 1e-6f) TryPlane((maxZ - origin.y) / dir.y, Vector2.down, ref best, ref normal);

            float R = _rules.blockRadius + r, R2 = R * R;
            for (int row = 0; row < _board.Rows; row++)
            for (int col = 0; col < _board.Columns; col++)
            {
                if (_board[row, col].kind != CellKind.Block) continue;
                Vector2 c = _rules.CellCenter(row, col);
                Vector2 m = origin - c;
                float b = Vector2.Dot(m, dir);
                float k = m.sqrMagnitude - R2;
                if (k > 0f && b > 0f) continue;
                float disc = b * b - k;
                if (disc < 0f) continue;
                float t = Mathf.Max(0f, -b - Mathf.Sqrt(disc));
                if (t >= best) continue;
                best = t;
                normal = (origin + dir * t - c).normalized;
            }
            return best;
        }

        static void TryPlane(float t, Vector2 n, ref float best, ref Vector2 normal)
        {
            if (t >= 0f && t < best) { best = t; normal = n; }
        }

        void EnsureCapacity(int count)
        {
            if (count <= _pos.Length) return;
            int size = Mathf.NextPowerOfTwo(count);
            Array.Resize(ref _pos, size);
            Array.Resize(ref _vel, size);
            Array.Resize(ref _state, size);
        }
    }
}
