using UnityEngine;
using UnityEngine.Rendering;

namespace Balls99.Runtime
{
    /// <summary>
    /// Collects matrices for one mesh/material during a frame and draws them with GPU instancing.
    /// Hundreds of balls, their shadows and the aim dots cost a handful of draw calls and no GameObjects.
    /// </summary>
    public sealed class InstancedBatch
    {
        const int MaxPerCall = 1023;

        readonly Mesh _mesh;
        RenderParams _params;
        Matrix4x4[] _matrices;
        int _count;

        public InstancedBatch(Mesh mesh, Material material, int capacity = 128, bool castShadows = false)
        {
            _mesh = mesh;
            material.enableInstancing = true;
            _params = new RenderParams(material)
            {
                shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = false,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000f),
            };
            _matrices = new Matrix4x4[capacity];
        }

        public void Clear() => _count = 0;

        public void Add(in Matrix4x4 matrix)
        {
            if (_count == _matrices.Length)
            {
                System.Array.Resize(ref _matrices, _count * 2);
            }

            _matrices[_count++] = matrix;
        }

        public void Draw()
        {
            for (int start = 0; start < _count; start += MaxPerCall)
            {
                Graphics.RenderMeshInstanced(_params, _mesh, 0, _matrices, Mathf.Min(MaxPerCall, _count - start), start);
            }
        }
    }
}
