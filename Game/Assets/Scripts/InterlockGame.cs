using System;
using UnityEngine;

public sealed class InterlockGame : MonoBehaviour
{
    public TableData Level { get; private set; }
    public Motion Puzzle { get; private set; }
    public StudioView Studio { get; private set; }
    public int Selected { get; private set; } = -1;
    public int Freed { get; private set; }
    public string Notice { get; private set; } = "";
    public int TouchStarts { get; private set; }
    public int MovableCount => Puzzle != null ? Puzzle.MovableCount : (Level != null ? Level.pieces.Length : 0);
    public bool Won => Puzzle != null && Freed == MovableCount;
    public TableHud Hud { get; private set; }

    public TableData[] Levels { get; private set; }
    public int LevelIndex { get; private set; }
    public bool LevelMenu { get; private set; }
    public bool HintsAvailable => true;
    public bool CanUndo => history.Count > 0 && !exitAnim && !LevelMenu;
    public int UndoCount => history.Count;
    public bool HasNext => LevelIndex+1 < Levels.Length;
    public bool Completed(int index) => PlayerPrefs.GetInt("gecme.done."+Levels[index].id)==1;
    public int CompletedCount
    {
        get
        {
            int c = 0;
            if (Levels != null) for (int i = 0; i < Levels.Length; i++) if (Completed(i)) c++;
            return c;
        }
    }
    public bool ShowcaseMode { get; private set; }
    public bool PlayingDaily { get; private set; }
    public static string DailyDateKey => DateTime.Today.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
    public bool DailyCompleted => PlayerPrefs.GetInt("gecme.daily." + DailyDateKey) == 1;
    public int DailyLevelIndex
    {
        get
        {
            if (Levels == null || Levels.Length == 0) return 0;
            int minIdx = Math.Min(3, Levels.Length - 1);
            int span = Math.Max(1, Levels.Length - minIdx);
            DateTime d = DateTime.Today;
            uint h = (uint)(d.Year * 10000 + d.Month * 100 + d.Day);
            h = (h ^ (h >> 16)) * 2654435761u;
            return minIdx + (int)(h % (uint)span);
        }
    }

    public ContactFeedback Feedback { get; private set; }
    public GameAnalytics Analytics { get; private set; }
    public CinematicMode Cinematic { get; private set; }
    public float? HintTarget { get; private set; }
    public int HintAxisSlot { get; private set; }
    public bool Muted => Feedback != null && Feedback.Muted;
    public void ToggleMute() => Feedback?.ToggleMute();
    public string Language => GameLocale.Code;
    public void ToggleLanguage() { GameLocale.Toggle(); Notice = ""; Feedback?.PlaySelect(); }
    public bool HasOrbited { get; private set; }
    public bool WonFirstTime { get; private set; }
    public bool Reassembling { get; private set; }
    public bool CanReassemble => Won && solveSteps.Count > 0 && !Reassembling;
    public bool IsDragging => held;
    public bool IsExitAnimating => exitAnim;
    public bool LevelHasAnchor
    {
        get
        {
            if (Level == null || Level.pieces == null) return false;
            for (int i = 0; i < Level.pieces.Length; i++) if (Level.pieces[i].anchor) return true;
            return false;
        }
    }

    public bool LevelHasDualAxis
    {
        get
        {
            if (Level == null || Level.pieces == null) return false;
            for (int i = 0; i < Level.pieces.Length; i++) if (Level.pieces[i].HasSecondAxis) return true;
            return false;
        }
    }

    static bool TutorialDone(string id) => PlayerPrefs.GetInt("gecme.tut." + id, 0) == 1;

    public string ActiveMechanicLesson
    {
        get
        {
            string explicitLesson = GameLocale.LevelLesson(Level);
            if (!string.IsNullOrEmpty(explicitLesson)) return explicitLesson;
            if (Level == null || Won) return "";
            if (LevelHasDualAxis && !TutorialDone("corner_slide")) return GameLocale.T("lesson_corner");
            if (LevelHasAnchor && !TutorialDone("fixed_anchor")) return GameLocale.T("lesson_anchor");
            if ((Level.id == "sisli-yol" || Level.id == "cift-surgu" || Level.id == "dolambac") && !TutorialDone("captive_key"))
                return GameLocale.T("lesson_captive");
            return "";
        }
    }

