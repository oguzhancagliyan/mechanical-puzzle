using System.Runtime.InteropServices;
using UnityEngine;

// Native tactile haptics wrapper for Moonclasp.
// Uses iOS Taptic Engine (UIFeedbackGenerator) via MoonHaptics.mm on iOS,
// Android VibrationEffect.createOneShot (API 26+) via AndroidJavaClass on Android,
// and safe no-op fallback on WebGL/Editor. Persists preference under moon.cfg.haptics.
public static class MoonHaptics
{
    const string PrefKey = "moon.cfg.haptics";
    static bool initialized;
    static bool enabled = true;
    static float lastTriggerAt = -10f;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void MoonHaptics_Prepare();
    [DllImport("__Internal")] static extern void MoonHaptics_Trigger(int kind, float intensity);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject androidVibrator;
    static AndroidJavaClass androidVibrationEffect;
    static int androidSdkInt;
    static bool androidInitTried;

    static void EnsureAndroidVibrator()
    {
        if (androidInitTried) return;
        androidInitTried = true;
        try
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                androidSdkInt = version.GetStatic<int>("SDK_INT");
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                androidVibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            if (androidSdkInt >= 26)
                androidVibrationEffect = new AndroidJavaClass("android.os.VibrationEffect");
        }
        catch { androidVibrator = null; }
    }

    static void TriggerAndroid(int kind, float intensity)
    {
        EnsureAndroidVibrator();
        if (androidVibrator == null) return;
        long ms = kind == 4 ? 32 : kind == 3 ? 24 : kind == 2 ? 14 : 9;
        int amp = Mathf.Clamp(Mathf.RoundToInt(intensity * 210f), 30, 255);
        try
        {
            if (androidSdkInt >= 26 && androidVibrationEffect != null)
            {
                using (var effect = androidVibrationEffect.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                    androidVibrator.Call("vibrate", effect);
            }
            else
            {
                androidVibrator.Call("vibrate", ms);
            }
        }
        catch { }
    }
#endif

    public static bool Enabled
    {
        get { EnsureInit(); return enabled; }
        set
        {
            EnsureInit();
            enabled = value;
            PlayerPrefs.SetInt(PrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) Selection();
        }
    }

    static void EnsureInit()
    {
        if (initialized) return;
        initialized = true;
        enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
#if UNITY_IOS && !UNITY_EDITOR
        if (enabled) MoonHaptics_Prepare();
#elif UNITY_ANDROID && !UNITY_EDITOR
        if (enabled) EnsureAndroidVibrator();
#endif
    }

    static void Fire(int kind, float intensity, float minCooldown = 0.035f)
    {
        EnsureInit();
        if (!enabled) return;
        float now = Time.unscaledTime;
        if (now - lastTriggerAt < minCooldown) return;
        lastTriggerAt = now;
#if UNITY_IOS && !UNITY_EDITOR
        MoonHaptics_Trigger(kind, intensity);
#elif UNITY_ANDROID && !UNITY_EDITOR
        TriggerAndroid(kind, intensity);
#endif
    }

    public static void Prepare()
    {
        EnsureInit();
#if UNITY_IOS && !UNITY_EDITOR
        if (enabled) MoonHaptics_Prepare();
#endif
    }

    public static void Selection() => Fire(0, 0.55f, 0.04f);
    public static void Pick() => Fire(1, 0.55f, 0.04f);
    public static void Detent(float intensity = 0.65f) => Fire(2, intensity, 0.035f);
    public static void Blocked() => Fire(3, 0.50f, 0.08f);
    public static void Release() => Fire(2, 0.85f, 0.04f);
    public static void Success() => Fire(4, 1.0f, 0.01f);
    public static void Warning() => Fire(5, 0.85f, 0.05f);
}
