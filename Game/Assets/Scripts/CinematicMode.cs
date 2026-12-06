using UnityEngine;

// Developer-only tool for recording clean 9:16 marketing videos using production physics & foley.
// Isolated from production builds via compile guards (UNITY_EDITOR || DEVELOPMENT_BUILD || INTERLOCK_QA || GECME_DEV_TOOLS).
public sealed class CinematicMode : MonoBehaviour
{
    public static bool IsBuildEnabled
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || INTERLOCK_QA || GECME_DEV_TOOLS
            return true;
#else
            return false;
#endif
        }
    }

    static readonly string[] HeroIds = { "ince-gecit", "kose", "labirent", "basyapit" };
    static readonly string[] HeroLabels = { "L11", "L21", "L24", "L30" };
    static readonly float[] OrbitSpeeds = { 0f, 14f, 26f };
    static readonly float[] ZoomLevels = { 1.0f, 1.22f };

    InterlockGame game;
    public bool Active { get; private set; }
    public bool PanelHidden { get; private set; }
    public bool Looping { get; private set; }

    int orbitIdx = 1;
    int zoomIdx;
    int logoTaps;
    float lastLogoTap;

    enum PlayState { Idle, WaitBeforeSolve, Sliding, WaitExit, WaitBeforeReassemble, Reassembling, WaitAfterReassemble }
    PlayState state = PlayState.Idle;
    float stateTimer;

    int animPiece = -1, animSlot;
    float animFrom, animTo, animOther, animElapsed;
    bool animWillExit;
    int animExitDir;
    const float SlideDuration = 0.50f;

    public void Attach(InterlockGame owner)
    {
        game = owner;
    }

    public bool HandleLogoTap()
    {
        if (!IsBuildEnabled) return false;
        float now = Time.unscaledTime;
        if (now - lastLogoTap > 2.5f) logoTaps = 0;
        lastLogoTap = now;
        logoTaps++;
        if (logoTaps >= 5)
        {
            logoTaps = 0;
            Toggle();
            return true;
        }
        return false;
    }

    public void Toggle()
    {
        if (!IsBuildEnabled) return;
        if (Active) Exit();
        else Enter();
    }

    public void Enter()
    {
        if (!IsBuildEnabled || game == null || Active) return;
        Active = true;
        PanelHidden = false;
        Looping = false;
        state = PlayState.Idle;
        game.EnterCinematicMode();
        ApplyFraming();
    }

    public void Exit()
    {
        if (!Active) return;
        Active = false;
        PanelHidden = false;
        Looping = false;
        state = PlayState.Idle;
        animPiece = -1;
        game.ExitCinematicMode();
    }

    public void StartAutoSolve(bool loop)
    {
        if (!IsBuildEnabled || !Active || game == null) return;
        Looping = loop;
        game.ResetCinematicLevel();
        ApplyFraming();
        state = PlayState.WaitBeforeSolve;
        stateTimer = 0.55f;
    }

    public void TriggerReassemble()
    {
        if (!IsBuildEnabled || !Active || game == null || !game.CanReassemble) return;
        Looping = false;
        game.Reassemble();
        ApplyFraming();
        state = PlayState.Reassembling;
    }

    void ApplyFraming()
    {
        game.Studio.ResetView();
        float z = ZoomLevels[zoomIdx];
        if (Mathf.Abs(z - 1f) > 0.01f) game.Studio.Zoom(z);
    }

    void JumpHero(string id)
    {
        if (!IsBuildEnabled || game == null || game.Levels == null) return;
        for (int i = 0; i < game.Levels.Length; i++)
        {
            if (game.Levels[i].id == id)
            {
                state = PlayState.Idle;
                Looping = false;
                game.LoadCinematicLevel(i);
                ApplyFraming();
                return;
            }
        }
    }

    void StepLevel(int delta)
    {
        if (!IsBuildEnabled || game == null || game.Levels == null) return;
        int n = game.Levels.Length;
        int next = (game.LevelIndex + delta + n) % n;
        state = PlayState.Idle;
        Looping = false;
        game.LoadCinematicLevel(next);
        ApplyFraming();
    }

    void Update()
    {
        if (!IsBuildEnabled || game == null) return;
        if (Input.GetKeyDown(KeyCode.C)) Toggle();
        if (!Active) return;
        if (Input.GetKeyDown(KeyCode.H)) PanelHidden = !PanelHidden;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (state == PlayState.Idle) StartAutoSolve(true);
            else { Looping = false; state = PlayState.Idle; }
        }

        float dt = Time.unscaledDeltaTime;
        float orbitSpeed = OrbitSpeeds[orbitIdx];
        if (orbitSpeed > 0.01f && !game.IsDragging && Input.touchCount == 0)
            game.Studio.AutoRotate(dt * orbitSpeed);

        switch (state)
        {
            case PlayState.WaitBeforeSolve:
                stateTimer -= dt;
                if (stateTimer <= 0f) BeginNextSolverStep();
                break;

            case PlayState.Sliding:
                UpdateSlideStep(dt);
                break;

            case PlayState.WaitExit:
                if (!game.IsExitAnimating)
                {
                    if (game.Won)
                    {
                        if (Looping)
                        {
                            state = PlayState.WaitBeforeReassemble;
                            stateTimer = 0.75f;
                        }
                        else state = PlayState.Idle;
                    }
                    else
                    {
                        state = PlayState.WaitBeforeSolve;
                        stateTimer = 0.18f;
                    }
                }
                break;

            case PlayState.WaitBeforeReassemble:
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    if (game.CanReassemble)
                    {
                        game.Reassemble();
                        ApplyFraming();
                        state = PlayState.Reassembling;
                    }
                    else
                    {
                        StartAutoSolve(Looping);
                    }
                }
                break;

            case PlayState.Reassembling:
                if (!game.Reassembling)
                {
                    if (Looping)
                    {
                        state = PlayState.WaitAfterReassemble;
                        stateTimer = 0.85f;
                    }
                    else state = PlayState.Idle;
                }
                break;

            case PlayState.WaitAfterReassemble:
                stateTimer -= dt;
                if (stateTimer <= 0f) StartAutoSolve(true);
                break;
        }
    }

    void BeginNextSolverStep()
    {
        if (game.Won || !HintSolver.TryNext(game.Puzzle, out int p, out int slot, out float target))
        {
            state = PlayState.Idle;
            return;
        }
        animPiece = p;
        animSlot = slot;
        animFrom = game.Puzzle.Offset(p, slot);
        animTo = target;
        animOther = game.Puzzle.AxisCount(p) > 1 ? game.Puzzle.Offset(p, 1 - slot) : 0f;
        animExitDir = animTo > animFrom ? 1 : -1;
        animWillExit = game.Puzzle.CanExit(p, slot, animExitDir);
        animElapsed = 0f;
        game.Studio.Highlight(p);
        game.Feedback.PlaySelect();
        state = PlayState.Sliding;
    }

    void UpdateSlideStep(float dt)
    {
        animElapsed += dt;
        float t = Mathf.Clamp01(animElapsed / SlideDuration);
        float ease = t * t * (3f - 2f * t);
        float cur = Mathf.Lerp(animFrom, animTo, ease);
        float prev = game.Puzzle.Offset(animPiece, animSlot);
        float delta = cur - prev;
        if (Mathf.Abs(delta) > 0.0001f)
            game.Feedback.UpdateSlide(delta, dt);
        game.ApplyCinematicPreview(animPiece, animSlot, cur, animOther);

        if (t >= 1f)
        {
            game.Feedback.Release();
            game.CommitCinematicStep(animPiece, animSlot, animFrom, animTo, animOther, animWillExit, animExitDir);
            state = animWillExit ? PlayState.WaitExit : PlayState.WaitBeforeSolve;
            stateTimer = 0.22f;
            animPiece = -1;
        }
    }

    // Minimal dev strip touch & draw helpers called by TableHud only when Active == true
    public bool HandleTouch(Vector2 guiPoint, float left, float right, float bottom)
    {
        if (!Active) return false;
        if (PanelHidden)
        {
            // Tap bottom-left corner to unhide dev strip
            Rect unhide = new Rect(left, bottom - 56f, 88f, 56f);
            if (unhide.Contains(guiPoint)) { PanelHidden = false; return true; }
            return false;
        }
        Rect strip = new Rect(left, bottom - 92f, right - left, 92f);
        if (!strip.Contains(guiPoint)) return false;

        float w = right - left;
        float topY = bottom - 86f;
        float botY = bottom - 42f;
        float bw = (w - 30f) / 6f;

        // Top row: <  L11  L21  L24  L30  >
        if (new Rect(left, topY, bw, 36f).Contains(guiPoint)) { StepLevel(-1); return true; }
        for (int i = 0; i < 4; i++)
            if (new Rect(left + (i + 1) * (bw + 6f), topY, bw, 36f).Contains(guiPoint)) { JumpHero(HeroIds[i]); return true; }
        if (new Rect(left + 5 * (bw + 6f), topY, bw, 36f).Contains(guiPoint)) { StepLevel(1); return true; }

        // Bottom row: Solve | Loop | Orbit | Zoom | Hide | Exit
        if (new Rect(left, botY, bw, 36f).Contains(guiPoint)) { StartAutoSolve(false); return true; }
        if (new Rect(left + (bw + 6f), botY, bw, 36f).Contains(guiPoint))
        {
            if (Looping) { Looping = false; state = PlayState.Idle; }
            else StartAutoSolve(true);
            return true;
        }
        if (new Rect(left + 2 * (bw + 6f), botY, bw, 36f).Contains(guiPoint)) { orbitIdx = (orbitIdx + 1) % OrbitSpeeds.Length; return true; }
        if (new Rect(left + 3 * (bw + 6f), botY, bw, 36f).Contains(guiPoint)) { zoomIdx = (zoomIdx + 1) % ZoomLevels.Length; ApplyFraming(); return true; }
        if (new Rect(left + 4 * (bw + 6f), botY, bw, 36f).Contains(guiPoint)) { PanelHidden = true; return true; }
        if (new Rect(left + 5 * (bw + 6f), botY, bw, 36f).Contains(guiPoint)) { Exit(); return true; }
        return true;
    }

    static void DrawBtn(Rect r, string label, bool active, Color on, Color btn, Color fg,
                        System.Action<Rect, Color, float> boxFn,
                        System.Action<Rect, string, int, Color, bool, TextAnchor> textFn)
    {
        boxFn(r, active ? on : btn, 12f);
        textFn(r, label, 12, fg, true, TextAnchor.MiddleCenter);
    }

    public void DrawOverlay(float left, float right, float bottom, System.Action<Rect, Color, float> boxFn,
                            System.Action<Rect, string, int, Color, bool, TextAnchor> textFn)
    {
        if (!Active || PanelHidden) return;
        float w = right - left;
        float topY = bottom - 86f;
        float botY = bottom - 42f;
        float bw = (w - 30f) / 6f;
        Color bg = new Color(.13f, .24f, .23f, .78f);
        Color btn = new Color(.98f, .97f, .94f, .16f);
        Color on = new Color(.13f, .53f, .51f, .92f);
        Color fg = StudioArt.Hex("FAF8F1");

        boxFn(new Rect(left - 6f, bottom - 94f, w + 12f, 96f), bg, 18f);

        DrawBtn(new Rect(left, topY, bw, 36f), "‹", false, on, btn, fg, boxFn, textFn);
        for (int i = 0; i < 4; i++)
            DrawBtn(new Rect(left + (i + 1) * (bw + 6f), topY, bw, 36f), HeroLabels[i], game.Level != null && game.Level.id == HeroIds[i], on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + 5 * (bw + 6f), topY, bw, 36f), "›", false, on, btn, fg, boxFn, textFn);

        DrawBtn(new Rect(left, botY, bw, 36f), "Solve", state == PlayState.Sliding && !Looping, on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + (bw + 6f), botY, bw, 36f), "Loop", Looping, on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + 2 * (bw + 6f), botY, bw, 36f), orbitIdx == 0 ? "Orb 0" : (orbitIdx == 1 ? "Orb 1" : "Orb 2"), orbitIdx > 0, on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + 3 * (bw + 6f), botY, bw, 36f), zoomIdx == 0 ? "1.0x" : "1.2x", zoomIdx > 0, on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + 4 * (bw + 6f), botY, bw, 36f), "Hide", false, on, btn, fg, boxFn, textFn);
        DrawBtn(new Rect(left + 5 * (bw + 6f), botY, bw, 36f), "Exit", false, on, btn, fg, boxFn, textFn);
    }
}
