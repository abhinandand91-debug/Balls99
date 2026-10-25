using Balls99.Core;
using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>Shared materials for one hp tier: neon body, the glow pool under it and the flat colour for FX.</summary>
    public sealed class TierLook
    {
        public Material body;
        public Material glow;
        public Color color;
    }

    /// <summary>Pooled view for one occupied board cell. Update only runs while the view is animating.</summary>
    public abstract class CellView : MonoBehaviour
    {
        public abstract CellKind Kind { get; }
        public abstract void Bind(in Cell cell, TierLook look);
    }
}
