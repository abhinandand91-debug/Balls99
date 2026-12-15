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
            var profile = new List<(float radius, float height, Vector2 normal)>
            {
                (0f, 1f, Vector2.up),
                (0.5f - bevelR, 1f, Vector2.up),
            };
            for (int bevelStepIndex = 1; bevelStepIndex <= bevelSteps; bevelStepIndex++)
            {
                float bevelAngle = Mathf.PI * 0.5f * (1f - (float)bevelStepIndex / bevelSteps); // 90deg -> 0deg
                float radius = 0.5f - bevelR + Mathf.Cos(bevelAngle) * bevelR;
                float height = 1f - bevelY + Mathf.Sin(bevelAngle) * bevelY;
                // ellipse normal: gradient of (r/a)^2 + (y/b)^2
                var normal = new Vector2(Mathf.Cos(bevelAngle) / bevelR, Mathf.Sin(bevelAngle) / bevelY).normalized;
                profile.Add((radius, height, normal));
            }
            profile.Add((0.5f, -1f, Vector2.right));

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            int rings = profile.Count;
            int stride = segments + 1;

            for (int ringIndex = 0; ringIndex < rings; ringIndex++)
            {
                var (ringRadius, yPosition, ringNormal) = profile[ringIndex];
                for (int segmentIndex = 0; segmentIndex <= segments; segmentIndex++)
                {
                    float angle = (float)segmentIndex / segments * Mathf.PI * 2f;
                    float cosine = Mathf.Cos(angle), sine = Mathf.Sin(angle);
                    verts.Add(new Vector3(cosine * ringRadius, yPosition, sine * ringRadius));
                    norms.Add(new Vector3(cosine * ringNormal.x, ringNormal.y, sine * ringNormal.x).normalized);
                }
            }
            for (int index = 0; index < rings - 1; index++)
            {
                for (int segmentIndex = 0; segmentIndex < segments; segmentIndex++)
                {
                    int ringVertex = index * stride + segmentIndex, ringNext = ringVertex + 1, ringAbove = ringVertex + stride, ringNextAbove = ringAbove + 1;
                    tris.Add(ringVertex);
                    tris.Add(ringNext);
                    tris.Add(ringAbove);
                    tris.Add(ringNext);
                    tris.Add(ringNextAbove);
                    tris.Add(ringAbove);
                }
            }

            // flat bottom cap (rarely seen, keeps the mesh closed)
            int centre = verts.Count;
            verts.Add(new Vector3(0f, -1f, 0f));
            norms.Add(Vector3.down);
            for (int segmentIndex = 0; segmentIndex <= segments; segmentIndex++)
            {
                float angle = (float)segmentIndex / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(angle) * 0.5f, -1f, Mathf.Sin(angle) * 0.5f));
                norms.Add(Vector3.down);
            }
            for (int segmentIndex = 0; segmentIndex < segments; segmentIndex++)
            {
                tris.Add(centre);
                tris.Add(centre + 1 + segmentIndex);
                tris.Add(centre + 2 + segmentIndex); // clockwise seen from below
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
