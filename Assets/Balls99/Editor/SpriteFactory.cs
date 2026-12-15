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

            Fill("circle", 512, 512, position => Circle(position, 0.97f));
            Fill("ring", 512, 512, position => Mathf.Abs(Circle(position, 0.9f)) - 0.07f);
            Gradient("pill", 512, 256, position => Box(position, new Vector2(1.96f, 0.96f), 0.96f), new Vector4(128, 0, 128, 0));
            Fill("pill_outline", 512, 256, position => Mathf.Abs(Box(position, new Vector2(1.9f, 0.9f), 0.9f)) - 0.06f, new Vector4(128, 0, 128, 0));
            Fill("card", 256, 256, position => Box(position, new Vector2(0.98f, 0.98f), 0.75f), new Vector4(96, 96, 96, 96));
            Radial("glow", 256, radius => Mathf.Exp(-radius * radius * 4.5f) * Mathf.Clamp01((1f - radius) * 6f));
            Radial("blob", 64, radius => Mathf.Pow(Mathf.Clamp01(1f - radius), 1.6f));
            Ball("ball", 512);

            Fill("star", 256, 256, position => Star(position, 0.98f, 0.46f) - 0.0f);
            Fill("play", 256, 256, position => Polygon(position, new[] { new Vector2(-0.45f, 0.72f), new Vector2(-0.45f, -0.72f), new Vector2(0.78f, 0f) }) - 0.12f);
            Fill("pause", 256, 256, position => Mathf.Min(Box(position - new Vector2(-0.33f, 0f), new Vector2(0.17f, 0.68f), 0.1f),
                                                  Box(position - new Vector2(0.33f, 0f), new Vector2(0.17f, 0.68f), 0.1f)));
            Fill("gear", 256, 256, Gear);
            Fill("cart", 256, 256, Cart);
            Fill("trophy", 256, 256, Trophy);
            Fill("home", 256, 256, Home);
            Fill("restart", 256, 256, Restart);
            Fill("arrow_down", 256, 256, position => Mathf.Min(Box(position - new Vector2(0f, 0.28f), new Vector2(0.14f, 0.5f), 0.08f),
                Polygon(position, new[] { new Vector2(-0.62f, -0.05f), new Vector2(0.62f, -0.05f), new Vector2(0f, -0.82f) }) - 0.06f));
            Fill("fast", 256, 256, position => Mathf.Min(
                Polygon(position, new[] { new Vector2(-0.85f, 0.6f), new Vector2(-0.85f, -0.6f), new Vector2(0f, 0f) }) - 0.06f,
                Polygon(position, new[] { new Vector2(0f, 0.6f), new Vector2(0f, -0.6f), new Vector2(0.85f, 0f) }) - 0.06f));
            Fill("close", 256, 256, position => Mathf.Min(Segment(position, new Vector2(-0.55f, -0.55f), new Vector2(0.55f, 0.55f), 0.15f),
                                                  Segment(position, new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f), 0.15f)));
            Fill("check", 256, 256, position => Mathf.Min(Segment(position, new Vector2(-0.6f, 0.0f), new Vector2(-0.18f, -0.45f), 0.15f),
                                                  Segment(position, new Vector2(-0.18f, -0.45f), new Vector2(0.62f, 0.5f), 0.15f)));
            Fill("gloss", 128, 128, position => Arc(position, 0.72f, 0.12f, 15f, 75f));
            Outlined("hand", 512, 512, Hand, 0.07f, new Color(0.12f, 0.08f, 0.2f));

            // neon kit
            Alpha("pill_glow", 512, 256, position => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(Box(position, new Vector2(1.5f, 0.5f), 0.5f), 0f) / 0.48f), 2f), new Vector4(192, 0, 192, 0));
            Fill("card_outline", 256, 256, position => Mathf.Abs(Box(position, new Vector2(0.94f, 0.94f), 0.72f)) - 0.035f, new Vector4(96, 96, 96, 96));
            Alpha("streak", 64, 128, position =>
            {
                float blend = Mathf.Clamp01((position.y + 2f) / 4f);
                return Mathf.Pow(blend, 1.6f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(position.x)), 1.5f);
            });
            Alpha("spark", 64, 64, position => Mathf.Exp(-position.sqrMagnitude * 6f) * Mathf.Clamp01((1f - position.magnitude) * 4f));
            Alpha("ring_soft", 256, 256, position =>
            {
                float ringDistance = (position.magnitude - 0.78f) / 0.09f;
                return Mathf.Exp(-ringDistance * ringDistance) * Mathf.Clamp01((1f - position.magnitude) * 8f);
            });
            Alpha("glowline", 32, 32, position => Mathf.Exp(-position.x * position.x * 4.5f) * Mathf.Clamp01((1f - Mathf.Abs(position.x)) * 6f));

            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ shapes

        static float Gear(Vector2 position)
        {
            float distance = Circle(position, 0.6f);
            for (int index = 0; index < 8; index++)
            {
                Vector2 toothPoint = Rotate(position, index * 45f) - new Vector2(0f, 0.68f);
                distance = Mathf.Min(distance, Box(toothPoint, new Vector2(0.17f, 0.22f), 0.06f));
            }
            return Mathf.Max(distance, -Circle(position, 0.26f));
        }

        static float Cart(Vector2 position)
        {
            float basket = Polygon(position, new[] { new Vector2(-0.5f, 0.45f), new Vector2(0.82f, 0.45f), new Vector2(0.62f, -0.18f), new Vector2(-0.34f, -0.18f) }) - 0.04f;
            float handle = Mathf.Min(Segment(position, new Vector2(-0.92f, 0.72f), new Vector2(-0.6f, 0.72f), 0.09f),
                                     Segment(position, new Vector2(-0.6f, 0.72f), new Vector2(-0.34f, -0.18f), 0.09f));
            float bar = Mathf.Min(Segment(position, new Vector2(-0.34f, -0.18f), new Vector2(-0.3f, -0.4f), 0.08f),
                                  Segment(position, new Vector2(-0.3f, -0.4f), new Vector2(0.62f, -0.4f), 0.08f));
            float wheels = Mathf.Min(Circle(position - new Vector2(-0.22f, -0.7f), 0.14f), Circle(position - new Vector2(0.52f, -0.7f), 0.14f));
            return Mathf.Min(Mathf.Min(basket, handle), Mathf.Min(bar, wheels));
        }

        static float Trophy(Vector2 position)
        {
            float top = Box(position - new Vector2(0f, 0.68f), new Vector2(0.56f, 0.22f), 0.04f);
            float bowl = Mathf.Max(Circle(position - new Vector2(0f, 0.5f), 0.56f), position.y - 0.5f);
            float cup = Mathf.Min(top, bowl);
            Vector2 mirrored = new Vector2(Mathf.Abs(position.x), position.y);
            float handles = Mathf.Max(Mathf.Abs(Circle(mirrored - new Vector2(0.55f, 0.55f), 0.24f)) - 0.07f, 0.55f - mirrored.x);
            float stem = Box(position - new Vector2(0f, -0.22f), new Vector2(0.1f, 0.3f), 0.03f);
            float baseD = Box(position - new Vector2(0f, -0.72f), new Vector2(0.4f, 0.13f), 0.07f);
            return Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(stem, baseD));
        }

        static float Home(Vector2 position)
        {
            float house = Polygon(position, new[]
            {
                new Vector2(0f, 0.86f), new Vector2(0.86f, 0.06f), new Vector2(0.62f, 0.06f), new Vector2(0.62f, -0.78f),
                new Vector2(-0.62f, -0.78f), new Vector2(-0.62f, 0.06f), new Vector2(-0.86f, 0.06f),
            }) - 0.04f;
            return Mathf.Max(house, -Box(position - new Vector2(0f, -0.5f), new Vector2(0.17f, 0.3f), 0.04f));
        }

        static float Restart(Vector2 position)
        {
            float ring = Arc(position, 0.58f, 0.15f, 70f, 380f);
            Vector2 tip = Polar(0.58f, 70f);
            Vector2 tangent = Polar(1f, 160f); // counter-clockwise end of the arc
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            float head = Polygon(position, new[] { tip + side * 0.34f, tip - side * 0.34f, tip - tangent * 0.36f }) - 0.04f;
            return Mathf.Min(ring, head);
        }

        static float Hand(Vector2 position)
        {
            position = Rotate(position, -12f);
            float finger = Segment(position, new Vector2(-0.12f, -0.05f), new Vector2(-0.12f, 0.72f), 0.15f);
            float palm = Box(position - new Vector2(0.08f, -0.42f), new Vector2(0.36f, 0.34f), 0.2f);
            float k1 = Segment(position, new Vector2(0.14f, -0.08f), new Vector2(0.14f, 0.06f), 0.14f);
            float k2 = Segment(position, new Vector2(0.38f, -0.14f), new Vector2(0.38f, -0.02f), 0.12f);
            float thumb = Segment(position, new Vector2(-0.3f, -0.42f), new Vector2(-0.52f, -0.12f), 0.13f);
            return Mathf.Min(Mathf.Min(finger, palm), Mathf.Min(Mathf.Min(k1, k2), thumb));
        }

        // ------------------------------------------------------------------ SDF primitives

        static float Circle(Vector2 position, float circleRadius) => position.magnitude - circleRadius;

        static float Box(Vector2 position, Vector2 halfSize, float radius)
        {
            Vector2 cornerOffset = new Vector2(Mathf.Abs(position.x), Mathf.Abs(position.y)) - halfSize + Vector2.one * radius;
            return Vector2.Max(cornerOffset, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(cornerOffset.x, cornerOffset.y), 0f) - radius;
        }

        static float Segment(Vector2 position, Vector2 segmentStart, Vector2 segmentEnd, float lineRadius)
        {
            Vector2 pa = position - segmentStart, ba = segmentEnd - segmentStart;
            float height = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * height).magnitude - lineRadius;
        }

        static float Polygon(Vector2 position, Vector2[] corners)
        {
            float distanceSquared = Vector2.Dot(position - corners[0], position - corners[0]);
            float sign = 1f;
            for (int index = 0, previousIndex = corners.Length - 1; index < corners.Length; previousIndex = index, index++)
            {
                Vector2 edge = corners[previousIndex] - corners[index], toPoint = position - corners[index];
                Vector2 offset = toPoint - edge * Mathf.Clamp01(Vector2.Dot(toPoint, edge) / Vector2.Dot(edge, edge));
                distanceSquared = Mathf.Min(distanceSquared, Vector2.Dot(offset, offset));
                bool c1 = position.y >= corners[index].y, c2 = position.y < corners[previousIndex].y, c3 = edge.x * toPoint.y > edge.y * toPoint.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                {
                    sign = -sign;
                }
            }
            return sign * Mathf.Sqrt(distanceSquared);
        }

        static float Star(Vector2 position, float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int index = 0; index < 10; index++)
            {
                pts[index] = Polar(index % 2 == 0 ? outer : inner, 90f + index * 36f);
            }

            const float round = 0.08f;
            return Polygon(position * (1f + round), pts) - round;
        }

        /// <summary>Ring segment from angle a0 to a1 (degrees, counter-clockwise, 0 = +x).</summary>
        static float Arc(Vector2 position, float radius, float thickness, float a0, float a1)
        {
            float ang = Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg;
            float span = a1 - a0;
            float rel = Mathf.Repeat(ang - a0, 360f);
            if (rel <= span)
            {
                return Mathf.Abs(position.magnitude - radius) - thickness * 0.5f;
            }

            Vector2 e0 = Polar(radius, a0), e1 = Polar(radius, a1);
            return Mathf.Min((position - e0).magnitude, (position - e1).magnitude) - thickness * 0.5f;
        }

        static Vector2 Polar(float length, float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * length;

        static Vector2 Rotate(Vector2 position, float deg)
        {
            float radians = deg * Mathf.Deg2Rad, cosine = Mathf.Cos(radians), sine = Mathf.Sin(radians);
            return new Vector2(cosine * position.x - sine * position.y, sine * position.x + cosine * position.y);
        }

        // ------------------------------------------------------------------ rasterisers

        static void Fill(string name, int width, int height, Func<Vector2, float> sdf, Vector4 border = default) =>
            Rasterise(name, width, height, border, (position, px) => new Color(1f, 1f, 1f, Coverage(sdf(position), px)));

        static void Gradient(string name, int width, int height, Func<Vector2, float> sdf, Vector4 border) =>
            Rasterise(name, width, height, border, (position, px) =>
            {
                float shade = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(position.y * 0.5f + 0.5f));
                return new Color(shade, shade, shade, Coverage(sdf(position), px));
            });

        static void Outlined(string name, int width, int height, Func<Vector2, float> sdf, float outline, Color ink) =>
            Rasterise(name, width, height, default, (position, px) =>
            {
                float distance = sdf(position);
                float outer = Coverage(distance - outline, px);
                float inner = Coverage(distance, px);
                Color color = Color.Lerp(ink, Color.white, inner);
                color.a = outer;
                return color;
            });

        static void Alpha(string name, int width, int height, Func<Vector2, float> alpha, Vector4 border = default) =>
            Rasterise(name, width, height, border, (position, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(position))));

        static void Radial(string name, int size, Func<float, float> alpha) =>
            Rasterise(name, size, size, default, (position, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(position.magnitude))));

        /// <summary>Greyscale shaded sphere (tinted in UI): soft key light top-left, rim shadow, specular dot.</summary>
        static void Ball(string name, int size) =>
            Rasterise(name, size, size, default, (position, px) =>
            {
                float distance = Circle(position, 0.97f);
                float coverage = Coverage(distance, px);
                float r2 = Mathf.Min(1f, position.sqrMagnitude / (0.97f * 0.97f));
                Vector3 surfaceNormal = new Vector3(position.x / 0.97f, position.y / 0.97f, Mathf.Sqrt(1f - r2));
                Vector3 lightDirection = new Vector3(-0.45f, 0.6f, 0.65f).normalized;
                float diff = Mathf.Clamp01(Vector3.Dot(surfaceNormal, lightDirection)) * 0.45f + 0.62f;
                float bottom = Mathf.Clamp01(-position.y) * Mathf.Pow(r2, 2f) * 0.25f;
                float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(surfaceNormal, (lightDirection + Vector3.forward).normalized)), 40f) * 0.6f;
                float brightness = Mathf.Clamp01(diff - bottom + spec);
                return new Color(brightness, brightness, brightness, coverage);
            });

        static float Coverage(float distance, float pixel) => Mathf.Clamp01(0.5f - distance / pixel);

        /// <summary>Designer art dropped here (same file name) replaces the generated sprite on the next build.</summary>
        public const string CustomDir = "Assets/Balls99/Art/Custom";

        static void Rasterise(string name, int width, int height, Vector4 border, Func<Vector2, float, Color> shade)
        {
            string custom = $"{CustomDir}/{name}.png";
            if (File.Exists(custom))
            {
                // keep the 9-slice border proportional to the generated sprite if the designer exported at another size
                var size = ReadPngSize(custom);
                float scale = size.x > 0 ? (float)size.x / width : 1f;
                Import(name, custom, border * scale);
                return;
            }

            float unit = Mathf.Min(width, height) * 0.5f;
            float pixel = 1f / unit;
            var pixels = new Color32[width * height];
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    var position = new Vector2((column + 0.5f - width * 0.5f) / unit, (row + 0.5f - height * 0.5f) / unit);
                    pixels[row * width + column] = shade(position, pixel);
                }
            }

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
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
            if (bytes.Length < 24)
            {
                return Vector2Int.zero;
            }

            int W(int offset) => (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
            return new Vector2Int(W(16), W(20)); // IHDR width/height
        }

        static void Import(string name, string sourceFile, Vector4 border)
        {
            string path = $"{Dir}/{name}.png";
            if (sourceFile != null)
            {
                File.Copy(sourceFile, path, true);
            }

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
