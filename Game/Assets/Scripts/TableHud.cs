using System.Collections.Generic;
using UnityEngine;

public sealed class TableHud : MonoBehaviour
{
    enum MenuView { Home, Collection, Vitrin, Settings }

    static readonly string[] CollectionIds = { "flow", "captive", "mastery" };
    static readonly Color[] CollectionAccents = {
        StudioArt.Hex("1F8A82"),
        StudioArt.Hex("B86B2B"),
        StudioArt.Hex("8B6A2B")
    };

    InterlockGame game;
    Font regular, bold;
    GUIStyle type;
    readonly Dictionary<string, Texture2D> thumbCache = new Dictionary<string, Texture2D>();

    static readonly Color cream = StudioArt.Hex("F1EDE5");
    static readonly Color ink = StudioArt.Hex("223F3D"), muted = StudioArt.Hex("526762");
    static readonly Color paper = StudioArt.Hex("FAF8F3"), snow = StudioArt.Hex("FAF8F1");
    static readonly Color stone = StudioArt.Hex("EBE7DC"), stoneHover = StudioArt.Hex("E1DDD0");
    static readonly Color borderSoft = new Color(.13f, .24f, .23f, .10f);
    static readonly Color blocked = StudioArt.Hex("737C76"), guide = StudioArt.Hex("205C56"),
        solution = StudioArt.Hex("AB6418");

    float scale, left, right, top, bottom;
    Rect reset, hint, undo, replay, viewButton, levelsButton, next, muteButton, reassemble;
    MenuView menuView = MenuView.Home;
    // -1 = All 30 levels grouped by chapter; 0/1/2 = Flow/Captive/Mastery chapter filter
    int selectedCollection = -1;

    // Smooth vertical scroll & calm cross-fade state
    float collectionScrollY, vitrinScrollY;
    float menuAlpha;
    bool menuPointerDown, menuDragging;
    Vector2 menuPointerStart, menuPointerLast;

    public void Attach(InterlockGame owner)
    {
        game = owner;
        regular = Resources.Load<Font>("Type/Barlow-Regular");
        bold = Resources.Load<Font>("Type/Barlow-SemiBold");
    }

    void Update()
    {
        if (game == null) return;
        float target = game.LevelMenu ? 1f : 0f;
        float speed = target > menuAlpha ? 9.5f : 11f;
        menuAlpha = Mathf.MoveTowards(menuAlpha, target, Time.unscaledDeltaTime * speed);
    }

    Texture2D ThumbOf(string levelId)
    {
        if (string.IsNullOrEmpty(levelId)) return null;
        if (!thumbCache.TryGetValue(levelId, out Texture2D tex))
        {
            tex = Resources.Load<Texture2D>("Thumbnails/" + levelId);
            thumbCache[levelId] = tex;
        }
        return tex;
    }

    void Layout()
    {
        Rect safe = Screen.safeArea;
        scale = Mathf.Max(.5f, Mathf.Min(safe.width / 414f, safe.height / 760f));
        float margin = 22f;
        left = safe.xMin / scale + margin;
        right = safe.xMax / scale - margin;
        top = (Screen.height - safe.yMax) / scale + 16f;
        bottom = (Screen.height - safe.yMin) / scale - 18f;
        reset = new Rect(right - 46, top - 2, 46, 44);
        levelsButton = new Rect(left + 36, top - 2, 96, 44);
        viewButton = new Rect(right - 165, top - 2, 109, 44);
        muteButton = new Rect(viewButton.x - 54, top - 2, 44, 44);
        hint = new Rect(right - 91, bottom - 70, 80, 48);
        undo = new Rect(hint.x - 56, bottom - 70, 48, 48);
        float half = (right - left - 36) * .5f;
        bool hasPrimary = game.HasNext || game.PlayingDaily;
        replay = new Rect(left + 12, bottom - 80, hasPrimary ? half : right - left - 24, 48);
        next = new Rect(replay.xMax + 12, replay.y, half, 48);
        reassemble = new Rect(right - 118, bottom - 138, 106, 36);
    }

    // Simplified Home hierarchy rectangles (fits narrow 375pt iPhone 17e & modern 402pt iPhone 18 Pro)
    Rect MenuCloseButton() => new Rect(right - 74f, top + 2f, 74f, 38f);
    Rect SettingsButton() => new Rect(right - 162f, top + 2f, 80f, 38f);
    Rect MenuBackButton() => new Rect(left, top + 2f, 42f, 38f);
    Rect ContinueButton() => new Rect(left, top + 64f, right - left, 246f);
    Rect LevelsMenuButton() => new Rect(left, top + 328f, right - left, 76f);
    Rect DailyButton() => new Rect(left, top + 422f, (right - left - 12f) * .5f, 68f);
    Rect ShowcaseButton() => new Rect(left + (right - left - 12f) * .5f + 12f, top + 422f, (right - left - 12f) * .5f, 68f);

    // Filter pills inside Levels screen: 0 = All, 1 = Flow, 2 = Captive, 3 = Mastery
    Rect FilterPill(int pillIdx)
    {
        float gap = 6f;
        float w = (right - left - gap * 3f) / 4f;
        return new Rect(left + pillIdx * (w + gap), top + 50f, w, 32f);
    }

    float LevelsViewportTop => top + 92f;
    float VitrinViewportTop => top + 66f;
    float ScrollViewportBottom => bottom - 4f;

    const float LevelTileH = 156f;
    const float LevelTileGap = 12f;
    const float GroupHeaderH = 38f;
    const float GroupBlockGap = 16f;

    // Position of level tile (0..29) in unified grouped Levels view OR filtered 10-level view
    Rect LevelGridTile(int levelIdx)
    {
        float w = (right - left - LevelTileGap) * .5f;
        if (selectedCollection >= 0)
        {
            int local = levelIdx - selectedCollection * 10;
            int col = local % 2;
            int row = local / 2;
            float y = LevelsViewportTop + 6f + row * (LevelTileH + LevelTileGap) - collectionScrollY;
            return new Rect(left + col * (w + LevelTileGap), y, w, LevelTileH);
        }
        int grp = levelIdx / 10;
        int loc = levelIdx % 10;
        int c = loc % 2;
        int r = loc / 2;
        float blockH = GroupHeaderH + 5f * LevelTileH + 4f * LevelTileGap + GroupBlockGap;
        float gy = LevelsViewportTop + 6f + grp * blockH + GroupHeaderH + r * (LevelTileH + LevelTileGap) - collectionScrollY;
        return new Rect(left + c * (w + LevelTileGap), gy, w, LevelTileH);
    }

    Rect GroupHeaderRect(int grp)
    {
        float blockH = GroupHeaderH + 5f * LevelTileH + 4f * LevelTileGap + GroupBlockGap;
        float gy = LevelsViewportTop + 6f + grp * blockH - collectionScrollY;
        return new Rect(left, gy, right - left, GroupHeaderH - 6f);
    }

    float MaxCollectionScroll()
    {
        float viewH = Mathf.Max(120f, ScrollViewportBottom - LevelsViewportTop);
        if (selectedCollection >= 0)
        {
            float contentH = 5f * LevelTileH + 4f * LevelTileGap + 24f;
            return Mathf.Max(0f, contentH - viewH);
        }
        float blockH = GroupHeaderH + 5f * LevelTileH + 4f * LevelTileGap + GroupBlockGap;
        float totalH = 3f * blockH + 16f;
        return Mathf.Max(0f, totalH - viewH);
    }

    Rect VitrinTile(int levelIdx)
    {
        int col = levelIdx % 3;
        int row = levelIdx / 3;
        float gap = 10f;
        float w = (right - left - gap * 2f) / 3f;
        float h = 122f;
        float bannerOffset = game.CompletedCount == 0 ? 44f : 4f;
        return new Rect(left + col * (w + gap), VitrinViewportTop + bannerOffset + row * (h + gap) - vitrinScrollY, w, h);
    }

    float MaxVitrinScroll()
    {
        int rows = game != null && game.Levels != null ? Mathf.CeilToInt(game.Levels.Length / 3f) : 10;
        float bannerOffset = game != null && game.CompletedCount == 0 ? 44f : 4f;
        float contentH = bannerOffset + rows * 122f + Mathf.Max(0, rows - 1) * 10f + 16f;
        float viewH = Mathf.Max(120f, ScrollViewportBottom - VitrinViewportTop);
        return Mathf.Max(0f, contentH - viewH);
    }

    Rect LangToggle() => new Rect(right - 102f, top + 85f, 88f, 36f);
    Rect SettingsMuteButton() => new Rect(right - 102f, top + 157f, 88f, 36f);
    Rect CopyLogButton() => new Rect(right - 102f, top + 234f, 88f, 38f);
    Rect ShowcasePrev() => new Rect(left + 12f, bottom - 70f, 44f, 44f);
    Rect ShowcaseNext() => new Rect(left + 64f, bottom - 70f, 44f, 44f);
    Rect ShowcasePlay() => new Rect(right - 92f, bottom - 70f, 80f, 44f);
    Rect MechanicHelpButton() => new Rect(right - 34f, top + 156f, 34f, 34f);
    Rect ActiveGhostPillRect(int stage)
    {
        float pw = stage == 21 ? 166f : (stage == 14 ? 150f : 134f);
        return new Rect(right - pw, top + 156f, pw, 36f);
    }

#if INTERLOCK_QA
    public int MenuViewIndex => (int)menuView;
    public int SelectedCollection => selectedCollection;

