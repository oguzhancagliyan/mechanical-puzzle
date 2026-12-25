using System;
using System.Collections.Generic;
using UnityEngine;

// Economy, 5-Life regen, solver-calibrated Move Budget, Rewarded Ads (max 3 x +5),
// "Ay Izi" best-state recovery, Ay Tozu soft currency, Usta Paketi, and Atolye skins.
// All keys live under "moon.eco.*" so existing "moon.key.*" saves remain 100% untouched.
public sealed partial class MoonGame
{
    const string Eco = "moon.eco.";
    static int MaxLives => MoonConfig.Current.maxLives;
    static int LifeRegenSeconds => MoonConfig.Current.lifeRegenSeconds;
    static int MaxAdsPerAttempt => MoonConfig.Current.maxAdsPerAttempt;
    static int AdBonusMoves => MoonConfig.Current.adBonusMoves;
    static int DustForMoves => MoonConfig.Current.dustForMoves;
    static int DustForLives => MoonConfig.Current.dustForLives;
    static int DustFirstWin => MoonConfig.Current.dustFirstWin;
    static int DustGoldSeal => MoonConfig.Current.dustGoldSeal;
    static int DustSeriesChest => MoonConfig.Current.dustSeriesChest;
    static int DustWeeklyWin => MoonConfig.Current.dustWeeklyWin;
    static int HintRefillCount => MoonConfig.Current.hintRefillCount;
    static int DustForHints => MoonConfig.Current.dustForHints;

    enum ModalKind { None, OutOfMoves, ConfirmRestart, NoLives, AdPlaying, ChestReward, MasterInfo, OutOfHints, Settings, LegalTerms, LegalPrivacy, QaDiagnostics }
    ModalKind modal;
    int versionTapCount;
    float lastVersionTapAt;
    int pendingLevel = -1;
    string modalNotice;
    float modalNoticeUntil;

    // Persistent economy state
    int lives = 5;
    long regenStartTicks;
    int dust = 60;
    bool masterPack;
    int unlockedSkins = 1; // bit 0 = Classic Gold Brass
    int activeSkin;
    int claimedChests;
    int lastWinDust;
    bool lastWinGoldSeal;
    int winStreak;
    bool[] goldSeals;
    int totalGoldSeals;

    // Active attempt state (persisted per level)
    string attemptId = "";
    int attemptInitialBudget;
    int attemptStartOpt;
    int attemptSpentMoves;
    int attemptBonusMoves;
    int attemptAdsUsed;
    bool attemptCommitted;
    int attemptBestDist = int.MaxValue;
    string attemptBestTrail = "";
    int currentSolverDist = -1;
    int attemptHintsLeft = 3;

    // Simulated Rewarded Ad playback (SDK-ready hook: replace with Unity Ads / AdMob callback)
    enum AdAction { None, PlusMoves, AyIzi, PlusOneLife, PlusHints }
    AdAction pendingAd;
    float adStartedAt;
    const float AdSimDuration = 1.6f;

    // Observatory instrument names per 5-level series
    static readonly string[] instruments = {
        "Ay Pusulası", "Yıldız Küresi", "Gece Saati", "Gök Atlası",
        "Küçük Gökküre", "Güneş Kadranı", "Büyük Usturlap", "Ay Projektörü",
        "Sedefli Ay Küresi", "Çift Aktarmalı Saat", "Mekanik Güneş", "Göksel Kemer", "Yan Galeri Saati",
        "Altın Terazi", "Janus Mührü", "Ay Düğümü Küresi",
        "Terazi Kemeri", "Çifte Mühür", "Sedef Düğümü", "Yüzüncü Ay Tacı",
        "Billur Gökküre"
    };

    static readonly string[] skinNames = { "Antik Pirinç", "Sedef Platin", "Obsidyen Bakır", "İznik Çini" };
    static readonly int[] skinPrices = { 0, 120, 160, 200 };
    static readonly Color[] skinKeyTints = {
        new Color(1f, .98f, .92f),
        new Color(.86f, .92f, 1.04f),
        new Color(1.06f, .76f, .58f),
        new Color(.74f, .98f, .96f)
    };

    bool SafeOnboarding => chapter < MoonConfig.Current.safeOnboardingLevels;
    bool EcoActive => MoonConfig.Current.economyEnabled && !SafeOnboarding && !masterPack;
    int StreakBonusMoves => Math.Min(MoonConfig.Current.streakBonusCap, winStreak);
    bool IsMasterLevel(int idx) => idx >= 9 && (idx + 1) % PageSize == 0;
    int MovesRemaining => attemptInitialBudget + attemptBonusMoves - attemptSpentMoves;
    bool CanUseAyIzi => EcoActive && attemptAdsUsed < MaxAdsPerAttempt
        && attemptBestDist > 0 && attemptBestDist <= AdBonusMoves
        && (currentSolverDist < 0 || attemptBestDist < currentSolverDist);

    void SetupEconomy()
    {
        if (!PlayerPrefs.HasKey(Eco + "init"))
        {
            PlayerPrefs.SetInt(Eco + "init", 1);
            PlayerPrefs.SetInt(Eco + "lives", MaxLives);
            PlayerPrefs.SetInt(Eco + "dust", 60);
            PlayerPrefs.SetInt(Eco + "skins", 1);
            PlayerPrefs.Save();
        }
        lives = Mathf.Clamp(PlayerPrefs.GetInt(Eco + "lives", MaxLives), 0, MaxLives);
        long.TryParse(PlayerPrefs.GetString(Eco + "regen", "0"), out regenStartTicks);
        dust = Math.Max(0, PlayerPrefs.GetInt(Eco + "dust", 60));
        masterPack = PlayerPrefs.GetInt(Eco + "master", 0) == 1;
        unlockedSkins = Math.Max(1, PlayerPrefs.GetInt(Eco + "skins", 1));
        activeSkin = Mathf.Clamp(PlayerPrefs.GetInt(Eco + "skin", 0), 0, skinNames.Length - 1);
        claimedChests = PlayerPrefs.GetInt(Eco + "chests", 0);
        winStreak = Math.Max(0, PlayerPrefs.GetInt(Eco + "streak", 0));
        goldSeals = new bool[chapters.Length];
        totalGoldSeals = 0;
        for (int i = 0; i < chapters.Length; i++)
        {
            goldSeals[i] = PlayerPrefs.GetInt(Eco + "gold." + chapters[i].id, 0) == 1;
            if (goldSeals[i]) totalGoldSeals++;
        }
        LoadAttemptState();
        SetupDailyRewards();
        TickLives();
    }

