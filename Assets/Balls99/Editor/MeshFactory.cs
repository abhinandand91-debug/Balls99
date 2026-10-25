using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Generated meshes. The puck replaces Unity's 20-sided cylinder: 64 segments and a rounded top bevel
    /// (so the neon rim catches a smooth highlight), same footprint as the built-in cylinder
    /// (radius 0.5, y in [-1, 1]) so scales and the NeonBlock shader work unchanged.
    /// </summary>
    public static class MeshFactory
    {
        public const string Dir = "Assets/Balls99/Art/Meshes";
        public const string PuckPath = Dir + "/Puck.asset";

        public static Mesh Puck(int segments = 64, int bevelSteps = 6, float bevelR = 0.07f, float bevelY = 0.4f)
        {
            // profile from the top centre outwards and down: (radius, height, normal in r/y)
            var profile = new List<(float r, float y, Vector2 n)>
            {
                (0f, 1f, Vector2.up),
                (0.5f - bevelR, 1f, Vector2.up),
            };
            for (int i = 1; i <= bevelSteps; i++)
            {
                float t = Mathf.PI * 0.5f * (1f - (float)i / bevelSteps); // 90deg -> 0deg
                float r = 0.5f - bevelR + Mathf.Cos(t) * bevelR;
                float y = 1f - bevelY + Mathf.Sin(t) * bevelY;
                // ellipse normal: gradient of (r/a)^2 + (y/b)^2
                var n = new Vector2(Mathf.Cos(t) / bevelR, Mathf.Sin(t) / bevelY).normalized;
                profile.Add((r, y, n));
            }
            profile.Add((0.5f, -1f, Vector2.right));

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            int rings = profile.Count;
            int stride = segments + 1;

            for (int p = 0; p < rings; p++)
            {
                var (r, y, n) = profile[p];
                for (int s = 0; s <= segments; s++)
                {
                    float a = (float)s / segments * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    verts.Add(new Vector3(c * r, y, sn * r));
                    norms.Add(new Vector3(c * n.x, n.y, sn * n.x).normalized);
                }
            }
            for (int p = 0; p < rings - 1; p++)
            for (int s = 0; s < segments; s++)
            {
                int a = p * stride + s, b = a + 1, c2 = a + stride, d = c2 + 1;
                tris.Add(a); tris.Add(b); tris.Add(c2);
                tris.Add(b); tris.Add(d); tris.Add(c2);
            }

            // flat bottom cap (rarely seen, keeps the mesh closed)
            int centre = verts.Count;
            verts.Add(new Vector3(0f, -1f, 0f));
            norms.Add(Vector3.down);
            for (int s = 0; s <= segments; s++)
            {
                float a = (float)s / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, -1f, Mathf.Sin(a) * 0.5f));
                norms.Add(Vector3.down);
            }
            for (int s = 0; s < segments; s++)
            {
                tris.Add(centre); tris.Add(centre + 1 + s); tris.Add(centre + 2 + s); // clockwise seen from below
            }

            var mesh = new Mesh { name = "Puck" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        public static Mesh BuildPuckAsset()
        {
            Directory.CreateDirectory(Dir);
            var mesh = Puck();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(PuckPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, PuckPath);
            return mesh;
        }
    }
}
