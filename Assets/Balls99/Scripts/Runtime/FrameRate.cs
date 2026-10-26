using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>Runs at the display's refresh rate (60-120 Hz) so 90/120 Hz phones get the smoother picture.</summary>
    public static class FrameRate
    {
        public static void Apply()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // the browser drives frames with requestAnimationFrame; -1 follows it exactly
            Application.targetFrameRate = -1;
            return;
#endif
            QualitySettings.vSyncCount = 0;
            double hz = Screen.currentResolution.refreshRateRatio.value;
            Application.targetFrameRate = Mathf.Clamp(Mathf.RoundToInt((float)hz), 60, 120);
        }
    }
}