    public int OnboardingStage
    {
        get
        {
            if (Level == null || Won || LevelMenu || ShowcaseMode || (Cinematic != null && Cinematic.Active) || HintTarget.HasValue)
                return 0;
            if (Level.id == "first-touch" && Freed == 0 && Selected < 0)
                return HasOrbited ? 2 : 1;
            // Show mechanic ghost cue on the FIRST encounter with each mechanic on ANY level (including jumped/resumed/daily levels!)
            if (LevelHasDualAxis && Freed == 0 && UndoCount == 0 && Selected < 0 && !TutorialDone("corner_slide"))
                return 21;
            if (LevelHasAnchor && Freed == 0 && Selected < 0 && !TutorialDone("fixed_anchor"))
                return 11;
            if ((Level.id == "sisli-yol" || Level.id == "cift-surgu" || Level.id == "dolambac") && Freed == 0 && UndoCount == 0 && Selected < 0 && !TutorialDone("captive_key"))
                return 14;
            return 0;
        }
    }

    float orbitAccum;
    bool contactCounted;

    readonly SlideGesture slide = new SlideGesture();
    const int MouseId = int.MaxValue;
    int owner = -1;
    bool held, orbit, hadTouches;
    readonly TouchOwnership touchOwnership=new TouchOwnership();
    int pairMode;
    bool pairInStage;
    Vector2 pairCenter;
    float pairSpan;
    const int RightMouseId=MouseId-1;
    Vector2 previous, deferredPress;
    int deferredTap=-1;
    float noticeUntil;
    sealed class UndoSnapshot
    {
        public Motion Puzzle;
        public int Freed;
        public int Selected;
    }

    readonly System.Collections.Generic.List<UndoSnapshot> history = new System.Collections.Generic.List<UndoSnapshot>();
    const int MaxUndoSteps = 64;
    UndoSnapshot pendingUndo;
    bool dragMoved;

    struct SolveStep { public int Piece, AxisSlot; public float From, To, OtherOffset; public bool Exited; }
    readonly System.Collections.Generic.List<SolveStep> solveSteps = new System.Collections.Generic.List<SolveStep>();
    int activeStepPiece = -1, activeStepSlot;
    float activeStepFrom, activeStepOther;
    int dragAxisSlot = -1;
    int reassembleStep;
    float reassembleElapsed;
    const float ReassembleStepDuration = 0.34f;

    bool exitAnim;
    int exitIndex = -1, exitAxisSlot, exitDirection;
    float exitFrom, exitTo, exitOtherOffset, exitElapsed;
    const float ExitDuration = 0.3f;
    bool winAnim;
    float winElapsed, winFloatTime, winScale;
    Vector3[] winStartPos, winEndPos;
    const float WinDuration = 0.55f;

    void Awake()
    {
        Application.targetFrameRate = 60;
        Input.simulateMouseWithTouches = false;
        var levels=new System.Collections.Generic.List<TableData>();
        foreach(var asset in Resources.LoadAll<TextAsset>("Demo"))
            if(asset.name=="Level") levels.Add(JsonUtility.FromJson<TableData>(asset.text));
        levels.Sort((a,b)=>a.order.CompareTo(b.order));
        Levels=levels.ToArray();
        Studio = gameObject.AddComponent<StudioView>();
        Studio.Create();
        Feedback=gameObject.AddComponent<ContactFeedback>();
        Feedback.Setup(Studio);
        Analytics=new GameAnalytics();
        Cinematic=gameObject.AddComponent<CinematicMode>();
        Cinematic.Attach(this);
        Hud = gameObject.AddComponent<TableHud>();
        Hud.Attach(this);
        int resume=Array.FindIndex(Levels,l=>l.id==PlayerPrefs.GetString("gecme.level"));
        LoadLevel(Math.Max(0,resume));
    }

    public void LoadLevel(int index) => LoadLevel(index, false);

    public void LoadLevel(int index, bool daily)
    {
        if(index<0 || index>=Levels.Length) return;
        LevelIndex=index;
        Level=Levels[index];
        LevelMenu=false;
        ShowcaseMode=false;
        PlayingDaily=daily;
        HasOrbited=false;
        orbitAccum=0f;
        if (!daily)
        {
            PlayerPrefs.SetString("gecme.level",Level.id);
            PlayerPrefs.Save();
        }
        Studio.LoadPieces(Level);
        ResetLevelState();
        Analytics?.TrackLevelStart(Level.id, Level.order);
    }

    public void StartDailyLock()
    {
        LoadLevel(DailyLevelIndex, true);
    }

    public void OpenShowcase()
    {
        int first = -1;
        for (int i = 0; i < Levels.Length; i++) if (Completed(i)) { first = i; break; }
        if (first < 0)
        {
            Message(GameLocale.T("showcase_empty"), 1.6f);
            return;
        }
        int target = Completed(LevelIndex) ? LevelIndex : first;
        LoadLevel(target, false);
        ShowcaseMode = true;
        Feedback?.PlaySelect();
    }

