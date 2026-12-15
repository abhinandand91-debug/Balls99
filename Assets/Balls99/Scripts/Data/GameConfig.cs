using System;
using Balls99.Core;
using UnityEngine;

namespace Balls99.Data
{
    [Serializable]
    public sealed class BallSkin
    {
        public string id = "white";
        public Color color = Color.white;
        [Min(0)] public int price;
    }

    /// <summary>All tunables and shared render assets. One asset, created by Balls99 ▸ Build Project.</summary>
    [CreateAssetMenu(menuName = "Balls99/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        public BoardRules board = new BoardRules();
        public RowRules rows = new RowRules();

        [Header("Turn flow")]
        [Tooltip("Seconds between consecutive ball launches.")]
        public float launchInterval = 0.07f;
        public float rowShiftDuration = 0.28f;
        [Tooltip("Turn time (seconds) after which the simulation speeds up to the matching multiplier.")]
        public float[] speedUpAfter = { 6f, 12f };
        public float[] speedUpMultiplier = { 2f, 3f };
        [Tooltip("Stars needed to revive once per run (clears the three lowest rows).")]
        public int reviveCost = 20;

        [Header("Look")]
        [Tooltip("Block colour by hp tier: 1, 2-3, 4-7, 8-15 ... (log2).")]
        public Color[] blockPalette =
        {
            new Color(0.93f, 0.16f, 0.30f), new Color(1.00f, 0.47f, 0.15f), new Color(1.00f, 0.80f, 0.10f),
            new Color(0.30f, 0.85f, 0.35f), new Color(0.10f, 0.80f, 0.90f), new Color(0.25f, 0.45f, 1.00f),
            new Color(0.62f, 0.30f, 1.00f), new Color(1.00f, 0.30f, 0.75f),
        };
        public BallSkin[] skins =
        {
            new BallSkin { id = "white", color = Color.white, price = 0 },
        };

        [Header("Render assets")]
        public Mesh ballMesh;
        public Mesh quadMesh;
        public Material ballMaterial;
        public Material shadowMaterial;
        public Material aimDotMaterial;
        public Material trailMaterial;
        public Material beatRingMaterial;

        public int TierOf(int hp)
        {
            int tier = 0;
            while (hp > 1 && tier < blockPalette.Length - 1)
            {
                hp >>= 1;
                tier++;
            }
            return tier;
        }

        /// <summary>Speed multiplier for the time spent shooting this turn.</summary>
        public float SpeedFor(float turnTime)
        {
            float multiplier = 1f;
            for (int index = 0; index < speedUpAfter.Length && index < speedUpMultiplier.Length; index++)
            {
                if (turnTime >= speedUpAfter[index])
                {
                    multiplier = speedUpMultiplier[index];
                }
            }

            return multiplier;
        }
    }
}