    void SaveEconomy()
    {
        PlayerPrefs.SetInt(Eco + "lives", lives);
        PlayerPrefs.SetString(Eco + "regen", regenStartTicks.ToString());
        PlayerPrefs.SetInt(Eco + "dust", dust);
        PlayerPrefs.SetInt(Eco + "master", masterPack ? 1 : 0);
        PlayerPrefs.SetInt(Eco + "skins", unlockedSkins);
        PlayerPrefs.SetInt(Eco + "skin", activeSkin);
        PlayerPrefs.SetInt(Eco + "chests", claimedChests);
        PlayerPrefs.SetInt(Eco + "streak", winStreak);
        SaveAttemptState();
        PlayerPrefs.Save();
    }

    void SaveAttemptState()
    {
        PlayerPrefs.SetString(Eco + "att.id", attemptId ?? "");
        PlayerPrefs.SetInt(Eco + "att.budget", attemptInitialBudget);
        PlayerPrefs.SetInt(Eco + "att.opt", attemptStartOpt);
        PlayerPrefs.SetInt(Eco + "att.spent", attemptSpentMoves);
        PlayerPrefs.SetInt(Eco + "att.bonus", attemptBonusMoves);
        PlayerPrefs.SetInt(Eco + "att.ads", attemptAdsUsed);
        PlayerPrefs.SetInt(Eco + "att.commit", attemptCommitted ? 1 : 0);
        PlayerPrefs.SetInt(Eco + "att.bdist", attemptBestDist);
        PlayerPrefs.SetString(Eco + "att.btrail", attemptBestTrail ?? "");
        PlayerPrefs.SetInt(Eco + "att.hints", attemptHintsLeft);
    }

    void LoadAttemptState()
    {
        attemptId = PlayerPrefs.GetString(Eco + "att.id", "");
        attemptInitialBudget = PlayerPrefs.GetInt(Eco + "att.budget", 15);
        attemptStartOpt = PlayerPrefs.GetInt(Eco + "att.opt", 8);
        attemptSpentMoves = PlayerPrefs.GetInt(Eco + "att.spent", 0);
        attemptBonusMoves = PlayerPrefs.GetInt(Eco + "att.bonus", 0);
        attemptAdsUsed = PlayerPrefs.GetInt(Eco + "att.ads", 0);
        attemptCommitted = PlayerPrefs.GetInt(Eco + "att.commit", 0) == 1;
        attemptBestDist = PlayerPrefs.GetInt(Eco + "att.bdist", int.MaxValue);
        attemptBestTrail = PlayerPrefs.GetString(Eco + "att.btrail", "");
        attemptHintsLeft = PlayerPrefs.GetInt(Eco + "att.hints", 3);
    }

    void TickLives()
    {
        if (masterPack) { lives = MaxLives; regenStartTicks = 0; return; }
        if (lives >= MaxLives) { regenStartTicks = 0; return; }
        long now = DateTime.UtcNow.Ticks;
        if (regenStartTicks <= 0) { regenStartTicks = now; SaveEconomy(); return; }
        double elapsed = TimeSpan.FromTicks(Math.Max(0, now - regenStartTicks)).TotalSeconds;
        int gained = (int)(elapsed / LifeRegenSeconds);
        if (gained > 0)
        {
            lives = Math.Min(MaxLives, lives + gained);
            regenStartTicks = lives >= MaxLives ? 0 : regenStartTicks + TimeSpan.FromSeconds((long)gained * LifeRegenSeconds).Ticks;
            SaveEconomy();
        }
    }

    string LifeTimerText()
    {
        if (masterPack) return "∞";
        if (lives >= MaxLives) return MoonLoc.T("Dolu", "Full");
        long now = DateTime.UtcNow.Ticks;
        double elapsed = regenStartTicks > 0 ? TimeSpan.FromTicks(Math.Max(0, now - regenStartTicks)).TotalSeconds : 0;
        int rem = Mathf.Clamp(LifeRegenSeconds - (int)elapsed, 0, LifeRegenSeconds);
        return (rem / 60).ToString("00") + ":" + (rem % 60).ToString("00");
    }

    void ConsumeLife()
    {
        if (winStreak > 0) MoonTelemetry.Simple("streak_lost", chapter, level != null ? level.id : "", winStreak.ToString());
        winStreak = 0;
        if (masterPack) { SaveEconomy(); return; }
        if (lives == MaxLives) regenStartTicks = DateTime.UtcNow.Ticks;
        lives = Math.Max(0, lives - 1);
        MoonTelemetry.Simple("life_consumed", chapter, level != null ? level.id : "", lives.ToString());
        SaveEconomy();
    }

    int ComputeBudget(MoonDrive startMotor)
    {
        int opt = KeyPath.Distance(startMotor);
        if (opt <= 0) opt = 8;
        var cfg = MoonConfig.Current;
        return Math.Max(cfg.moveBudgetMin, Mathf.CeilToInt(opt * cfg.moveBudgetMultiplier) + cfg.moveBudgetFlatOffset) + StreakBonusMoves;
    }

    int ComputeHintAllowance(int optMoves)
    {
        var cfg = MoonConfig.Current;
        if (IsMasterLevel(chapter) || optMoves >= 11) return cfg.hintHardCount;
        if (optMoves >= 8) return cfg.hintMediumCount;
        return cfg.hintEasyCount;
    }

    void InitAttemptForCurrentLevel(bool forceFresh)
    {
        int optNow = KeyPath.Distance(motor);
        currentSolverDist = optNow;
        if (!forceFresh && attemptId == level.id && attemptInitialBudget > 0)
        {
            if (optNow > 0 && optNow < attemptBestDist)
            {
                attemptBestDist = optNow;
                attemptBestTrail = journal.Encode();
            }
            if (EcoActive && MovesRemaining <= 0 && !Won) modal = ModalKind.OutOfMoves;
            return;
        }
        attemptId = level.id;
        attemptStartOpt = optNow > 0 ? optNow : 8;
        attemptInitialBudget = ComputeBudget(motor);
        attemptSpentMoves = 0;
        attemptBonusMoves = 0;
        attemptAdsUsed = 0;
        attemptCommitted = false;
        attemptBestDist = optNow > 0 ? optNow : int.MaxValue;
        attemptBestTrail = journal.Encode();
        attemptHintsLeft = ComputeHintAllowance(attemptStartOpt);
        SaveEconomy();
    }