    public void StepShowcase(int delta)
    {
        if (!ShowcaseMode || Levels == null) return;
        int n = Levels.Length;
        for (int step = 1; step <= n; step++)
        {
            int idx = (LevelIndex + delta * step % n + n) % n;
            if (Completed(idx))
            {
                LoadLevel(idx, false);
                ShowcaseMode = true;
                Feedback?.PlaySelect();
                return;
            }
        }
    }

    public void ExitShowcase(bool playCurrent)
    {
        if (!ShowcaseMode) return;
        ShowcaseMode = false;
        if (!playCurrent) ToggleLevels();
        else Feedback?.PlaySelect();
    }

    public void ToggleLevels()
    {
        Release();
        ShowcaseMode = false;
        LevelMenu=!LevelMenu;
    }

    void Win()
    {
        WonFirstTime = !Completed(LevelIndex);
        PlayerPrefs.SetInt("gecme.done."+Level.id,1);
        if (PlayingDaily || LevelIndex == DailyLevelIndex)
            PlayerPrefs.SetInt("gecme.daily." + DailyDateKey, 1);
        PlayerPrefs.Save();
        if (Level.id == "first-touch") Analytics?.TrackTutorialComplete("orbit_basics");
        if (LevelHasAnchor) Analytics?.TrackTutorialComplete("fixed_anchor");
        if (Level.id == "sisli-yol" || Level.id == "cift-surgu" || Level.id == "dolambac") Analytics?.TrackTutorialComplete("captive_key");
        if (LevelHasDualAxis) Analytics?.TrackTutorialComplete("corner_slide");
        if (Cinematic == null || !Cinematic.Active) Analytics?.TrackComplete();
        Feedback.Clear();
        Feedback.PlayWin();
        Studio.Highlight(-1);
        if (Cinematic != null && Cinematic.Active)
        {
            // In Cinematic Mode keep clean stage ready for seamless Reverse Assembly loop
            winAnim = false;
            winEndPos = null;
            return;
        }
        Studio.FrameSolution();
        ComputeDisplayLayout(out Vector3[] targets, out float scale);
        int count = Level.pieces.Length;
        winStartPos = new Vector3[count];
        winEndPos = new Vector3[count];
        winScale = scale;
        Vector3 right = Studio.Lens.transform.right;
        Vector3 up = Studio.Lens.transform.up;
        for (int i = 0; i < count; i++)
        {
            winEndPos[i] = targets[i];
            winStartPos[i] = targets[i] + up * -0.85f + right * (i - (count - 1) * 0.5f) * 0.35f;
            Studio.Place(i, winStartPos[i] + Studio.PieceCenter(i) * (winScale * 0.8f), false);
            Studio.SetPieceVisual(i, winScale * 0.2f, 0.8f, true);
        }
        winAnim = true;
        winElapsed = 0f;
        winFloatTime = 0f;
    }

    public void Restart()
    {
        if (Puzzle != null && !Won) Analytics?.TrackRestart(Freed);
        ResetLevelState();
        if (Level != null) Analytics?.TrackLevelStart(Level.id, Level.order);
    }

    void ResetLevelState()
    {
        Release();
        history.Clear();
        solveSteps.Clear();
        activeStepPiece = -1;
        Reassembling = false;
        WonFirstTime = false;
        pendingUndo = null;
        dragMoved = false;
        contactCounted = false;
        exitAnim = false;
        exitIndex = -1;
        winAnim = false;
        winStartPos = null;
        winEndPos = null;
        LevelMenu = false;
        Feedback.Clear();
        HintTarget = null;
        Puzzle = Level.StartMotion();
        Selected = -1;
        Freed = 0;
        Notice = "";
        Studio.ResetView();
        for (int i = 0; i < Level.pieces.Length; i++)
        {
            Studio.Piece(i).localScale=Vector3.one;
            Studio.Piece(i).localRotation=Quaternion.identity;
            Studio.SetPieceVisual(i, 1f, 0f, true);
            Studio.Place(i, Vector3.zero, false);
        }
        Studio.Highlight(-1);
    }

    public void Undo()
    {
        if (!CanUndo) return;
        Release();
        winAnim = false;
        winStartPos = null;
        winEndPos = null;
        Feedback.Clear();
        HintTarget = null;
        int last = history.Count - 1;
        var snap = history[last];
        history.RemoveAt(last);
        if (solveSteps.Count > 0) solveSteps.RemoveAt(solveSteps.Count - 1);
        Puzzle = snap.Puzzle.Copy();
        Freed = snap.Freed;
        for (int i = 0; i < Level.pieces.Length; i++)
        {
            Studio.Piece(i).localRotation = Quaternion.identity;
            Studio.SetPieceVisual(i, 1f, 0f, true);
            bool removed = Puzzle.Removed(i);
            Studio.Place(i, PieceWorldOffset(i), removed);
        }
        int nextSelected = snap.Selected >= 0 && snap.Selected < Level.pieces.Length && !Puzzle.Removed(snap.Selected)
            ? snap.Selected : -1;
        Selected = nextSelected;
        Studio.Highlight(nextSelected);
        Feedback.PlaySelect();
        Analytics?.TrackUndo(history.Count);
        Message(GameLocale.T("undone"), 1.2f);
    }

