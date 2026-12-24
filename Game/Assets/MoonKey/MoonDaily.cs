using System;
using UnityEngine;

// 7-Day Lunar Return Calendar ("Günlük Ay Hediyesi") for Moonclasp.
// Calm, non-intrusive D1-D7 retention loop housed inside the Event tab (no forced login popup spam!).
// Persists under moon.eco.daily.* so existing moon.key.* saves remain 100% untouched.
public sealed partial class MoonGame
{
    readonly struct DailyGift
    {
        public readonly int Dust;
        public readonly int Lives;
        public readonly string TrLabel;
        public readonly string EnLabel;
        public DailyGift(int dust, int lives, string tr, string en)
        {
            Dust = dust; Lives = lives; TrLabel = tr; EnLabel = en;
        }
    }

    static readonly DailyGift[] dailyGifts = {
        new DailyGift(25,  0, "+25 Toz",  "+25 Dust"),
        new DailyGift(0,   1, "+1 Can",   "+1 Life"),
        new DailyGift(40,  0, "+40 Toz",  "+40 Dust"),
        new DailyGift(55,  0, "+55 Toz",  "+55 Dust"),
        new DailyGift(0,   2, "+2 Can",   "+2 Lives"),
        new DailyGift(75,  0, "+75 Toz",  "+75 Dust"),
        new DailyGift(150, 5, "+150+5C",  "+150+5L")
    };

    int dailyStreakDay;     // 0..6 next claimable day index
    int lastDailyEpochDay;  // UTC epoch day number of last claim

    int CurrentUtcEpochDay => (int)(DateTime.UtcNow - new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalDays;

    bool CanClaimDailyGift => lastDailyEpochDay != CurrentUtcEpochDay;

    void SetupDailyRewards()
    {
        dailyStreakDay = Mathf.Clamp(PlayerPrefs.GetInt(Eco + "daily.day", 0), 0, dailyGifts.Length - 1);
        lastDailyEpochDay = PlayerPrefs.GetInt(Eco + "daily.epoch", -999);
        // If player missed more than 1 calendar day, gently reset cycle back to Day 1
        int today = CurrentUtcEpochDay;
        if (lastDailyEpochDay > -900 && today - lastDailyEpochDay > 1)
        {
            dailyStreakDay = 0;
        }
    }

    void ClaimDailyGift()
    {
        if (!CanClaimDailyGift)
        {
            ShowModalNotice(MoonLoc.T("Bugünkü hediyeni aldın · Yarın tekrar gel!", "Today's gift claimed · Return tomorrow!"));
            PlayUi();
            return;
        }
        int dayIdx = Mathf.Clamp(dailyStreakDay, 0, dailyGifts.Length - 1);
        var gift = dailyGifts[dayIdx];
        if (gift.Dust > 0) dust += gift.Dust;
        if (gift.Lives > 0 && !masterPack)
        {
            lives = Math.Min(MaxLives, lives + gift.Lives);
            if (lives >= MaxLives) regenStartTicks = 0;
        }
        lastDailyEpochDay = CurrentUtcEpochDay;
        dailyStreakDay = (dayIdx + 1) % dailyGifts.Length;
        PlayerPrefs.SetInt(Eco + "daily.day", dailyStreakDay);
        PlayerPrefs.SetInt(Eco + "daily.epoch", lastDailyEpochDay);
        SaveEconomy();
        Play(chestClip ? chestClip : chime, .76f);
        MoonHaptics.Success();
        MoonTelemetry.Simple("daily_gift_claimed", chapter, level != null ? level.id : "", "day_" + (dayIdx + 1));
        ShowModalNotice(MoonLoc.T(
            "Gün " + (dayIdx + 1) + " hediyesi alındı: " + gift.TrLabel + "!",
            "Day " + (dayIdx + 1) + " gift claimed: " + gift.EnLabel + "!"));
    }

    void DrawDailyReturnCard(Rect box)
    {
        bool ready = CanClaimDailyGift;
        Tray(box, 20, ready);
        style.alignment = TextAnchor.MiddleLeft;
        Label(box.x + 14, box.y + 8, 210, 20, MoonLoc.T("GÜNLÜK AY HEDİYESİ", "7-DAY LUNAR GIFT"), 11, gold);
        style.alignment = TextAnchor.MiddleRight;
        Label(box.xMax - 122, box.y + 8, 108, 20,
            ready ? MoonLoc.T("Hazır · Al!", "Ready · Claim!") : MoonLoc.T("Yarın hazır", "Ready tomorrow"),
            11, ready ? gold : lilac, ready);
        style.alignment = TextAnchor.MiddleCenter;

        float cw = (box.width - 28f - 6 * 4f) / 7f;
        float cy = box.y + 32f;
        float ch = box.height - 42f;
        int claimedCount = ready ? dailyStreakDay : (dailyStreakDay == 0 ? dailyGifts.Length : dailyStreakDay);
        for (int i = 0; i < dailyGifts.Length; i++)
        {
            var r = new Rect(box.x + 14f + i * (cw + 4f), cy, cw, ch);
            bool isDone = i < claimedCount;
            bool isToday = ready && i == dailyStreakDay;
            Box(r, isToday ? gold : isDone ? new Color(1, .84f, .46f, .45f) : hair, 10);
            Box(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2),
                isToday ? new Color(.22f, .14f, .34f) : isDone ? new Color(.12f, .09f, .24f) : new Color(.06f, .04f, .14f), 9);
            Label(r.x, r.y + 4, r.width, 14, MoonLoc.T("G", "D") + (i + 1), 9, isToday ? gold : lilac, isToday);
            if (isDone) Star(new Vector2(r.center.x, r.y + 30), 6.5f, gold);
            else Label(r.x + 1, r.y + 20, r.width - 2, 24,
                i == 6 ? "150+" : (dailyGifts[i].Dust > 0 ? "+" + dailyGifts[i].Dust : "+" + dailyGifts[i].Lives + MoonLoc.T("C", "L")),
                10, isToday ? white : lilac, isToday);
        }
    }
}
