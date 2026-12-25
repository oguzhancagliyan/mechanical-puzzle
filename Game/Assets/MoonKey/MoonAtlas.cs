using System;
using UnityEngine;

// Gökküre Atlası (scrollable winding astrolabe saga map), Top Economy Bar,
// Bottom 4-Tab Navigation (Atlas / Koleksiyon / Etkinlik / Atölye),
// Weekly Event screen, and Atölye Shop & Skins screen.
public sealed partial class MoonGame
{
    int atlasFocus;
    float atlasScroll, atlasTargetScroll, atlasVel;
    bool atlasDragging, atlasDragged;
    float atlasDragStartY, atlasDragLastY;
    const float AtlasNodeStep = 104f;

    Rect topLivesPill, topDustPill, topGridBtn;
    Rect atlasPlayBtn, atlasRecenterBtn;
    readonly Rect[] navTabs = new Rect[4];

    static readonly string[] roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV", "XV", "XVI", "XVII", "XVIII", "XIX", "XX", "XXI" };

    void SetupAtlas()
    {
        atlasFocus = Mathf.Clamp(resume, 0, Math.Max(0, chapters.Length - 1));
        atlasScroll = atlasTargetScroll = atlasFocus * AtlasNodeStep;
        LayoutAtlas();
    }

    void LayoutAtlas()
    {
        topLivesPill = new Rect(left, top + 1, 102, 42);
        topDustPill = new Rect(left + 110, top + 1, 114, 42);
        topGridBtn = new Rect(right - 98, top + 1, 44, 42);
        // Seat primary CTA cleanly above the grounded bottom dock (also preserves web.cjs click zone).
        atlasPlayBtn = new Rect(mid - 156, dockTop - 80, 312, 60);
        atlasRecenterBtn = new Rect(right - 122, top + 96, 122, 32);
        float navW = 348f / 4f;
        for (int i = 0; i < 4; i++)
            navTabs[i] = new Rect(left + i * navW, dockTop + 4, navW, 58);
    }

    float AtlasViewTop => top + 90;
    float AtlasViewBottom => dockTop - 88;
    float AtlasCenterY => (AtlasViewTop + AtlasViewBottom) * .5f + 10f;
    float AtlasMaxScroll => Math.Max(0, (chapters.Length - 1) * AtlasNodeStep);

    Vector2 AtlasNodePos(int idx)
    {
        float y = AtlasCenterY - (idx * AtlasNodeStep - atlasScroll);
        float x = mid + Mathf.Sin(idx * .92f + .35f) * 86f;
        return new Vector2(x, y);
    }

    Vector2 AtlasChestPos(int seriesIdx)
    {
        int lastIdx = Math.Min(chapters.Length - 1, seriesIdx * PageSize + PageSize - 1);
        var p = AtlasNodePos(lastIdx);
        float side = p.x >= mid ? -1f : 1f;
        return new Vector2(side > 0 ? right - 42f : left + 42f, p.y - 6f);
    }

    void FocusAtlas(int index, bool snapImmediate = false)
    {
        index = Mathf.Clamp(index, 0, Math.Max(0, chapters.Length - 1));
        bool changed = atlasFocus != index || level == null || chapter != index;
        atlasFocus = index;
        atlasTargetScroll = index * AtlasNodeStep;
        if (snapImmediate) { atlasScroll = atlasTargetScroll; atlasVel = 0; }
        if (changed && screen == ScreenKind.Home)
        {
            LoadShowcaseModel(index, true);
        }
    }

    void TickAtlas()
    {
        if (screen != ScreenKind.Home) return;
        float dt = Time.unscaledDeltaTime;
        if (!atlasDragging)
        {
            if (Mathf.Abs(atlasVel) > 2f)
            {
                atlasScroll += atlasVel * dt;
                atlasVel *= Mathf.Exp(-6.5f * dt);
                atlasTargetScroll = Mathf.Clamp(atlasScroll, 0, AtlasMaxScroll);
            }
            else
            {
                atlasVel = 0;
                atlasScroll = Mathf.Lerp(atlasScroll, Mathf.Clamp(atlasTargetScroll, 0, AtlasMaxScroll), 1f - Mathf.Exp(-10f * dt));
            }
            atlasScroll = Mathf.Clamp(atlasScroll, -32f, AtlasMaxScroll + 32f);
        }
        // Position the live 3D lock directly on the focused Atlas node when visible!
        var focusPos = AtlasNodePos(atlasFocus);
        bool visible = focusPos.y > AtlasViewTop + 26 && focusPos.y < AtlasViewBottom - 26 && modal == ModalKind.None;
        foreach (var b in bodies) if (b) b.enabled = visible;
        if (visible)
        {
            heroX = focusPos.x;
            heroY = focusPos.y;
            heroSize = 148f;
            ShowpieceCamera();
        }
        else
        {
            night.SetVector("_Dial", Vector4.zero);
        }
    }

