using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>
    /// Balls99 ▸ Build Android APK / AAB. Builds every enabled scene (Boot first) with the player settings applied by
    /// <see cref="ProjectBuilder"/> (IL2CPP, ARM64, portrait). Unsigned builds use Unity's debug keystore, which is fine
    /// for installing on your own device; set a release keystore in Player Settings before uploading to Google Play.
    /// From the command line:
    /// <code>Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Balls99.EditorTools.AndroidBuild.BuildApk</code>
    /// </summary>
    public static class AndroidBuild
    {
        const string OutDir = "Builds/Android";

        [MenuItem("Balls99/Build Android APK")]
        public static void BuildApk() => Build(false);

        [MenuItem("Balls99/Build Android App Bundle (AAB)")]
        public static void BuildAab() => Build(true);

        static void Build(bool appBundle)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            // re-apply name, package id, icons and render settings so a build never ships stale player settings
            ProjectBuilder.ApplyProjectSettings();
            EditorUserBuildSettings.buildAppBundle = appBundle;
            Directory.CreateDirectory(OutDir);
            string file = $"{OutDir}/{PlayerSettings.productName.Replace(" ", "")}-{PlayerSettings.bundleVersion}.{(appBundle ? "aab" : "apk")}";

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = file,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"Balls99 android build: {summary.result} -> {file} ({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalMinutes:0.0} min, {summary.totalErrors} errors)");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
            if (summary.result == BuildResult.Succeeded && !Application.isBatchMode) EditorUtility.RevealInFinder(file);
        }
    }
}