    Vector3 PieceWorldOffset(int i)
    {
        Vector3 v = Level.pieces[i].axis.Vector * Puzzle.Offset(i, 0);
        if (Puzzle.AxisCount(i) > 1) v += Level.pieces[i].axis2.Vector * Puzzle.Offset(i, 1);
        return v;
    }

    Vector3 PieceWorldOffset(int i, int axisSlot, float mainOffset, float otherOffset)
    {
        if (Puzzle.AxisCount(i) <= 1) return Level.pieces[i].axis.Vector * mainOffset;
        return Level.pieces[i].AxisVector(axisSlot) * mainOffset + Level.pieces[i].AxisVector(1 - axisSlot) * otherOffset;
    }

    void CommitPendingUndo(int axisSlot)
    {
        if (dragMoved || pendingUndo == null) return;
        dragMoved = true;
        activeStepPiece = Selected;
        activeStepSlot = axisSlot;
        activeStepFrom = pendingUndo.Puzzle.Offset(Selected, axisSlot);
        activeStepOther = pendingUndo.Puzzle.AxisCount(Selected) > 1 ? pendingUndo.Puzzle.Offset(Selected, 1 - axisSlot) : 0f;
        if (history.Count >= MaxUndoSteps) history.RemoveAt(0);
        history.Add(pendingUndo);
        pendingUndo = null;
        Analytics?.TrackMove(false);
    }

    void FinalizeActiveStep(float toOffset, bool exited)
    {
        if (activeStepPiece >= 0 && (exited || Mathf.Abs(toOffset - activeStepFrom) > 0.01f))
            solveSteps.Add(new SolveStep { Piece = activeStepPiece, AxisSlot = activeStepSlot, From = activeStepFrom, To = toOffset, OtherOffset = activeStepOther, Exited = exited });
        activeStepPiece = -1;
    }

    public void Reassemble()
    {
        if (!CanReassemble) return;
        Release();
        winAnim = false;
        winEndPos = null;
        Reassembling = true;
        reassembleStep = solveSteps.Count - 1;
        reassembleElapsed = 0f;
        Studio.ResetView();
        Studio.Highlight(-1);
        for (int i = 0; i < Level.pieces.Length; i++)
        {
            Studio.Piece(i).localRotation = Quaternion.identity;
            Studio.SetPieceVisual(i, 1f, 0f, true);
            bool hide = !Puzzle.Fixed(i);
            Studio.Place(i, Vector3.zero, hide);
        }
        Feedback.PlaySelect();
    }

    public void CopyAnalyticsLog()
    {
        if (Analytics == null) return;
        GUIUtility.systemCopyBuffer = Analytics.ExportLogText();
        Feedback?.PlaySelect();
        Message(GameLocale.T("log_copied"), 1.8f);
    }

    public void ApplyCinematicPreview(int piece, int axisSlot, float offset, float otherOffset)
    {
        Studio.Place(piece, PieceWorldOffset(piece, axisSlot, offset, otherOffset), false);
    }

    public void CommitCinematicStep(int piece, int axisSlot, float from, float to, float otherOffset, bool willExit, int exitDir)
    {
        float delta = to - Puzzle.Offset(piece, axisSlot);
        float reached = Puzzle.Slide(piece, axisSlot, delta, out bool autoExit);
        Studio.Place(piece, PieceWorldOffset(piece), Puzzle.Removed(piece));
        if (autoExit || willExit)
        {
            activeStepPiece = piece;
            activeStepSlot = axisSlot;
            activeStepFrom = from;
            activeStepOther = otherOffset;
            StartExitAnimation(piece, axisSlot, reached, exitDir);
        }
        else
        {
            solveSteps.Add(new SolveStep { Piece = piece, AxisSlot = axisSlot, From = from, To = reached, OtherOffset = otherOffset, Exited = false });
            Feedback.PlaySelect();
        }
    }

    public void Hint()
    {
        if (!HintsAvailable || Won || exitAnim || LevelMenu) return;
        Release();
        HintTarget = null;
        if (!HintSolver.TryNext(Puzzle, out int piece, out int axisSlot, out float target))
        {
            Message(GameLocale.T("no_path"), 4);
            return;
        }
        Select(piece);
        HintAxisSlot = axisSlot;
        HintTarget = target;
        Notice = "";
        Analytics?.TrackHint(Freed);
    }

    public void ResetView()
    {
        Release();
        Studio.ResetView();
        if(Won)DisplayParts();
    }

