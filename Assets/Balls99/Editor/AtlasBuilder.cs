using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Packs every UI sprite into one Sprite Atlas (V2) so the canvas renders from a single texture and
    /// consecutive images batch instead of breaking on each texture switch. World textures (glows, trails,
    /// particles) are used directly by materials and stay out of the atlas.
    /// </summary>
    public static class AtlasBuilder
    {
        public const string AtlasPath = "Assets/Balls99/Art/UI.spriteatlasv2";

        /// <summary>Keeps atlas packing on in the editor even if project settings were reverted.</summary>
        [InitializeOnLoadMethod]
        static void EnsurePacking()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2 && EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2Build)
            {
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            }
        }

        public static void Build()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

            var sprites = SpriteFactory.UiSprites
                .Select(uiSprite => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFactory.Dir}/{uiSprite}.png"))
                .Where(uiSprite => uiSprite != null)
                .Cast<Object>()
                .ToArray();

            if (AssetDatabase.LoadMainAssetAtPath(AtlasPath) != null)
            {
                AssetDatabase.DeleteAsset(AtlasPath);
            }

            var atlas = new SpriteAtlasAsset();
            atlas.Add(sprites);
            SpriteAtlasAsset.Save(atlas, AtlasPath);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.includeInBuild = true;
            // no tight packing or rotation: 9-sliced sprites need their full rectangles
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = true,
                padding = 4,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear,
            };
            importer.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 4096,
                format = TextureImporterFormat.ASTC_4x4,
                compressionQuality = 100,
            });
            importer.SaveAndReimport();
            Debug.Log($"Balls99: UI atlas packed with {sprites.Length} sprites");
        }
    }
}