    public Vector2 CollectionCardCenter(int idx)
    {
        Layout();
        // In unified Levels screen, chapter filters sit at FilterPill(idx + 1)
        Vector2 p = FilterPill(idx + 1).center * scale;
        return new Vector2(p.x / Screen.width, p.y / Screen.height);
    }

    public Vector2 CollectionTileCenter(int localIdx)
    {
        Layout();
        int lvIdx = selectedCollection >= 0 ? selectedCollection * 10 + localIdx : localIdx;
        Vector2 p = LevelGridTile(lvIdx).center * scale;
        return new Vector2(p.x / Screen.width, p.y / Screen.height);
    }

    public Vector2 VitrinTileCenter(int levelIdx)
    {
        Layout();
        Vector2 p = VitrinTile(levelIdx).center * scale;
        return new Vector2(p.x / Screen.width, p.y / Screen.height);
    }

    public Vector2 ActionCenter(string action)
    {
        Layout();
        Rect r;
        if (action=="undo") r = undo;
        else switch (action)
        {
            case "first": r = LevelGridTile(0); break;
            case "continue": r = ContinueButton(); break;
            case "levelsMenu": r = LevelsMenuButton(); break;
            case "filterAll": r = FilterPill(0); break;
            case "settings": r = SettingsButton(); break;
            case "menuClose": r = MenuCloseButton(); break;
            case "menuBack": r = MenuBackButton(); break;
            case "daily": r = DailyButton(); break;
            case "showcase": r = ShowcaseButton(); break;
            case "showcasePrev": r = ShowcasePrev(); break;
            case "showcaseNext": r = ShowcaseNext(); break;
            case "showcasePlay": r = ShowcasePlay(); break;
            case "lang": r = LangToggle(); break;
            case "copyLog": r = CopyLogButton(); break;
            case "mechanicHelp": r = MechanicHelpButton(); break;
            case "reset": r = reset; break;
            case "hint": r = hint; break;
            case "view": r = viewButton; break;
            case "mute": r = muteButton; break;
            case "levels": r = game != null && game.LevelMenu ? MenuCloseButton() : levelsButton; break;
            case "next": r = next; break;
            default: r = replay; break;
        }
        Vector2 p = r.center * scale;
        return new Vector2(p.x / Screen.width, p.y / Screen.height);
    }
#endif

    public void HandleMenuPointerBegin(Vector2 screenPoint)
    {
        Layout();
        Vector2 p = ToGui(screenPoint);
        menuPointerDown = true;
        menuDragging = false;
        menuPointerStart = p;
        menuPointerLast = p;
    }

    public void HandleMenuPointerDrag(Vector2 screenPoint)
    {
        if (!menuPointerDown) return;
        Layout();
        Vector2 p = ToGui(screenPoint);
        float dy = p.y - menuPointerLast.y;
        menuPointerLast = p;
        if (!menuDragging && (p - menuPointerStart).sqrMagnitude >= 10f * 10f)
            menuDragging = true;
        if (menuDragging)
        {
            if (menuView == MenuView.Collection)
                collectionScrollY = Mathf.Clamp(collectionScrollY - dy, 0f, MaxCollectionScroll());
            else if (menuView == MenuView.Vitrin)
                vitrinScrollY = Mathf.Clamp(vitrinScrollY - dy, 0f, MaxVitrinScroll());
        }
    }

    public void HandleMenuScroll(float deltaY)
    {
        Layout();
        if (menuView == MenuView.Collection)
            collectionScrollY = Mathf.Clamp(collectionScrollY - deltaY, 0f, MaxCollectionScroll());
        else if (menuView == MenuView.Vitrin)
            vitrinScrollY = Mathf.Clamp(vitrinScrollY - deltaY, 0f, MaxVitrinScroll());
    }

    public void HandleMenuPointerEnd(Vector2 screenPoint)
    {
        if (!menuPointerDown) return;
        bool wasDragging = menuDragging;
        menuPointerDown = false;
        menuDragging = false;
        if (!wasDragging)
            HandleMenuTap(screenPoint);
    }

    void HandleMenuTap(Vector2 screenPoint)
    {
        Layout();
        Vector2 p = ToGui(screenPoint);
        if (CinematicMode.IsBuildEnabled && menuView == MenuView.Home && new Rect(left - 4, top, 36, 40).Contains(p)
            && game.Cinematic != null && game.Cinematic.HandleLogoTap())
            return;

        if (menuView == MenuView.Home)
        {
            if (MenuCloseButton().Contains(p)) { game.Feedback?.PlayUiTap(); game.ToggleLevels(); }
            else if (SettingsButton().Contains(p)) { menuView = MenuView.Settings; game.Feedback?.PlayUiTap(); }
            else if (ContinueButton().Contains(p)) { game.Feedback?.PlayUiTap(); game.ContinueNormal(); }
            else if (LevelsMenuButton().Contains(p))
            {
                selectedCollection = -1;
                collectionScrollY = 0f;
                menuView = MenuView.Collection;
                game.Feedback?.PlayUiTap();
            }
            else if (DailyButton().Contains(p)) { game.Feedback?.PlayUiTap(); game.StartDailyLock(); }
            else if (ShowcaseButton().Contains(p)) { vitrinScrollY = 0f; menuView = MenuView.Vitrin; game.Feedback?.PlayUiTap(); }
        }
        else if (menuView == MenuView.Collection)
        {
            if (MenuBackButton().Contains(p)) { menuView = MenuView.Home; game.Feedback?.PlayUiTap(); return; }
            for (int f = 0; f < 4; f++)
            {
                if (FilterPill(f).Contains(p))
                {
                    selectedCollection = f - 1;
                    collectionScrollY = 0f;
                    game.Feedback?.PlayUiTap();
                    return;
                }
            }
            if (p.y >= LevelsViewportTop && p.y <= ScrollViewportBottom)
            {
                int startIdx = selectedCollection >= 0 ? selectedCollection * 10 : 0;
                int endIdx = selectedCollection >= 0 ? Mathf.Min(game.Levels.Length, startIdx + 10) : game.Levels.Length;
                for (int lvIdx = startIdx; lvIdx < endIdx; lvIdx++)
                {
                    if (LevelGridTile(lvIdx).Contains(p))
                    {
                        menuView = MenuView.Home;
                        game.Feedback?.PlayUiTap();
                        game.LoadLevel(lvIdx);
                        break;
                    }
                }
            }
        }
        else if (menuView == MenuView.Vitrin)
        {
            if (MenuBackButton().Contains(p)) { menuView = MenuView.Home; game.Feedback?.PlayUiTap(); }
            else if (p.y >= VitrinViewportTop && p.y <= ScrollViewportBottom)
            {
                for (int i = 0; i < game.Levels.Length; i++)
                {
                    if (VitrinTile(i).Contains(p))
                    {
                        if (game.Completed(i))
                            game.OpenShowcaseAt(i);
                        else
                            game.Feedback?.PlayFixedThud();
                        break;
                    }
                }
            }
        }
        else if (menuView == MenuView.Settings)
        {
            if (MenuBackButton().Contains(p)) { menuView = MenuView.Home; game.Feedback?.PlayUiTap(); }
            else if (MenuCloseButton().Contains(p)) { menuView = MenuView.Home; game.Feedback?.PlayUiTap(); game.ToggleLevels(); }
            else if (LangToggle().Contains(p)) game.ToggleLanguage();
            else if (SettingsMuteButton().Contains(p)) game.ToggleMute();
            else if (CopyLogButton().Contains(p)) game.CopyAnalyticsLog();
        }
    }