    void AtlasScrollWheel(float deltaY)
    {
        if (screen != ScreenKind.Home || modal != ModalKind.None) return;
        atlasTargetScroll = Mathf.Clamp(atlasTargetScroll + deltaY * 42f, 0, AtlasMaxScroll);
        atlasVel = 0;
    }

    bool BeginAtlasDrag(Vector2 screenPos)
    {
        if (screen != ScreenKind.Home || modal != ModalKind.None) return false;
        var p = GuiPoint(screenPos);
        if (p.y < AtlasViewTop || p.y > AtlasViewBottom) return false;
        atlasDragging = true;
        atlasDragged = false;
        atlasDragStartY = atlasDragLastY = p.y;
        atlasVel = 0;
        return true;
    }

    void UpdateAtlasDrag(Vector2 screenPos)
    {
        if (!atlasDragging) return;
        var p = GuiPoint(screenPos);
        float dy = p.y - atlasDragLastY;
        if (Mathf.Abs(p.y - atlasDragStartY) > 9f) atlasDragged = true;
        if (atlasDragged)
        {
            atlasScroll = Mathf.Clamp(atlasScroll + dy, -32f, AtlasMaxScroll + 32f);
            atlasTargetScroll = Mathf.Clamp(atlasScroll, 0, AtlasMaxScroll);
            atlasVel = dy / Mathf.Max(0.008f, Time.unscaledDeltaTime);
        }
        atlasDragLastY = p.y;
    }

    bool EndAtlasDrag(Vector2 screenPos)
    {
        if (!atlasDragging) return false;
        atlasDragging = false;
        if (atlasDragged)
        {
            atlasDragged = false;
            return true;
        }
        return false;
    }

    void DrawEconomyTopBar(bool showGrid)
    {
        // Lives pill (Ay Işığı)
        Tray(topLivesPill, 21, lives == 0 && !masterPack);
        // Crescent emblem
        var lc = new Vector2(topLivesPill.x + 21, topLivesPill.center.y);
        Dot(lc, 10, masterPack || lives > 0 ? gold : new Color(.95f, .42f, .44f));
        Dot(lc + new Vector2(4, -2), 8, new Color(.065f, .044f, .145f));
        Label(topLivesPill.x + 34, topLivesPill.y + 2, 62, 20, masterPack ? "∞ Zen" : lives + " / " + MaxLives, 14, white);
        Label(topLivesPill.x + 34, topLivesPill.y + 20, 62, 16, LifeTimerText(), 10, masterPack || lives == MaxLives ? gold : lilac, false);

        // Ay Tozu pill
        Tray(topDustPill, 21);
        Star(new Vector2(topDustPill.x + 20, topDustPill.center.y), 8, gold);
        Label(topDustPill.x + 32, topDustPill.y, 52, topDustPill.height, dust.ToString(), 15, white);
        var plusC = new Vector2(topDustPill.xMax - 18, topDustPill.center.y);
        Dot(plusC, 11, gold);
        Stroke(plusC + new Vector2(-5, 0), plusC + new Vector2(5, 0), 2.2f, ink);
        Stroke(plusC + new Vector2(0, -5), plusC + new Vector2(0, 5), 2.2f, ink);

        if (showGrid)
        {
            Button(topGridBtn);
            GridIcon(topGridBtn.center);
        }
        SoundIcon();
    }

    void DrawBottomNav(int activeIndex)
    {
        // Full-width grounded museum dock extending cleanly down to the bottom edge (hugs iOS home indicator).
        float fullW = Mathf.Max(screenW + 4f, right + 24f);
        float dockH = Mathf.Max(68f, screenH - dockTop + 4f);
        Box(new Rect(-2, dockTop, fullW, dockH), new Color(.055f, .038f, .13f, .99f));
        Box(new Rect(-2, dockTop, fullW, 1.5f), new Color(1, .84f, .46f, .34f));
        Box(new Rect(-2, dockTop + 1.5f, fullW, 1f), new Color(.92f, .86f, 1f, .07f));
        string[] labels = {
            MoonLoc.T("Atlas", "Atlas"),
            MoonLoc.T("Koleksiyon", "Collection"),
            MoonLoc.T("Etkinlik", "Event"),
            MoonLoc.T("Atölye", "Workshop")
        };
        for (int i = 0; i < 4; i++)
        {
            var r = navTabs[i];
            bool act = i == activeIndex;
            if (act)
            {
                Box(new Rect(r.x + 5, r.y + 2, r.width - 10, r.height - 4), new Color(1, .84f, .45f, .13f), 14);
                Box(new Rect(r.center.x - 16, dockTop, 32, 3), gold, 1.5f);
            }
            var ic = new Vector2(r.center.x, r.y + 20);
            var col = act ? gold : lilac;
            if (i == 0)
            {
                Star(ic, 7, col);
                Arc(ic, 10, 20, 340, 1.4f, new Color(col.r, col.g, col.b, .55f));
            }
            else if (i == 1)
            {
                Medal(ic);
            }
            else if (i == 2)
            {
                Arc(ic, 8, 0, 360, 1.8f, col);
                Dot(ic, 3.2f, col);
                if (CanClaimDailyGift || !IsWeeklyCompleted()) Dot(ic + new Vector2(12, -8), 3.5f, gold);
            }
            else
            {
                // Atölye emblem (compass/diamond)
                Stroke(ic + new Vector2(0, -8), ic + new Vector2(8, 0), 2f, col);
                Stroke(ic + new Vector2(8, 0), ic + new Vector2(0, 8), 2f, col);
                Stroke(ic + new Vector2(0, 8), ic + new Vector2(-8, 0), 2f, col);
                Stroke(ic + new Vector2(-8, 0), ic + new Vector2(0, -8), 2f, col);
                Dot(ic, 2.5f, col);
            }
            Label(r.x, r.y + 34, r.width, 20, labels[i], 11, act ? gold : lilac, act);
        }
    }

