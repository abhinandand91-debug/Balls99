using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Balls99 ▸ Build WebGL (itch.io). A portrait 540x960 browser build that itch.io can host as "play in browser":
    /// Gzip with decompression fallback (itch.io doesn't send Content-Encoding headers), size-optimised IL2CPP.
    /// Output: Builds/WebGL/NeonDrop (zip the folder contents and upload as an HTML game).
    /// </summary>
    public static class WebBuild
    {
        const string OutDir = "Builds/WebGL/NeonDrop";

        [MenuItem("Balls99/Build WebGL (itch.io)")]
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            ProjectBuilder.ApplyProjectSettings();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            EditorUserBuildSettings.development = false;

            if (Directory.Exists(OutDir))
            {
                Directory.Delete(OutDir, true);
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            });
            var buildSummary = report.summary;
            Debug.Log($"Balls99 webgl build: {buildSummary.result} -> {OutDir} ({buildSummary.totalTime.TotalMinutes:0.0} min, {buildSummary.totalErrors} errors)");
            if (buildSummary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
