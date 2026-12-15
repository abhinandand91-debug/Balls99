using System.IO;
using Balls99.Core;
using Balls99.Data;
using Balls99.Runtime;
using Balls99.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Balls99 ▸ Build Project regenerates everything the game needs from code: sprites, font asset,
    /// materials, config, prefabs, the Game scene and Android/portrait player settings.
    /// Two passes because assets imported in the same editor frame can serialise as null references:
    /// <code>
    /// Unity -batchmode -quit -projectPath . -executeMethod Balls99.EditorTools.ProjectBuilder.CreateAssets
    /// Unity -batchmode -quit -projectPath . -executeMethod Balls99.EditorTools.ProjectBuilder.BuildScene
    /// </code>
    /// </summary>
    public static partial class ProjectBuilder
    {
        const string Root = "Assets/Balls99";
        const string Fonts = Root + "/Fonts";
        const string Materials = Root + "/Materials";
        const string Prefabs = Root + "/Prefabs";
        const string ScenePath = Root + "/Scenes/Game.unity";
        const string BootScenePath = Root + "/Scenes/Boot.unity";
        const string ConfigPath = Root + "/Data/GameConfig.asset";
        const string FontTtf = Fonts + "/Baloo2-ExtraBold.ttf";
        const string FontAssetPath = Fonts + "/Baloo2-ExtraBold SDF.asset";
        const string FontShadowPath = Fonts + "/Baloo2-ExtraBold SDF Shadow.mat";
        const string FontChars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";

        const string FontGlowCyanPath = Fonts + "/Baloo2-ExtraBold SDF Glow Cyan.mat";
        const string FontGlowPinkPath = Fonts + "/Baloo2-ExtraBold SDF Glow Pink.mat";
        const string FontGlowYellowPath = Fonts + "/Baloo2-ExtraBold SDF Glow Yellow.mat";

        // neon synthwave palette
        static readonly Color Pink = new Color(1f, 0.2f, 0.75f);
        static readonly Color Cyan = new Color(0.15f, 0.95f, 1f);
        static readonly Color Violet = new Color(0.62f, 0.32f, 1f);
        static readonly Color Yellow = new Color(1f, 0.88f, 0.2f);
        static readonly Color Lime = new Color(0.7f, 1f, 0.3f);
        static readonly Color Green = new Color(0.2f, 1f, 0.6f);
        static readonly Color Ink = new Color(0.05f, 0.01f, 0.12f, 0.94f);
        static readonly Color Dim = new Color(0.01f, 0f, 0.04f, 0.78f);

        [MenuItem("Balls99/Build Project (assets + scene)")]
        public static void BuildAll()
        {
            CreateAssets();
            EditorApplication.delayCall += () => EditorApplication.delayCall += BuildScene;
        }

        [MenuItem("Balls99/Reset Save Data")]
        public static void ResetSave() => SaveService.DeleteAll();

        // ================================================================== pass 1

        public static void CreateAssets()
        {
            bool tmpJustImported = ImportTmpEssentials();
            SpriteFactory.BuildAll();
            AtlasBuilder.Build();
            // TMP settings only load after a domain reload, so a fresh import defers the font to BuildScene
            if (!tmpJustImported)
            {
                BuildFont();
            }

            ApplyProjectSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Balls99: assets created");
        }

        static bool ImportTmpEssentials()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                return false;
            }

            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(package, false);
            AssetDatabase.Refresh();
            return true;
        }

        static void BuildFont()
        {
            AssetDatabase.ImportAsset(FontTtf);
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
                var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = Path.GetFileNameWithoutExtension(FontAssetPath);
                AssetDatabase.CreateAsset(fa, FontAssetPath);
                fa.material.name = fa.name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                foreach (var tex in fa.atlasTextures)
                {
                    tex.name = fa.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(tex, fa);
                }
                fa.TryAddCharacters(FontChars, out string missing);
                if (!string.IsNullOrEmpty(missing))
                {
                    Debug.Log($"Balls99: font has no glyph for \"{missing}\" (fallback used)");
                }

                EditorUtility.SetDirty(fa);
            }
            AssetDatabase.SaveAssets();

            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            var shadow = AssetDatabase.LoadAssetAtPath<Material>(FontShadowPath);
            if (shadow == null)
            {
                shadow = new Material(asset.material);
                AssetDatabase.CreateAsset(shadow, FontShadowPath);
            }
            shadow.CopyPropertiesFromMaterial(asset.material);
            shadow.EnableKeyword("UNDERLAY_ON");
            shadow.SetColor("_UnderlayColor", new Color(0.16f, 0f, 0.3f, 0.55f));
            shadow.SetFloat("_UnderlayOffsetX", 0.25f);
            shadow.SetFloat("_UnderlayOffsetY", -0.6f);
            shadow.SetFloat("_UnderlayDilate", 0.4f);
            shadow.SetFloat("_UnderlaySoftness", 0.25f);
            EditorUtility.SetDirty(shadow);

            GlowFont(asset, FontGlowCyanPath, new Color(0.1f, 0.9f, 1f));
            GlowFont(asset, FontGlowPinkPath, new Color(1f, 0.15f, 0.7f));
            GlowFont(asset, FontGlowYellowPath, new Color(1f, 0.55f, 0.05f));
        }

        static void GlowFont(TMP_FontAsset asset, string path, Color glow)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(asset.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.CopyPropertiesFromMaterial(asset.material);
            mat.EnableKeyword("GLOW_ON");
            mat.SetColor("_GlowColor", new Color(glow.r, glow.g, glow.b, 0.85f));
            mat.SetFloat("_GlowOffset", 0f);
            mat.SetFloat("_GlowInner", 0.08f);
            mat.SetFloat("_GlowOuter", 0.45f);
            mat.SetFloat("_GlowPower", 0.6f);
            mat.SetFloat("_FaceDilate", 0.05f);
            EditorUtility.SetDirty(mat);
        }

        internal static void ApplyProjectSettings()
        {
            PlayerSettings.productName = "Neon Drop";
            PlayerSettings.companyName = "Neon Drop";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.jsstudios.neondrop");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // classic Activity entry point: GameActivity adds a Gradle-driven CMake build of native glue that this game
            // doesn't need (and that failed to configure on this machine's toolchain)
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            AppIcons.Apply();

            // One forward pass, no shadow maps, no HDR, no copies: the look comes from the custom shaders.
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                SetIfExists(so, "m_MSAA", 4);
                SetIfExists(so, "m_SupportsHDR", false);
                SetIfExists(so, "m_MainLightShadowsSupported", false);
                SetIfExists(so, "m_AdditionalLightShadowsSupported", false);
                SetIfExists(so, "m_RequireDepthTexture", false);
                SetIfExists(so, "m_RequireOpaqueTexture", false);
                SetIfExists(so, "m_AdditionalLightsRenderingMode", 0);
                SetIfExists(so, "m_RenderScale", 1f);
                // the GPU Resident Drawer needs BatchRendererGroup shader variants that get stripped from player
                // builds (black screen); the game instances its own balls, so it gains nothing here
                SetIfExists(so, "m_GPUResidentDrawerMode", 0);
                // TMP block labels share one material and are tiny meshes: dynamic batching merges them into one draw
                SetIfExists(so, "m_SupportsDynamicBatching", true);
                SetIfExists(so, "m_UseSRPBatcher", true);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void SetIfExists(SerializedObject so, string name, object value)
        {
            var serializedProperty = so.FindProperty(name);
            if (serializedProperty == null)
            {
                return;
            }

            switch (value)
            {
                case bool flagValue:
                    serializedProperty.boolValue = flagValue;
                    break;
                case int index:
                    if (serializedProperty.propertyType == SerializedPropertyType.Enum)
                    {
                        serializedProperty.enumValueIndex = index;
                    }
                    else
                    {
                        serializedProperty.intValue = index;
                    }

                    break;
                case float numberValue:
                    serializedProperty.floatValue = numberValue;
                    break;
            }
        }

        // ================================================================== pass 2

        static TMP_FontAsset _font;
        static Material _fontShadow, _glowCyan, _glowPink, _glowYellow;
        static GameConfig _config;

        static void LoadFonts()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) == null || AssetDatabase.LoadAssetAtPath<Material>(FontGlowCyanPath) == null)
            {
                BuildFont();
            }

            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            _fontShadow = AssetDatabase.LoadAssetAtPath<Material>(FontShadowPath);
            _glowCyan = AssetDatabase.LoadAssetAtPath<Material>(FontGlowCyanPath);
            _glowPink = AssetDatabase.LoadAssetAtPath<Material>(FontGlowPinkPath);
            _glowYellow = AssetDatabase.LoadAssetAtPath<Material>(FontGlowYellowPath);
        }

        /// <summary>Builds both scenes: Game, then Boot (first in the build).</summary>
        public static void BuildScene()
        {
            LoadFonts();
            if (_font == null)
            {
                Debug.LogError("Balls99: run CreateAssets first (font missing)");
                return;
            }
            ApplyProjectSettings();

            // new scene first: opening a scene unloads unreferenced assets, which would null the prefab handles below
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var mats = BuildMaterials();
            _config = BuildConfig(mats);
            var prefabs = BuildWorldPrefabs(mats);
            var shopItem = BuildShopItemPrefab();

            BuildWorld(mats, prefabs, out var game, out var fx);
            BuildUI(game, fx, shopItem);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildBootScene();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("Balls99: scenes built at " + BootScenePath + " and " + ScenePath);
        }

        // ------------------------------------------------------------------ materials & config

        sealed class Mats
        {
            public Material block, flash, blockGlow, ball, ballGlow, trail, rail, railTop, railGlow, railGlowPink,
                board, background, aimDot, line, lineGlow, ring, star, spark, shard, shockwave, bgParticle, beatRing;
        }

        static Mats BuildMaterials()
        {
            Directory.CreateDirectory(Materials);
            var neonBlock = Shader.Find("Balls99/NeonBlock");
            var unlit = Shader.Find("Balls99/Unlit");
            var mats = new Mats();

            mats.block = Mat("Block", neonBlock, mat =>
            {
                mat.SetColor("_Color", Pink);
                mat.SetFloat("_CapDark", 0.1f);
                mat.SetFloat("_Intensity", 1f);
            });
            mats.flash = Mat("BlockFlash", neonBlock, mat =>
            {
                mat.SetColor("_Color", Color.white);
                mat.SetFloat("_CapDark", 0.8f);
                mat.SetFloat("_Intensity", 1.3f);
            });
            mats.blockGlow = Mat("BlockGlow", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("glow");
                mat.SetColor("_Color", new Color(1f, 1f, 1f, 0.5f));
            });
            mats.ball = Mat("Ball", Shader.Find("Balls99/NeonBall"), mat => mat.SetColor("_Color", Color.white));
            mats.ballGlow = Mat("BallGlow", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("glow");
                mat.SetColor("_Color", new Color(1f, 1f, 1f, 0.45f));
            });
            mats.trail = Mat("BallTrail", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("streak");
                mat.SetColor("_Color", new Color(1f, 1f, 1f, 0.7f));
            });
            mats.rail = Mat("Rail", unlit, mat =>
            {
                Opaque(mat);
                mat.SetColor("_Color", Cyan);
            });
            mats.railTop = Mat("RailTop", unlit, mat =>
            {
                Opaque(mat);
                mat.SetColor("_Color", Pink);
            });
            mats.railGlow = Mat("RailGlow", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("glowline");
                mat.SetColor("_Color", new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f));
            });
            mats.railGlowPink = Mat("RailGlowPink", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("glowline");
                mat.SetColor("_Color", new Color(Pink.r, Pink.g, Pink.b, 0.5f));
            });
            mats.board = Mat("Board", Shader.Find("Balls99/Board"), mat =>
            {
                var rules = new Balls99.Core.BoardRules();
                mat.SetVector("_GridOrigin", new Vector4(-rules.HalfWidth, rules.launchGap, 0f, 0f));
                mat.SetFloat("_CellSize", rules.cellSize);
                mat.SetFloat("_GridMinZ", rules.launchGap - 0.02f);
                mat.SetFloat("_DangerZ", rules.launchGap + rules.cellSize);
            });
            mats.background = Mat("Background", Shader.Find("Balls99/Background"), mat =>
            {
                mat.SetColor("_SunTop", new Color(1f, 0.62f, 0.12f));
                mat.SetColor("_SunBottom", new Color(0.95f, 0.08f, 0.5f));
                mat.SetFloat("_SunRadius", 0.1f);
            });
            mats.aimDot = Mat("AimDot", unlit, mat =>
            {
                Additive(mat);
                mat.SetColor("_Color", new Color(0.55f, 1f, 1f, 1f));
            });
            mats.line = Mat("LaunchLine", unlit, mat =>
            {
                Opaque(mat);
                mat.SetColor("_Color", Pink);
            });
            mats.lineGlow = mats.railGlowPink;
            mats.ring = Mat("PickupRing", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("ring_soft");
                mat.SetColor("_Color", new Color(Cyan.r, Cyan.g, Cyan.b, 0.9f));
            });
            mats.star = Mat("StarPickup", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("star");
                mat.SetColor("_Color", Yellow);
            });
            mats.spark = Mat("Spark", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("spark");
                mat.SetColor("_Color", Color.white);
            });
            mats.shard = Mat("Shard", unlit, mat =>
            {
                Opaque(mat);
                mat.SetColor("_Color", Color.white);
            });
            mats.beatRing = Mat("BeatRing", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("ring_soft");
                mat.SetColor("_Color", new Color(1f, 0.85f, 0.35f, 0.85f));
            });
            mats.shockwave = Mat("Shockwave", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("ring_soft");
                mat.SetColor("_Color", Color.white);
            });
            mats.bgParticle = Mat("BackgroundParticle", unlit, mat =>
            {
                Additive(mat);
                mat.mainTexture = Tex("spark");
                mat.SetColor("_Color", new Color(1f, 0.7f, 1f, 0.6f));
            });
            AssetDatabase.SaveAssets();
            return mats;
        }

        static void Additive(Material mat)
        {
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.renderQueue = 3000;
        }

        static void Opaque(Material mat)
        {
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_Cull", 2f);
            mat.renderQueue = 2000;
        }

        static void Alpha(Material mat)
        {
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;
        }

        static Material Mat(string name, Shader shader, System.Action<Material> setup)
        {
            string path = $"{Materials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.enableInstancing = true;
            setup?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameConfig BuildConfig(Mats materials)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }
            cfg.ballMesh = BuiltinMesh(PrimitiveType.Sphere);
            cfg.quadMesh = BuiltinMesh(PrimitiveType.Quad);
            cfg.ballMaterial = materials.ball;
            cfg.shadowMaterial = materials.ballGlow;
            cfg.aimDotMaterial = materials.aimDot;
            cfg.trailMaterial = materials.trail;
            cfg.beatRingMaterial = materials.beatRing;
            cfg.blockPalette = new[]
            {
                new Color(1f, 0.2f, 0.45f), new Color(1f, 0.5f, 0.12f), new Color(1f, 0.9f, 0.15f), new Color(0.45f, 1f, 0.25f),
                new Color(0.1f, 0.95f, 1f), new Color(0.3f, 0.5f, 1f), new Color(0.68f, 0.32f, 1f), new Color(1f, 0.25f, 0.95f),
            };
            cfg.skins = new[]
            {
                Skin("white", Color.white, 0),
                Skin("cyan", Cyan, 15),
                Skin("pink", Pink, 25),
                Skin("lime", Lime, 35),
                Skin("sun", Yellow, 45),
                Skin("violet", Violet, 60),
                Skin("ember", new Color(1f, 0.45f, 0.1f), 75),
                Skin("laser", new Color(1f, 0.15f, 0.25f), 90),
                Skin("ocean", new Color(0.25f, 0.45f, 1f), 110),
                Skin("mint", Green, 130),
                Skin("gold", new Color(1f, 0.75f, 0.25f), 160),
                Skin("ultra", new Color(0.85f, 0.4f, 1f), 200),
            };
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        static BallSkin Skin(string id, Color skinColor, int price) => new BallSkin { id = id, color = skinColor, price = price };

        static Mesh BuiltinMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFactory.Dir}/{name}.png");

        const string LogoPath = "Assets/Balls99/Art/Branding/neon_drop_logo.png";

        /// <summary>Full-colour brand art used on the canvas (kept out of the tintable UI atlas).</summary>
        static Sprite LogoSprite()
        {
            var importer = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        }

        /// <summary>
        /// The source texture for world materials. Never use sprite.texture here: once a sprite is packed into the UI
        /// atlas it returns the whole atlas page.
        /// </summary>
        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpriteFactory.Dir}/{name}.png");

        // ------------------------------------------------------------------ helpers shared by world + UI

        static void Wire(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var serializedProperty = so.FindProperty(field);
            if (serializedProperty == null)
            {
                Debug.LogError($"Balls99: {target.GetType().Name}.{field} not found");
                return;
            }
            switch (value)
            {
                case Object objectValue:
                    serializedProperty.objectReferenceValue = objectValue;
                    break;
                case null:
                    serializedProperty.objectReferenceValue = null;
                    break;
                case float numberValue:
                    serializedProperty.floatValue = numberValue;
                    break;
                case int index:
                    if (serializedProperty.propertyType == SerializedPropertyType.Enum)
                    {
                        serializedProperty.enumValueIndex = index;
                    }
                    else
                    {
                        serializedProperty.intValue = index;
                    }

                    break;
                case bool flagValue:
                    serializedProperty.boolValue = flagValue;
                    break;
                case Color color:
                    serializedProperty.colorValue = color;
                    break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = mat;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        static TextMeshPro WorldText(string name, Transform parent, string text, float size, Vector3 pos, Vector3 euler, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            var textMeshPro = go.GetComponent<TextMeshPro>();
            textMeshPro.font = _font;
            textMeshPro.fontSharedMaterial = _fontShadow;
            textMeshPro.text = text;
            textMeshPro.fontSize = size;
            textMeshPro.alignment = align;
            textMeshPro.color = Color.white;
            textMeshPro.textWrappingMode = TextWrappingModes.NoWrap;
            textMeshPro.rectTransform.sizeDelta = new Vector2(2f, 1f);
            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return textMeshPro;
        }
    }
}
