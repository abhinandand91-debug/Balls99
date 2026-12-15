using System;
using UnityEngine;

namespace Balls99.Core
{
    /// <summary>
    /// Board geometry and ball physics constants. Plain data so the core can be unit tested without a scene.
    /// The board lives on the XZ plane; the core works in 2D where Vector2.y is world Z.
    /// Launch line is at z = 0, rows grow towards +z, row 0 is the top (spawn) row.
    /// </summary>
    [Serializable]
    public sealed class BoardRules
    {
        [Header("Grid")]
        [Min(3)] public int columns = 7;
        [Min(4)] public int rows = 10;
        [Min(0.1f)] public float cellSize = 1f;
        [Tooltip("Empty space between the launch line and the bottom row.")]
        [Min(0f)] public float launchGap = 1.6f;

        [Header("Bodies")]
        public float blockRadius = 0.37f;
        public float ballRadius = 0.12f;
        public float pickupRadius = 0.22f;

        [Header("Ball physics")]
        [Tooltip("Constant ball speed in units per second (no gravity, no friction, perfect reflection).")]
        public float ballSpeed = 15f;
        [Tooltip("Smallest |vz| / speed allowed after a bounce, stops balls skating sideways forever.")]
        [Range(0.02f, 0.5f)] public float minVerticalRatio = 0.1f;
        [Tooltip("Max aim angle from straight up, in degrees.")]
        [Range(30f, 89f)] public float maxAimAngle = 80f;
        [Tooltip("Speed at which landed balls roll to the gather point.")]
        public float gatherSpeed = 18f;

        public float HalfWidth => columns * cellSize * 0.5f;
        public float LaunchZ => 0f;
        public float TopZ => launchGap + rows * cellSize;

        public Vector2 CellCenter(int row, int col) =>
            new Vector2((col - (columns - 1) * 0.5f) * cellSize, launchGap + (rows - row - 0.5f) * cellSize);

        /// <summary>Nearest grid cell for a board point (may be out of range).</summary>
        public void PointToCell(Vector2 position, out int row, out int col)
        {
            col = Mathf.RoundToInt(position.x / cellSize + (columns - 1) * 0.5f);
            row = Mathf.FloorToInt(rows - (position.y - launchGap) / cellSize);
        }

        public float ClampLaunchX(float xPosition)
        {
            float limit = HalfWidth - ballRadius;
            return Mathf.Clamp(xPosition, -limit, limit);
        }

        /// <summary>Unit direction for an aim angle (degrees, 0 = straight up, positive = right).</summary>
        public Vector2 AimDirection(float angleDeg)
        {
            float radians = Mathf.Clamp(angleDeg, -maxAimAngle, maxAimAngle) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        }
    }
}