    void Message(string text, float duration)
    {
        Notice = text;
        noticeUntil = Time.unscaledTime + duration;
    }

    void Select(int i)
    {
        int previousSelected = Selected;
        if (Selected != i) HintTarget = null;
        Selected = i;
        Studio.Highlight(i);
        if (i >= 0 && i != previousSelected && !exitAnim) Feedback.PlaySelect();
    }

    void Release()
    {
        if (activeStepPiece >= 0 && Puzzle != null) FinalizeActiveStep(Puzzle.Offset(activeStepPiece, activeStepSlot), false);
        if (held) slide.End(owner);
        Feedback.Release();
        held = false;
        orbit = false;
        owner = -1;
        deferredTap=-1;
        dragAxisSlot = -1;
        pendingUndo = null;
        dragMoved = false;
        contactCounted = false;
    }

    void Begin(int id, Vector2 point,bool orbitOnly=false)
    {
        if (held) return;
        if (!orbitOnly && Hud.ActionAt(point)) return;
        if (LevelMenu || !Hud.IsStage(point)) return;
        held = true;
        owner = id;
        previous = point;
        bool canPick=!orbitOnly && !Won && !exitAnim && !ShowcaseMode && (Cinematic == null || !Cinematic.Active);
        int exact=canPick?Studio.Pick(point):-1;
        int guideSlot = 0;
        bool guide=canPick && Hud.GuideAt(point, out guideSlot);
        int hit=guide?Selected:exact;
        if (hit >= 0 && Puzzle.Fixed(hit))
        {
            Feedback.PlaySelect();
            Message(GameLocale.T("fixed_notice"), 1.2f);
            orbit = true;
            return;
        }
        // A drag belongs to the guide; a tap can select the visible piece beneath it.
        deferredTap=guide && exact!=hit?exact:-1;
        deferredPress=point;
        if(hit>=0)Select(hit);
        orbit=hit<0;
        if(orbit)return;
        Notice = "";
        pendingUndo = new UndoSnapshot { Puzzle = Puzzle.Copy(), Freed = Freed, Selected = Selected };
        dragMoved = false;
        if (Puzzle.AxisCount(Selected) == 1)
        {
            dragAxisSlot = 0;
            Vector2 projected = Studio.SlideAxisPixels(Selected, 0);
            slide.Begin(id, point.x, point.y, projected.x, projected.y, PointerSlop());
        }
        else if (guide)
        {
            dragAxisSlot = guideSlot;
            Vector2 projected = Studio.SlideAxisPixels(Selected, dragAxisSlot);
            slide.Begin(id, point.x, point.y, projected.x, projected.y, PointerSlop());
        }
        else
        {
            dragAxisSlot = -1;
        }
    }
    static float PointerSlop() => Mathf.Max(3f,Mathf.Min(Screen.width,Screen.height)*.008f);

    void FinishPointer(int id, Vector2 point)
    {
        if(!held || id!=owner)return;
        Drag(id,point);
        if(!held)return;
        if(deferredTap>=0)Select(deferredTap);
        Release();
    }