    bool HandleBottomNavTap(Vector2 p)
    {
        for (int i = 0; i < 4; i++)
        {
            if (!navTabs[i].Contains(p)) continue;
            if (i == 0 && screen != ScreenKind.Home) Home();
            else if (i == 1 && screen != ScreenKind.Collection) OpenCollection();
            else if (i == 2 && screen != ScreenKind.Events) OpenEvents();
            else if (i == 3 && screen != ScreenKind.Shop) OpenShop();
            return true;
        }
        return false;
    }

    void DrawAtlasHome()
    {
        float vTop = AtlasViewTop, vBot = AtlasViewBottom;
        int centerSeries = Mathf.Clamp(Mathf.RoundToInt(atlasScroll / AtlasNodeStep) / PageSize, 0, series.Length - 1);
        int seriesSolved = 0;
        for (int k = centerSeries * PageSize; k < Math.Min(chapters.Length, (centerSeries + 1) * PageSize); k++)
            if (earned[k]) seriesSolved++;

        // 1. Scrollable map drawn in normal scaled space; top & bottom scrims cleanly mask edges.
        float time = Time.unscaledTime;
        for (int s = 0; s < series.Length; s++)
        {
            int firstInSeries = s * PageSize;
            if (firstInSeries >= chapters.Length) break;
            var baseP = AtlasNodePos(firstInSeries);
            float bannerY = baseP.y + 52f;
            if (bannerY > vTop - 20 && bannerY < vBot + 20)
            {
                Stroke(new Vector2(left + 8, bannerY), new Vector2(mid - 74, bannerY), 1f, new Color(1, .84f, .45f, .22f));
                Stroke(new Vector2(mid + 74, bannerY), new Vector2(right - 8, bannerY), 1f, new Color(1, .84f, .45f, .22f));
                string tag = (s < roman.Length ? roman[s] + " · " : "") + SeriesName(s).ToUpperInvariant();
                Label(left, bannerY - 12, 348, 22, tag, 11, new Color(1, .86f, .52f, .78f));
            }
        }

        // Golden astrolabe path connecting nodes
        for (int i = 0; i < chapters.Length - 1; i++)
        {
            var a = AtlasNodePos(i);
            var b = AtlasNodePos(i + 1);
            if ((a.y < vTop - 60 && b.y < vTop - 60) || (a.y > vBot + 60 && b.y > vBot + 60)) continue;
            bool lit = earned[i];
            Color railCol = lit ? new Color(1, .84f, .45f, .78f) : new Color(.78f, .76f, .96f, .22f);
            Vector2 prev = a;
            for (int seg = 1; seg <= 6; seg++)
            {
                float t = seg / 6f;
                float s = t * t * (3f - 2f * t);
                var pt = new Vector2(Mathf.Lerp(a.x, b.x, s), Mathf.Lerp(a.y, b.y, t));
                if ((prev.y >= vTop - 16 && prev.y <= vBot + 16) || (pt.y >= vTop - 16 && pt.y <= vBot + 16))
                {
                    Stroke(prev, pt, lit ? 3.2f : 2.0f, railCol);
                    if (lit && seg == 3 && pt.y > vTop && pt.y < vBot)
                    {
                        float pulse = .5f + .5f * Mathf.Sin(time * 2.4f + i);
                        Dot(pt, 2.2f + pulse * 1.4f, gold);
                    }
                }
                prev = pt;
            }
        }

        // Series Milestone Boxes ("Mekanik Astronomi Kutusu") every 5 levels
        for (int s = 0; s < series.Length; s++)
        {
            if (s * PageSize + PageSize - 1 >= chapters.Length) break;
            var cp = AtlasChestPos(s);
            if (cp.y < vTop + 10 || cp.y > vBot - 16) continue;
            bool done = IsSeriesComplete(s);
            bool claimed = IsChestClaimed(s);
            float pulse = done && !claimed ? .5f + .5f * Mathf.Sin(time * 4f) : 0;
            var box = new Rect(cp.x - 32, cp.y - 24, 64, 48);
            if (done && !claimed) Dot(cp, 34 + pulse * 6, new Color(1, .82f, .38f, .16f));
            Box(new Rect(box.x - 1, box.y - 1, box.width + 2, box.height + 2), done ? gold : bronze, 12);
            Box(box, claimed ? new Color(.10f, .07f, .20f) : done ? new Color(.22f, .14f, .32f) : new Color(.06f, .04f, .14f), 11);
            Stroke(new Vector2(box.x + 4, box.y + 17), new Vector2(box.xMax - 4, box.y + 17), 1.6f, done ? gold : bronze);
            Star(new Vector2(box.center.x, box.y + 17), claimed ? 5 : 7, done ? gold : lilac);
            for (int p = 0; p < 5; p++)
            {
                bool lit = earned[s * PageSize + p];
                Dot(new Vector2(box.center.x + (p - 2) * 9, box.yMax - 9), lit ? 2.8f : 2f, lit ? gold : hair);
            }
            string chestLbl = claimed
                ? MoonLoc.T("Açıldı", "Opened")
                : done ? "+" + DustSeriesChest + MoonLoc.T(" Toz!", " Dust!") : (s < instruments.Length ? InstrumentName(s) : MoonLoc.T("Sandık", "Chest"));
            Label(cp.x - 54, box.yMax + 2, 108, 18, chestLbl, 10, done && !claimed ? gold : lilac, done && !claimed);
        }

        // Level Nodes
        for (int i = 0; i < chapters.Length; i++)
        {
            var p = AtlasNodePos(i);
            if (p.y < vTop - 24 || p.y > vBot + 24) continue;
            bool isFocus = i == atlasFocus;
            bool isSolved = earned[i];
            bool isCurrentResume = i == resume;

            if (isFocus)
            {
                if (p.y < vTop + 18 || p.y > vBot - 18) continue;
                float wave = .5f + .5f * Mathf.Sin(time * 2.2f);
                Dot(p, 70 + wave * 4, new Color(1, .82f, .42f, .07f));
                Arc(p, 65, 0, 360, 1.8f, new Color(1, .84f, .46f, .62f));
                Arc(p, 58, time * 18f, time * 18f + 135f, 1.2f, new Color(1, .92f, .70f, .45f));
                Arc(p, 58, time * 18f + 180f, time * 18f + 315f, 1.2f, new Color(1, .92f, .70f, .45f));
                var badge = new Rect(p.x - 46, p.y + 46, 92, 22);
                Box(badge, gold, 11);
                Label(badge.x, badge.y, badge.width, badge.height, MoonLoc.T("BÖLÜM ", "LEVEL ") + numbers[i], 11, ink);
                continue;
            }

            if (p.y < vTop + 10 || p.y > vBot - 10) continue;
            bool isBoss = IsMasterLevel(i);
            bool hasGold = goldSeals != null && i < goldSeals.Length && goldSeals[i];
            float r = isCurrentResume ? 31f : isBoss ? 29f : 27f;
            if (isBoss)
                Arc(p, r + 4.5f, 0, 360, 1.8f, new Color(.78f, .52f, 1f, .72f));
            Box(new Rect(p.x - r - 1, p.y - r - 1, (r + 1) * 2, (r + 1) * 2),
                isSolved ? gold : isBoss ? new Color(.76f, .48f, 1f, .88f) : isCurrentResume ? new Color(1, .85f, .52f, .75f) : hair, r + 1);
            Box(new Rect(p.x - r, p.y - r, r * 2, r * 2),
                isSolved ? new Color(.14f, .09f, .26f) : isBoss ? new Color(.11f, .06f, .22f) : new Color(.065f, .044f, .145f), r);
            Portrait(i, p, r * 1.35f, !isSolved && !isCurrentResume);
            var nb = new Rect(p.x - 16, p.y + r - 9, 32, 17);
            Box(nb, isSolved ? gold : isBoss ? new Color(.52f, .28f, .84f) : new Color(.12f, .09f, .24f), 8);
            Label(nb.x, nb.y, nb.width, nb.height, numbers[i], 10, isSolved ? ink : white);
            if (hasGold)
            {
                Dot(new Vector2(p.x + r - 4, p.y - r + 4), 9, new Color(1, .82f, .32f, .25f));
                Star(new Vector2(p.x + r - 4, p.y - r + 4), 7.5f, gold);
            }
            else if (isSolved) Star(new Vector2(p.x + r - 4, p.y - r + 4), 6.5f, new Color(.90f, .88f, 1f));
            bool hasChest = (i % PageSize == PageSize - 1);
            if (hasChest)
            {
                // Keep 5th-node title directly below its number badge so it never touches the milestone chest!
                string lbl = isBoss ? LockTitle(i) + " · 2x" : LockTitle(i);
                Label(p.x - 62, p.y + r + 10, 124, 18, lbl, 11, isBoss ? gold : isSolved || isCurrentResume ? white : lilac, isBoss || isSolved || isCurrentResume);
            }
            else
            {
                float lx = p.x >= mid ? p.x - r - 108 : p.x + r + 8;
                style.alignment = p.x >= mid ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                Label(lx, p.y - 11, 100, 22, LockTitle(i), 12, isSolved || isCurrentResume ? white : lilac, isSolved || isCurrentResume);
                style.alignment = TextAnchor.MiddleCenter;
            }
        }

        // Top gradient scrim + Series Header + Economy Bar
        Box(new Rect(0, 0, Screen.width / scale + 2, vTop + 4), new Color(.045f, .032f, .11f, .94f));
        DrawEconomyTopBar(true);
        Label(left, top + 46, 348, 18, "M O O N C L A S P", 11, gold);
        Label(left, top + 62, 348, 26, SeriesName(centerSeries) + "  ·  " + seriesSolved + "/5   (" + tally + ")", 16, white);

        // Win Streak momentum pill (Candy Crush / Royal Match retention loop)
        if (winStreak > 0)
        {
            var sp = new Rect(left, top + 96, 172, 30);
            Tray(sp, 15, true);
            Star(new Vector2(sp.x + 16, sp.center.y), 6.5f, gold);
            Label(sp.x + 24, sp.y, sp.width - 28, sp.height, MoonLoc.T("Seri x" + winStreak + "  ·  +" + StreakBonusMoves + " hamle", "Streak x" + winStreak + "  ·  +" + StreakBonusMoves + " moves"), 11, gold);
        }

        // Quick jump back to current level if scrolled far away
        if (Mathf.Abs(atlasScroll - resume * AtlasNodeStep) > AtlasNodeStep * 2.2f)
        {
            Tray(atlasRecenterBtn, 16, true);
            Star(new Vector2(atlasRecenterBtn.x + 15, atlasRecenterBtn.center.y), 5, gold);
            Label(atlasRecenterBtn.x + 18, atlasRecenterBtn.y, atlasRecenterBtn.width - 20, atlasRecenterBtn.height, MoonLoc.T("BÖLÜM ", "LEVEL ") + numbers[resume], 12, gold);
        }

        // Bottom scrim + Gilded CTA + Grounded 4-Tab Dock
        Box(new Rect(-2, vBot - 6, Mathf.Max(screenW + 4f, right + 24f), dockTop - (vBot - 6) + 2), new Color(.045f, .032f, .11f, .985f));
        Box(new Rect(-2, vBot - 6, Mathf.Max(screenW + 4f, right + 24f), 1f), new Color(.91f, .83f, 1f, .10f));
        string ctaTitle = (atlasFocus == resume && PlayerPrefs.HasKey(Save + "moves." + chapters[atlasFocus].id))
            ? MoonLoc.T("Devam et  ·  ", "Continue  ·  ") + LockTitle(atlasFocus)
            : (earned[atlasFocus] ? MoonLoc.T("Yeniden oyna  ·  ", "Replay  ·  ") : MoonLoc.T("Başla  ·  ", "Play  ·  ")) + LockTitle(atlasFocus);
        Gilded(atlasPlayBtn, ctaTitle);
        DrawBottomNav(0);
    }

