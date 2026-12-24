using System;
using UnityEngine;

// Remote-Config-ready live economy & A/B tuning layer for Geçme · Ay Kapısı.
// All defaults match our validated 100-level production calibration.
// When Firebase Remote Config or Unity Remote Config is connected, call
// MoonConfig.ApplyRemoteJson(json) to override parameters without shipping a build.
[Serializable]
public sealed class MoonConfigData
{
    public string variant = "default_v1";
    public bool economyEnabled = true;          // A/B flag: test Zen-first vs. F2P Lives/Moves
    public int safeOnboardingLevels = 5;        // L01..L05 free onboarding
    public int maxLives = 5;
    public int lifeRegenSeconds = 20 * 60;
    public int maxAdsPerAttempt = 3;
    public int adBonusMoves = 5;
    public float moveBudgetMultiplier = 1.8f;
    public int moveBudgetFlatOffset = 2;
    public int moveBudgetMin = 10;
    public int streakBonusCap = 3;
    public int dustForMoves = 30;
    public int dustForLives = 60;
    public int dustFirstWin = 10;
    public int dustGoldSeal = 15;
    public int dustSeriesChest = 60;
    public int dustWeeklyWin = 25;
    public int hintEasyCount = 3;               // Free hints per attempt when opt <= 7
    public int hintMediumCount = 4;             // Free hints per attempt when opt 8..10
    public int hintHardCount = 5;               // Free hints per attempt when opt >= 11 or Master
    public int hintRefillCount = 2;             // Hints granted by Ad or Moon Dust
    public int dustForHints = 15;               // Soft-currency cost for +2 hints
}

public static class MoonConfig
{
    const string PrefKey = "moon.cfg.remote_json";
    static MoonConfigData current;

    public static MoonConfigData Current
    {
        get
        {
            if (current == null) Load();
            return current;
        }
    }

    public static void Load()
    {
        current = new MoonConfigData();
        string cached = PlayerPrefs.GetString(PrefKey, "");
        if (!string.IsNullOrEmpty(cached))
        {
            try
            {
                JsonUtility.FromJsonOverwrite(cached, current);
                Clamp();
            }
            catch
            {
                current = new MoonConfigData();
            }
        }
    }

    public static bool ApplyRemoteJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return false;
        try
        {
            var next = new MoonConfigData();
            JsonUtility.FromJsonOverwrite(json, next);
            current = next;
            Clamp();
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(current));
            PlayerPrefs.Save();
            return true;
        }
        catch
        {
            return false;
        }
    }

    static void Clamp()
    {
        current.safeOnboardingLevels = Mathf.Clamp(current.safeOnboardingLevels, 0, 100);
        current.maxLives = Mathf.Clamp(current.maxLives, 1, 20);
        current.lifeRegenSeconds = Mathf.Clamp(current.lifeRegenSeconds, 60, 7200);
        current.maxAdsPerAttempt = Mathf.Clamp(current.maxAdsPerAttempt, 0, 10);
        current.adBonusMoves = Mathf.Clamp(current.adBonusMoves, 1, 20);
        current.moveBudgetMultiplier = Mathf.Clamp(current.moveBudgetMultiplier, 1.1f, 4.0f);
        current.moveBudgetFlatOffset = Mathf.Clamp(current.moveBudgetFlatOffset, 0, 20);
        current.moveBudgetMin = Mathf.Clamp(current.moveBudgetMin, 5, 40);
        current.streakBonusCap = Mathf.Clamp(current.streakBonusCap, 0, 10);
        current.hintEasyCount = Mathf.Clamp(current.hintEasyCount, 1, 10);
        current.hintMediumCount = Mathf.Clamp(current.hintMediumCount, 1, 12);
        current.hintHardCount = Mathf.Clamp(current.hintHardCount, 1, 15);
        current.hintRefillCount = Mathf.Clamp(current.hintRefillCount, 1, 10);
        current.dustForHints = Mathf.Clamp(current.dustForHints, 5, 100);
    }
}