    void OnCommittedMove()
    {
        if (Won) return;
        attemptCommitted = true;
        attemptSpentMoves++;
        if (EcoActive)
        {
            int dist = KeyPath.Distance(motor);
            currentSolverDist = dist;
            if (dist > 0 && dist <= attemptBestDist)
            {
                attemptBestDist = dist;
                attemptBestTrail = journal.Encode();
            }
            SaveEconomy();
            if (MovesRemaining <= 0)
            {
                modal = ModalKind.OutOfMoves;
                Play(contact);
                MoonHaptics.Warning();
                MoonTelemetry.OutOfMoves(chapter, level != null ? level.id : "", attemptAdsUsed, dist, CanUseAyIzi);
            }
        }
        else
        {
            SaveEconomy();
        }
    }

    void OnLevelWonEconomy(bool freshWin)
    {
        lastWinDust = 0;
        lastWinGoldSeal = false;
        winStreak++;
        int winBase = IsMasterLevel(chapter) ? DustFirstWin * 2 : DustFirstWin;
        if (freshWin)
        {
            lastWinDust += winBase;
            dust += winBase;
        }
        int movesTaken = Math.Max(1, attemptSpentMoves > 0 ? attemptSpentMoves : history.Count);
        bool earnedGoldNow = attemptAdsUsed == 0 && attemptStartOpt > 0 && movesTaken <= attemptStartOpt + 1;
        if (earnedGoldNow)
        {
            lastWinGoldSeal = true;
            if (goldSeals != null && chapter < goldSeals.Length && !goldSeals[chapter])
            {
                goldSeals[chapter] = true;
                totalGoldSeals++;
                PlayerPrefs.SetInt(Eco + "gold." + level.id, 1);
                lastWinDust += DustGoldSeal;
                dust += DustGoldSeal;
            }
        }
        if (weeklyActive && chapter == WeeklyLevelIndex() && !IsWeeklyCompleted())
        {
            PlayerPrefs.SetInt(Eco + "weekly." + WeeklyKey(), 1);
            lastWinDust += DustWeeklyWin;
            dust += DustWeeklyWin;
        }
        int adsUsedAtWin = attemptAdsUsed;
        int optAtWin = attemptStartOpt;
        // Clear finished attempt cleanly (no life lost!)
        attemptId = "";
        attemptCommitted = false;
        attemptSpentMoves = 0;
        attemptBonusMoves = 0;
        attemptAdsUsed = 0;
        SaveEconomy();
        MoonTelemetry.LevelComplete(chapter, level != null ? level.id : "", freshWin, movesTaken, optAtWin, adsUsedAtWin, lastWinGoldSeal, Time.unscaledTime - levelStartedAt);
    }

    bool TryStartLevelWithEconomy(int index, bool restart = false)
    {
        TickLives();
        bool needsLifeCheck = MoonConfig.Current.economyEnabled && index >= MoonConfig.Current.safeOnboardingLevels && !masterPack;
        if (needsLifeCheck && lives <= 0 && (restart || attemptId != chapters[index].id))
        {
            pendingLevel = index;
            modal = ModalKind.NoLives;
            Play(contact);
            MoonHaptics.Warning();
            return false;
        }
        if (restart && EcoActive && attemptCommitted)
        {
            ConsumeLife();
            if (lives <= 0 && !masterPack)
            {
                // Still allow this paid retry, just deducted 1 life already!
            }
        }
        StartLevel(index, restart);
        return true;
    }

    void RequestRestart()
    {
        if (EcoActive && attemptCommitted)
        {
            modal = ModalKind.ConfirmRestart;
            Play(pick);
            return;
        }
        StartLevel(chapter, true);
        Play(click);
    }

    // Series milestone chest helpers
    bool IsSeriesComplete(int seriesIdx)
    {
        int start = seriesIdx * PageSize;
        int end = Math.Min(chapters.Length, start + PageSize);
        if (start >= end) return false;
        for (int i = start; i < end; i++) if (!earned[i]) return false;
        return true;
    }

    bool IsChestClaimed(int seriesIdx) => (claimedChests & (1 << seriesIdx)) != 0;

    int chestModalSeries = -1;
    void ClaimSeriesChest(int seriesIdx)
    {
        if (!IsSeriesComplete(seriesIdx) || IsChestClaimed(seriesIdx)) return;
        claimedChests |= (1 << seriesIdx);
        dust += DustSeriesChest;
        if (!masterPack && lives < MaxLives)
        {
            lives = Math.Min(MaxLives, lives + 1);
            if (lives >= MaxLives) regenStartTicks = 0;
        }
        chestModalSeries = seriesIdx;
        modal = ModalKind.ChestReward;
        SaveEconomy();
        Play(chestClip ? chestClip : chime, .80f);
        MoonHaptics.Success();
        MoonTelemetry.Simple("series_chest_claimed", seriesIdx * PageSize, seriesIdx < series.Length ? series[seriesIdx] : "");
    }

    // Weekly Sky Event ("Haftanın Gök Olayı")
    bool weeklyActive;
    string WeeklyKey()
    {
        var utc = DateTime.UtcNow;
        int week = (utc.DayOfYear - 1) / 7;
        return utc.Year + "w" + week;
    }
    int WeeklyLevelIndex()
    {
        if (chapters == null || chapters.Length <= 10) return 0;
        int week = (DateTime.UtcNow.DayOfYear - 1) / 7;
        return 9 + (week % Math.Max(1, chapters.Length - 9));
    }
    bool IsWeeklyCompleted() => PlayerPrefs.GetInt(Eco + "weekly." + WeeklyKey(), 0) == 1;

    // Rewarded Ad SDK Bridge (with safe no-fill recovery & iOS ATT authorization)
    void StartRewardedAd(AdAction action)
    {
        if (masterPack)
        {
            CompleteRewardedAd(action);
            return;
        }
        MoonMonetization.RequestAttIfNeeded(_ =>
        {
            if (MoonMonetization.HasLiveAdSdk)
            {
                if (!MoonMonetization.Ads.IsRewardedReady)
                {
                    MoonTelemetry.Simple("ad_no_fill", chapter, level != null ? level.id : "", action.ToString());
                    ShowModalNotice(MoonLoc.T("Reklam şu an hazır değil, lütfen tekrar dene.", "Ad not ready right now, please try again."));
                    Play(contact);
                    return;
                }
                MoonMonetization.Ads.ShowRewarded(action.ToString(),
                    () => { modal = ModalKind.None; CompleteRewardedAd(action); },
                    err =>
                    {
                        MoonTelemetry.Simple("ad_failed", chapter, level != null ? level.id : "", err ?? "unknown");
                        ShowModalNotice(MoonLoc.T("Reklam tamamlanamadı · Durumun korundu.", "Ad could not complete · Progress preserved."));
                        Play(contact);
                    });
                return;
            }
            pendingAd = action;
            adStartedAt = Time.unscaledTime;
            modal = ModalKind.AdPlaying;
            Play(pick);
        });
    }