    bool BrowseAtlas(Vector2 p)
    {
        if (topLivesPill.Contains(p))
        {
            if (!masterPack && lives < MaxLives) { pendingLevel = -1; modal = ModalKind.NoLives; Play(pick); }
            else OpenShop();
            return true;
        }
        if (topDustPill.Contains(p)) { OpenShop(); return true; }
        if (topGridBtn.Contains(p)) { OpenPicker(); return true; }
        if (sound.Contains(p)) { OpenSettings(); return true; }
        if (atlasPlayBtn.Contains(p)) { weeklyActive = false; TryStartLevelWithEconomy(atlasFocus); return true; }
        if (HandleBottomNavTap(p)) return true;

        if (Mathf.Abs(atlasScroll - resume * AtlasNodeStep) > AtlasNodeStep * 2.2f && atlasRecenterBtn.Contains(p))
        {
            FocusAtlas(resume);
            Play(pick);
            return true;
        }

        if (p.y >= AtlasViewTop && p.y <= AtlasViewBottom)
        {
            // Check milestone chests first
            for (int s = 0; s < series.Length; s++)
            {
                if (s * PageSize + PageSize - 1 >= chapters.Length) break;
                var cp = AtlasChestPos(s);
                if (Vector2.Distance(p, cp) < 38f)
                {
                    if (IsSeriesComplete(s) && !IsChestClaimed(s)) ClaimSeriesChest(s);
                    else
                    {
                        FocusAtlas(s * PageSize + PageSize - 1);
                        Play(pick);
                    }
                    return true;
                }
            }
            // Check level nodes
            for (int i = 0; i < chapters.Length; i++)
            {
                var np = AtlasNodePos(i);
                float hitR = i == atlasFocus ? 64f : 34f;
                if (Vector2.Distance(p, np) < hitR)
                {
                    if (i == atlasFocus) { weeklyActive = false; TryStartLevelWithEconomy(i); }
                    else { FocusAtlas(i); Play(pick); }
                    return true;
                }
            }
        }
        return false;
    }