    public bool ActionAt(Vector2 screenPoint)
    {
        Layout();
        var p = new Vector2(screenPoint.x, Screen.height - screenPoint.y) / scale;
        if (game.Cinematic != null && game.Cinematic.Active)
            return game.Cinematic.HandleTouch(p, left, right, bottom);
        if (CinematicMode.IsBuildEnabled && new Rect(left - 4, top - 2, 36, 40).Contains(p) && game.Cinematic != null && game.Cinematic.HandleLogoTap())
            return true;
        if (levelsButton.Contains(p))
        {
            menuView = game.ShowcaseMode ? MenuView.Vitrin : MenuView.Home;
            game.Feedback?.PlayUiTap();
            game.ToggleLevels();
            return true;
        }
        if (muteButton.Contains(p)) { game.ToggleMute(); return true; }
        if (game.LevelMenu)
        {
            HandleMenuTap(screenPoint);
            return true;
        }
        if (game.ShowcaseMode)
        {
            if (ShowcasePrev().Contains(p)) { game.StepShowcase(-1); return true; }
            if (ShowcaseNext().Contains(p)) { game.StepShowcase(1); return true; }
            if (ShowcasePlay().Contains(p)) { game.ExitShowcase(true); return true; }
            if (viewButton.Contains(p)) { game.ResetView(); return true; }
            if (reset.Contains(p)) { menuView = MenuView.Vitrin; game.ExitShowcase(false); return true; }
            return !StageContains(p);
        }
        if (game.HasMechanicHelp)
        {
            if (game.MechanicHelpOpen && ActiveGhostPillRect(game.LevelPrimaryMechanicStage).Contains(p))
            {
                game.ToggleMechanicHelp();
                return true;
            }
            if (!game.MechanicHelpOpen && game.OnboardingStage == 0 && MechanicHelpButton().Contains(p))
            {
                game.ToggleMechanicHelp();
                return true;
            }
        }
        if (game.Won && game.CanReassemble && reassemble.Contains(p)) { game.Reassemble(); return true; }
        if (game.Won && game.PlayingDaily && next.Contains(p)) { game.ContinueNormal(); return true; }
        if (game.Won && game.HasNext && next.Contains(p)) { game.LoadLevel(game.LevelIndex + 1); return true; }
        if (game.Won && replay.Contains(p)) { game.Restart(); return true; }
        if (reset.Contains(p)) { game.RequestRestart(); return true; }
        if (viewButton.Contains(p)) { game.ResetView(); return true; }
        if (!game.Won && game.CanUndo && undo.Contains(p)) { game.Undo(); return true; }
        if (!game.Won && game.HintsAvailable && hint.Contains(p)) { game.Hint(); return true; }
        return !StageContains(p);
    }

    bool StageContains(Vector2 point)
    {
        if (game.Cinematic != null && game.Cinematic.Active)
            return game.Cinematic.PanelHidden || point.y < bottom - 96f;
        return point.x >= left - 15 && point.x <= right + 15 && point.y >= top + 143 &&
            point.y <= bottom - (game.Won ? 152 : 94);
    }

    public bool IsStage(Vector2 screenPoint)
    {
        Layout();
        return StageContains(ToGui(screenPoint));
    }

    Vector2 ToGui(Vector2 point) => new Vector2(point.x, Screen.height - point.y) / scale;

    public bool GuideAt(Vector2 screenPoint) => GuideAt(screenPoint, out _);

    public bool GuideAt(Vector2 screenPoint, out int axisSlot)
    {
        axisSlot = 0;
        if (game.Selected < 0 || game.Won) return false;
        Layout();
        Vector2 pt = ToGui(screenPoint);
        if (game.HintTarget.HasValue)
        {
            int slot = game.HintAxisSlot;
            GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
            Vector2 delta = pt - origin;
            float projected = Vector2.Dot(delta, direction);
            float sign = HintSign();
            float low = Mathf.Min(0, 42 * sign);
            float high = Mathf.Max(0, 42 * sign);
            Vector2 nearest = direction * Mathf.Clamp(projected, low, high);
            axisSlot = slot;
            return (delta - nearest).sqrMagnitude <= 25f * 25f;
        }
        int axes = game.Puzzle.AxisCount(game.Selected);
        float bestDistSq = 25f * 25f;
        bool hit = false;
        for (int slot = 0; slot < axes; slot++)
        {
            GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
            Vector2 delta = pt - origin;
            float projected = Vector2.Dot(delta, direction);
            Vector2 nearest = direction * Mathf.Clamp(projected, -49f, 49f);
            float distSq = (delta - nearest).sqrMagnitude;
            if (distSq <= bestDistSq)
            {
                bestDistSq = distSq;
                axisSlot = slot;
                hit = true;
            }
        }
        return hit;
    }

