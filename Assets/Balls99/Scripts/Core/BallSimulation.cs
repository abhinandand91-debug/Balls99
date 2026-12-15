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

        public Vector2 GetPosition(int index) => _pos[index];
        public Vector2 GetVelocity(int index) => _vel[index];
        public BallState GetState(int index) => _state[index];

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
            for (int index = 0; index < count; index++)
            {
                _pos[index] = home;
                _vel[index] = Vector2.zero;
                _state[index] = BallState.Parked;
            }
        }

        public bool LaunchNext(Vector2 direction)
        {
            if (AllLaunched)
            {
                return false;
            }

            int index = LaunchedCount++;
            _state[index] = BallState.Flying;
            _pos[index] = new Vector2(LaunchX, _rules.LaunchZ);
            _vel[index] = EnforceMinVertical(direction.normalized * _rules.ballSpeed);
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
            for (int index = LaunchedCount; index < Count; index++)
            {
                _state[index] = BallState.Landed;
            }

            LaunchedCount = Count;
            _recalling = true;
            for (int index = 0; index < Count; index++)
            {
                if (_state[index] != BallState.Flying)
                {
                    continue;
                }

                _state[index] = BallState.Returning;
                _vel[index] = new Vector2(0f, -_rules.ballSpeed * RecallSpeedMultiplier);
            }
        }

        public void Step(float dt)
        {
            if (dt <= 0f || Count == 0)
            {
                return;
            }

            if (InFlightCount > 0)
            {
                float maxMove = _rules.ballRadius * 0.75f;
                float fastest = _rules.ballSpeed * (_recalling ? RecallSpeedMultiplier : 1f);
                int steps = Mathf.Clamp(Mathf.CeilToInt(fastest * dt / maxMove), 1, MaxSubSteps);
                float height = dt / steps;
                for (int step = 0; step < steps && InFlightCount > 0; step++)
                {
                    for (int launchedIndex = 0; launchedIndex < LaunchedCount; launchedIndex++)
                    {
                        var st = _state[launchedIndex];
                        if (st == BallState.Flying)
                        {
                            AdvanceFlying(launchedIndex, height);
                        }
                        else if (st == BallState.Returning)
                        {
                            AdvanceReturning(launchedIndex, height);
                        }
                    }
                }
            }

            Gather(dt);
        }

        void AdvanceFlying(int index, float height)
        {
            float radius = _rules.ballRadius;
            float minX = -_rules.HalfWidth + radius, maxX = _rules.HalfWidth - radius, maxZ = _rules.TopZ - radius;
            Vector2 vel = _vel[index];
            Vector2 position = _pos[index] + vel * height;
            bool bounced = false;

            if (position.x < minX)
            {
                position.x = 2f * minX - position.x;
                vel.x = Mathf.Abs(vel.x);
                bounced = true;
            }
            else if (position.x > maxX)
            {
                position.x = 2f * maxX - position.x;
                vel.x = -Mathf.Abs(vel.x);
                bounced = true;
            }
            if (position.y > maxZ)
            {
                position.y = 2f * maxZ - position.y;
                vel.y = -Mathf.Abs(vel.y);
                bounced = true;
            }

            _rules.PointToCell(position, out int row, out int col);
            float blockR = _rules.blockRadius + radius, blockR2 = blockR * blockR;
            float pickR = _rules.pickupRadius + radius, pickR2 = pickR * pickR;

            for (int rr = row - 1; rr <= row + 1; rr++)
            {
                if ((uint)rr >= (uint)_board.Rows)
                {
                    continue;
                }

                for (int cc = col - 1; cc <= col + 1; cc++)
                {
                    if ((uint)cc >= (uint)_board.Columns)
                    {
                        continue;
                    }

                    ref Cell cell = ref _board[rr, cc];
                    if (cell.kind == CellKind.Empty)
                    {
                        continue;
                    }

                    Vector2 center = _rules.CellCenter(rr, cc);
                    Vector2 offset = position - center;
                    float d2 = offset.sqrMagnitude;

                    if (cell.kind == CellKind.Block)
                    {
                        if (d2 >= blockR2)
                        {
                            continue;
                        }

                        float dist = Mathf.Sqrt(d2);
                        Vector2 normal = dist > 1e-5f ? offset / dist : -vel.normalized;
                        position = center + normal * blockR;
                        float vn = Vector2.Dot(vel, normal);
                        if (vn >= 0f)
                        {
                            continue;
                            // already separating, no new impact
                        }

                        vel -= 2f * vn * normal;
                        bounced = true;
                        int dealt = Mathf.Min(HitDamage, cell.hp);
                        int hp = cell.hp -= dealt;
                        if (hp <= 0)
                        {
                            cell = default;
                        }

                        _listener?.OnBlockHit(rr, cc, Mathf.Max(hp, 0), dealt, center + normal * _rules.blockRadius);
                    }
                    else if (d2 < pickR2)
                    {
                        var kind = cell.kind;
                        cell = default;
                        _listener?.OnPickup(rr, cc, kind);
                    }
                }
            }

            if (bounced)
            {
                vel = EnforceMinVertical(vel);
            }

            if (position.y <= _rules.LaunchZ && vel.y < 0f)
            {
                position.y = _rules.LaunchZ;
                position.x = _rules.ClampLaunchX(position.x);
                _pos[index] = position;
                Land(index);
                return;
            }

            _pos[index] = position;
            _vel[index] = vel;
        }

        void AdvanceReturning(int index, float height)
        {
            Vector2 position = _pos[index] + _vel[index] * height;
            if (position.y <= _rules.LaunchZ)
            {
                position.y = _rules.LaunchZ;
                _pos[index] = position;
                Land(index);
                return;
            }
            _pos[index] = position;
        }

        void Land(int index)
        {
            _state[index] = BallState.Landed;
            _vel[index] = Vector2.zero;
            InFlightCount--;
            bool first = !HasGatherX;
            if (first)
            {
                HasGatherX = true;
                GatherX = _rules.ClampLaunchX(_pos[index].x);
            }
            _listener?.OnBallLanded(index, first);
        }

        void Gather(float dt)
        {
            bool done = AllLaunched && InFlightCount == 0;
            if (HasGatherX)
            {
                float step = _rules.gatherSpeed * dt;
                for (int index = 0; index < Count; index++)
                {
                    if (_state[index] != BallState.Landed)
                    {
                        continue;
                    }

                    float xPosition = _pos[index].x;
                    if (xPosition == GatherX)
                    {
                        continue;
                    }

                    xPosition = Mathf.MoveTowards(xPosition, GatherX, step);
                    _pos[index].x = xPosition;
                    if (xPosition != GatherX)
                    {
                        done = false;
                    }
                }
            }
            IsTurnComplete = done;
        }

        Vector2 EnforceMinVertical(Vector2 velocity)
        {
            float speed = _rules.ballSpeed;
            float minVz = speed * _rules.minVerticalRatio;
            if (Mathf.Abs(velocity.y) < minVz)
            {
                float sy = velocity.y > 0f ? 1f : -1f; // a dead-flat ball is nudged downwards so it returns
                float sx = velocity.x >= 0f ? 1f : -1f;
                velocity = new Vector2(sx * Mathf.Sqrt(speed * speed - minVz * minVz), sy * minVz);
                return velocity;
            }
            return velocity.normalized * speed; // kill float drift
        }

        /// <summary>
        /// Sweeps a ball-sized circle from <paramref name="origin"/> along <paramref name="dir"/> against walls and blocks.
        /// Returns the travel distance to the first contact (or maxDist) and the contact normal. Used by the aim preview.
        /// </summary>
        public float CastBall(Vector2 origin, Vector2 dir, float maxDist, out Vector2 normal)
        {
            float radius = _rules.ballRadius;
            float minX = -_rules.HalfWidth + radius, maxX = _rules.HalfWidth - radius, maxZ = _rules.TopZ - radius;
            float best = maxDist;
            normal = Vector2.zero;

            if (dir.x < -1e-6f)
            {
                TryPlane((minX - origin.x) / dir.x, Vector2.right, ref best, ref normal);
            }
            else if (dir.x > 1e-6f)
            {
                TryPlane((maxX - origin.x) / dir.x, Vector2.left, ref best, ref normal);
            }

            if (dir.y > 1e-6f)
            {
                TryPlane((maxZ - origin.y) / dir.y, Vector2.down, ref best, ref normal);
            }

            float hitRadius = _rules.blockRadius + radius, R2 = hitRadius * hitRadius;
            for (int row = 0; row < _board.Rows; row++)
            {
                for (int col = 0; col < _board.Columns; col++)
                {
                    if (_board[row, col].kind != CellKind.Block)
                    {
                        continue;
                    }

                    Vector2 cellCenter = _rules.CellCenter(row, col);
                    Vector2 fromCenter = origin - cellCenter;
                    float projection = Vector2.Dot(fromCenter, dir);
                    float distanceTerm = fromCenter.sqrMagnitude - R2;
                    if (distanceTerm > 0f && projection > 0f)
                    {
                        continue;
                    }

                    float disc = projection * projection - distanceTerm;
                    if (disc < 0f)
                    {
                        continue;
                    }

                    float hitDistance = Mathf.Max(0f, -projection - Mathf.Sqrt(disc));
                    if (hitDistance >= best)
                    {
                        continue;
                    }

                    best = hitDistance;
                    normal = (origin + dir * hitDistance - cellCenter).normalized;
                }
            }

            return best;
        }

        static void TryPlane(float distance, Vector2 planeNormal, ref float best, ref Vector2 normal)
        {
            if (distance >= 0f && distance < best)
            {
                best = distance;
                normal = planeNormal;
            }
        }

        void EnsureCapacity(int count)
        {
            if (count <= _pos.Length)
            {
                return;
            }

            int size = Mathf.NextPowerOfTwo(count);
            Array.Resize(ref _pos, size);
            Array.Resize(ref _vel, size);
            Array.Resize(ref _state, size);
        }
    }
}
