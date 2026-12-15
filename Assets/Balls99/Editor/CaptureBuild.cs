using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Balls99.EditorTools
{
    /// <summary>Builds a macOS player with the BALLS_CAPTURE define for automated screenshots (run it with -shots &lt;dir&gt;).</summary>
    public static class CaptureBuild
    {
        public static void BuildMac()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Balls99/Scenes/Boot.unity", "Assets/Balls99/Scenes/Game.unity" },
                locationPathName = "Builds/Capture/Balls99.app",
                target = BuildTarget.StandaloneOSX,
                extraScriptingDefines = new[] { "BALLS_CAPTURE" },
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Balls99 capture build: " + report.summary.result);
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
