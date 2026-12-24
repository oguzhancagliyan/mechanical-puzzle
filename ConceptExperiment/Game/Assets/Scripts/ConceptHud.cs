using System;
using System.Globalization;
using UnityEngine;

// Ultra-minimal museum gallery HUD for Geçme — Final Concept Experiment.
// Razor-sharp 9-sliced frosted glass surfaces, procedural anti-aliased icon glyphs (zero missing Unicode boxes),
// proper Turkish dotted-I typography, and whisper-quiet controls so the artifact owns the viewport.
public class ConceptHud : MonoBehaviour
{
    public bool Turkish { get; set; } = true;
    public event Action OnReset;
    public event Action OnUndo;
    public event Action OnHint;
    public event Action OnReassemble;
    public event Action OnNextArtifact;
    public event Action<int> OnSelectArtifact;
    public event Action OnToggleLang;

    Font fontReg, fontSemi;
    Texture2D texCardFill, texCardBorder, texCircleFill, texCircleBorder;
    Texture2D iconReset, iconUndo;
    GUIStyle styleCardFill, styleCardBorder;

    static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");

    string artifactNumeral = "I";
    string titleTr = "", titleEn = "";
    string subTr = "", subEn = "";
    int freedCount, movableCount, moveCount, optimalMoves;
    int activeIndex, totalArtifacts = 1;
    bool canUndo, isSolved, isReassembling;
    string whisperMsg = "";
    float whisperTimer;
    ConceptMaterials.ThemePalette pal;

    readonly Rect[] hitRects = new Rect[12];
    int hitRectCount;

    void Awake()
    {
        fontReg = Resources.Load<Font>("Type/Barlow-Regular");
        fontSemi = Resources.Load<Font>("Type/Barlow-SemiBold");

        texCardFill = MakeRoundedRect(96, 96, 26, false);
        texCardBorder = MakeRoundedRect(96, 96, 26, true);
        texCircleFill = MakeCircle(96, false);
        texCircleBorder = MakeCircle(96, true);

        iconReset = MakeResetIcon(64);
        iconUndo = MakeUndoIcon(64);

        styleCardFill = new GUIStyle { normal = { background = texCardFill }, border = new RectOffset(28, 28, 28, 28) };
        styleCardBorder = new GUIStyle { normal = { background = texCardBorder }, border = new RectOffset(28, 28, 28, 28) };
    }

    public void Configure(ConceptMaterials.Theme theme, int idx, int total, string numeral,
        string trTitle, string enTitle, string trSub, string enSub, int totalMovable, int optMoves)
    {
        pal = ConceptMaterials.PaletteFor(theme);
        activeIndex = idx;
        totalArtifacts = total;
        artifactNumeral = numeral;
        titleTr = trTitle;
        titleEn = enTitle;
        subTr = trSub;
        subEn = enSub;
        movableCount = totalMovable;
        optimalMoves = optMoves;
    }

    public void UpdateProgress(int freed, int moves, bool undoAvail, bool solved, bool reassembling)
    {
        freedCount = freed;
        moveCount = moves;
        canUndo = undoAvail;
        isSolved = solved;
        isReassembling = reassembling;
    }

    public void ShowWhisper(string msg, float duration = 2.6f)
    {
        whisperMsg = msg;
        whisperTimer = duration;
    }