    // --- Weekly Sky Event Screen ("Etkinlik") ---
    void OpenEvents()
    {
        Change(ScreenKind.Events);
        Play(pick);
    }

    void DrawEvents()
    {
        DrawEconomyTopBar(false);
        Label(left, top + 50, 348, 18, MoonLoc.T("H A F T A N I N   G Ö K   O L A Y I", "W E E K L Y   C E L E S T I A L   E V E N T"), 11, gold);
        Label(left, top + 68, 348, 36, MoonLoc.T("Kanlı Ay Meydan Okuması", "Blood Moon Challenge"), 24, white);

        // 1. 7-Day Lunar Return Calendar (D1-D7 retention loop)
        var dailyCard = new Rect(left + 4, top + 112, 340, 96);
        DrawDailyReturnCard(dailyCard);

        // 2. Weekly Featured Lock Challenge
        int idx = WeeklyLevelIndex();
        bool done = IsWeeklyCompleted();
        var card = new Rect(left + 4, dailyCard.yMax + 12, 340, 242);
        Tray(card, 22, !done);
        Portrait(idx, new Vector2(card.center.x, card.y + 78), 104);
        Label(card.x + 16, card.y + 136, card.width - 32, 20, MoonLoc.T("ÖZEL KİLİT  ·  BÖLÜM ", "FEATURED LOCK  ·  LEVEL ") + numbers[idx], 11, gold);
        Label(card.x + 16, card.y + 156, card.width - 32, 32, LockTitle(idx), 22, white);
        Label(card.x + 20, card.y + 190, card.width - 40, 44,
            done ? MoonLoc.T("Bu haftanın gök olayını tamamladın! Yeni kilit gelecek hafta.", "Weekly challenge complete! A new lock arrives next week.")
                 : MoonLoc.T("Bu kilidi açarak +" + DustWeeklyWin + " Ay Tozu bonus kazan.", "Unlock this puzzle to earn +" + DustWeeklyWin + " bonus Moon Dust."), 13, lilac, false, null, true);

        var playWeekly = new Rect(mid - 156, card.yMax + 12, 312, 54);
        Gilded(playWeekly, done ? MoonLoc.T("Tekrar Dene", "Replay Challenge") : MoonLoc.T("Meydan Okumayı Başlat", "Start Challenge"));

        // 3. Observatory Instruments progress summary
        int unlockedInst = 0;
        for (int s = 0; s < series.Length; s++) if (IsSeriesComplete(s)) unlockedInst++;
        var obs = new Rect(left + 4, playWeekly.yMax + 12, 340, 52);
        Tray(obs, 16);
        Label(obs.x + 16, obs.y + 6, obs.width - 32, 18, MoonLoc.T("RASATHANE ENSTRÜMANLARI", "OBSERVATORY INSTRUMENTS"), 10, gold);
        Label(obs.x + 16, obs.y + 24, obs.width - 32, 22, unlockedInst + " / " + series.Length + MoonLoc.T(" gök aleti tamamlandı", " instruments restored"), 14, white);

        if (Time.unscaledTime < modalNoticeUntil)
            Label(left, dockTop - 28, 348, 22, modalNotice, 13, gold);

        DrawBottomNav(2);
    }

