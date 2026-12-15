using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>
    /// Full-screen gradient drawn by a quad whose vertex shader outputs clip space directly,
    /// so it fills the screen for any camera without per-frame work. Bounds are huge so it is never culled.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BackgroundView : MonoBehaviour
    {
        //--------- Unity Methods ------
        void Awake()
        {
            var mesh = new Mesh { name = "Fullscreen Quad" };
            mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        //--------- Unity Methods ------
    }
}