    void TickAdPlayback()
    {
        if (modal != ModalKind.AdPlaying) return;
        if (Time.unscaledTime - adStartedAt >= AdSimDuration)
        {
            var act = pendingAd;
            pendingAd = AdAction.None;
            modal = ModalKind.None;
            CompleteRewardedAd(act);
        }
    }

    void CompleteRewardedAd(AdAction action)
    {
        MoonTelemetry.Simple("ad_completed", chapter, level != null ? level.id : "", action.ToString());
        if (action == AdAction.PlusMoves)
        {
            if (attemptAdsUsed < MaxAdsPerAttempt)
            {
                attemptAdsUsed++;
                attemptBonusMoves += AdBonusMoves;
                SaveEconomy();
                Status(MoonLoc.T("+" + AdBonusMoves + " hamle eklendi", "+" + AdBonusMoves + " moves added"));
                Play(chime);
                MoonHaptics.Success();
            }
        }
        else if (action == AdAction.AyIzi)
        {
            if (attemptAdsUsed < MaxAdsPerAttempt)
            {
                attemptAdsUsed++;
                attemptBonusMoves += AdBonusMoves;
                // Restore best state from Ay Izi trail!
                var fresh = new MoonDrive(Orrery ? null : level.StartMotion(), level.id);
                var restoredHist = new Stack<MoonDrive>();
                journal.Clear();
                if (journal.Restore(attemptBestTrail, ref fresh, restoredHist))
                {
                    motor = fresh;
                    history.Clear();
                    var arr = restoredHist.ToArray();
                    for (int i = arr.Length - 1; i >= 0; i--) history.Push(arr[i]);
                    Store();
                    selected = motor.CanExit(0, -1) ? 0 : -1;
                    hinted = false;
                    Sync();
                }
                currentSolverDist = KeyPath.Distance(motor);
                SaveEconomy();
                Status(MoonLoc.T("Ay İzi: En iyi konuma dönüldü (+" + AdBonusMoves + " hamle)", "Moon Trace: Restored best state (+" + AdBonusMoves + " moves)"));
                Play(chime);
                MoonHaptics.Success();
            }
        }
        else if (action == AdAction.PlusOneLife)
        {
            lives = Math.Min(MaxLives, lives + 1);
            if (lives >= MaxLives) regenStartTicks = 0;
            SaveEconomy();
            Play(chime);
            MoonHaptics.Success();
            if (pendingLevel >= 0)
            {
                int target = pendingLevel;
                pendingLevel = -1;
                StartLevel(target);
            }
        }
        else if (action == AdAction.PlusHints)
        {
            attemptHintsLeft += HintRefillCount;
            SaveEconomy();
            Play(chime);
            MoonHaptics.Success();
            MoonTelemetry.Simple("hint_refilled", chapter, level != null ? level.id : "", "ad");
            Status(MoonLoc.T("+" + HintRefillCount + " ipucu eklendi", "+" + HintRefillCount + " hints added"));
            Suggest();
        }
    }

    void ShowModalNotice(string txt)
    {
        modalNotice = txt;
        modalNoticeUntil = Time.unscaledTime + 2.0f;
    }

