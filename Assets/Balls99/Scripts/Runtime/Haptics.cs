using UnityEngine;

namespace Balls99.Runtime
{
    /// <summary>Short vibration pulses. Android uses VibrationEffect (API 26+) through cached JNI objects; elsewhere it is a no-op.</summary>
    public sealed class Haptics
    {
        public bool Enabled { get; set; } = true;

        const float MinInterval = 0.06f;
        float _last = -1f;

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject _vibrator;
        AndroidJavaClass _effect;
        int _sdk;

        public Haptics()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                _sdk = version.GetStatic<int>("SDK_INT");
                if (_sdk >= 26)
                {
                    _effect = new AndroidJavaClass("android.os.VibrationEffect");
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("Haptics unavailable: " + exception.Message);
                _vibrator = null;
            }
        }

        void Vibrate(long ms, int amplitude)
        {
            if (_vibrator == null)
            {
                return;
            }

            if (_effect != null)
            {
                using var fx = _effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                _vibrator.Call("vibrate", fx);
            }
            else
            {
                _vibrator.Call("vibrate", ms);
            }
        }
#else
        void Vibrate(long ms, int amplitude)
        { }
#endif

        public void Light() => Pulse(12, 60);
        public void Medium() => Pulse(25, 140);
        public void Heavy() => Pulse(60, 255);

        void Pulse(long ms, int amplitude)
        {
            if (!Enabled)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - _last < MinInterval)
            {
                return;
            }

            _last = now;
            Vibrate(ms, amplitude);
        }
    }
}