    bool BrowseEvents(Vector2 p)
    {
        if (topLivesPill.Contains(p) || topDustPill.Contains(p)) { OpenShop(); return true; }
        if (sound.Contains(p)) { OpenSettings(); return true; }
        if (HandleBottomNavTap(p)) return true;
        var dailyCard = new Rect(left + 4, top + 112, 340, 96);
        if (dailyCard.Contains(p))
        {
            ClaimDailyGift();
            return true;
        }
        var playWeekly = new Rect(mid - 156, top + 474, 312, 54);
        if (playWeekly.Contains(p))
        {
            weeklyActive = true;
            TryStartLevelWithEconomy(WeeklyLevelIndex(), true);
            return true;
        }
        return true;
    }

    // --- Atölye (Shop & Cosmetic Finishes) ---
    void OpenShop()
    {
        Change(ScreenKind.Shop);
        Play(pick);
    }

    void DrawShop()
    {
        DrawEconomyTopBar(false);
        Label(left, top + 52, 348, 22, MoonLoc.T("U S T A   A T Ö L Y E S İ", "M A S T E R   W O R K S H O P"), 12, gold);
        Label(left, top + 72, 348, 36, MoonLoc.T("Atölye", "Workshop"), 28, white);

        // 1. Usta Paketi Hero Card
        var masterCard = new Rect(left, top + 114, 348, 120);
        Tray(masterCard, 22, true);
        style.alignment = TextAnchor.MiddleLeft;
        Label(masterCard.x + 16, masterCard.y + 10, 200, 22, MoonLoc.T("USTA PAKETİ (ZEN)", "MASTER PACK (ZEN)"), 13, gold);
        Label(masterCard.x + 16, masterCard.y + 34, 206, 44, MoonLoc.T("Sınırsız Ay Işığı · Sınırsız Hamle\nReklamsız anında ödüller", "Unlimited Lives · Unlimited Moves\nAd-free instant rewards"), 13, white, false, null, true);
        style.alignment = TextAnchor.MiddleCenter;
        var masterBtn = new Rect(masterCard.xMax - 122, masterCard.y + 32, 108, 46);
        if (masterPack)
        {
            Box(masterBtn, new Color(.22f, .52f, .38f), 14);
            Label(masterBtn.x, masterBtn.y, masterBtn.width, masterBtn.height, MoonLoc.T("Aktif", "Active"), 14, white);
        }
        else
        {
            Box(masterBtn, gold, 14);
            Label(masterBtn.x, masterBtn.y, masterBtn.width, masterBtn.height, MoonLoc.T("Aktifleştir", "Activate"), 14, ink);
        }
        Label(masterCard.x + 16, masterCard.yMax - 25, masterCard.width - 32, 20,
            masterPack ? MoonLoc.T("Tüm sınırlamalar kaldırıldı (kapatmak için dokun)", "All limits removed (tap to switch back)") : MoonLoc.T("Tek seferlik kalıcı paket · Test modu", "One-time permanent unlock · Test mode"), 11, lilac, false);

        // 2. Quick Resource Refills (Lives & Ay Tozu)
        var lifeCard = new Rect(left, masterCard.yMax + 10, 168, 88);
        var dustCard = new Rect(left + 180, masterCard.yMax + 10, 168, 88);
        Tray(lifeCard, 18);
        Label(lifeCard.x + 8, lifeCard.y + 8, lifeCard.width - 16, 22, MoonLoc.T("5 Can Doldur", "Refill 5 Lives"), 14, white);
        Label(lifeCard.x + 8, lifeCard.y + 29, lifeCard.width - 16, 20, MoonLoc.T("Tam Ay Işığı", "Full Moonlight"), 11, lilac, false);
        Box(new Rect(lifeCard.x + 18, lifeCard.yMax - 32, lifeCard.width - 36, 25), dust >= DustForLives && lives < MaxLives ? gold : hair, 12);
        Label(lifeCard.x + 18, lifeCard.yMax - 32, lifeCard.width - 36, 25, lives >= MaxLives ? MoonLoc.T("Dolu", "Full") : DustForLives + MoonLoc.T(" Ay Tozu", " Dust"), 12, dust >= DustForLives && lives < MaxLives ? ink : lilac);

        Tray(dustCard, 18);
        Label(dustCard.x + 8, dustCard.y + 8, dustCard.width - 16, 22, MoonLoc.T("+150 Ay Tozu", "+150 Moon Dust"), 14, gold);
        Label(dustCard.x + 8, dustCard.y + 29, dustCard.width - 16, 20, MoonLoc.T("Hazine Kesesi", "Treasure Pouch"), 11, lilac, false);
        Box(new Rect(dustCard.x + 18, dustCard.yMax - 32, dustCard.width - 36, 25), gold, 12);
        Label(dustCard.x + 18, dustCard.yMax - 32, dustCard.width - 36, 25, MoonLoc.T("Demo Al", "Claim Demo"), 13, ink);

        // 3. Cosmetic Key Finishes ("Kilit Yüzeyleri")
        float sy = lifeCard.yMax + 18;
        Label(left, sy, 348, 22, MoonLoc.T("ANAHTAR YÜZEYLERİ", "KEY FINISHES"), 12, gold);
        for (int i = 0; i < skinNames.Length; i++)
        {
            var sr = new Rect(left + (i % 2) * 178, sy + 26 + (i / 2) * 76, 170, 68);
            bool owned = (unlockedSkins & (1 << i)) != 0;
            bool equipped = activeSkin == i;
            Tray(sr, 16, equipped);
            Dot(new Vector2(sr.x + 24, sr.center.y), 13, skinKeyTints[i] * gold);
            style.alignment = TextAnchor.MiddleLeft;
            Label(sr.x + 44, sr.y + 10, 120, 22, SkinName(i), 12, white);
            Label(sr.x + 44, sr.y + 34, 120, 20, equipped ? MoonLoc.T("Kuşanıldı", "Equipped") : owned ? MoonLoc.T("Seç", "Select") : skinPrices[i] + MoonLoc.T(" Ay Tozu", " Dust"), 11, equipped ? gold : lilac, owned);
            style.alignment = TextAnchor.MiddleCenter;
        }

        if (Time.unscaledTime < modalNoticeUntil)
            Label(left, dockTop - 30, 348, 22, modalNotice, 13, gold);

        DrawBottomNav(3);
    }

