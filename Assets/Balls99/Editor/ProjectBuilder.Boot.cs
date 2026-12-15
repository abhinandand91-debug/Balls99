using Balls99.Boot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Balls99.EditorTools
{
    /// <summary>Boot scene: synthwave backdrop + neon loader that streams in the Game scene.</summary>
    public static partial class ProjectBuilder
    {
        static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadFonts(); // opening a scene can unload the cached font handles

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0f, 0.06f);
            cam.allowHDR = false;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            AddVolume();

            var background = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Background.mat");
            var bg = new GameObject("Background", typeof(MeshFilter), typeof(MeshRenderer), typeof(Balls99.Runtime.BackgroundView));
            bg.GetComponent<MeshRenderer>().sharedMaterial = background;
            var particles = new Mats { bgParticle = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/BackgroundParticle.mat") };
            BuildBackgroundParticles(particles);
            var bgParticles = GameObject.Find("Background Particles").transform;
            bgParticles.position = new Vector3(0f, 0f, 6f); // in front of this camera instead of under a board
            var shape = bgParticles.GetComponent<ParticleSystem>().shape;
            shape.scale = new Vector3(14f, 24f, 0.2f);

            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            var root = canvasGo.transform;

            // logo
            // logo drops in with a bounce; the halo behind it pops in once it lands
            var logo = Rect("Logo", root, new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(1000f, 500f));
            var titleRoot = Rect("Halo", logo, Center, new Vector2(0f, -20f), new Vector2(760f, 520f));
            var titleGroup = titleRoot.gameObject.AddComponent<CanvasGroup>();
            Glow(titleRoot, Pink, Center, Vector2.zero, new Vector2(760f, 520f), 0.3f);
            Glow(titleRoot, Cyan, Center, new Vector2(0f, 120f), new Vector2(360f, 360f), 0.25f);
            var ringA = Rect("Logo Image", logo, Center, Vector2.zero, new Vector2(1000f, 500f));
            var logoImg = Img("Neon Drop", ringA, LogoSprite(), Color.white);
            logoImg.preserveAspect = true;
            Stretch(logoImg.rectTransform);

            // progress bar
            var bar = Rect("Loader", root, new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(660f, 44f));
            var barGlow = Slice(Img("Glow", bar, Sprite("pill_glow"), new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f)), 120f);
            Place(barGlow.rectTransform, Center, Vector2.zero, new Vector2(760f, 120f));
            var track = Slice(Img("Track", bar, Sprite("pill"), Ink), 44f);
            Stretch(track.rectTransform);
            var fillRt = Rect("Fill", bar, Vector2.zero, Vector2.zero, Vector2.zero);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.001f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = new Vector2(6f, 6f);
            fillRt.offsetMax = new Vector2(-6f, -6f);
            var fill = Slice(Img("Fill Image", fillRt, Sprite("pill"), Pink), 32f);
            Stretch(fill.rectTransform);
            var outline = Slice(Img("Outline", bar, Sprite("pill_outline"), Cyan), 44f);
            Stretch(outline.rectTransform);

            // hopping ball above the bar with a fading trail
            var runnerTrack = Rect("Runner Track", bar, Center, new Vector2(0f, 52f), new Vector2(660f, 10f));
            var trail = new Image[8];
            for (int index = trail.Length - 1; index >= 0; index--)
            {
                trail[index] = Img("Trail " + index, runnerTrack, Sprite("circle"), new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f));
                Place(trail[index].rectTransform, Center, Vector2.zero, new Vector2(30f, 30f));
            }
            var runner = Rect("Runner", runnerTrack, Center, Vector2.zero, new Vector2(46f, 46f));
            var runnerGlow = Img("Glow", runner, Sprite("glow"), new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f));
            Place(runnerGlow.rectTransform, Center, Vector2.zero, new Vector2(130f, 130f));
            var runnerBall = Img("Ball", runner, Sprite("ball"), Color.white);
            Stretch(runnerBall.rectTransform);

            var percent = Text("Percent", bar, "0%", 64f, Yellow, Center, new Vector2(0f, -78f), new Vector2(300f, 90f), _glowYellow);
            var tip = Text("Tip", root, "", 38f, new Color(0.8f, 0.95f, 1f), new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(1000f, 80f));
            tip.textWrappingMode = TMPro.TextWrappingModes.Normal;

            var fader = Img("Fader", root, null, new Color(0f, 0f, 0f, 0f));
            Stretch(fader.rectTransform);

            var view = canvasGo.AddComponent<LoaderView>();
            Wire(view, "ringA", ringA);
            Wire(view, "ringB", (Object)null);
            Wire(view, "title", titleRoot);
            Wire(view, "titleGroup", titleGroup);
            Wire(view, "barArea", runnerTrack);
            Wire(view, "fill", fillRt);
            Wire(view, "runner", runner);
            var so = new SerializedObject(view);
            var trailProp = so.FindProperty("trail");
            trailProp.arraySize = trail.Length;
            for (int trailIndex = 0; trailIndex < trail.Length; trailIndex++)
            {
                trailProp.GetArrayElementAtIndex(trailIndex).objectReferenceValue = trail[trailIndex];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            Wire(view, "percent", percent);
            Wire(view, "tip", tip);
            Wire(view, "fader", fader);

            var loader = new GameObject("Boot").AddComponent<BootLoader>();
            Wire(loader, "view", view);

            EditorSceneManager.SaveScene(scene, BootScenePath);
        }
    }
}