    void ApplyActiveSkinToMaterials()
    {
        if (activeSkin <= 0 || activeSkin >= skinKeyTints.Length) return;
        if (bodies.Count > 0 && bodies[0] && bodies[0].sharedMaterial)
        {
            var c = StudioArt.Hex(level.pieces[0].color);
            var tint = skinKeyTints[activeSkin];
            bodies[0].sharedMaterial.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, 1f);
        }
    }

    void OpenSettings()
    {
        modal = ModalKind.Settings;
        PlayUi();
    }

    // --- Modal UI Layout & Drawing ---
    Rect ModalCard()
    {
        float h = (modal == ModalKind.Settings || modal == ModalKind.LegalTerms || modal == ModalKind.LegalPrivacy || modal == ModalKind.QaDiagnostics) ? 452f : 344f;
        return new Rect(mid - 162, (top + bottom) * .5f - h * .5f, 324, h);
    }

    void DrawModal()
    {
        if (modal == ModalKind.None) return;
        Box(new Rect(0, 0, Screen.width / scale + 2, Screen.height / scale + 2), new Color(.02f, .015f, .06f, .78f));
        var card = ModalCard();
        Box(new Rect(card.x - 1, card.y - 1, card.width + 2, card.height + 2), gold, 26);
        Box(card, new Color(.07f, .05f, .16f, .98f), 25);

        if (modal == ModalKind.AdPlaying)
        {
            float p = Mathf.Clamp01((Time.unscaledTime - adStartedAt) / AdSimDuration);
            Label(card.x + 20, card.y + 42, card.width - 40, 32, MoonLoc.T("ÖDÜLLÜ REKLAM", "REWARDED AD"), 15, gold);
            Label(card.x + 20, card.y + 84, card.width - 40, 40, MoonLoc.T("Ödül hazırlanıyor...", "Preparing reward..."), 24, white);
            Label(card.x + 20, card.y + 132, card.width - 40, 48, MoonLoc.T("(Test modu · Reklam SDK'sına hazır)", "(Test mode · Ready for Ad SDK)"), 13, lilac, false, null, true);
            var bar = new Rect(card.x + 36, card.y + 206, card.width - 72, 14);
            Box(bar, hair, 7);
            Box(new Rect(bar.x, bar.y, bar.width * p, bar.height), gold, 7);
            Label(card.x + 20, card.y + 236, card.width - 40, 26, Mathf.RoundToInt(p * 100) + "%", 16, white);
            return;
        }

        if (modal == ModalKind.OutOfMoves)
        {
            int adsLeft = MaxAdsPerAttempt - attemptAdsUsed;
            bool ayIzi = CanUseAyIzi;
            Label(card.x + 20, card.y + 20, card.width - 40, 24, ayIzi ? MoonLoc.T("AY İZİ BULUNDU", "MOON TRACE FOUND") : MoonLoc.T("HAMLE BİTTİ", "OUT OF MOVES"), 14, gold);
            Label(card.x + 20, card.y + 48, card.width - 40, 36, ayIzi ? MoonLoc.T("Açmaya çok yakındın!", "So close to unlocking!") : MoonLoc.T("Hamle hakkın tükendi", "No moves remaining"), 23, white);
            string sub = ayIzi
                ? MoonLoc.T("Önceki en iyi konumundan bu kilit 5 hamle içinde açılabilir.", "From your best position, this lock opens within " + AdBonusMoves + " moves.")
                : adsLeft > 0
                    ? MoonLoc.T("Ödüllü reklamla +" + AdBonusMoves + " hamle alıp kaldığın yerden devam et.", "Watch a short ad for +" + AdBonusMoves + " moves and continue.")
                    : MoonLoc.T("Bu denemede " + MaxAdsPerAttempt + " reklam hakkın doldu. Yeniden deneyebilirsin.", "All " + MaxAdsPerAttempt + " ad continues used. Try again from the start.");
            Label(card.x + 24, card.y + 88, card.width - 48, 52, sub, 14, lilac, false, null, true);

            var btn1 = new Rect(card.x + 22, card.y + 148, card.width - 44, 52);
            var btn2 = new Rect(card.x + 22, card.y + 210, card.width - 44, 48);
            var btn3 = new Rect(card.x + 22, card.y + 270, card.width - 44, 48);

            if (adsLeft > 0)
            {
                Gilded(btn1, ayIzi
                    ? MoonLoc.T("Ay İzi · +" + AdBonusMoves + " Hamle", "Moon Trace · +" + AdBonusMoves + " Moves")
                    : MoonLoc.T("Reklam · +" + AdBonusMoves + " Hamle (" + adsLeft + "/" + MaxAdsPerAttempt + ")", "Watch Ad · +" + AdBonusMoves + " (" + adsLeft + "/" + MaxAdsPerAttempt + ")"));
            }
            else
            {
                Tray(btn1, 18);
                Label(btn1.x, btn1.y, btn1.width, btn1.height, MoonLoc.T("Reklam hakkı doldu (" + MaxAdsPerAttempt + "/" + MaxAdsPerAttempt + ")", "Ad limit reached (" + MaxAdsPerAttempt + "/" + MaxAdsPerAttempt + ")"), 15, lilac);
            }

            Tray(btn2, 18, dust >= DustForMoves);
            Label(btn2.x, btn2.y, btn2.width, btn2.height, MoonLoc.T(DustForMoves + " Ay Tozu · +" + AdBonusMoves + " Hamle", DustForMoves + " Moon Dust · +" + AdBonusMoves + " Moves"), 16, dust >= DustForMoves ? gold : lilac);

            Tray(btn3, 18);
            Label(btn3.x, btn3.y, btn3.width, btn3.height,
                winStreak > 0
                    ? MoonLoc.T("Baştan dene (-1 Can · Seri sıfırlanır)", "Restart (-1 Life · Resets streak)")
                    : MoonLoc.T("Baştan dene (-1 Can)", "Restart (-1 Life)"),
                winStreak > 0 ? 13 : 16, white);
            return;
        }

        if (modal == ModalKind.ConfirmRestart)
        {
            Label(card.x + 20, card.y + 34, card.width - 40, 26, MoonLoc.T("DENEMEYİ SIFIRLA", "RESTART LOCK"), 14, gold);
            Label(card.x + 20, card.y + 68, card.width - 40, 42, MoonLoc.T("Başa almak istiyor musun?", "Reset this lock?"), 22, white);
            string restartMsg = MoonLoc.T(
                MovesRemaining + " hamlen kaldı. Baştan başlarsan 1 Can harcanacak" + (winStreak > 0 ? " ve " + winStreak + "'lik Galibiyet Serin sıfırlanacak." : "."),
                MovesRemaining + " moves left. Restarting uses 1 Life" + (winStreak > 0 ? " and resets your " + winStreak + "-win streak." : "."));
            Label(card.x + 24, card.y + 116, card.width - 48, 66, restartMsg, 14, lilac, false, null, true);

            var btnKeep = new Rect(card.x + 24, card.y + 194, card.width - 48, 54);
            var btnReset = new Rect(card.x + 24, card.y + 260, card.width - 48, 50);
            Gilded(btnKeep, MoonLoc.T("Devam et", "Keep Playing"));
            Tray(btnReset, 18);
            Label(btnReset.x, btnReset.y, btnReset.width, btnReset.height, MoonLoc.T("Baştan başla · -1 Can", "Restart · -1 Life"), 16, white);
            return;
        }

        if (modal == ModalKind.NoLives)
        {
            Label(card.x + 20, card.y + 24, card.width - 40, 24, MoonLoc.T("AY IŞIĞI TÜKENDİ", "OUT OF MOONLIGHT"), 14, gold);
            Label(card.x + 20, card.y + 52, card.width - 40, 36, MoonLoc.T("Canın kalmadı", "No Lives Left"), 26, white);
            Label(card.x + 24, card.y + 90, card.width - 48, 42, MoonLoc.T("Sonraki can: " + LifeTimerText() + " · L01-L05 hep ücretsiz!", "Next life: " + LifeTimerText() + " · L01-L05 are always free!"), 14, lilac, false, null, true);

            var btnAd = new Rect(card.x + 22, card.y + 140, card.width - 44, 52);
            var btnDust = new Rect(card.x + 22, card.y + 202, card.width - 44, 48);
            var btnShop = new Rect(card.x + 22, card.y + 260, card.width - 44, 46);
            Gilded(btnAd, MoonLoc.T("Reklam İzle · +1 Can", "Watch Ad · +1 Life"));
            Tray(btnDust, 18, dust >= DustForLives);
            Label(btnDust.x, btnDust.y, btnDust.width, btnDust.height, MoonLoc.T(DustForLives + " Ay Tozu · 5 Can Doldur", DustForLives + " Moon Dust · Refill Lives"), 15, dust >= DustForLives ? gold : lilac);
            Tray(btnShop, 18);
            Label(btnShop.x, btnShop.y, btnShop.width, btnShop.height, MoonLoc.T("Atölye / Usta Paketi'ni Gör", "View Workshop / Master Pack"), 15, white);
            return;
        }

        if (modal == ModalKind.ChestReward)
        {
            string inst = chestModalSeries >= 0 && chestModalSeries < instruments.Length ? InstrumentName(chestModalSeries) : MoonLoc.T("Astronomi Eseri", "Observatory Relic");
            Label(card.x + 20, card.y + 28, card.width - 40, 24, MoonLoc.T("RASATHANE KUTUSU AÇILDI", "OBSERVATORY CHEST OPENED"), 13, gold);
            Label(card.x + 20, card.y + 62, card.width - 40, 42, inst, 26, white);
            Star(new Vector2(card.center.x, card.y + 148), 32, gold);
            Label(card.x + 20, card.y + 196, card.width - 40, 34, MoonLoc.T("+" + DustSeriesChest + " Ay Tozu  ·  +1 Can!", "+" + DustSeriesChest + " Moon Dust  ·  +1 Life!"), 18, gold);
            Label(card.x + 24, card.y + 230, card.width - 48, 34, MoonLoc.T("Eser Rasathane koleksiyonuna eklendi.", "Added to your Observatory collection."), 14, lilac, false, null, true);
            var btnOk = new Rect(card.x + 36, card.y + 272, card.width - 72, 50);
            Gilded(btnOk, MoonLoc.T("Harika!", "Wonderful!"));
            return;
        }

        if (modal == ModalKind.OutOfHints)
        {
            Label(card.x + 20, card.y + 24, card.width - 40, 24, MoonLoc.T("İPUCU TÜKENDİ", "OUT OF HINTS"), 14, gold);
            Label(card.x + 20, card.y + 52, card.width - 40, 36, MoonLoc.T("Bu kilitte ipucun bitti", "No hints left here"), 23, white);
            Label(card.x + 24, card.y + 90, card.width - 48, 48,
                MoonLoc.T("Kısa bir reklamla veya Ay Tozu ile +" + HintRefillCount + " ipucu alıp bir sonraki hamleyi gör.",
                          "Get +" + HintRefillCount + " hints via a short ad or Moon Dust to reveal the next move."),
                14, lilac, false, null, true);

            var btnAd = new Rect(card.x + 22, card.y + 148, card.width - 44, 52);
            var btnDust = new Rect(card.x + 22, card.y + 210, card.width - 44, 48);
            var btnClose = new Rect(card.x + 22, card.y + 270, card.width - 44, 48);
            Gilded(btnAd, MoonLoc.T("Reklam İzle · +" + HintRefillCount + " İpucu", "Watch Ad · +" + HintRefillCount + " Hints"));
            Tray(btnDust, 18, dust >= DustForHints);
            Label(btnDust.x, btnDust.y, btnDust.width, btnDust.height,
                MoonLoc.T(DustForHints + " Ay Tozu · +" + HintRefillCount + " İpucu", DustForHints + " Moon Dust · +" + HintRefillCount + " Hints"),
                15, dust >= DustForHints ? gold : lilac);
            Tray(btnClose, 18);
            Label(btnClose.x, btnClose.y, btnClose.width, btnClose.height, MoonLoc.T("Kendim Çözeyim", "Solve on My Own"), 15, white);
            return;
        }

        if (modal == ModalKind.Settings)
        {
            Label(card.x + 20, card.y + 16, card.width - 40, 20, MoonLoc.T("T E R C İ H L E R", "P R E F E R E N C E S"), 11, gold);
            Label(card.x + 20, card.y + 36, card.width - 40, 34, MoonLoc.T("Ayarlar", "Settings"), 26, white);

            float ry = card.y + 80f;
            float step = 50f;
            DrawSettingRow(new Rect(card.x + 20, ry + step * 0, card.width - 40, 42),
                MoonLoc.T("Ses & Müzik", "Sound & Music"),
                muted ? MoonLoc.T("Kapalı", "Muted") : MoonLoc.T("Açık", "On"), !muted);
            DrawSettingRow(new Rect(card.x + 20, ry + step * 1, card.width - 40, 42),
                MoonLoc.T("Dokunsal Titreşim", "Tactile Haptics"),
                MoonHaptics.Enabled ? MoonLoc.T("Açık", "On") : MoonLoc.T("Kapalı", "Off"), MoonHaptics.Enabled);
            DrawSettingRow(new Rect(card.x + 20, ry + step * 2, card.width - 40, 42),
                MoonLoc.T("Dil / Language", "Language"),
                MoonLoc.T("Türkçe", "English"), true);
            DrawSettingRow(new Rect(card.x + 20, ry + step * 3, card.width - 40, 42),
                MoonLoc.T("Kullanım Koşulları", "Terms & Conditions"), "›", false);
            DrawSettingRow(new Rect(card.x + 20, ry + step * 4, card.width - 40, 42),
                MoonLoc.T("Gizlilik Politikası", "Privacy Policy"), "›", false);
            DrawSettingRow(new Rect(card.x + 20, ry + step * 5, card.width - 40, 42),
                MoonLoc.T("Satın Almaları Geri Yükle", "Restore Purchases"), "›", false);

            var closeBtn = new Rect(card.x + 48, card.yMax - 68, card.width - 96, 42);
            Gilded(closeBtn, MoonLoc.T("Kapat", "Close"));
            Label(card.x + 20, card.yMax - 24, card.width - 40, 18,
                MoonLoc.T("Moonclasp  ·  v1.0  ·  " + chapters.Length + " Kilit", "Moonclasp  ·  v1.0  ·  " + chapters.Length + " Locks"),
                10, lilac, false);

            if (Time.unscaledTime < modalNoticeUntil)
                Label(card.x + 16, card.yMax + 8, card.width - 32, 22, modalNotice, 13, gold);
            return;
        }

        if (modal == ModalKind.LegalTerms || modal == ModalKind.LegalPrivacy)
        {
            bool terms = modal == ModalKind.LegalTerms;
            Label(card.x + 20, card.y + 18, card.width - 40, 20, MoonLoc.T("Y A S A L   B İ L G İ", "L E G A L"), 11, gold);
            Label(card.x + 20, card.y + 38, card.width - 40, 34,
                terms ? MoonLoc.T("Kullanım Koşulları", "Terms & Conditions") : MoonLoc.T("Gizlilik Politikası", "Privacy Policy"),
                22, white);
            string body = terms
                ? MoonLoc.T(
                    "Moonclasp'ı kullanarak bu koşulları kabul edersiniz.\n\n" +
                    "• Oyun içi sanal öğeler (Ay Tozu, anahtar yüzeyleri, Usta Paketi) yalnızca kişisel eğlence içindir ve nakde çevrilemez.\n\n" +
                    "• İlerlemeniz ve tercihleriniz cihazınızda saklanır. Uygulama silinirse yerel kayıtlar sıfırlanabilir.\n\n" +
                    "• Ödüllü reklamlar ve uygulama içi satın alımlar tamamen isteğe bağlıdır; tüm kilitler beceriyle çözülebilir.\n\n" +
                    "• Destek & iletişim: support@moonclasp.app",
                    "By playing Moonclasp, you agree to these terms.\n\n" +
                    "• Virtual items (Moon Dust, key finishes, Master Pack) are licensed for personal play only and hold no cash value.\n\n" +
                    "• Progress and settings are stored locally on your device. Uninstalling may clear local save data.\n\n" +
                    "• Rewarded ads and in-app purchases are optional; every lock is mathematically solvable without spending.\n\n" +
                    "• Support & contact: support@moonclasp.app")
                : MoonLoc.T(
                    "Gizliliğinize saygı duyuyoruz.\n\n" +
                    "• Kişisel kimlik bilgisi, konum veya kişi listeniz toplanmaz.\n\n" +
                    "• Oyun ilerlemesi, ses/titreşim tercihleri ve anonim bölüm istatistikleri yalnızca oyun deneyimini iyileştirmek için kullanılır.\n\n" +
                    "• Reklam veya mağaza servisleri etkinleştirildiğinde Apple App Store / Google Play gizlilik standartlarına uyulur.\n\n" +
                    "• Veri talepleri için: privacy@moonclasp.app",
                    "We respect your privacy.\n\n" +
                    "• We do not collect personal identity data, precise location, or contacts.\n\n" +
                    "• Save progress, audio/haptics preferences, and anonymous puzzle diagnostics are used solely to improve gameplay balance.\n\n" +
                    "• When ad or store SDKs are enabled, platform privacy rules (Apple ATT / Google Play) are strictly honored.\n\n" +
                    "• Privacy requests: privacy@moonclasp.app");
            style.alignment = TextAnchor.UpperLeft;
            Label(card.x + 22, card.y + 82, card.width - 44, 294, body, 13, lilac, false, null, true);
            style.alignment = TextAnchor.MiddleCenter;
            var backBtn = new Rect(card.x + 48, card.yMax - 62, card.width - 96, 44);
            Gilded(backBtn, MoonLoc.T("Ayarlara Dön", "Back to Settings"));
            return;
        }

        if (modal == ModalKind.QaDiagnostics)
        {
            Label(card.x + 20, card.y + 18, card.width - 40, 20, "Q A   D I A G N O S T I C S", 11, gold);
            Label(card.x + 20, card.y + 38, card.width - 40, 32, "Moonclasp Build Info", 22, white);
            string diag =
                "Version: v1.0 (" + chapters.Length + " locks)\n" +
                "Platform: " + Application.platform + "  ·  Target FPS: " + Application.targetFrameRate + "\n" +
                "Language: " + MoonLoc.Code.ToUpperInvariant() + "  ·  Haptics: " + (MoonHaptics.Enabled ? "ON" : "OFF") + "\n" +
                "Solved: " + total + "/" + chapters.Length + "  ·  Gold Seals: " + totalGoldSeals + "\n" +
                "Streak: x" + winStreak + "  ·  Daily Day: " + (dailyStreakDay + 1) + "/7\n" +
                "Config Variant: " + MoonConfig.Current.variant + " (eco=" + MoonConfig.Current.economyEnabled + ")\n" +
                "ATT Status: " + MoonMonetization.GetAttStatus() + "  ·  Live Ad SDK: " + (MoonMonetization.HasLiveAdSdk ? "YES" : "TEST") + "\n" +
                "Session Events: " + MoonTelemetry.SessionEventCount + "\n" +
                "Telemetry Log:\n" + MoonTelemetry.LogFilePath;
            style.alignment = TextAnchor.UpperLeft;
            Label(card.x + 20, card.y + 82, card.width - 40, 290, diag, 12, lilac, false, null, true);
            style.alignment = TextAnchor.MiddleCenter;
            var backBtn = new Rect(card.x + 48, card.yMax - 62, card.width - 96, 44);
            Gilded(backBtn, MoonLoc.T("Ayarlara Dön", "Back to Settings"));
        }
    }

    void DrawSettingRow(Rect r, string title, string value, bool highlight)
    {
        Tray(r, 14, highlight);
        style.alignment = TextAnchor.MiddleLeft;
        Label(r.x + 14, r.y, r.width - 108, r.height, title, 14, white);
        style.alignment = TextAnchor.MiddleRight;
        Label(r.xMax - 98, r.y, 84, r.height, value, 13, highlight ? gold : lilac, highlight);
        style.alignment = TextAnchor.MiddleCenter;
    }

    bool HandleModalTap(Vector2 p)
    {
        if (modal == ModalKind.None) return false;
        if (modal == ModalKind.AdPlaying) return true;
        var card = ModalCard();

        if (modal == ModalKind.OutOfMoves)
        {
            int adsLeft = MaxAdsPerAttempt - attemptAdsUsed;
            var btn1 = new Rect(card.x + 22, card.y + 148, card.width - 44, 52);
            var btn2 = new Rect(card.x + 22, card.y + 210, card.width - 44, 48);
            var btn3 = new Rect(card.x + 22, card.y + 270, card.width - 44, 48);
            if (btn1.Contains(p) && adsLeft > 0)
            {
                StartRewardedAd(CanUseAyIzi ? AdAction.AyIzi : AdAction.PlusMoves);
            }
            else if (btn2.Contains(p))
            {
                if (dust >= DustForMoves)
                {
                    dust -= DustForMoves;
                    attemptBonusMoves += AdBonusMoves;
                    SaveEconomy();
                    modal = ModalKind.None;
                    Status(MoonLoc.T("+" + AdBonusMoves + " hamle alındı", "+" + AdBonusMoves + " moves added"));
                    Play(chime);
                    MoonHaptics.Success();
                }
                else
                {
                    modal = ModalKind.None;
                    OpenShop();
                    ShowModalNotice(MoonLoc.T("Yetersiz Ay Tozu (" + DustForMoves + " gerekli)", "Not enough Moon Dust (" + DustForMoves + " needed)"));
                }
            }
            else if (btn3.Contains(p))
            {
                modal = ModalKind.None;
                ConsumeLife();
                if (lives <= 0 && !masterPack)
                {
                    pendingLevel = chapter;
                    modal = ModalKind.NoLives;
                }
                else StartLevel(chapter, true);
            }
            return true;
        }

        if (modal == ModalKind.ConfirmRestart)
        {
            var btnKeep = new Rect(card.x + 24, card.y + 194, card.width - 48, 54);
            var btnReset = new Rect(card.x + 24, card.y + 260, card.width - 48, 50);
            if (btnKeep.Contains(p) || !card.Contains(p)) { modal = ModalKind.None; Play(pick); }
            else if (btnReset.Contains(p))
            {
                modal = ModalKind.None;
                ConsumeLife();
                if (lives <= 0 && !masterPack)
                {
                    pendingLevel = chapter;
                    modal = ModalKind.NoLives;
                }
                else StartLevel(chapter, true);
            }
            return true;
        }

        if (modal == ModalKind.NoLives)
        {
            var btnAd = new Rect(card.x + 22, card.y + 140, card.width - 44, 52);
            var btnDust = new Rect(card.x + 22, card.y + 202, card.width - 44, 48);
            var btnShop = new Rect(card.x + 22, card.y + 260, card.width - 44, 46);
            if (!card.Contains(p)) { modal = ModalKind.None; pendingLevel = -1; return true; }
            if (btnAd.Contains(p)) StartRewardedAd(AdAction.PlusOneLife);
            else if (btnDust.Contains(p) && dust >= DustForLives)
            {
                dust -= DustForLives;
                lives = MaxLives;
                regenStartTicks = 0;
                SaveEconomy();
                modal = ModalKind.None;
                Play(chime);
                if (pendingLevel >= 0) { int t = pendingLevel; pendingLevel = -1; StartLevel(t); }
            }
            else if (btnShop.Contains(p))
            {
                modal = ModalKind.None;
                pendingLevel = -1;
                OpenShop();
            }
            return true;
        }

        if (modal == ModalKind.ChestReward)
        {
            modal = ModalKind.None;
            Play(pick);
            return true;
        }

        if (modal == ModalKind.OutOfHints)
        {
            var btnAd = new Rect(card.x + 22, card.y + 148, card.width - 44, 52);
            var btnDust = new Rect(card.x + 22, card.y + 210, card.width - 44, 48);
            var btnClose = new Rect(card.x + 22, card.y + 270, card.width - 44, 48);
            if (!card.Contains(p) || btnClose.Contains(p)) { modal = ModalKind.None; PlayUi(); return true; }
            if (btnAd.Contains(p)) StartRewardedAd(AdAction.PlusHints);
            else if (btnDust.Contains(p))
            {
                if (dust >= DustForHints)
                {
                    dust -= DustForHints;
                    attemptHintsLeft += HintRefillCount;
                    SaveEconomy();
                    modal = ModalKind.None;
                    Play(chime);
                    MoonHaptics.Success();
                    MoonTelemetry.Simple("hint_refilled", chapter, level != null ? level.id : "", "dust");
                    Status(MoonLoc.T("+" + HintRefillCount + " ipucu alındı", "+" + HintRefillCount + " hints unlocked"));
                    Suggest();
                }
                else
                {
                    modal = ModalKind.None;
                    OpenShop();
                    ShowModalNotice(MoonLoc.T("Yetersiz Ay Tozu (" + DustForHints + " gerekli)", "Not enough Moon Dust (" + DustForHints + " needed)"));
                }
            }
            return true;
        }

        if (modal == ModalKind.Settings)
        {
            var closeBtn = new Rect(card.x + 48, card.yMax - 68, card.width - 96, 42);
            if (!card.Contains(p) || closeBtn.Contains(p)) { modal = ModalKind.None; PlayUi(); return true; }
            float ry = card.y + 80f;
            float step = 50f;
            if (new Rect(card.x + 20, ry + step * 0, card.width - 40, 42).Contains(p))
            {
                ToggleSound();
                MoonTelemetry.Simple("settings_sound", chapter, level != null ? level.id : "", muted ? "off" : "on");
            }
            else if (new Rect(card.x + 20, ry + step * 1, card.width - 40, 42).Contains(p))
            {
                MoonHaptics.Enabled = !MoonHaptics.Enabled;
                PlayUi();
                MoonTelemetry.Simple("settings_haptics", chapter, level != null ? level.id : "", MoonHaptics.Enabled ? "on" : "off");
            }
            else if (new Rect(card.x + 20, ry + step * 2, card.width - 40, 42).Contains(p))
            {
                MoonLoc.Toggle();
                RefreshLocaleStrings();
                PlayUi();
                MoonTelemetry.Simple("language_changed", chapter, level != null ? level.id : "", MoonLoc.Code);
            }
            else if (new Rect(card.x + 20, ry + step * 3, card.width - 40, 42).Contains(p))
            {
                modal = ModalKind.LegalTerms;
                PlayUi();
            }
            else if (new Rect(card.x + 20, ry + step * 4, card.width - 40, 42).Contains(p))
            {
                modal = ModalKind.LegalPrivacy;
                PlayUi();
            }
            else if (new Rect(card.x + 20, ry + step * 5, card.width - 40, 42).Contains(p))
            {
                PlayUi();
                if (MoonMonetization.HasLiveIapSdk)
                {
                    MoonMonetization.Iap.RestorePurchases(restored =>
                    {
                        if (restored) { masterPack = true; lives = MaxLives; regenStartTicks = 0; SaveEconomy(); }
                        ShowModalNotice(restored
                            ? MoonLoc.T("Satın almalar geri yüklendi!", "Purchases restored!")
                            : MoonLoc.T("Geri yüklenecek satın alma bulunamadı.", "No prior purchases found to restore."));
                    });
                }
                else
                {
                    ShowModalNotice(masterPack
                        ? MoonLoc.T("Usta Paketi aktif ve doğrulandı.", "Master Pack is active and verified.")
                        : MoonLoc.T("Geri yüklenecek satın alma bulunamadı.", "No prior purchases found to restore."));
                }
            }
            else if (new Rect(card.x + 20, card.yMax - 28, card.width - 40, 28).Contains(p))
            {
                if (Time.unscaledTime - lastVersionTapAt > 1.5f) versionTapCount = 0;
                lastVersionTapAt = Time.unscaledTime;
                versionTapCount++;
                if (versionTapCount >= 5)
                {
                    versionTapCount = 0;
                    modal = ModalKind.QaDiagnostics;
                    PlayUi();
                }
            }
            return true;
        }

        if (modal == ModalKind.LegalTerms || modal == ModalKind.LegalPrivacy || modal == ModalKind.QaDiagnostics)
        {
            modal = ModalKind.Settings;
            PlayUi();
            return true;
        }
        return true;
    }
}