    static void Box(Rect r, Color c, float radius = 0)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
    }

    static void CardFrame(Rect r, Color fill, float radius)
    {
        Box(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), borderSoft, radius + 1f);
        Box(r, fill, radius);
    }

    static void DrawThumb(Rect r, Texture2D tex, float radius)
    {
        Box(r, cream, radius);
        if (tex != null)
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true, 0f, Color.white, 0f, radius);
    }

    static void DrawLockGlyph(Rect r, Color c, float s = 1f)
    {
        Vector2 ctr = r.center;
        Box(new Rect(ctr.x - 7f * s, ctr.y - 1f * s, 14f * s, 11f * s), c, 2.5f * s);
        Line(new Vector2(ctr.x - 4f * s, ctr.y - 1f * s), new Vector2(ctr.x - 4f * s, ctr.y - 6.5f * s), c, 2f * s);
        Line(new Vector2(ctr.x + 4f * s, ctr.y - 1f * s), new Vector2(ctr.x + 4f * s, ctr.y - 6.5f * s), c, 2f * s);
        Line(new Vector2(ctr.x - 4f * s, ctr.y - 6.5f * s), new Vector2(ctr.x + 4f * s, ctr.y - 6.5f * s), c, 2f * s);
    }

    static void DrawGridIcon(Rect r, Color c)
    {
        Vector2 ctr = r.center;
        float b = 6.5f, g = 3f;
        Box(new Rect(ctr.x - b - g * .5f, ctr.y - b - g * .5f, b, b), c, 2f);
        Box(new Rect(ctr.x + g * .5f, ctr.y - b - g * .5f, b, b), c, 2f);
        Box(new Rect(ctr.x - b - g * .5f, ctr.y + g * .5f, b, b), c, 2f);
        Box(new Rect(ctr.x + g * .5f, ctr.y + g * .5f, b, b), c, 2f);
    }

    static void Line(Vector2 a, Vector2 b, Color c, float weight = 1)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < .001f) return;
        Matrix4x4 old = GUI.matrix;
        Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(a.x, a.y, 0), rotation, Vector3.one);
        Box(new Rect(0, -weight / 2, d.magnitude, weight), c, weight / 2);
        GUI.matrix = old;
    }

    void Text(Rect r, string s, int size, Color color, bool heavy = false, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        if (type == null) type = new GUIStyle();
        type.font = heavy ? bold : regular;
        type.fontSize = Mathf.RoundToInt(size * scale);
        type.alignment = anchor;
        type.normal.textColor = color;
        type.clipping = TextClipping.Clip;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        GUI.Label(new Rect(r.x * scale, r.y * scale, r.width * scale, r.height * scale), s, type);
        GUI.matrix = old;
    }

    static void Mark(float x, float y)
    {
        Line(new Vector2(x + 1, y + 16), new Vector2(x + 16, y + 7), StudioArt.ColorOf(0), 6);
        Line(new Vector2(x + 9, y + 22), new Vector2(x + 24, y + 13), StudioArt.ColorOf(1), 6);
        Line(new Vector2(x + 17, y + 16), new Vector2(x + 17, y + 1), StudioArt.ColorOf(2), 6);
    }

    void ResetIcon()
    {
        bool armed = game.ResetArmed;
        Box(reset, armed ? solution : new Color(.99f, .985f, .96f, .85f), 22);
        Color fg = armed ? snow : ink;
        var c = reset.center;
        Vector2 last = c;
        for (int j = 0; j <= 23; j++)
        {
            float a = (-132 + j * (286f / 23)) * Mathf.Deg2Rad;
            Vector2 pt = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8.4f;
            if (j > 0) Line(last, pt, fg, 1.8f); last = pt;
        }
        Vector2 tip = c + new Vector2(-6, -6);
        Line(tip, tip + new Vector2(.4f, -4.8f), fg, 1.8f);
        Line(tip, tip + new Vector2(4.9f, .2f), fg, 1.8f);
    }

    void MuteIcon()
    {
        bool mutedAudio = game.Muted;
        Box(muteButton, new Color(.99f, .985f, .96f, .85f), 22);
        var c = muteButton.center;
        Color fg = mutedAudio ? mutedColor() : ink;
        Box(new Rect(c.x - 8f, c.y - 3f, 4.5f, 6f), fg, 1f);
        Line(new Vector2(c.x - 3.5f, c.y - 3f), new Vector2(c.x + 1.5f, c.y - 6.5f), fg, 2.2f);
        Line(new Vector2(c.x - 3.5f, c.y + 3f), new Vector2(c.x + 1.5f, c.y + 6.5f), fg, 2.2f);
        Line(new Vector2(c.x + 1.5f, c.y - 6.5f), new Vector2(c.x + 1.5f, c.y + 6.5f), fg, 2.2f);
        if (mutedAudio)
        {
            Line(new Vector2(c.x + 4.5f, c.y - 3.5f), new Vector2(c.x + 9.5f, c.y + 3.5f), fg, 2f);
            Line(new Vector2(c.x + 9.5f, c.y - 3.5f), new Vector2(c.x + 4.5f, c.y + 3.5f), fg, 2f);
        }
        else
        {
            Line(new Vector2(c.x + 4.8f, c.y - 3.2f), new Vector2(c.x + 5.8f, c.y), fg, 1.7f);
            Line(new Vector2(c.x + 5.8f, c.y), new Vector2(c.x + 4.8f, c.y + 3.2f), fg, 1.7f);
            Line(new Vector2(c.x + 7.8f, c.y - 5.5f), new Vector2(c.x + 9.2f, c.y), fg, 1.7f);
            Line(new Vector2(c.x + 9.2f, c.y), new Vector2(c.x + 7.8f, c.y + 5.5f), fg, 1.7f);
        }
    }

    static Color mutedColor() => StudioArt.Hex("7A8884");

    void UndoButton()
    {
        bool active = game.CanUndo;
        Box(undo, new Color(.98f, .98f, .94f, active ? .14f : .06f), 22);
        Color fg = active ? snow : new Color(.82f, .88f, .85f, .38f);
        var c = undo.center;
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x + 3f, c.y - 2.5f), fg, 2f);
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x - 2.5f, c.y - 6.5f), fg, 2f);
        Line(new Vector2(c.x - 6.5f, c.y - 2.5f), new Vector2(c.x - 2.5f, c.y + 1.5f), fg, 2f);
        Vector2 last = new Vector2(c.x + 3f, c.y - 2.5f);
        for (int j = 1; j <= 8; j++)
        {
            float a = (-90f + j * (180f / 8f)) * Mathf.Deg2Rad;
            Vector2 pt = new Vector2(c.x + 3f, c.y + 2f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f;
            Line(last, pt, fg, 2f);
            last = pt;
        }
        Line(last, new Vector2(c.x - 3.5f, c.y + 6.5f), fg, 2f);
    }

    void Arrow(Vector2 origin, Vector2 direction, float length, Color color, bool available)
    {
        Vector2 end = origin + direction * length;
        Vector2 cross = new Vector2(-direction.y, direction.x);
        if (available) Line(origin, end, color, 3.5f);
        else for (int i = 0; i < 3; i++)
            Line(origin + direction * (3 + i * 9), origin + direction * (8 + i * 9), color, 2f);
        Line(end, end - direction * 10 + cross * 7, color, 3.3f);
        Line(end, end - direction * 10 - cross * 7, color, 3.3f);
        if (!available) Line(end - direction * 11 + cross * 7, end - direction * 11 - cross * 7, color, 2.4f);
    }

    void GuideGeometry(int i, int axisSlot, out Vector3 screen, out Vector2 origin, out Vector2 direction)
    {
        var center = game.Studio.PieceBounds(i).center;
        screen = game.Studio.Lens.WorldToScreenPoint(center);
        var axis = game.Studio.GuideAxis(i, axisSlot);
        direction = new Vector2(axis.X, -axis.Y).normalized;
        origin = ToGui(screen);
        origin.x = Mathf.Clamp(origin.x, left + 56, right - 56);
        origin.y = Mathf.Clamp(origin.y, top + 204, bottom - 160);
    }

    float HintSign() => Mathf.Sign(game.HintTarget.Value - game.Puzzle.Offset(game.Selected, game.HintAxisSlot));

    void Direction()
    {
        int i = game.Selected;
        if (i < 0 || game.Won) return;
        if (game.HintTarget.HasValue)
        {
            int slot = game.HintAxisSlot;
            GuideGeometry(i, slot, out Vector3 screen, out Vector2 origin, out Vector2 direction);
            float delta = game.HintTarget.Value - game.Puzzle.Offset(i, slot);
            Vector2 end = direction * HintSign();
            Line(origin, end * 42 + origin, paper, 9);
            Arrow(origin, end, 42, solution, true);
            if (!game.Puzzle.CanExit(i, slot, delta > 0 ? 1 : -1))
            {
                Vector2 projected = game.Studio.AxisPixels(i, slot);
                Vector2 target = new Vector2(screen.x + projected.x * delta,
                    Screen.height - screen.y - projected.y * delta) / scale;
                if (target.x >= left && target.x <= right && target.y >= top + 170 && target.y < bottom - 120)
                {
                    Box(new Rect(target.x - 7, target.y - 7, 14, 14), paper, 7);
                    Box(new Rect(target.x - 4, target.y - 4, 8, 8), solution, 4);
                }
            }
            return;
        }

        int axes = game.Puzzle.AxisCount(i);
        GuideGeometry(i, 0, out _, out Vector2 baseOrigin, out _);
        Box(new Rect(baseOrigin.x - 7, baseOrigin.y - 7, 14, 14), paper, 7);
        for (int slot = 0; slot < axes; slot++)
        {
            GuideGeometry(i, slot, out _, out Vector2 origin, out Vector2 direction);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 dir = direction * sign;
                bool available = game.Puzzle.CanSlide(i, slot, sign);
                Line(origin + dir * 10, origin + dir * 49, paper, 9);
                Arrow(origin + dir * 10, dir, 39, available ? guide : blocked, available);
            }
        }
    }

    // Contextual, touch-through visual tutorials drawn directly over/beside the 3D puzzle
    // so players learn fixed anchors, partial parking, and 2-axis L-slides without reading text.
    void DrawOnboarding()
    {
        int stage = game.OnboardingStage;
        if (stage == 0)
        {
            if (game.HasMechanicHelp)
            {
                Rect q = MechanicHelpButton();
                Box(q, new Color(.99f, .985f, .96f, .82f), 17f);
                Text(q, "?", 15, muted, true, TextAnchor.MiddleCenter);
            }
            return;
        }
        float t = Time.unscaledTime;

        if (stage == 1)
        {
            // World-space curved 360 orbit finger cue right beneath the puzzle
            Vector2 orbitCenter = new Vector2((left + right) * .5f, bottom - 178f);
            Vector2 prev = Vector2.zero;
            for (int j = 0; j <= 18; j++)
            {
                float a = (-145f + j * (290f / 18f)) * Mathf.Deg2Rad;
                Vector2 pt = orbitCenter + new Vector2(Mathf.Cos(a) * 44f, Mathf.Sin(a) * 14f);
                if (j > 0) Line(prev, pt, new Color(.13f, .25f, .24f, .26f), 2.5f);
                prev = pt;
            }
            float ang = Mathf.Sin(t * 2.1f) * 1.45f;
            Vector2 finger = orbitCenter + new Vector2(Mathf.Cos(ang) * 44f, Mathf.Sin(ang) * 14f);
            Box(new Rect(finger.x - 10f, finger.y - 10f, 20f, 20f), new Color(.12f, .36f, .34f, .25f), 10f);
            Box(new Rect(finger.x - 5.5f, finger.y - 5.5f, 11f, 11f), guide, 5.5f);

            Rect pill = ActiveGhostPillRect(1);
            Box(pill, new Color(.99f, .985f, .96f, .88f), 18f);
            Text(pill, GameLocale.T("onboard_orbit"), 13, ink, true, TextAnchor.MiddleCenter);
            return;
        }

        if (stage == 2)
        {
            int freePiece = -1;
            for (int i = 0; i < game.Level.pieces.Length; i++)
            {
                if (!game.Puzzle.Removed(i) && (game.Puzzle.CanExit(i, -1) || game.Puzzle.CanExit(i, 1)))
                {
                    freePiece = i;
                    break;
                }
            }
            if (freePiece < 0) return;
            Vector3 screen = game.Studio.Lens.WorldToScreenPoint(game.Studio.PieceBounds(freePiece).center);
            Vector2 center = ToGui(screen);
            if (screen.z <= 0f || !StageContains(center)) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
            float size = Mathf.Lerp(28f, 44f, pulse);
            float alpha = Mathf.Lerp(0.75f, 0.22f, pulse);
            Box(new Rect(center.x - size * .5f, center.y - size * .5f, size, size), new Color(.67f, .39f, .09f, alpha), size * .5f);
            float inner = size - 6f;
            Box(new Rect(center.x - inner * .5f, center.y - inner * .5f, inner, inner), new Color(.99f, .985f, .96f, alpha * .75f), inner * .5f);
            return;
        }

        if (stage == 11)
        {
            // World-space contextual visual: padlock emblem directly on fixed anchor + gentle movable pulse
            int anc = game.TutorialAnchorIndex;
            if (anc >= 0)
            {
                Vector3 scr = game.Studio.Lens.WorldToScreenPoint(game.Studio.PieceBounds(anc).center);
                Vector2 ctr = ToGui(scr);
                if (scr.z > 0f && StageContains(ctr))
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                    float ringSz = Mathf.Lerp(38f, 48f, pulse);
                    Box(new Rect(ctr.x - ringSz * .5f, ctr.y - ringSz * .5f, ringSz, ringSz),
                        new Color(.49f, .44f, .38f, Mathf.Lerp(0.32f, 0.12f, pulse)), ringSz * .5f);
                    Box(new Rect(ctr.x - 16f, ctr.y - 16f, 32f, 32f), new Color(.98f, .97f, .94f, .92f), 16f);
                    DrawLockGlyph(new Rect(ctr.x - 10f, ctr.y - 9f, 20f, 20f), StudioArt.Hex("6B6359"), 0.92f);
                }
            }
            int mov = game.TutorialMovableIndex;
            if (mov >= 0 && game.Selected < 0)
            {
                Vector3 scr = game.Studio.Lens.WorldToScreenPoint(game.Studio.PieceBounds(mov).center);
                Vector2 ctr = ToGui(scr);
                if (scr.z > 0f && StageContains(ctr))
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.8f);
                    float sz = Mathf.Lerp(22f, 34f, pulse);
                    Box(new Rect(ctr.x - sz * .5f, ctr.y - sz * .5f, sz, sz),
                        new Color(.12f, .52f, .49f, Mathf.Lerp(0.45f, 0.14f, pulse)), sz * .5f);
                }
            }
            Rect pill = ActiveGhostPillRect(11);
            Box(pill, new Color(.99f, .985f, .96f, .90f), 18f);
            DrawLockGlyph(new Rect(pill.x + 12f, pill.center.y - 8f, 16f, 16f), StudioArt.Hex("7B7268"), 0.8f);
            Text(new Rect(pill.x + 34f, pill.y, pill.width - 40f, pill.height), GameLocale.T("onboard_anchor"), 13, ink, true);
            return;
        }

        if (stage == 14)
        {
            // World-space contextual visual: halfway-park ghost rail aligned with a slidable piece (non-spoiler)
            int mov = game.TutorialMovableIndex;
            if (mov >= 0)
            {
                GuideGeometry(mov, 0, out _, out Vector2 origin, out Vector2 dir);
                int sign = game.Puzzle.CanSlide(mov, 0, 1) ? 1 : -1;
                Vector2 d = dir * sign;
                Vector2 a = origin + d * 12f;
                Vector2 b = origin + d * 56f;
                Vector2 notch = Vector2.Lerp(a, b, 0.72f);
                Vector2 perp = new Vector2(-d.y, d.x);
                Line(a, b, new Color(.99f, .98f, .95f, .88f), 10f);
                Line(a, b, new Color(.13f, .25f, .24f, .34f), 3f);
                Line(notch - perp * 8f, notch + perp * 8f, solution, 3f);
                float cyc = (t * 0.75f) % 1.4f;
                float u = cyc < 0.7f ? cyc / 0.7f : (cyc < 1.05f ? 1f : 1f - (cyc - 1.05f) / 0.35f);
                float ease = u * u * (3f - 2f * u);
                Vector2 dot = Vector2.Lerp(a, notch, ease);
                Box(new Rect(dot.x - 8f, dot.y - 8f, 16f, 16f), new Color(.99f, .98f, .95f, .92f), 8f);
                Box(new Rect(dot.x - 5f, dot.y - 5f, 10f, 10f), guide, 5f);
            }
            Rect pill = ActiveGhostPillRect(14);
            Box(pill, new Color(.99f, .985f, .96f, .90f), 18f);
            float railX = pill.x + 12f, railY = pill.center.y;
            Line(new Vector2(railX, railY), new Vector2(railX + 24f, railY), new Color(.13f, .25f, .24f, .32f), 2f);
            Line(new Vector2(railX + 14f, railY - 5f), new Vector2(railX + 14f, railY + 5f), solution, 2f);
            float cycle = Mathf.PingPong(t * 0.9f, 1f);
            float easeP = cycle * cycle * (3f - 2f * cycle);
            float dotX = Mathf.Lerp(railX + 1f, railX + 14f, easeP);
            Box(new Rect(dotX - 3.5f, railY - 3.5f, 7f, 7f), guide, 3.5f);
            Text(new Rect(pill.x + 42f, pill.y, pill.width - 48f, pill.height), GameLocale.T("onboard_captive"), 13, ink, true);
            return;
        }

        if (stage == 21)
        {
            // World-space contextual visual: animated L-path tracing BOTH real projected axes of the 2-axis piece!
            int dual = game.TutorialDualAxisIndex;
            if (dual >= 0)
            {
                GuideGeometry(dual, 0, out _, out Vector2 origin, out Vector2 dir0);
                GuideGeometry(dual, 1, out _, out _, out Vector2 dir1);
                int s0 = game.Puzzle.CanSlide(dual, 0, 1) ? 1 : -1;
                int s1 = game.Puzzle.CanSlide(dual, 1, 1) ? 1 : -1;
                Vector2 p0 = origin;
                Vector2 p1 = origin + dir0 * (s0 * 38f);
                Vector2 p2 = p1 + dir1 * (s1 * 38f);
                Line(p0, p1, new Color(.99f, .98f, .95f, .88f), 10f);
                Line(p1, p2, new Color(.99f, .98f, .95f, .88f), 10f);
                Line(p0, p1, new Color(.13f, .25f, .24f, .42f), 3f);
                Line(p1, p2, new Color(.13f, .25f, .24f, .42f), 3f);
                Box(new Rect(p1.x - 4.5f, p1.y - 4.5f, 9f, 9f), solution, 4.5f);
                float cyc = (t * 0.68f) % 1.35f;
                Vector2 dot = cyc < 0.5f ? Vector2.Lerp(p0, p1, cyc / 0.5f) :
                              cyc < 1.0f ? Vector2.Lerp(p1, p2, (cyc - 0.5f) / 0.5f) : p2;
                Box(new Rect(dot.x - 8.5f, dot.y - 8.5f, 17f, 17f), new Color(.99f, .98f, .95f, .92f), 8.5f);
                Box(new Rect(dot.x - 5.5f, dot.y - 5.5f, 11f, 11f), guide, 5.5f);
            }
            Rect pill = ActiveGhostPillRect(21);
            Box(pill, new Color(.99f, .985f, .96f, .90f), 18f);
            Vector2 g0 = new Vector2(pill.x + 14f, pill.center.y - 6f);
            Vector2 g1 = new Vector2(pill.x + 28f, pill.center.y - 6f);
            Vector2 g2 = new Vector2(pill.x + 28f, pill.center.y + 7f);
            Line(g0, g1, new Color(.13f, .25f, .24f, .35f), 2f);
            Line(g1, g2, new Color(.13f, .25f, .24f, .35f), 2f);
            float cycP = (t * 0.65f) % 1.3f;
            Vector2 dotP = cycP < 0.5f ? Vector2.Lerp(g0, g1, cycP / 0.5f) :
                           cycP < 1.0f ? Vector2.Lerp(g1, g2, (cycP - 0.5f) / 0.5f) : g2;
            Box(new Rect(dotP.x - 3.5f, dotP.y - 3.5f, 7f, 7f), guide, 3.5f);
            Text(new Rect(pill.x + 38f, pill.y, pill.width - 44f, pill.height), GameLocale.T("onboard_corner"), 13, ink, true);
        }
    }

    void DrawContact()
    {
        float strength = game.Feedback.Strength;
        if (strength <= 0f) return;
        Vector3 screen = game.Studio.Lens.WorldToScreenPoint(game.Feedback.Point);
        Vector2 center = ToGui(screen);
        if (screen.z <= 0f || !StageContains(center)) return;
        float size = Mathf.Lerp(26f, 12f, strength);
        Color ring = new Color(.11f, .55f, .52f, strength);
        Box(new Rect(center.x - size / 2, center.y - size / 2, size, size), ring, size / 2);
        float core = size - 4;
        Box(new Rect(center.x - core / 2, center.y - core / 2, core, core), new Color(.98f, 1f, .98f, strength), core / 2);
    }

