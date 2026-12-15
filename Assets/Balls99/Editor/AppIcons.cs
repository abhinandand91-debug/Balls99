using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>
    /// App icon from Art/Branding: the full-bleed 1024 icon as the default/legacy icon, and the 432 px
    /// foreground + background layers as Android adaptive icons (the launcher masks them to its own shape).
    /// </summary>
    public static class AppIcons
    {
        const string Dir = "Assets/Balls99/Art/Branding";

        public static void Apply()
        {
            var icon = Load("app_icon");
            var fg = Load("app_icon_foreground");
            var bg = Load("app_icon_background");
            if (icon == null)
            {
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var android = NamedBuildTarget.Android;
            if (fg != null && bg != null)
            {
                var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
                foreach (var slot in adaptive)
                {
                    slot.SetTextures(bg, fg);
                }

                PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);
            }
            foreach (var kind in new[] { AndroidPlatformIconKind.Round, AndroidPlatformIconKind.Legacy })
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var slot in icons)
                {
                    slot.SetTexture(icon);
                }

                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
        }

        static Texture2D Load(string name)
        {
            string path = $"{Dir}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