    public bool PointOverHud(Vector2 screenPos)
    {
        Vector2 guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y);
        for (int i = 0; i < hitRectCount; i++)
            if (hitRects[i].Contains(guiPos)) return true;
        return false;
    }

    void Update()
    {
        if (whisperTimer > 0f) whisperTimer = Mathf.Max(0f, whisperTimer - Time.deltaTime);
    }

    void OnGUI()
    {
        hitRectCount = 0;
        float w = Screen.width;
        float h = Screen.height;
        Rect safe = Screen.safeArea;
        float topSafe = Mathf.Max(h - (safe.y + safe.height), h * 0.044f);
        float botSafe = Mathf.Max(safe.y, h * 0.034f);
        float s = Mathf.Clamp(w / 390f, 0.85f, 3.3f);

        // 1. TOP MUSEUM PLACARD
        float padX = 22f * s;
        float topY = topSafe + 10f * s;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = fontSemi ?? fontReg,
            fontSize = Mathf.RoundToInt(16.5f * s),
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = pal.HudTextPrimary },
        };
        var subStyle = new GUIStyle(GUI.skin.label)
        {
            font = fontReg,
            fontSize = Mathf.RoundToInt(12f * s),
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = pal.HudTextMuted },
        };

        string rawTitle = Turkish ? titleTr.ToUpper(TrCulture) : titleEn.ToUpperInvariant();
        string titleText = $"{artifactNumeral}  ·  {rawTitle}";
        GUI.Label(new Rect(padX, topY, w - 95f * s, 26f * s), titleText, titleStyle);

        string statusSub = $"{(Turkish ? subTr : subEn)}  ·  {freedCount}/{movableCount}";
        GUI.Label(new Rect(padX, topY + 23f * s, w - 95f * s, 20f * s), statusSub, subStyle);

        // Minimal TR/EN language pill top-right
        float langW = 44f * s, langH = 26f * s;
        Rect langRect = new Rect(w - padX - langW, topY + 2f * s, langW, langH);
        RegisterHit(langRect);
        if (DrawPillButton(langRect, Turkish ? "TR" : "EN", pal.HudGlassBg, pal.HudGlassBorder, pal.HudTextPrimary, Mathf.RoundToInt(11f * s)))
            OnToggleLang?.Invoke();

        // Artifact selector pills (only shown when >1 artifact is in catalog)
        if (totalArtifacts > 1)
        {
            float swW = 42f * s, swH = 25f * s, gap = 10f * s;
            float totalW = totalArtifacts * swW + (totalArtifacts - 1) * gap;
            float sx = (w - totalW) * 0.5f;
            float sy = topY + 54f * s;
            string[] nums = { "I", "II", "III" };
            for (int i = 0; i < totalArtifacts; i++)
            {
                Rect r = new Rect(sx + i * (swW + gap), sy, swW, swH);
                RegisterHit(r);
                bool active = (i == activeIndex);
                Color bg = active ? new Color(pal.HudAccent.r, pal.HudAccent.g, pal.HudAccent.b, 0.24f) : pal.HudGlassBg;
                Color bd = active ? pal.HudAccent : pal.HudGlassBorder;
                Color tc = active ? pal.HudAccent : pal.HudTextMuted;
                if (DrawPillButton(r, nums[i], bg, bd, tc, Mathf.RoundToInt(11.5f * s)))
                    OnSelectArtifact?.Invoke(i);
            }
        }

        // 2. WHISPER MESSAGE
        if (whisperTimer > 0f && !string.IsNullOrEmpty(whisperMsg))
        {
            float alpha = Mathf.Clamp01(whisperTimer * 1.4f);
            float wy = h - botSafe - (isSolved ? 156f : 96f) * s;
            var wStyle = new GUIStyle(GUI.skin.label)
            {
                font = fontReg,
                fontSize = Mathf.RoundToInt(12.5f * s),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(pal.HudTextPrimary.r, pal.HudTextPrimary.g, pal.HudTextPrimary.b, alpha * 0.92f) },
            };
            GUI.Label(new Rect(padX, wy, w - padX * 2f, 24f * s), whisperMsg, wStyle);
        }

        // 3. BOTTOM CONTROLS
        if (isSolved && !isReassembling)
        {
            float cardW = Mathf.Min(w - 36f * s, 354f * s);
            float cardH = 114f * s;
            Rect card = new Rect((w - cardW) * 0.5f, h - botSafe - cardH - 10f * s, cardW, cardH);
            RegisterHit(card);
            DrawGlassBox(card, pal.HudGlassBg, pal.HudGlassBorder);

            var vTitle = new GUIStyle(GUI.skin.label)
            {
                font = fontSemi ?? fontReg,
                fontSize = Mathf.RoundToInt(14.5f * s),
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = pal.HudAccent },
            };
            var vSub = new GUIStyle(GUI.skin.label)
            {
                font = fontReg,
                fontSize = Mathf.RoundToInt(12f * s),
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = pal.HudTextMuted },
            };
            GUI.Label(new Rect(card.x, card.y + 13f * s, card.width, 22f * s),
                Turkish ? "MEKANİZMA AÇILDI" : "MECHANISM UNLOCKED", vTitle);
            string stat = Turkish
                ? $"{moveCount} hamle  ·  en kısa {optimalMoves}"
                : $"{moveCount} moves  ·  optimal {optimalMoves}";
            GUI.Label(new Rect(card.x, card.y + 35f * s, card.width, 20f * s), stat, vSub);

            float btnH = 38f * s;
            float btnY = card.y + card.height - btnH - 12f * s;
            float btnGap = 10f * s;
            float btnW = (card.width - 28f * s - btnGap) * 0.5f;

            Rect rReasm = new Rect(card.x + 14f * s, btnY, btnW, btnH);
            RegisterHit(rReasm);
            Color primaryBg = new Color(pal.HudAccent.r, pal.HudAccent.g, pal.HudAccent.b, pal.DarkTheme ? 0.24f : 0.18f);
            if (DrawPillButton(rReasm, Turkish ? "Yeniden Birleştir" : "Reassemble",
                primaryBg, pal.HudAccent, pal.HudTextPrimary, Mathf.RoundToInt(12.5f * s)))
                OnReassemble?.Invoke();

            Rect rNext = new Rect(rReasm.xMax + btnGap, btnY, btnW, btnH);
            RegisterHit(rNext);
            string nextLbl = totalArtifacts > 1
                ? (Turkish ? "Sonraki Nesne" : "Next Artifact")
                : (Turkish ? "Tekrar Çöz" : "Reset Lock");
            if (DrawPillButton(rNext, nextLbl, pal.HudGlassBg, pal.HudGlassBorder, pal.HudTextPrimary, Mathf.RoundToInt(12.5f * s)))
                OnNextArtifact?.Invoke();
        }
        else if (!isReassembling)
        {
            // Minimal circular museum control dock: Reset · Undo · Hint
            float d = 46f * s;
            float gap = 20f * s;
            float totalW = d * 3f + gap * 2f;
            float x0 = (w - totalW) * 0.5f;
            float y0 = h - botSafe - d - 14f * s;

            Rect rReset = new Rect(x0, y0, d, d);
            Rect rUndo = new Rect(x0 + d + gap, y0, d, d);
            Rect rHint = new Rect(x0 + (d + gap) * 2f, y0, d, d);
            RegisterHit(rReset); RegisterHit(rUndo); RegisterHit(rHint);

            if (DrawCircleIconButton(rReset, iconReset, true)) OnReset?.Invoke();
            if (DrawCircleIconButton(rUndo, iconUndo, canUndo)) if (canUndo) OnUndo?.Invoke();
            if (DrawCircleTextButton(rHint, "?", true, Mathf.RoundToInt(18f * s))) OnHint?.Invoke();
        }
    }

    void RegisterHit(Rect r)
    {
        if (hitRectCount < hitRects.Length) hitRects[hitRectCount++] = r;
    }

    void DrawGlassBox(Rect r, Color bg, Color border)
    {
        Color prev = GUI.color;
        GUI.color = bg;
        GUI.Box(r, GUIContent.none, styleCardFill);
        GUI.color = border;
        GUI.Box(r, GUIContent.none, styleCardBorder);
        GUI.color = prev;
    }

    bool DrawPillButton(Rect r, string label, Color bg, Color border, Color textCol, int fontSize)
    {
        DrawGlassBox(r, bg, border);
        var st = new GUIStyle(GUI.skin.label)
        {
            font = fontSemi ?? fontReg,
            fontSize = fontSize,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = textCol },
        };
        GUI.Label(r, label, st);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    bool DrawCircleIconButton(Rect r, Texture2D icon, bool enabled)
    {
        Color prev = GUI.color;
        float a = enabled ? 1f : 0.34f;
        GUI.color = new Color(pal.HudGlassBg.r, pal.HudGlassBg.g, pal.HudGlassBg.b, pal.HudGlassBg.a * a);
        GUI.DrawTexture(r, texCircleFill);
        GUI.color = new Color(pal.HudGlassBorder.r, pal.HudGlassBorder.g, pal.HudGlassBorder.b, pal.HudGlassBorder.a * a);
        GUI.DrawTexture(r, texCircleBorder);

        float pad = r.width * 0.27f;
        GUI.color = new Color(pal.HudTextPrimary.r, pal.HudTextPrimary.g, pal.HudTextPrimary.b, a * 0.92f);
        GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, r.width - pad * 2f, r.height - pad * 2f), icon);
        GUI.color = prev;
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    bool DrawCircleTextButton(Rect r, string glyph, bool enabled, int fontSize)
    {
        Color prev = GUI.color;
        float a = enabled ? 1f : 0.34f;
        GUI.color = new Color(pal.HudGlassBg.r, pal.HudGlassBg.g, pal.HudGlassBg.b, pal.HudGlassBg.a * a);
        GUI.DrawTexture(r, texCircleFill);
        GUI.color = new Color(pal.HudGlassBorder.r, pal.HudGlassBorder.g, pal.HudGlassBorder.b, pal.HudGlassBorder.a * a);
        GUI.DrawTexture(r, texCircleBorder);
        GUI.color = prev;

        var st = new GUIStyle(GUI.skin.label)
        {
            font = fontSemi ?? fontReg,
            fontSize = fontSize,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(pal.HudTextPrimary.r, pal.HudTextPrimary.g, pal.HudTextPrimary.b, a * 0.92f) },
        };
        GUI.Label(r, glyph, st);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    static Texture2D MakeRoundedRect(int w, int h, float rad, bool borderOnly)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var cols = new Color[w * h];
        float bw = 2.2f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = Mathf.Max(0f, Mathf.Max(rad - x, x - (w - 1 - rad)));
            float dy = Mathf.Max(0f, Mathf.Max(rad - y, y - (h - 1 - rad)));
            float sdf = Mathf.Sqrt(dx * dx + dy * dy) - rad; // <0 inside
            float a = borderOnly
                ? Mathf.Clamp01(0.75f - Mathf.Abs(sdf + bw * 0.5f) / (bw * 0.6f))
                : Mathf.Clamp01(-sdf + 0.5f);
            cols[y * w + x] = new Color(1f, 1f, 1f, a);
        }
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    static Texture2D MakeCircle(int n, bool borderOnly)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var cols = new Color[n * n];
        float r = n * 0.5f - 1.5f;
        float cx = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cx)) - r;
            float a = borderOnly
                ? Mathf.Clamp01(1f - Mathf.Abs(d + 1.2f) / 1.4f)
                : Mathf.Clamp01(-d + 0.5f);
            cols[y * n + x] = new Color(1f, 1f, 1f, a);
        }
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    static Texture2D MakeResetIcon(int n)
    {
        // Crisp 275-deg circular arc with clean arrowhead
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var cols = new Color[n * n];
        float c = (n - 1) * 0.5f;
        float rad = n * 0.34f;
        float thick = n * 0.055f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = x - c, dy = y - c;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg; // -180..180
            if (ang < 0) ang += 360f;
            float a = 0f;
            // Arc from 55 deg to 345 deg
            if (ang >= 55f && ang <= 345f)
            {
                float dRing = Mathf.Abs(dist - rad);
                a = Mathf.Max(a, Mathf.Clamp01((thick - dRing) * 1.4f));
            }
            // Arrowhead at top-right (~55 deg)
            Vector2 tip = new Vector2(c + Mathf.Cos(55f * Mathf.Deg2Rad) * rad, c + Mathf.Sin(55f * Mathf.Deg2Rad) * rad);
            float d1 = DistToSegment(new Vector2(x, y), tip, tip + new Vector2(-n * 0.14f, n * 0.03f));
            float d2 = DistToSegment(new Vector2(x, y), tip, tip + new Vector2(n * 0.02f, -n * 0.14f));
            a = Mathf.Max(a, Mathf.Clamp01((thick * 0.95f - Mathf.Min(d1, d2)) * 1.4f));
            cols[y * n + x] = new Color(1f, 1f, 1f, a);
        }
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    static Texture2D MakeUndoIcon(int n)
    {
        // Clean curved back-arrow (left arrowhead + horizontal shaft + curved tail)
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var cols = new Color[n * n];
        float thick = n * 0.055f;
        Vector2 tip = new Vector2(n * 0.22f, n * 0.58f);
        Vector2 mid = new Vector2(n * 0.56f, n * 0.58f);
        Vector2 arcC = new Vector2(n * 0.56f, n * 0.42f);
        float arcR = n * 0.16f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            Vector2 p = new Vector2(x, y);
            float d = DistToSegment(p, tip, mid);
            d = Mathf.Min(d, DistToSegment(p, tip, tip + new Vector2(n * 0.13f, n * 0.13f)));
            d = Mathf.Min(d, DistToSegment(p, tip, tip + new Vector2(n * 0.13f, -n * 0.13f)));
            // Right semicircle down to bottom bar
            if (x >= arcC.x)
            {
                float dr = Mathf.Abs(Vector2.Distance(p, arcC) - arcR);
                d = Mathf.Min(d, dr);
            }
            d = Mathf.Min(d, DistToSegment(p, new Vector2(n * 0.36f, n * 0.26f), new Vector2(n * 0.56f, n * 0.26f)));
            float a = Mathf.Clamp01((thick - d) * 1.4f);
            cols[y * n + x] = new Color(1f, 1f, 1f, a);
        }
        t.SetPixels(cols);
        t.Apply();
        return t;
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }
}
