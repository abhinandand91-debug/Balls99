using Balls99.Core;
using Balls99.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Balls99.EditorTools
{
    public static partial class ProjectBuilder
    {
        const string VolumePath = Root + "/Settings/NeonVolume.asset";

        sealed class WorldPrefabs
        {
            public BlockView block;
            public PickupView ballPickup, starPickup;
            public TextMeshPro floatingText;
        }

        static WorldPrefabs BuildWorldPrefabs(Mats mats)
        {
            System.IO.Directory.CreateDirectory(Prefabs);
            AssetDatabase.DeleteAsset($"{Prefabs}/Block.prefab"); // replaced by the label-only BlockLabel prefab
            var rules = _config.board;
            var result = new WorldPrefabs();
            var flat = new Vector3(90f, 0f, 0f);
            var faceCamera = new Vector3(90f, 0f, 0f); // CameraFacing re-aims these at runtime for either view

            // block label: the puck + glow are drawn instanced by BoardView, only the number is a pooled object
            {
                float blockDiameter = rules.blockRadius * 2f;
                var root = new GameObject("BlockLabel");
                var label = WorldText("Label", root.transform, "1", 4.4f, new Vector3(0f, 0.285f, 0f), flat);
                label.fontSharedMaterial = _fontShadow;
                label.rectTransform.sizeDelta = new Vector2(blockDiameter * 0.95f, blockDiameter * 0.7f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 2f;
                label.fontSizeMax = 5.2f;
                var view = root.AddComponent<BlockView>();
                Wire(view, "label", label);
                result.block = Save<BlockView>(root, "BlockLabel");
            }

            // +1 ball pickup: energy ball inside a pulsing cyan ring
            {
                var root = new GameObject("BallPickup");
                var glow = Primitive(PrimitiveType.Quad, "Glow", root.transform, mats.ballGlow);
                glow.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                glow.transform.localEulerAngles = flat;
                glow.transform.localScale = Vector3.one * 0.6f;
                var ring = Primitive(PrimitiveType.Quad, "Ring", root.transform, mats.ring);
                ring.transform.localPosition = new Vector3(0f, 0.008f, 0f);
                ring.transform.localEulerAngles = flat;
                ring.transform.localScale = Vector3.one * rules.pickupRadius * 3.2f;
                var ball = Primitive(PrimitiveType.Sphere, "Ball", root.transform, mats.ball);
                ball.transform.localPosition = new Vector3(0f, rules.ballRadius * 1.1f, 0f);
                ball.transform.localScale = Vector3.one * rules.ballRadius * 2.2f;
                var plus = WorldText("Plus", root.transform, "+1", 2.2f, new Vector3(0.26f, 0.3f, 0.12f), faceCamera);
                plus.fontSharedMaterial = _glowCyan;
                plus.gameObject.AddComponent<CameraFacing>();
                var view = root.AddComponent<PickupView>();
                Wire(view, "kind", (int)CellKind.BallPickup);
                Wire(view, "pulse", ring.transform);
                result.ballPickup = Save<PickupView>(root, "BallPickup");
            }

            // star pickup: spinning glowing star
            {
                var root = new GameObject("StarPickup");
                var glow = Primitive(PrimitiveType.Quad, "Glow", root.transform, mats.blockGlow);
                glow.transform.localPosition = new Vector3(0f, 0.004f, 0f);
                glow.transform.localEulerAngles = flat;
                glow.transform.localScale = Vector3.one * 0.7f;
                var pivot = new GameObject("Spin").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = new Vector3(0f, 0.3f, 0f);
                var star = Primitive(PrimitiveType.Quad, "Star", pivot, mats.star);
                star.transform.localEulerAngles = Vector3.zero; // the Spin pivot billboards towards the camera
                star.transform.localScale = Vector3.one * 0.5f;
                var view = root.AddComponent<PickupView>();
                Wire(view, "kind", (int)CellKind.Star);
                Wire(view, "spin", pivot);
                result.starPickup = Save<PickupView>(root, "StarPickup");
            }

            {
                var text = WorldText("FloatingText", null, "+1", 3.4f, Vector3.zero, faceCamera);
                text.fontSharedMaterial = _glowPink;
                result.floatingText = Save<TextMeshPro>(text.gameObject, "FloatingText");
            }
            return result;
        }

        static T Save<T>(GameObject root, string name) where T : Component
        {
            string path = $"{Prefabs}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            // reload from disk: the object returned by SaveAsPrefabAsset can serialise as a null reference
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<T>();
        }

        static void BuildWorld(Mats mats, WorldPrefabs worldPrefabs, out GameController game, out FxService fx)
        {
            var rules = _config.board;
            float hw = rules.HalfWidth;
            const float near = -7f; // board runs off the bottom of the screen
            float far = rules.TopZ;
            float length = far - near;
            float midZ = (far + near) * 0.5f;

            // camera + post (bloom does the neon glow)
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0f, 0.06f);
            cam.allowHDR = false;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
            var rig = camGo.AddComponent<CameraRig>();
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 25f, 5f), Quaternion.Euler(90f, 0f, 0f));
            BuildVolume();

            var bg = new GameObject("Background", typeof(MeshFilter), typeof(MeshRenderer), typeof(BackgroundView));
            bg.GetComponent<MeshRenderer>().sharedMaterial = mats.background;
            BuildBackgroundParticles(mats);

            // play field: dark glass, neon tube rails with light spill on the glass
            var world = new GameObject("World");
            var board = Primitive(PrimitiveType.Quad, "Board", world.transform, mats.board);
            board.transform.localPosition = new Vector3(0f, 0f, midZ);
            board.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            board.transform.localScale = new Vector3(hw * 2f, length, 1f);

            const float tube = 0.1f;
            Box("Rail L", world.transform, mats.rail, new Vector3(-hw - tube * 0.5f, tube * 0.5f, midZ), new Vector3(tube, tube, length));
            Box("Rail R", world.transform, mats.rail, new Vector3(hw + tube * 0.5f, tube * 0.5f, midZ), new Vector3(tube, tube, length));
            Box("Rail Top", world.transform, mats.railTop, new Vector3(0f, tube * 0.5f, far + tube * 0.5f), new Vector3(hw * 2f + tube * 2f, tube, tube));
            FlatGlow("Glow L", world.transform, mats.railGlow, new Vector3(-hw, 0.003f, midZ), 0f, new Vector2(1.1f, length));
            FlatGlow("Glow R", world.transform, mats.railGlow, new Vector3(hw, 0.003f, midZ), 0f, new Vector2(1.1f, length));
            FlatGlow("Glow Top", world.transform, mats.railGlowPink, new Vector3(0f, 0.003f, far), 90f, new Vector2(1.1f, hw * 2f + 0.6f));

            float lineZ = rules.LaunchZ - rules.ballRadius - 0.03f;
            var line = Primitive(PrimitiveType.Quad, "Launch Line", world.transform, mats.line);
            line.transform.localPosition = new Vector3(0f, 0.004f, lineZ);
            line.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            line.transform.localScale = new Vector3(hw * 2f, 0.04f, 1f);
            FlatGlow("Launch Glow", world.transform, mats.lineGlow, new Vector3(0f, 0.003f, lineZ), 90f, new Vector2(0.6f, hw * 2f));

            var boardViewGo = new GameObject("Board View");
            boardViewGo.transform.SetParent(world.transform, false);
            var content = new GameObject("Content").transform;
            content.SetParent(boardViewGo.transform, false);
            var boardView = boardViewGo.AddComponent<BoardView>();
            Wire(boardView, "labelPrefab", worldPrefabs.block);
            Wire(boardView, "puckMesh", MeshFactory.BuildPuckAsset());
            Wire(boardView, "ballPickupPrefab", worldPrefabs.ballPickup);
            Wire(boardView, "starPickupPrefab", worldPrefabs.starPickup);
            Wire(boardView, "blockMaterial", mats.block);
            Wire(boardView, "blockGlowMaterial", mats.blockGlow);
            Wire(boardView, "flashMaterial", mats.flash);
            Wire(boardView, "content", content);

            var balls = new GameObject("Balls").AddComponent<BallsView>();
            balls.transform.SetParent(world.transform, false);
            var aim = new GameObject("Aim").AddComponent<AimController>();
            aim.transform.SetParent(world.transform, false);

            var markerGo = new GameObject("Launch Marker");
            markerGo.transform.SetParent(world.transform, false);
            markerGo.transform.localPosition = new Vector3(0f, 0.004f, rules.LaunchZ - 0.62f);
            var dot = Primitive(PrimitiveType.Sphere, "Dot", markerGo.transform, mats.ball);
            dot.transform.localPosition = new Vector3(-0.22f, 0f, 0f);
            dot.transform.localScale = new Vector3(0.2f, 0.02f, 0.2f);
            var count = WorldText("Count", markerGo.transform, "1", 4.2f, new Vector3(0.62f, 0f, 0f), new Vector3(90f, 0f, 0f), TextAlignmentOptions.Left);
            count.fontSharedMaterial = _glowCyan;
            count.rectTransform.sizeDelta = new Vector2(1.4f, 0.6f);
            var marker = markerGo.AddComponent<LaunchMarker>();
            Wire(marker, "label", count);

            // effects
            var fxGo = new GameObject("Fx");
            fx = fxGo.AddComponent<FxService>();
            Wire(fx, "sparks", BuildSparks(mats, fxGo.transform));
            Wire(fx, "shards", BuildShards(mats, fxGo.transform));
            Wire(fx, "rings", BuildRings(mats, fxGo.transform));
            Wire(fx, "floatingTextPrefab", worldPrefabs.floatingText);

            // game
            var gameGo = new GameObject("Game");
            var audio = gameGo.AddComponent<AudioService>();
            game = gameGo.AddComponent<GameController>();
            Wire(game, "config", _config);
            Wire(game, "worldRoot", world);
            Wire(game, "boardView", boardView);
            Wire(game, "ballsView", balls);
            Wire(game, "aim", aim);
            Wire(game, "launchMarker", marker);
            Wire(game, "fx", fx);
            Wire(game, "audioService", audio);
            Wire(game, "cameraRig", rig);
        }

        static void BuildVolume()
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(VolumePath));
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath) != null)
            {
                AssetDatabase.DeleteAsset(VolumePath);
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.68f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.color.Override(new Color(0.08f, 0f, 0.15f));
            vignette.smoothness.Override(0.5f);
            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);

            AddVolume();
        }

        static void AddVolume()
        {
            var go = new GameObject("Post Processing");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        }

        static void FlatGlow(string name, Transform parent, Material mat, Vector3 pos, float yaw, Vector2 size)
        {
            var go = Primitive(PrimitiveType.Quad, name, parent, mat);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(90f, yaw, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        static void Box(string name, Transform parent, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = Primitive(PrimitiveType.Cube, name, parent, mat);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
        }

        static ParticleSystem NewSystem(string name, Transform parent, out ParticleSystem.MainModule main)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            return ps;
        }

        static ParticleSystem BuildSparks(Mats mats, Transform parent)
        {
            var ps = NewSystem("Sparks", parent, out var main);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.maxParticles = 1500;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.05f;
            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(new[] { 0f, 0.6f, 1f }, new[] { 1f, 1f, 0f });
            var particleSystemRenderer = Renderer(ps.gameObject, mats.spark);
            particleSystemRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleSystemRenderer.velocityScale = 0.06f;
            particleSystemRenderer.lengthScale = 1.5f;
            return ps;
        }

        static ParticleSystem BuildShards(Mats mats, Transform parent)
        {
            var ps = NewSystem("Shards", parent, out var main);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 2.2f;
            main.maxParticles = 600;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.25f;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-12f, 12f);
            spin.y = new ParticleSystem.MinMaxCurve(-12f, 12f);
            spin.z = new ParticleSystem.MinMaxCurve(-12f, 12f);
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            var floor = new GameObject("Floor Plane").transform;
            floor.SetParent(ps.transform, false);
            collision.AddPlane(floor);
            collision.bounce = 0.45f;
            collision.dampen = 0.35f;
            collision.radiusScale = 0.5f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var particleSystemRenderer = Renderer(ps.gameObject, mats.shard);
            particleSystemRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            particleSystemRenderer.mesh = BuiltinMesh(PrimitiveType.Cube);
            particleSystemRenderer.alignment = ParticleSystemRenderSpace.World;
            return ps;
        }

        static ParticleSystem BuildRings(Mats mats, Transform parent)
        {
            var ps = NewSystem("Shockwaves", parent, out var main);
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.startSize = 1.4f;
            main.maxParticles = 64;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(new[] { 0f, 1f }, new[] { 1f, 0f });
            var particleSystemRenderer = Renderer(ps.gameObject, mats.shockwave);
            particleSystemRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            return ps;
        }

        static void BuildBackgroundParticles(Mats mats)
        {
            var go = new GameObject("Background Particles");
            go.transform.position = new Vector3(0f, -2.5f, 6f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.4f, 0.9f, 0.6f), new Color(0.4f, 0.9f, 1f, 0.9f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(28f, 0.2f, 44f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(new[] { 0f, 0.2f, 0.8f, 1f }, new[] { 0f, 1f, 1f, 0f });
            Renderer(go, mats.bgParticle);
        }

        static ParticleSystem.MinMaxGradient Fade(float[] times, float[] alphas)
        {
            var gradient = new Gradient();
            var gradientAlphaKeys = new GradientAlphaKey[times.Length];
            for (int timeIndex = 0; timeIndex < times.Length; timeIndex++)
            {
                gradientAlphaKeys[timeIndex] = new GradientAlphaKey(alphas[timeIndex], times[timeIndex]);
            }

            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, gradientAlphaKeys);
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        static ParticleSystemRenderer Renderer(GameObject go, Material mat)
        {
            var particleSystemRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleSystemRenderer.sharedMaterial = mat;
            particleSystemRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleSystemRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleSystemRenderer.receiveShadows = false;
            return particleSystemRenderer;
        }
    }
}
