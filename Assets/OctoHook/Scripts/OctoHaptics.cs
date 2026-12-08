using System.Runtime.InteropServices;
using UnityEngine;

namespace OctoHook
{
    public enum HapticCue { Selection, Grab, Release, Bounce, Success, Failure }

    public static class OctoHaptics
    {
        const string Preference = "OctoHook.haptics";
        static float nextTransientTime;

        public static bool Enabled => PlayerPrefs.GetInt(Preference, 0) != 0;

        public static void SetEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(Preference, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Play(HapticCue cue)
        {
            if (!Enabled || !Application.isMobilePlatform) return;
            float time = Time.unscaledTime;
            bool priority = cue == HapticCue.Success || cue == HapticCue.Failure;
            if (!priority && time < nextTransientTime) return;
            nextTransientTime = time + .055f;

#if UNITY_IOS && !UNITY_EDITOR
            OctoPlayHaptic((int)cue);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null) return;
            int effect = cue switch
            {
                HapticCue.Bounce => 0,
                HapticCue.Success => 16,
                HapticCue.Failure => 17,
                HapticCue.Grab => 3,
                _ => 4
            };
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (effect >= 16 && version.GetStatic<int>("SDK_INT") < 30) effect = 0;
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() => AndroidFeedback(effect)));
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void OctoPlayHaptic(int cue);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        static void AndroidFeedback(int effect)
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var window = activity?.Call<AndroidJavaObject>("getWindow");
            using var view = window?.Call<AndroidJavaObject>("getDecorView");
            view?.Call<bool>("performHapticFeedback", effect);
        }
#endif
    }
}
