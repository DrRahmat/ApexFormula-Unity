using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Low-latency Android tactile haptic pulses for gear shifts, kerb hits,
    /// ERS activation, contacts, and FIA lights-out start.
    /// </summary>
    public static class Haptics
    {
        private static float lastPulseTime;

        public static void Pulse(int milliseconds, int amplitude = 120)
        {
            if (!SaveData.HapticsOn) return;
            if (Time.unscaledTime - lastPulseTime < 0.035f) return;
            lastPulseTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null) return;

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                int sdk = version.GetStatic<int>("SDK_INT");
                if (sdk >= 26)
                {
                    using var effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = effectClass.CallStatic<AndroidJavaObject>(
                        "createOneShot", (long)milliseconds, Mathf.Clamp(amplitude, 1, 255));
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch
            {
                // Safely ignore on devices without vibrator service
            }
#endif
        }
    }
}
