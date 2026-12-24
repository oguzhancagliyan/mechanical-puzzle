using System;
using System.Runtime.InteropServices;
using UnityEngine;

// Production-ready Ads, IAP & iOS ATT abstraction for Moonclasp.
// Keeps core gameplay decoupled from AdMob / StoreKit / Google Play Billing SDKs so
// plugging in live credentials or switching mediation takes one adapter implementation.
public interface IMoonAdProvider
{
    string ProviderName { get; }
    bool IsRewardedReady { get; }
    void Initialize(string appId, string rewardedUnitId);
    void ShowRewarded(string placement, Action onRewarded, Action<string> onFailed);
}

public interface IMoonIapProvider
{
    string ProviderName { get; }
    void Purchase(string productId, Action onSuccess, Action<string> onFailed);
    void RestorePurchases(Action<bool> onComplete);
}

public static class MoonSkus
{
    public const string MasterPack = "app.moonclasp.master_pack";
    public const string DustSmall = "app.moonclasp.dust_150";
    public const string DustLarge = "app.moonclasp.dust_500";

    // Official Google AdMob test IDs — replace via MoonConfig or build config when live.
    public const string DefaultIosAppId = "ca-app-pub-3940256099942544~1458002511";
    public const string DefaultIosRewardedId = "ca-app-pub-3940256099942544/1712485313";
    public const string DefaultAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
    public const string DefaultAndroidRewardedId = "ca-app-pub-3940256099942544/5224354917";
}

public static class MoonMonetization
{
    static IMoonAdProvider adProvider;
    static IMoonIapProvider iapProvider;
    static bool attRequested;
    static Action<int> pendingAttCallback;

#if UNITY_IOS && !UNITY_EDITOR
    delegate void NativeAttDelegate(int status);
    [DllImport("__Internal")] static extern int MoonATT_GetStatus();
    [DllImport("__Internal")] static extern void MoonATT_Request(NativeAttDelegate callback);

    [AOT.MonoPInvokeCallback(typeof(NativeAttDelegate))]
    static void OnNativeAttComplete(int status)
    {
        MoonTelemetry.Simple("att_status", 0, "", status.ToString());
        var cb = pendingAttCallback;
        pendingAttCallback = null;
        cb?.Invoke(status);
    }
#endif

    public static IMoonAdProvider Ads => adProvider;
    public static IMoonIapProvider Iap => iapProvider;
    public static bool HasLiveAdSdk => adProvider != null;
    public static bool HasLiveIapSdk => iapProvider != null;

    public static void RegisterProviders(IMoonAdProvider ads, IMoonIapProvider iap)
    {
        adProvider = ads;
        iapProvider = iap;
        if (adProvider != null)
        {
#if UNITY_ANDROID
            adProvider.Initialize(MoonSkus.DefaultAndroidAppId, MoonSkus.DefaultAndroidRewardedId);
#else
            adProvider.Initialize(MoonSkus.DefaultIosAppId, MoonSkus.DefaultIosRewardedId);
#endif
        }
    }

    public static int GetAttStatus()
    {
#if UNITY_IOS && !UNITY_EDITOR
        return MoonATT_GetStatus();
#else
        return 3;
#endif
    }

    public static void RequestAttIfNeeded(Action<int> onComplete = null)
    {
        if (attRequested)
        {
            onComplete?.Invoke(GetAttStatus());
            return;
        }
        attRequested = true;
#if UNITY_IOS && !UNITY_EDITOR
        pendingAttCallback = onComplete;
        MoonATT_Request(OnNativeAttComplete);
#else
        onComplete?.Invoke(3);
#endif
    }
}