    void Drag(int id, Vector2 point)
    {
        if (!held || id != owner) return;
        Vector2 from=previous;
        previous=point;
        if (orbit)
        {
            Studio.Orbit(from,point);
            if (!HasOrbited)
            {
                orbitAccum += (point - from).magnitude;
                if (orbitAccum >= Mathf.Min(Screen.width, Screen.height) * 0.08f) HasOrbited = true;
            }
            return;
        }
        if (exitAnim) return;
        if(deferredTap>=0)
        {
            float slop=PointerSlop();
            if((point-deferredPress).sqrMagnitude>=slop*slop)deferredTap=-1;
        }
        int i = Selected;
        if (dragAxisSlot < 0)
        {
            Vector2 deltaPx = point - deferredPress;
            float slop = PointerSlop();
            if (deltaPx.sqrMagnitude < slop * slop) return;
            float bestScore = -1f;
            int bestSlot = 0;
            for (int slot = 0; slot < Puzzle.AxisCount(i); slot++)
            {
                Vector2 ax = Studio.SlideAxisPixels(i, slot);
                float len = ax.magnitude;
                if (len < 0.001f) continue;
                float proj = Vector2.Dot(deltaPx, ax / len);
                int sign = proj >= 0f ? 1 : -1;
                float score = Mathf.Abs(proj) * (Puzzle.CanSlide(i, slot, sign) ? 1.35f : 1f);
                if (HintTarget.HasValue && slot == HintAxisSlot && (HintTarget.Value - Puzzle.Offset(i, slot)) * proj > 0f)
                    score *= 1.25f;
                if (score > bestScore) { bestScore = score; bestSlot = slot; }
            }
            dragAxisSlot = bestSlot;
            Vector2 chosen = Studio.SlideAxisPixels(i, dragAxisSlot);
            slide.Begin(id, deferredPress.x, deferredPress.y, chosen.x, chosen.y, slop);
        }
        float distance = slide.Drag(id, point.x, point.y);
        if (Mathf.Abs(distance) < .00001f) return;
        int slotNow = dragAxisSlot;
        float before = Puzzle.Offset(i, slotNow);
        if (HintTarget.HasValue)
        {
            if (slotNow != HintAxisSlot) HintTarget = null;
            else
            {
                float remaining = HintTarget.Value - before;
                if (distance * remaining > 0f)
                    distance = Mathf.Sign(distance) * Mathf.Min(Mathf.Abs(distance), Mathf.Abs(remaining));
                else
                    HintTarget = null;
            }
        }
        float after = Puzzle.Slide(i, slotNow, distance, out bool autoExit, out Motion.Contact contact);
        bool removed = Puzzle.Removed(i);
        if (autoExit || removed || Mathf.Abs(after - before) > .005f) CommitPendingUndo(slotNow);
        Feedback.Observe(contact);
        if (contact.Blockers == 0 && Mathf.Abs(after - before) > .0001f)
            Feedback.UpdateSlide(after - before, Time.unscaledDeltaTime);
        Studio.Place(i, PieceWorldOffset(i), removed);
        if (HintTarget.HasValue && Mathf.Abs(after - HintTarget.Value) < .00001f)
        {
            HintTarget = null;
            if (!autoExit)
            {
                Message(GameLocale.T("move_done"), 1.5f);
                Release();
                return;
            }
        }
        if (autoExit)
        {
            StartExitAnimation(i, slotNow, after, distance>0?1:-1);
            return;
        }
        if (removed)
        {
            FinalizeActiveStep(after, true);
            Feedback.PlayRelease();
            Freed++;
            if (Won) Win();
            Select(-1);
            Message(GameLocale.F("piece_freed", GameLocale.PieceName(Level.pieces[i].name)), 1.5f);
            Release();
        }
        else if (contact.Blockers!=0)
        {
            if (!contactCounted) { contactCounted = true; Analytics?.TrackContact(); }
            Message(GameLocale.T("blocked"), .8f);
        }
        else if (Mathf.Abs(after-before) > .0001f) { contactCounted = false; Notice = ""; }
    }

    void StartExitAnimation(int i, int axisSlot, float from, int direction)
    {
        exitAnim = true;
        exitIndex = i;
        exitAxisSlot = axisSlot;
        exitFrom = from;
        exitDirection=direction;
        exitTo=from+direction*1.35f;
        exitOtherOffset = Puzzle.AxisCount(i) > 1 ? Puzzle.Offset(i, 1 - axisSlot) : 0f;
        exitElapsed = 0f;
        FinalizeActiveStep(exitTo, true);
        Release();
        Feedback.PlayRelease();
        Studio.Highlight(i);
    }

    void UpdateExitAnimation(float dt)
    {
        if (!exitAnim) return;
        int i = exitIndex;
        exitElapsed += dt;
        float t = Mathf.Clamp01(exitElapsed / ExitDuration);
        float travel = 1f - Mathf.Pow(1f - t, 3f);
        float target=Mathf.Lerp(exitFrom, exitTo, travel);
        float scale, flash;
        bool castShadows = true;
        if (t < 0.25f)
        {
            float pop = t / 0.25f;
            scale = Mathf.Lerp(1f, 1.06f, pop);
            flash = Mathf.Lerp(1f, 0.35f, pop);
        }
        else
        {
            float u = (t - 0.25f) / 0.75f;
            scale = Mathf.Lerp(1.06f, 0.02f, u * u * (3f - 2f * u));
            flash = Mathf.Lerp(0.35f, 0f, u);
            castShadows = u < 0.45f;
        }
        Vector3 offset = PieceWorldOffset(i, exitAxisSlot, target, exitOtherOffset) + Studio.PieceCenter(i) * (1f - scale);
        Studio.Place(i, offset, false);
        Studio.SetPieceVisual(i, scale, flash, castShadows);
        if(t>=1f)
        {
            Studio.SetPieceVisual(i, 1f, 0f, true);
            bool removed=Puzzle.FinishExit(i,exitAxisSlot,exitDirection);
            Studio.Place(i,PieceWorldOffset(i,exitAxisSlot,removed?exitTo:exitFrom,exitOtherOffset),removed);
            exitAnim = false;
            exitIndex = -1;
            if (!removed) return;
            Freed++;
            if (Won) Win();
            Select(-1);
            Message(GameLocale.F("piece_freed", GameLocale.PieceName(Level.pieces[i].name)), 1.5f);
        }
    }