    bool BrowseShop(Vector2 p)
    {
        if (sound.Contains(p)) { OpenSettings(); return true; }
        if (HandleBottomNavTap(p)) return true;

        var masterCard = new Rect(left, top + 114, 348, 120);
        var lifeCard = new Rect(left, masterCard.yMax + 10, 168, 88);
        var dustCard = new Rect(left + 180, masterCard.yMax + 10, 168, 88);

        if (masterCard.Contains(p))
        {
            if (MoonMonetization.HasLiveIapSdk && !masterPack)
            {
                MoonMonetization.Iap.Purchase(MoonSkus.MasterPack, () =>
                {
                    masterPack = true; lives = MaxLives; regenStartTicks = 0; SaveEconomy();
                    Play(chime); MoonHaptics.Success();
                    MoonTelemetry.Simple("iap_purchase", chapter, level != null ? level.id : "", MoonSkus.MasterPack);
                    ShowModalNotice(MoonLoc.T("Usta Paketi aktif! Sınırsız Zen modu açık.", "Master Pack active! Unlimited Zen mode enabled."));
                }, err => ShowModalNotice(MoonLoc.T("Satın alma iptal edildi.", "Purchase cancelled.")));
                return true;
            }
            masterPack = !masterPack;
            if (masterPack) { lives = MaxLives; regenStartTicks = 0; }
            SaveEconomy();
            Play(chime);
            MoonHaptics.Success();
            MoonTelemetry.Simple("shop_master_toggle", chapter, level != null ? level.id : "", masterPack ? "on" : "off");
            ShowModalNotice(masterPack
                ? MoonLoc.T("Usta Paketi aktif! Sınırsız Zen modu açık.", "Master Pack active! Unlimited Zen mode enabled.")
                : MoonLoc.T("Standart 5 Can & Hamle modu geri açıldı.", "Standard 5-Life & Move mode restored."));
            return true;
        }
        if (lifeCard.Contains(p))
        {
            if (lives >= MaxLives) ShowModalNotice(MoonLoc.T("Ay Işığı zaten dolu!", "Moonlight is already full!"));
            else if (dust >= DustForLives)
            {
                dust -= DustForLives;
                lives = MaxLives;
                regenStartTicks = 0;
                SaveEconomy();
                Play(chime, .74f);
                MoonHaptics.Success();
                MoonTelemetry.Simple("shop_refill_lives", chapter, level != null ? level.id : "");
                ShowModalNotice(MoonLoc.T("5 Ay Işığı dolduruldu!", "5 Lives refilled!"));
            }
            else ShowModalNotice(MoonLoc.T("Yetersiz Ay Tozu (" + DustForLives + " gerekli)", "Not enough Moon Dust (" + DustForLives + " needed)"));
            return true;
        }
        if (dustCard.Contains(p))
        {
            if (MoonMonetization.HasLiveIapSdk)
            {
                MoonMonetization.Iap.Purchase(MoonSkus.DustSmall, () =>
                {
                    dust += 150; SaveEconomy(); Play(chime, .74f); MoonHaptics.Success();
                    MoonTelemetry.Simple("iap_purchase", chapter, level != null ? level.id : "", MoonSkus.DustSmall);
                    ShowModalNotice(MoonLoc.T("+150 Ay Tozu eklendi!", "+150 Moon Dust added!"));
                }, err => ShowModalNotice(MoonLoc.T("Satın alma iptal edildi.", "Purchase cancelled.")));
                return true;
            }
            dust += 150;
            SaveEconomy();
            Play(chime, .74f);
            MoonHaptics.Success();
            MoonTelemetry.Simple("shop_demo_dust", chapter, level != null ? level.id : "");
            ShowModalNotice(MoonLoc.T("+150 Ay Tozu eklendi!", "+150 Moon Dust added!"));
            return true;
        }

        float sy = lifeCard.yMax + 18;
        for (int i = 0; i < skinNames.Length; i++)
        {
            var sr = new Rect(left + (i % 2) * 178, sy + 26 + (i / 2) * 76, 170, 68);
            if (!sr.Contains(p)) continue;
            bool owned = (unlockedSkins & (1 << i)) != 0;
            if (owned)
            {
                activeSkin = i;
                SaveEconomy();
                ApplyActiveSkinToMaterials();
                PlayUi();
                ShowModalNotice(MoonLoc.T(SkinName(i) + " yüzeyi seçildi.", SkinName(i) + " equipped."));
            }
            else if (dust >= skinPrices[i])
            {
                dust -= skinPrices[i];
                unlockedSkins |= (1 << i);
                activeSkin = i;
                SaveEconomy();
                ApplyActiveSkinToMaterials();
                Play(chime, .74f);
                MoonHaptics.Success();
                MoonTelemetry.Simple("shop_buy_skin", chapter, level != null ? level.id : "", skinNames[i]);
                ShowModalNotice(MoonLoc.T(SkinName(i) + " açıldı ve kuşanıldı!", SkinName(i) + " unlocked & equipped!"));
            }
            else ShowModalNotice(MoonLoc.T("Yetersiz Ay Tozu (" + skinPrices[i] + " gerekli)", "Not enough Moon Dust (" + skinPrices[i] + " needed)"));
            return true;
        }
        return true;
    }
}