#if INTERLOCK_QA
    public Vector2 GuideCenter()
    {
        Layout();
        int slot = game.HintTarget.HasValue ? game.HintAxisSlot : 0;
        GuideGeometry(game.Selected, slot, out _, out Vector2 origin, out Vector2 direction);
        Vector2 point = (origin + direction * (game.HintTarget.HasValue ? HintSign() * 32f : 34f)) * scale;
        return new Vector2(point.x / Screen.width, point.y / Screen.height);
    }
#endif

    void PageNavButton(Rect rect, string symbol, bool enabled)
    {
        Color bg = enabled ? stoneHover : new Color(.92f, .91f, .87f, .45f);
        Color fg = enabled ? ink : new Color(.13f, .25f, .24f, .25f);
        Box(rect, bg, 19);
        Text(new Rect(rect.x, rect.y - 2, rect.width, rect.height), symbol, 26, fg, true, TextAnchor.MiddleCenter);
    }

    // Independent Full-Screen Cream Navigation — hides all gameplay chrome completely.
    void DrawFullScreenMenu()
    {
        Color prevColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(menuAlpha));
        float fullW = Screen.width / scale + 2f;
        float fullH = Screen.height / scale + 2f;
        Box(new Rect(-1f, -1f, fullW, fullH), cream, 0f);

        if (menuView == MenuView.Home) DrawMenuHome();
        else if (menuView == MenuView.Collection) DrawMenuLevels();
        else if (menuView == MenuView.Vitrin) DrawMenuVitrin();
        else DrawMenuSettings();
        GUI.color = prevColor;
    }

    void DrawMenuHome()
    {
        float width = right - left;

        // 1. Brand Identity & Settings Header
        Mark(left, top + 9f);
        Text(new Rect(left + 32f, top + 2f, 110f, 38f), "Geçme", 25, ink, true);

        Rect setRect = SettingsButton();
        Box(setRect, stone, 19f);
        Text(setRect, GameLocale.T("settings"), 13, ink, true, TextAnchor.MiddleCenter);

        Rect closeRect = MenuCloseButton();
        Box(closeRect, paper, 19f);
        Text(closeRect, GameLocale.T("close"), 13, ink, true, TextAnchor.MiddleCenter);

        Box(new Rect(left, top + 52f, width, 1f), borderSoft);

        // 2. Dominant Hero Card: Active Puzzle Thumbnail + Large Level Number + Title + Primary Play/Continue CTA
        Rect hero = ContinueButton();
        Box(hero, ink, 24f);
        int continueIdx = game.ContinueTargetIndex;
        TableData activeLv = (game.Levels != null && continueIdx >= 0 && continueIdx < game.Levels.Length)
            ? game.Levels[continueIdx] : game.Level;

        Rect heroThumb = new Rect(hero.x + 18f, hero.y + 18f, 126f, 126f);
        DrawThumb(heroThumb, activeLv != null ? ThumbOf(activeLv.id) : null, 18f);

        float tx = heroThumb.xMax + 18f;
        float tw = hero.xMax - 18f - tx;
        string bigNum = "#" + (continueIdx + 1).ToString("00");
        Text(new Rect(tx, hero.y + 20f, 76f, 44f), bigNum, 36, snow, true);
        Text(new Rect(tx + 72f, hero.y + 32f, tw - 72f, 26f), "/ " + game.Levels.Length, 16, new Color(.74f, .86f, .82f), true);

        string title = activeLv != null ? GameLocale.LevelTitle(activeLv) : "";
        Text(new Rect(tx, hero.y + 70f, tw, 32f), title, 21, snow, true);

        string subLine = activeLv != null ? GameLocale.CollectionName(activeLv.collection) : "";
        if (game.Mode == GameMode.Normal && game.LevelIndex == continueIdx && !game.Won && (game.Freed > 0 || game.UndoCount > 0))
            subLine = GameLocale.F("freed_fmt", game.Freed, game.MovableCount);
        Text(new Rect(tx, hero.y + 106f, tw, 24f), subLine, 13, new Color(.78f, .89f, .85f));

        // Full-width crisp ivory CTA button inside Hero card
        Rect cta = new Rect(hero.x + 18f, hero.yMax - 68f, hero.width - 36f, 50f);
        Box(cta, paper, 16f);
        bool freshStart = continueIdx == 0 && game.CompletedCount == 0 && game.Freed == 0 && game.UndoCount == 0;
        string ctaText = GameLocale.T(freshStart ? "play_cta" : "continue_play") + "  ›";
        Text(cta, ctaText, 18, ink, true, TextAnchor.MiddleCenter);

        // 3. Prominent Levels Action Card (Direct Access to All 30 Levels Grouped by Chapter)
        Rect lvCard = LevelsMenuButton();
        CardFrame(lvCard, paper, 20f);
        Rect iconBox = new Rect(lvCard.x + 14f, lvCard.y + 16f, 44f, 44f);
        Box(iconBox, stone, 13f);
        DrawGridIcon(iconBox, ink);
        Text(new Rect(iconBox.xMax + 14f, lvCard.y + 14f, lvCard.width - 110f, 26f), GameLocale.T("levels"), 18, ink, true);
        Text(new Rect(iconBox.xMax + 14f, lvCard.y + 40f, lvCard.width - 110f, 22f),
            GameLocale.F("all_levels_sub", game.CompletedCount, game.Levels.Length), 13, muted);
        Text(new Rect(lvCard.xMax - 34f, lvCard.y, 24f, lvCard.height), "›", 24, ink, true, TextAnchor.MiddleCenter);

        // 4. Subordinate Secondary Row: Daily Puzzle & My Collection
        Rect dailyRect = DailyButton();
        bool dailyDone = game.DailyCompleted;
        if (dailyDone) Box(dailyRect, StudioArt.Hex("228783"), 18f);
        else CardFrame(dailyRect, paper, 18f);
        Text(new Rect(dailyRect.x + 14f, dailyRect.y + 12f, dailyRect.width - 28f, 24f),
            GameLocale.T(dailyDone ? "daily_done" : "daily_lock"), 14, dailyDone ? snow : ink, true);
        Text(new Rect(dailyRect.x + 14f, dailyRect.y + 38f, dailyRect.width - 28f, 20f),
            "#" + (game.DailyLevelIndex + 1) + " · " + GameLocale.LevelTitle(game.Levels[game.DailyLevelIndex]),
            12, dailyDone ? new Color(.84f, .94f, .92f) : muted);

        Rect showRect = ShowcaseButton();
        CardFrame(showRect, paper, 18f);
        int doneCount = game.CompletedCount;
        Text(new Rect(showRect.x + 14f, showRect.y + 12f, showRect.width - 38f, 24f),
            GameLocale.T("showcase"), 14, ink, true);
        Text(new Rect(showRect.x + 14f, showRect.y + 38f, showRect.width - 38f, 20f),
            doneCount + " / " + game.Levels.Length, 12, doneCount > 0 ? guide : muted, true);
        Text(new Rect(showRect.xMax - 26f, showRect.y, 18f, showRect.height), "›", 20, muted, true, TextAnchor.MiddleCenter);
    }

    // Unified Levels Screen: All 30 visual cards grouped under Flow / Captive / Mastery headers,
    // plus optional chapter filter pills at the top so collections stay organized without blocking access.
    void DrawMenuLevels()
    {
        float width = right - left;
        int startIdx = selectedCollection >= 0 ? selectedCollection * 10 : 0;
        int endIdx = selectedCollection >= 0 ? Mathf.Min(game.Levels.Length, startIdx + 10) : game.Levels.Length;

        if (selectedCollection < 0)
        {
            for (int grp = 0; grp < CollectionIds.Length; grp++)
            {
                Rect hdr = GroupHeaderRect(grp);
                if (hdr.yMax < LevelsViewportTop - 8f || hdr.y > ScrollViewportBottom + 8f) continue;
                string cid = CollectionIds[grp];
                int gDone = game.CollectionCompleted(cid);
                int gTot = game.CollectionTotal(cid);
                Box(new Rect(hdr.x, hdr.y + 7f, 4f, 18f), CollectionAccents[grp], 2f);
                Text(new Rect(hdr.x + 12f, hdr.y, hdr.width - 74f, hdr.height), GameLocale.CollectionName(cid), 15, ink, true);
                Text(new Rect(hdr.xMax - 60f, hdr.y, 60f, hdr.height), gDone + "/" + gTot, 13, gDone == gTot ? guide : muted, true, TextAnchor.MiddleRight);
            }
        }

        for (int idx = startIdx; idx < endIdx; idx++)
        {
            Rect tile = LevelGridTile(idx);
            if (tile.yMax < LevelsViewportTop - 8f || tile.y > ScrollViewportBottom + 8f) continue;

            TableData lv = game.Levels[idx];
            int grp = Mathf.Clamp(idx / 10, 0, CollectionAccents.Length - 1);
            bool isCurrent = idx == game.ContinueTargetIndex;
            bool isDone = game.Completed(idx);
            if (isCurrent) Box(tile, ink, 18f);
            else CardFrame(tile, paper, 18f);

            float thumbSz = Mathf.Min(102f, tile.width - 28f);
            Rect tRect = new Rect(tile.x + (tile.width - thumbSz) * .5f, tile.y + 14f, thumbSz, thumbSz);
            DrawThumb(tRect, ThumbOf(lv.id), 12f);

            Rect numPill = new Rect(tile.x + 8f, tile.y + 8f, 30f, 20f);
            Box(numPill, isCurrent ? new Color(.98f, .98f, .94f, .20f) : stone, 10f);
            Text(numPill, (idx + 1).ToString("00"), 11, isCurrent ? snow : muted, true, TextAnchor.MiddleCenter);

            if (isDone)
            {
                float cx = tile.xMax - 17f, cy = tile.y + 18f;
                Box(new Rect(cx - 8f, cy - 8f, 16f, 16f), isCurrent ? new Color(.98f, .98f, .94f, .26f) : CollectionAccents[grp], 8f);
                Line(new Vector2(cx - 3.5f, cy), new Vector2(cx - 1f, cy + 2.8f), snow, 1.6f);
                Line(new Vector2(cx - 1f, cy + 2.8f), new Vector2(cx + 4f, cy - 2.8f), snow, 1.6f);
            }

            Text(new Rect(tile.x + 10f, tile.yMax - 32f, tile.width - 20f, 24f),
                GameLocale.LevelTitle(lv), 14, isCurrent ? snow : ink, true, TextAnchor.MiddleCenter);
        }

        float maxScroll = MaxCollectionScroll();
        if (maxScroll > 2f)
        {
            float viewH = ScrollViewportBottom - LevelsViewportTop;
            float thumbH = Mathf.Max(32f, viewH * (viewH / (viewH + maxScroll)));
            float thumbY = LevelsViewportTop + (collectionScrollY / maxScroll) * (viewH - thumbH);
            Box(new Rect(right + 7f, thumbY, 3f, thumbH), new Color(.13f, .24f, .23f, .22f), 1.5f);
        }

        // Sticky Cream Header & Bottom Mask
        float fullW = Screen.width / scale + 2f;
        Box(new Rect(-1f, -1f, fullW, LevelsViewportTop + 1f), cream, 0f);
        Box(new Rect(-1f, ScrollViewportBottom, fullW, (Screen.height / scale) - ScrollViewportBottom + 2f), cream, 0f);

        PageNavButton(MenuBackButton(), "‹", true);
        Text(new Rect(left + 54f, top + 2f, width - 122f, 36f), GameLocale.T("levels"), 22, ink, true);
        Rect prog = new Rect(right - 64f, top + 6f, 64f, 28f);
        Box(prog, stone, 14f);
        Text(prog, game.CompletedCount + " / " + game.Levels.Length, 13, game.CompletedCount == game.Levels.Length ? guide : ink, true, TextAnchor.MiddleCenter);

        // Quick-jump chapter pills (All / Flow / Captive / Mastery)
        string[] pillLabels = {
            GameLocale.T("all_filter"),
            ShortCollectionLabel(0),
            ShortCollectionLabel(1),
            ShortCollectionLabel(2)
        };
        for (int f = 0; f < 4; f++)
        {
            Rect pr = FilterPill(f);
            bool active = (selectedCollection == f - 1);
            Box(pr, active ? ink : stone, 16f);
            Text(pr, pillLabels[f], 12, active ? snow : ink, true, TextAnchor.MiddleCenter);
        }
        Box(new Rect(left, top + 89f, width, 1f), borderSoft);
    }

    static string ShortCollectionLabel(int idx)
    {
        string full = GameLocale.CollectionName(CollectionIds[idx]);
        int dot = full.IndexOf('·');
        return dot >= 0 && dot + 1 < full.Length ? full.Substring(dot + 1).Trim() : full;
    }

    void DrawMenuVitrin()
    {
        float width = right - left;
        int doneCount = game.CompletedCount;

        if (doneCount == 0)
        {
            Rect banner = new Rect(left, VitrinViewportTop + 4f - vitrinScrollY, width, 32f);
            if (banner.yMax >= VitrinViewportTop - 8f)
            {
                Box(banner, stone, 14f);
                Text(banner, GameLocale.T("vitrin_empty"), 12, muted, true, TextAnchor.MiddleCenter);
            }
        }

        for (int i = 0; i < game.Levels.Length; i++)
        {
            Rect tile = VitrinTile(i);
            if (tile.yMax < VitrinViewportTop - 8f || tile.y > ScrollViewportBottom + 8f) continue;

            TableData lv = game.Levels[i];
            bool isDone = game.Completed(i);
            int packIdx = Mathf.Clamp(i / 10, 0, CollectionAccents.Length - 1);

            if (isDone)
            {
                CardFrame(tile, paper, 15f);
                float thumbSz = Mathf.Min(78f, tile.width - 18f);
                Rect tRect = new Rect(tile.x + (tile.width - thumbSz) * .5f, tile.y + 10f, thumbSz, thumbSz);
                DrawThumb(tRect, ThumbOf(lv.id), 10f);
                Box(new Rect(tile.xMax - 14f, tile.y + 8f, 7f, 7f), CollectionAccents[packIdx], 3.5f);
                Text(new Rect(tile.x + 6f, tile.yMax - 27f, tile.width - 12f, 20f),
                    (i + 1) + " · " + GameLocale.LevelTitle(lv), 11, ink, true, TextAnchor.MiddleCenter);
            }
            else
            {
                Box(tile, stone, 15f);
                DrawLockGlyph(new Rect(tile.x, tile.y + 16f, tile.width, 64f), StudioArt.Hex("B5AFA2"));
                Text(new Rect(tile.x + 6f, tile.yMax - 27f, tile.width - 12f, 20f),
                    "#" + (i + 1).ToString("00"), 11, StudioArt.Hex("8E8A80"), true, TextAnchor.MiddleCenter);
            }
        }

        float maxScroll = MaxVitrinScroll();
        if (maxScroll > 2f)
        {
            float viewH = ScrollViewportBottom - VitrinViewportTop;
            float thumbH = Mathf.Max(32f, viewH * (viewH / (viewH + maxScroll)));
            float thumbY = VitrinViewportTop + (vitrinScrollY / maxScroll) * (viewH - thumbH);
            Box(new Rect(right + 7f, thumbY, 3f, thumbH), new Color(.13f, .24f, .23f, .22f), 1.5f);
        }

        float fullW = Screen.width / scale + 2f;
        Box(new Rect(-1f, -1f, fullW, VitrinViewportTop + 1f), cream, 0f);
        Box(new Rect(-1f, ScrollViewportBottom, fullW, (Screen.height / scale) - ScrollViewportBottom + 2f), cream, 0f);

        PageNavButton(MenuBackButton(), "‹", true);
        Text(new Rect(left + 54f, top - 1f, width - 122f, 26f), GameLocale.T("showcase"), 20, ink, true);
        Text(new Rect(left + 54f, top + 24f, width - 122f, 18f), GameLocale.T("vitrin_sub"), 12, muted);
        Rect prog = new Rect(right - 62f, top + 7f, 62f, 28f);
        Box(prog, stone, 14f);
        Text(prog, doneCount + " / " + game.Levels.Length, 13, doneCount > 0 ? guide : muted, true, TextAnchor.MiddleCenter);
        Box(new Rect(left, top + 56f, width, 1f), borderSoft);
    }

    void DrawMenuSettings()
    {
        float width = right - left;
        PageNavButton(MenuBackButton(), "‹", true);
        Text(new Rect(left + 54f, top + 2f, width - 134f, 38f), GameLocale.T("settings"), 22, ink, true);
        Rect closeRect = MenuCloseButton();
        Box(closeRect, paper, 19f);
        Text(closeRect, GameLocale.T("close"), 13, ink, true, TextAnchor.MiddleCenter);
        Box(new Rect(left, top + 52f, width, 1f), borderSoft);

        Rect langRow = new Rect(left, top + 74f, width, 58f);
        CardFrame(langRow, paper, 16f);
        Text(new Rect(langRow.x + 16f, langRow.y, width - 124f, langRow.height), GameLocale.T("language_label"), 16, ink, true);
        Rect langRect = LangToggle();
        Box(langRect, stone, 18f);
        bool tr = GameLocale.IsTurkish;
        float halfW = langRect.width * .5f;
        Box(new Rect(tr ? langRect.x + 2f : langRect.x + halfW, langRect.y + 2f, halfW - 2f, langRect.height - 4f), ink, 16f);
        Text(new Rect(langRect.x, langRect.y, halfW, langRect.height), "TR", 13, tr ? snow : ink, true, TextAnchor.MiddleCenter);
        Text(new Rect(langRect.x + halfW, langRect.y, halfW, langRect.height), "EN", 13, tr ? ink : snow, true, TextAnchor.MiddleCenter);

        Rect soundRow = new Rect(left, top + 146f, width, 58f);
        CardFrame(soundRow, paper, 16f);
        Text(new Rect(soundRow.x + 16f, soundRow.y, width - 124f, soundRow.height), GameLocale.T("sound_label"), 16, ink, true);
        Rect soundBtn = SettingsMuteButton();
        Box(soundBtn, game.Muted ? stone : ink, 18f);
        Text(soundBtn, GameLocale.T(game.Muted ? "sound_off" : "sound_on"), 13, game.Muted ? muted : snow, true, TextAnchor.MiddleCenter);

        Rect dataRow = new Rect(left, top + 218f, width, 70f);
        CardFrame(dataRow, paper, 16f);
        Text(new Rect(dataRow.x + 16f, dataRow.y + 12f, width - 124f, 24f), GameLocale.T("test_data_label"), 16, ink, true);
        string meta = "v" + (game.Analytics != null ? game.Analytics.BuildVersion : "0.1.0")
            + " · " + (game.Analytics != null ? game.Analytics.EventCount : 0) + " ev";
        Text(new Rect(dataRow.x + 16f, dataRow.y + 38f, width - 124f, 20f), meta, 12, muted);
        Rect copyRect = CopyLogButton();
        Box(copyRect, ink, 19f);
        Text(copyRect, GameLocale.T("copy_log"), 13, snow, true, TextAnchor.MiddleCenter);
    }

    void Button(Rect rect, string text)
    {
        Box(rect, paper, 22);
        Text(rect, text, 16, ink, true, TextAnchor.MiddleCenter);
    }

    void Progress(int n)
    {
        float py = bottom - (game.Won ? 171 : 114);
        int movable = game.MovableCount;
        float maxDots = Mathf.Min(movable, 12);
        float dot = 9f;
        float gap = Mathf.Max(4f, Mathf.Min(6f, (right - left - 51 - maxDots * dot) / Mathf.Max(1, maxDots - 1)));
        float total = maxDots * dot + (maxDots - 1) * gap;
        float x = left + 2;
        int drawn = 0;
        for (int i = 0; i < n && drawn < maxDots; i++)
        {
            if (game.Puzzle.Fixed(i)) continue;
            float dx = x + drawn * (dot + gap);
            Box(new Rect(dx, py - 4, dot, dot), game.Puzzle.Removed(i) ? ink : game.Studio.PieceColor(i), 4.5f);
            if (game.Puzzle.Removed(i))
            {
                Line(new Vector2(dx + 2, py), new Vector2(dx + 4, py + 2), snow, 1.2f);
                Line(new Vector2(dx + 4, py + 2), new Vector2(dx + 7, py - 2), snow, 1.2f);
            }
            drawn++;
        }
        float textX = left + 2 + total + 12;
        float textW = Mathf.Max(0f, right - textX);
        Text(new Rect(textX, py - 13, textW, 26), GameLocale.F("freed_fmt", game.Freed, movable), 14, muted, true);
    }

    void OnGUI()
    {
        if (game == null || game.Puzzle == null || Event.current.type != EventType.Repaint) return;
        Layout();
        int n = game.Level.pieces.Length;
        var saved = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (game.Cinematic != null && game.Cinematic.Active)
        {
            game.Cinematic.DrawOverlay(left, right, bottom, Box, Text);
            GUI.matrix = saved;
            return;
        }
        // Full-screen independent navigation menu: zero gameplay chrome rendered underneath or around it.
        if (game.LevelMenu && menuAlpha >= 0.99f)
        {
            DrawFullScreenMenu();
            GUI.matrix = saved;
            return;
        }
        float width = right - left;
        Mark(left + 2, top + 9);
        Button(levelsButton, GameLocale.T(game.ShowcaseMode ? "showcase" : "levels"));
        MuteIcon();
        ResetIcon();
        Button(viewButton, GameLocale.T("reset_view"));
        Box(new Rect(left, top + 54, width, 1), new Color(.12f, .21f, .2f, .19f));

        // Active level number badge (always clearly visible on gameplay screen!)
        if (game.PlayingDaily)
        {
            Rect tag = new Rect(right - 122f, top + 72f, 122f, 24f);
            Box(tag, stone, 12f);
            Text(tag, GameLocale.T("daily_tag"), 11, guide, true, TextAnchor.MiddleCenter);
            Text(new Rect(left - 1, top + 62, width - 128f, 55), GameLocale.LevelTitle(game.Level), 36, ink, true);
        }
        else
        {
            Rect badge = new Rect(right - 66f, top + 73f, 66f, 26f);
            Box(badge, stone, 13f);
            Text(badge, (game.LevelIndex + 1).ToString("00") + " / " + game.Levels.Length, 12, ink, true, TextAnchor.MiddleCenter);
            Text(new Rect(left - 1, top + 62, width - 74f, 55), GameLocale.LevelTitle(game.Level), 38, ink, true);
        }

        Text(new Rect(left, top + 118, width, 26), game.ActiveMechanicLesson, 15, muted);
        DrawOnboarding();
        DrawContact();
        Direction();
        if (game.ShowcaseMode)
        {
            float y = bottom - 91;
            Box(new Rect(left, y, width, 91), ink, 19);
            PageNavButton(ShowcasePrev(), "‹", game.CompletedCount > 1);
            PageNavButton(ShowcaseNext(), "›", game.CompletedCount > 1);
            float midX = left + 118, midW = Mathf.Max(40f, right - 102 - midX);
            Text(new Rect(midX, y + 12, midW, 28), GameLocale.CollectionName(game.Level.collection), 14, snow, true);
            Text(new Rect(midX, y + 44, midW, 26), GameLocale.T("showcase_sub"), 13, new Color(.82f, .88f, .85f));
            Box(ShowcasePlay(), paper, 20);
            Text(ShowcasePlay(), GameLocale.T("play_lock"), 15, ink, true, TextAnchor.MiddleCenter);
        }
        else if (game.Won)
        {
            Box(new Rect(left, bottom - 154, width, 154), ink, 24);
            bool showReassemble = game.CanReassemble || game.Reassembling;
            bool firstClear = game.WonFirstTime;
            float titleTop = firstClear ? bottom - 148 : bottom - 140;
            if (showReassemble)
            {
                Text(new Rect(left + 18, titleTop, width - 142, 34), GameLocale.T("unlocked"), 25, snow, true, TextAnchor.MiddleLeft);
                if (firstClear)
                {
                    Rect badge = new Rect(left + 18, bottom - 112, Mathf.Min(218f, width - 146f), 22f);
                    Box(badge, new Color(.18f, .54f, .51f, .42f), 11f);
                    Text(new Rect(badge.x + 10f, badge.y, badge.width - 16f, badge.height),
                        GameLocale.F("added_collection", game.CompletedCount, game.Levels.Length), 12, new Color(.90f, .97f, .95f), true, TextAnchor.MiddleLeft);
                }
                Box(reassemble, new Color(.98f, .98f, .94f, game.Reassembling ? .08f : .15f), 18);
                Text(reassemble, GameLocale.T(game.Reassembling ? "reassembling" : "reassemble"), 13, snow, true, TextAnchor.MiddleCenter);
            }
            else
            {
                Text(new Rect(left, titleTop, width, 34), GameLocale.T("unlocked"), 27, snow, true, TextAnchor.MiddleCenter);
                if (firstClear)
                {
                    float bw = Mathf.Min(234f, width - 36f);
                    Rect badge = new Rect(left + (width - bw) * .5f, bottom - 112, bw, 22f);
                    Box(badge, new Color(.18f, .54f, .51f, .42f), 11f);
                    Text(badge, GameLocale.F("added_collection", game.CompletedCount, game.Levels.Length), 12, new Color(.90f, .97f, .95f), true, TextAnchor.MiddleCenter);
                }
            }
            if (game.PlayingDaily)
            {
                Box(replay, new Color(.98f, .98f, .94f, .15f), 24);
                Text(replay, GameLocale.T("replay"), 16, snow, true, TextAnchor.MiddleCenter);
                Button(next, GameLocale.T("return_progress"));
            }
            else if (game.HasNext)
            {
                Box(replay, new Color(.98f, .98f, .94f, .15f), 24);
                Text(replay, GameLocale.T("replay"), 16, snow, true, TextAnchor.MiddleCenter);
                Button(next, GameLocale.T("next_level"));
            }
            else
            {
                Box(replay, paper, 24);
                Text(replay, GameLocale.T("replay"), 16, ink, true, TextAnchor.MiddleCenter);
            }
        }
        else
        {
            float y = bottom - 91;
            Box(new Rect(left, y, width, 91), ink, 19);
            bool dual = game.Selected >= 0 && game.Puzzle.AxisCount(game.Selected) > 1;
            string heading = game.Selected < 0 ? GameLocale.T("tap_piece") :
                GameLocale.F(dual ? "selected_dual_fmt" : "selected_fmt", GameLocale.PieceName(game.Level.pieces[game.Selected].name));
            string detail = game.Selected < 0 ? GameLocale.T("drag_prompt") :
                dual ? GameLocale.T("drag_dual") :
                game.Studio.GuideAxis(game.Selected).Depth ? GameLocale.T("drag_depth") : GameLocale.T("drag_piece");
            if (game.HintTarget.HasValue)
            {
                int hSlot = game.HintAxisSlot;
                float remaining = game.HintTarget.Value - game.Puzzle.Offset(game.Selected, hSlot);
                detail = GameLocale.HintDetail(game.Puzzle.CanExit(game.Selected, hSlot, remaining > 0 ? 1 : -1), remaining);
            }
            else if (game.Notice.Length > 0) detail = game.Notice;

            float tx = left + 16;
            float swatchOffset = game.Selected >= 0 ? 22f : 0f;
            float textWidth = width - (game.HintsAvailable ? 168 : 88);
            if (game.Selected >= 0)
                Box(new Rect(tx, y + 17, 14, 14), game.Studio.PieceColor(game.Selected), 7);
            Text(new Rect(tx + swatchOffset, y + 7, textWidth - swatchOffset, 34), heading, 22, snow, true);
            Text(new Rect(tx, y + 44, textWidth, 38), detail, 14, new Color(.82f, .88f, .85f));
            UndoButton();
            if (game.HintsAvailable)
            {
                Box(hint, new Color(.98f, .98f, .94f, .14f), 22);
                Text(hint, GameLocale.T("hint"), 17, snow, true, TextAnchor.MiddleCenter);
            }
        }
        if (!game.ShowcaseMode) Progress(n);
        if (menuAlpha > 0.01f) DrawFullScreenMenu();
        GUI.matrix = saved;
    }
}