    void ComputeDisplayLayout(out Vector3[] targets, out float scale)
    {
        Vector3 right=Studio.Lens.transform.right;
        int count = Level.pieces.Length;
        const float gap=.25f;
        float width = Mathf.Min(5.75f, 1.2f * count + gap * (count - 1));
        var bounds = new Bounds[count];
        var spans = new float[count];
        float total=0;
        for(int i=0;i<count;i++)
        {
            bounds[i]=Studio.Piece(i).GetComponent<MeshFilter>().sharedMesh.bounds;
            spans[i]=Vector3.Dot(new Vector3(Mathf.Abs(right.x),Mathf.Abs(right.y),Mathf.Abs(right.z)),bounds[i].size);
            total+=spans[i];
        }
        scale=(width-gap*(count-1))/total;
        targets = new Vector3[count];
        float cursor=-width/2;
        for(int i=0;i<count;i++)
        {
            float span=spans[i]*scale;
            targets[i]=right*(cursor+span/2)-bounds[i].center*scale;
            cursor+=span+gap;
        }
    }

    void DisplayParts()
    {
        winAnim = false;
        Studio.FrameSolution();
        ComputeDisplayLayout(out Vector3[] targets, out float scale);
        winEndPos = targets;
        winScale = scale;
        for(int i=0;i<Level.pieces.Length;i++)
        {
            Studio.Place(i, winEndPos[i], false);
            Studio.SetPieceVisual(i, winScale, 0f, true);
        }
    }

    static float EaseOutBack(float p)
    {
        const float c1 = 1.35f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
    }

