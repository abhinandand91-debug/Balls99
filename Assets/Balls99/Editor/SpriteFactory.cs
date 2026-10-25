using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Draws every UI sprite and in-world texture from signed distance functions, so the project ships
    /// with no third-party art. Coordinates: p in [-1, 1] on the shorter texture axis, +y up.
    /// </summary>
    public static class SpriteFactory
    {
        public const string Dir = "Assets/Balls99/Art/Sprites";

        /// <summary>Sprites drawn on the UI canvas; packed into one atlas so the canvas batches.</summary>
        public static readonly string[] UiSprites =
        {
            "circle", "ring", "pill", "pill_outline", "card", "card_outline", "glow", "pill_glow", "ball", "gloss", "hand",
            "star", "play", "pause", "gear", "cart", "trophy", "home", "restart", "arrow_down", "fast", "close", "check",
        };

        public static void BuildAll()
        {
            Directory.CreateDirectory(Dir);

            Fill("circle", 512, 512, p => Circle(p, 0.97f));
            Fill("ring", 512, 512, p => Mathf.Abs(Circle(p, 0.9f)) - 0.07f);
            Gradient("pill", 512, 256, p => Box(p, new Vector2(1.96f, 0.96f), 0.96f), new Vector4(128, 0, 128, 0));
            Fill("pill_outline", 512, 256, p => Mathf.Abs(Box(p, new Vector2(1.9f, 0.9f), 0.9f)) - 0.06f, new Vector4(128, 0, 128, 0));
            Fill("card", 256, 256, p => Box(p, new Vector2(0.98f, 0.98f), 0.75f), new Vector4(96, 96, 96, 96));
            Radial("glow", 256, r => Mathf.Exp(-r * r * 4.5f) * Mathf.Clamp01((1f - r) * 6f));
            Radial("blob", 64, r => Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f));
            Ball("ball", 512);

            Fill("star", 256, 256, p => Star(p, 0.98f, 0.46f) - 0.0f);
            Fill("play", 256, 256, p => Polygon(p, new[] { new Vector2(-0.45f, 0.72f), new Vector2(-0.45f, -0.72f), new Vector2(0.78f, 0f) }) - 0.12f);
            Fill("pause", 256, 256, p => Mathf.Min(Box(p - new Vector2(-0.33f, 0f), new Vector2(0.17f, 0.68f), 0.1f),
                                                  Box(p - new Vector2(0.33f, 0f), new Vector2(0.17f, 0.68f), 0.1f)));
            Fill("gear", 256, 256, Gear);
            Fill("cart", 256, 256, Cart);
            Fill("trophy", 256, 256, Trophy);
            Fill("home", 256, 256, Home);
            Fill("restart", 256, 256, Restart);
            Fill("arrow_down", 256, 256, p => Mathf.Min(Box(p - new Vector2(0f, 0.28f), new Vector2(0.14f, 0.5f), 0.08f),
                Polygon(p, new[] { new Vector2(-0.62f, -0.05f), new Vector2(0.62f, -0.05f), new Vector2(0f, -0.82f) }) - 0.06f));
            Fill("fast", 256, 256, p => Mathf.Min(
                Polygon(p, new[] { new Vector2(-0.85f, 0.6f), new Vector2(-0.85f, -0.6f), new Vector2(0f, 0f) }) - 0.06f,
                Polygon(p, new[] { new Vector2(0f, 0.6f), new Vector2(0f, -0.6f), new Vector2(0.85f, 0f) }) - 0.06f));
            Fill("close", 256, 256, p => Mathf.Min(Segment(p, new Vector2(-0.55f, -0.55f), new Vector2(0.55f, 0.55f), 0.15f),
                                                  Segment(p, new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f), 0.15f)));
            Fill("check", 256, 256, p => Mathf.Min(Segment(p, new Vector2(-0.6f, 0.0f), new Vector2(-0.18f, -0.45f), 0.15f),
                                                  Segment(p, new Vector2(-0.18f, -0.45f), new Vector2(0.62f, 0.5f), 0.15f)));
            Fill("gloss", 128, 128, p => Arc(p, 0.72f, 0.12f, 15f, 75f));
            Outlined("hand", 512, 512, Hand, 0.07f, new Color(0.12f, 0.08f, 0.2f));

            // neon kit
            Alpha("pill_glow", 512, 256, p => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(Box(p, new Vector2(1.5f, 0.5f), 0.5f), 0f) / 0.48f), 2f), new Vector4(192, 0, 192, 0));
            Fill("card_outline", 256, 256, p => Mathf.Abs(Box(p, new Vector2(0.94f, 0.94f), 0.72f)) - 0.035f, new Vector4(96, 96, 96, 96));
            Alpha("streak", 64, 128, p =>
            {
                float t = Mathf.Clamp01((p.y + 2f) / 4f);
                return Mathf.Pow(t, 1.6f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(p.x)), 1.5f);
            });
            Alpha("spark", 64, 64, p => Mathf.Exp(-p.sqrMagnitude * 6f) * Mathf.Clamp01((1f - p.magnitude) * 4f));
            Alpha("ring_soft", 256, 256, p =>
            {
                float d = (p.magnitude - 0.78f) / 0.09f;
                return Mathf.Exp(-d * d) * Mathf.Clamp01((1f - p.magnitude) * 8f);
            });
            Alpha("glowline", 32, 32, p => Mathf.Exp(-p.x * p.x * 4.5f) * Mathf.Clamp01((1f - Mathf.Abs(p.x)) * 6f));

            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ shapes

        static float Gear(Vector2 p)
        {
            float d = Circle(p, 0.6f);
            for (int i = 0; i < 8; i++)
            {
                Vector2 q = Rotate(p, i * 45f) - new Vector2(0f, 0.68f);
                d = Mathf.Min(d, Box(q, new Vector2(0.17f, 0.22f), 0.06f));
            }
            return Mathf.Max(d, -Circle(p, 0.26f));
        }

        static float Cart(Vector2 p)
        {
            float basket = Polygon(p, new[] { new Vector2(-0.5f, 0.45f), new Vector2(0.82f, 0.45f), new Vector2(0.62f, -0.18f), new Vector2(-0.34f, -0.18f) }) - 0.04f;
            float handle = Mathf.Min(Segment(p, new Vector2(-0.92f, 0.72f), new Vector2(-0.6f, 0.72f), 0.09f),
                                     Segment(p, new Vector2(-0.6f, 0.72f), new Vector2(-0.34f, -0.18f), 0.09f));
            float bar = Mathf.Min(Segment(p, new Vector2(-0.34f, -0.18f), new Vector2(-0.3f, -0.4f), 0.08f),
                                  Segment(p, new Vector2(-0.3f, -0.4f), new Vector2(0.62f, -0.4f), 0.08f));
            float wheels = Mathf.Min(Circle(p - new Vector2(-0.22f, -0.7f), 0.14f), Circle(p - new Vector2(0.52f, -0.7f), 0.14f));
            return Mathf.Min(Mathf.Min(basket, handle), Mathf.Min(bar, wheels));
        }

        static float Trophy(Vector2 p)
        {
            float top = Box(p - new Vector2(0f, 0.68f), new Vector2(0.56f, 0.22f), 0.04f);
            float bowl = Mathf.Max(Circle(p - new Vector2(0f, 0.5f), 0.56f), p.y - 0.5f);
            float cup = Mathf.Min(top, bowl);
            Vector2 h = new Vector2(Mathf.Abs(p.x), p.y);
            float handles = Mathf.Max(Mathf.Abs(Circle(h - new Vector2(0.55f, 0.55f), 0.24f)) - 0.07f, 0.55f - h.x);
            float stem = Box(p - new Vector2(0f, -0.22f), new Vector2(0.1f, 0.3f), 0.03f);
            float baseD = Box(p - new Vector2(0f, -0.72f), new Vector2(0.4f, 0.13f), 0.07f);
            return Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(stem, baseD));
        }

        static float Home(Vector2 p)
        {
            float house = Polygon(p, new[]
            {
                new Vector2(0f, 0.86f), new Vector2(0.86f, 0.06f), new Vector2(0.62f, 0.06f), new Vector2(0.62f, -0.78f),
                new Vector2(-0.62f, -0.78f), new Vector2(-0.62f, 0.06f), new Vector2(-0.86f, 0.06f),
            }) - 0.04f;
            return Mathf.Max(house, -Box(p - new Vector2(0f, -0.5f), new Vector2(0.17f, 0.3f), 0.04f));
        }

        static float Restart(Vector2 p)
        {
            float ring = Arc(p, 0.58f, 0.15f, 70f, 380f);
            Vector2 tip = Polar(0.58f, 70f);
            Vector2 tangent = Polar(1f, 160f); // counter-clockwise end of the arc
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            float head = Polygon(p, new[] { tip + side * 0.34f, tip - side * 0.34f, tip - tangent * 0.36f }) - 0.04f;
            return Mathf.Min(ring, head);
        }

        static float Hand(Vector2 p)
        {
            p = Rotate(p, -12f);
            float finger = Segment(p, new Vector2(-0.12f, -0.05f), new Vector2(-0.12f, 0.72f), 0.15f);
            float palm = Box(p - new Vector2(0.08f, -0.42f), new Vector2(0.36f, 0.34f), 0.2f);
            float k1 = Segment(p, new Vector2(0.14f, -0.08f), new Vector2(0.14f, 0.06f), 0.14f);
            float k2 = Segment(p, new Vector2(0.38f, -0.14f), new Vector2(0.38f, -0.02f), 0.12f);
            float thumb = Segment(p, new Vector2(-0.3f, -0.42f), new Vector2(-0.52f, -0.12f), 0.13f);
            return Mathf.Min(Mathf.Min(finger, palm), Mathf.Min(Mathf.Min(k1, k2), thumb));
        }

        // ------------------------------------------------------------------ SDF primitives

        static float Circle(Vector2 p, float r) => p.magnitude - r;

        static float Box(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + Vector2.one * radius;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float Polygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        static float Star(Vector2 p, float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++) pts[i] = Polar(i % 2 == 0 ? outer : inner, 90f + i * 36f);
            const float round = 0.08f;
            return Polygon(p * (1f + round), pts) - round;
        }

        /// <summary>Ring segment from angle a0 to a1 (degrees, counter-clockwise, 0 = +x).</summary>
        static float Arc(Vector2 p, float radius, float thickness, float a0, float a1)
        {
            float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
            float span = a1 - a0;
            float rel = Mathf.Repeat(ang - a0, 360f);
            if (rel <= span) return Mathf.Abs(p.magnitude - radius) - thickness * 0.5f;
            Vector2 e0 = Polar(radius, a0), e1 = Polar(radius, a1);
            return Mathf.Min((p - e0).magnitude, (p - e1).magnitude) - thickness * 0.5f;
        }

        static Vector2 Polar(float r, float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

        static Vector2 Rotate(Vector2 p, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }

        // ------------------------------------------------------------------ rasterisers

        static void Fill(string name, int w, int h, Func<Vector2, float> sdf, Vector4 border = default) =>
            Rasterise(name, w, h, border, (p, px) => new Color(1f, 1f, 1f, Coverage(sdf(p), px)));

        static void Gradient(string name, int w, int h, Func<Vector2, float> sdf, Vector4 border) =>
            Rasterise(name, w, h, border, (p, px) =>
            {
                float shade = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(p.y * 0.5f + 0.5f));
                return new Color(shade, shade, shade, Coverage(sdf(p), px));
            });

        static void Outlined(string name, int w, int h, Func<Vector2, float> sdf, float outline, Color ink) =>
            Rasterise(name, w, h, default, (p, px) =>
            {
                float d = sdf(p);
                float outer = Coverage(d - outline, px);
                float inner = Coverage(d, px);
                Color c = Color.Lerp(ink, Color.white, inner);
                c.a = outer;
                return c;
            });

        static void Alpha(string name, int w, int h, Func<Vector2, float> alpha, Vector4 border = default) =>
            Rasterise(name, w, h, border, (p, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(p))));

        static void Radial(string name, int size, Func<float, float> alpha) =>
            Rasterise(name, size, size, default, (p, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(p.magnitude))));

        /// <summary>Greyscale shaded sphere (tinted in UI): soft key light top-left, rim shadow, specular dot.</summary>
        static void Ball(string name, int size) =>
            Rasterise(name, size, size, default, (p, px) =>
            {
                float d = Circle(p, 0.97f);
                float a = Coverage(d, px);
                float r2 = Mathf.Min(1f, p.sqrMagnitude / (0.97f * 0.97f));
                Vector3 n = new Vector3(p.x / 0.97f, p.y / 0.97f, Mathf.Sqrt(1f - r2));
                Vector3 l = new Vector3(-0.45f, 0.6f, 0.65f).normalized;
                float diff = Mathf.Clamp01(Vector3.Dot(n, l)) * 0.45f + 0.62f;
                float bottom = Mathf.Clamp01(-p.y) * Mathf.Pow(r2, 2f) * 0.25f;
                float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (l + Vector3.forward).normalized)), 40f) * 0.6f;
                float v = Mathf.Clamp01(diff - bottom + spec);
                return new Color(v, v, v, a);
            });

        static float Coverage(float d, float pixel) => Mathf.Clamp01(0.5f - d / pixel);

        /// <summary>Designer art dropped here (same file name) replaces the generated sprite on the next build.</summary>
        public const string CustomDir = "Assets/Balls99/Art/Custom";

        static void Rasterise(string name, int w, int h, Vector4 border, Func<Vector2, float, Color> shade)
        {
            string custom = $"{CustomDir}/{name}.png";
            if (File.Exists(custom))
            {
                // keep the 9-slice border proportional to the generated sprite if the designer exported at another size
                var size = ReadPngSize(custom);
                float scale = size.x > 0 ? (float)size.x / w : 1f;
                Import(name, custom, border * scale);
                return;
            }

            float unit = Mathf.Min(w, h) * 0.5f;
            float pixel = 1f / unit;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f - w * 0.5f) / unit, (y + 0.5f - h * 0.5f) / unit);
                pixels[y * w + x] = shade(p, pixel);
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            string path = $"{Dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Import(name, null, border);
        }

        static Vector2Int ReadPngSize(string file)
        {
            var bytes = File.ReadAllBytes(file);
            if (bytes.Length < 24) return Vector2Int.zero;
            int W(int o) => (bytes[o] << 24) | (bytes[o + 1] << 16) | (bytes[o + 2] << 8) | bytes[o + 3];
            return new Vector2Int(W(16), W(20)); // IHDR width/height
        }

        static void Import(string name, string sourceFile, Vector4 border)
        {
            string path = $"{Dir}/{name}.png";
            if (sourceFile != null) File.Copy(sourceFile, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.spriteBorder = border;
            // Full Rect: the atlas must not trim transparent margins, or 9-sliced sprites (pill_glow) lose their
            // fade-out rows and show hard lines at their edges
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