    void UpdateWinAnimation(float dt)
    {
        if (!Won || winEndPos == null) return;
        int count = Level.pieces.Length;
        if (winAnim)
        {
            winElapsed += dt;
            float pieceDur = WinDuration - 0.16f;
            for (int i = 0; i < count; i++)
            {
                float startDelay = i * (0.16f / Mathf.Max(1, count - 1));
                float p = Mathf.Clamp01((winElapsed - startDelay) / pieceDur);
                float scale = Mathf.LerpUnclamped(0.2f * winScale, winScale, EaseOutBack(p));
                float travel = 1f - Mathf.Pow(1f - p, 3f);
                Vector3 pos = Vector3.Lerp(winStartPos[i], winEndPos[i], travel);
                Vector3 center = Studio.PieceCenter(i);
                pos += center * (winScale - scale);
                float flash = Mathf.Lerp(0.75f, 0f, p);
                Studio.Place(i, pos, false);
                Studio.SetPieceVisual(i, scale, flash, true);
            }
            if (winElapsed >= WinDuration)
            {
                for (int i = 0; i < count; i++)
                {
                    Studio.Place(i, winEndPos[i], false);
                    Studio.SetPieceVisual(i, winScale, 0f, true);
                }
                winAnim = false;
            }
            return;
        }
        winFloatTime += dt;
        Vector3 up = Studio.Lens.transform.up;
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = winEndPos[i] + up * (Mathf.Sin(winFloatTime * 1.8f + i * 0.75f) * 0.03f);
            Studio.Place(i, pos, false);
        }
    }

    void UpdateReassembleAnimation(float dt)
    {
        if (!Reassembling) return;
        if (reassembleStep < 0 || reassembleStep >= solveSteps.Count)
        {
            Reassembling = false;
            return;
        }
        var step = solveSteps[reassembleStep];
        reassembleElapsed += dt;
        float t = Mathf.Clamp01(reassembleElapsed / ReassembleStepDuration);
        float ease = 1f - Mathf.Pow(1f - t, 3f);
        float offsetVal = Mathf.Lerp(step.To, step.From, ease);
        float scale = step.Exited ? Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(t * 1.5f)) : 1f;
        float flash = step.Exited ? Mathf.Lerp(0.55f, 0f, t) : 0f;
        Vector3 pos = PieceWorldOffset(step.Piece, step.AxisSlot, offsetVal, step.OtherOffset) + Studio.PieceCenter(step.Piece) * (1f - scale);
        Studio.Place(step.Piece, pos, false);
        Studio.SetPieceVisual(step.Piece, scale, flash, true);
        if (t >= 1f)
        {
            Studio.Place(step.Piece, PieceWorldOffset(step.Piece, step.AxisSlot, step.From, step.OtherOffset), false);
            Studio.SetPieceVisual(step.Piece, 1f, 0f, true);
            Feedback.PlaySelect();
            reassembleStep--;
            reassembleElapsed = 0f;
            if (reassembleStep < 0)
            {
                Reassembling = false;
                Feedback.PlayRelease();
            }
        }
    }

    void Update()
    {
        if (Notice.Length != 0 && Time.unscaledTime > noticeUntil) Notice = "";
        UpdateExitAnimation(Time.unscaledDeltaTime);
        UpdateReassembleAnimation(Time.unscaledDeltaTime);
        UpdateWinAnimation(Time.unscaledDeltaTime);
        if (ShowcaseMode && !held && Input.touchCount == 0)
            Studio.AutoRotate(Time.unscaledDeltaTime * 18f);
        if (Input.touchCount>0)
        {
            if(!hadTouches) Release();
            hadTouches=true;
            ReadTouches();
            return;
        }
        if(hadTouches)
        {
            hadTouches=false;
            touchOwnership.Update(0,0,0);
            Release();
            return;
        }

        touchOwnership.Update(0,0,0);
        Vector2 mouse=Input.mousePosition;
        if(Input.GetMouseButtonDown(0))Begin(MouseId,mouse);
        if(Input.GetMouseButtonDown(1))Begin(RightMouseId,mouse,true);
        if(held && (owner==MouseId || owner==RightMouseId))
        {
            int button=owner==MouseId?0:1;
            if(Input.GetMouseButton(button))Drag(owner,mouse);
            else if(Input.GetMouseButtonUp(button)) FinishPointer(owner,mouse);
        }
        float wheel=Input.mouseScrollDelta.y;
        if(!held && !LevelMenu && Hud.IsStage(mouse) && wheel!=0f)
            Studio.Zoom(Mathf.Exp(wheel*.10f));
    }

    void ReadTouches()
    {
        Touch first=default,second=default;
        int active=0;
        for(int i=0;i<Input.touchCount;i++)
        {
            Touch touch=Input.GetTouch(i);
            if(touch.phase==TouchPhase.Began)TouchStarts++;
            if(touch.phase==TouchPhase.Ended || touch.phase==TouchPhase.Canceled)continue;
            if(active==0)first=touch;
            else if(active==1)second=touch;
            active++;
        }

        if(active==0 && held && Input.touchCount==1)
        {
            Touch ended=Input.GetTouch(0);
            if(ended.phase==TouchPhase.Ended) FinishPointer(ended.fingerId,ended.position);
        }

        switch(touchOwnership.Update(active,first.fingerId,second.fingerId))
        {
            case 1:
                if(first.phase==TouchPhase.Began)Begin(first.fingerId,first.position);
                break;
            case 2:
                if(first.phase==TouchPhase.Moved)Drag(first.fingerId,first.position);
                break;
            case 3:
                Release();
                pairCenter=(first.position+second.position)*.5f;
                pairSpan=Vector2.Distance(first.position,second.position);
                pairMode=0;
                // A wide pinch can straddle the stage while its midpoint still targets the puzzle.
                pairInStage=!LevelMenu && Hud.IsStage(pairCenter);
                break;
            case 4:
                if(pairInStage)UpdatePair(first.position,second.position);
                break;
            default:
                Release();
                break;
        }
    }

    void UpdatePair(Vector2 first,Vector2 second)
    {
        Vector2 center=(first+second)*.5f;
        float span=Vector2.Distance(first,second);
        if(pairMode==0)
        {
            float centerTravel=Vector2.Distance(center,pairCenter);
            float separation=Mathf.Abs(span-pairSpan)*.75f;
            float slop=Mathf.Max(4f,Mathf.Min(Screen.width,Screen.height)*.012f);
            if(Mathf.Max(centerTravel,separation)<slop)return;
            pairMode=separation>centerTravel?2:1;
        }
        if(pairMode==1)
        {
            Studio.Orbit(pairCenter,center);
            if (!HasOrbited)
            {
                orbitAccum += (center - pairCenter).magnitude;
                if (orbitAccum >= Mathf.Min(Screen.width, Screen.height) * 0.08f) HasOrbited = true;
            }
        }
        else if(pairSpan>1f && span>1f)Studio.Zoom(span/pairSpan);
        pairCenter=center;
        pairSpan=span;
    }

    void Interrupt()
    {
        Release();
        touchOwnership.Cancel();
    }

    void OnApplicationFocus(bool focus) { if (!focus) { Interrupt(); Analytics?.Flush(); } }
    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Interrupt();
            if (Puzzle != null && !Won && (Cinematic == null || !Cinematic.Active))
                Analytics?.TrackLevelLeave("background", Freed);
            Analytics?.TrackSessionEnd();
        }
        else
        {
            if (Puzzle != null && !Won && (Cinematic == null || !Cinematic.Active))
                Analytics?.TrackLevelResume("foreground");
        }
    }
    void OnApplicationQuit()
    {
        if (Puzzle != null && !Won && (Cinematic == null || !Cinematic.Active))
            Analytics?.TrackLevelLeave("quit", Freed);
        Analytics?.TrackSessionEnd();
    }
}
