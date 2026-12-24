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
    public int NormalLevelIndex { get; private set; }
    public bool LevelMenu { get; private set; }
    public GameMode Mode { get; private set; } = GameMode.Normal;
    public bool HintsAvailable => true;
    public bool CanUndo => history.Count > 0 && !exitAnim && !LevelMenu && !ShowcaseMode && !InCinematic;
    public int UndoCount => history.Count;
    public bool HasNext => Mode == GameMode.Normal && LevelIndex + 1 < Levels.Length;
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
    public int CollectionCompleted(string collectionId)
    {
        int c = 0;
        if (Levels != null)
            for (int i = 0; i < Levels.Length; i++)
                if (Levels[i].collection == collectionId && Completed(i)) c++;
        return c;
    }
    public int CollectionTotal(string collectionId)
    {
        int c = 0;
        if (Levels != null)
            for (int i = 0; i < Levels.Length; i++)
                if (Levels[i].collection == collectionId) c++;
        return c;
    }
    public bool ShowcaseMode => Mode == GameMode.Showcase;
    public bool PlayingDaily => Mode == GameMode.Daily;
    public bool InCinematic => Mode == GameMode.Cinematic;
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
    public bool ResetArmed => resetArmedUntil > Time.unscaledTime;
    public bool NeedsResetConfirm => !Won && (UndoCount > 0 || Freed > 0) && (Mode == GameMode.Normal || Mode == GameMode.Daily);
    public bool MechanicHelpOpen { get; private set; }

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

    public bool LevelHasCaptiveKey =>
        Level != null && (Level.id == "sisli-yol" || Level.id == "cift-surgu" || Level.id == "dolambac" || Level.id == "return" || Level.id == "master");

    public int LevelPrimaryMechanicStage
    {
        get
        {
            if (Level == null) return 0;
            if (LevelHasDualAxis) return 21;
            if (LevelHasAnchor) return 11;
            if (LevelHasCaptiveKey) return 14;
            if (Level.id == "first-touch") return 1;
            return 0;
        }
    }

    public bool HasMechanicHelp => LevelPrimaryMechanicStage != 0 && !Won && !LevelMenu && !ShowcaseMode && !InCinematic;

    public void ToggleMechanicHelp()
    {
        if (!HasMechanicHelp) return;
        MechanicHelpOpen = !MechanicHelpOpen;
        Feedback?.PlaySelect();
    }

    static bool TutorialDone(string id) => PlayerPrefs.GetInt("gecme.tut." + id, 0) == 1;

    public static int ResolveContinueIndex(int currentIndex, bool currentWon, bool hasActiveProgress, bool[] completed)
    {
        if (completed == null || completed.Length == 0) return Math.Max(0, currentIndex);
        int n = completed.Length;
        int clamped = Math.Max(0, Math.Min(n - 1, currentIndex));
        if (!currentWon && hasActiveProgress) return clamped;
        if (!currentWon && !completed[clamped]) return clamped;
        for (int step = 1; step < n; step++)
        {
            int idx = (clamped + step) % n;
            if (!completed[idx]) return idx;
        }
        return clamped + 1 < n ? clamped + 1 : clamped;
    }

    public int ContinueTargetIndex
    {
        get
        {
            if (Levels == null || Levels.Length == 0) return 0;
            int n = Levels.Length;
            int idx = Mathf.Clamp(NormalLevelIndex, 0, n - 1);
            bool activeUnfinished = (Mode == GameMode.Normal && !Won && (Freed > 0 || UndoCount > 0))
                || (savedNormalState != null && savedNormalState.LevelId == Levels[idx].id && !savedNormalState.Won && savedNormalState.HasProgress);
            bool currentWon = (Mode == GameMode.Normal && LevelIndex == idx && Won);
            var done = new bool[n];
            for (int i = 0; i < n; i++) done[i] = Completed(i);
            return ResolveContinueIndex(idx, currentWon, activeUnfinished, done);
        }
    }

    public string ContinueSubtitle
    {
        get
        {
            if (Levels == null || Levels.Length == 0) return "";
            int targetIdx = ContinueTargetIndex;
            TableData targetLv = Levels[targetIdx];
            string baseLabel = "#" + (targetIdx + 1) + "  " + GameLocale.LevelTitle(targetLv);
            if (Mode == GameMode.Normal && LevelIndex == targetIdx && !Won && (Freed > 0 || UndoCount > 0))
                return baseLabel + " · " + GameLocale.F("freed_fmt", Freed, MovableCount);
            if (savedNormalState != null && savedNormalState.LevelId == targetLv.id && !savedNormalState.Won && savedNormalState.HasProgress)
            {
                int movable = 0;
                for (int i = 0; i < targetLv.pieces.Length; i++) if (!targetLv.pieces[i].anchor) movable++;
                return baseLabel + " · " + GameLocale.F("freed_fmt", savedNormalState.Freed, movable);
            }
            return baseLabel;
        }
    }

    public string ActiveMechanicLesson
    {
        get
        {
            if (Level == null || Won) return "";
            if (MechanicHelpOpen)
            {
                int st = LevelPrimaryMechanicStage;
                if (st == 21) return GameLocale.T("lesson_corner");
                if (st == 11) return GameLocale.T("lesson_anchor");
                if (st == 14) return GameLocale.T("lesson_captive");
                if (st == 1) return GameLocale.T("lesson_orbit");
            }
            int stage = OnboardingStage;
            if (stage == 11) return GameLocale.T("lesson_anchor");
            if (stage == 14) return GameLocale.T("lesson_captive");
            if (stage == 21) return GameLocale.T("lesson_corner");
            string explicitLesson = GameLocale.LevelLesson(Level);
            if (!string.IsNullOrEmpty(explicitLesson)) return explicitLesson;
            return "";
        }
    }

    public int OnboardingStage
    {
        get
        {
            if (Level == null || Won || LevelMenu || ShowcaseMode || InCinematic || HintTarget.HasValue)
                return 0;
            if (MechanicHelpOpen)
                return LevelPrimaryMechanicStage;
            if (Level.id == "first-touch" && Freed == 0)
                return HasOrbited ? (Selected < 0 ? 2 : 0) : 1;
            // Experience-driven cues stay visible even while a piece is selected until the mechanic is experienced.
            // Dedicated L21 Corner introduces 2-axis L-slide first; general combined levels (e.g. Daily L24) teach Fixed Anchor first.
            if (Level.id == "kose" && LevelHasDualAxis && !TutorialDone("corner_slide"))
                return 21;
            if (LevelHasAnchor && !TutorialDone("fixed_anchor"))
                return 11;
            if (LevelHasDualAxis && !TutorialDone("corner_slide"))
                return 21;
            if (LevelHasCaptiveKey && !TutorialDone("captive_key"))
                return 14;
            if (Time.unscaledTime < stuckCueUntil && LevelPrimaryMechanicStage != 0)
                return LevelPrimaryMechanicStage;
            return 0;
        }
    }

    public int TutorialAnchorIndex
    {
        get
        {
            if (Puzzle == null) return -1;
            for (int i = 0; i < Puzzle.Count; i++)
                if (Puzzle.Fixed(i)) return i;
            return -1;
        }
    }

    public int TutorialDualAxisIndex
    {
        get
        {
            if (Puzzle == null) return -1;
            for (int i = 0; i < Puzzle.Count; i++)
                if (!Puzzle.Removed(i) && !Puzzle.Fixed(i) && Puzzle.AxisCount(i) > 1) return i;
            return -1;
        }
    }

    public int TutorialMovableIndex
    {
        get
        {
            if (Puzzle == null) return -1;
            // On Captive Key tutorial, highlight a piece that can slide partially (without spoiling solution order)
            int fallback = -1;
            for (int i = 0; i < Puzzle.Count; i++)
            {
                if (Puzzle.Removed(i) || Puzzle.Fixed(i)) continue;
                bool canSlide = Puzzle.CanSlide(i, 0, -1) || Puzzle.CanSlide(i, 0, 1);
                if (!canSlide) continue;
                if (fallback < 0) fallback = i;
                bool canExit = Puzzle.CanExit(i, 0, -1) || Puzzle.CanExit(i, 0, 1);
                if (OnboardingStage == 14 && !canExit) return i;
                if (OnboardingStage == 11) return i;
            }
            return fallback;
        }
    }

    float orbitAccum;
    bool contactCounted;
    float resetArmedUntil;
    bool touchedFixedAnchor;
    bool movedMovableOnAnchorLevel;
    int dualAxisMask;
    int stuckFixedTaps;
    int stuckBlockedHits;
    float stuckCueUntil;
    float dragStartOffset;
    int dragLastDir;
    readonly IKeyValueStore stateStore = new UnityPrefsStore();
    SavedPuzzleState savedNormalState;
    SavedPuzzleState suspendedSession;
    GameMode suspendedMode = GameMode.Normal;
    int suspendedLevelIndex;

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
    const float ExitDuration = 0.34f;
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
        NormalLevelIndex = Math.Max(0, resume);
        TableData startLv = Levels[NormalLevelIndex];
        bool hasStartupMid = PlayStateStore.TryLoadNormal(stateStore, startLv.id, startLv.pieces.Length, PlayStateStore.ComputeGeometryHash(startLv), out SavedPuzzleState startupSaved)
            && startupSaved != null && !startupSaved.Won && startupSaved.HasProgress;
        if (!hasStartupMid && Completed(NormalLevelIndex))
            NormalLevelIndex = ContinueTargetIndex;
        LoadPlayLevel(NormalLevelIndex, GameMode.Normal, tryRestore: true);
    }

    public void LoadLevel(int index) => LoadLevel(index, false);

    public void LoadLevel(int index, bool daily)
    {
        if (index < 0 || index >= Levels.Length) return;
        GameMode targetMode = daily ? GameMode.Daily : GameMode.Normal;
        if (!daily && Mode == GameMode.Normal && index == NormalLevelIndex && !Won && HasCurrentProgress())
        {
            LevelMenu = false;
            return;
        }
        if (Mode == GameMode.Normal && daily) SaveCurrentPlayState();
        if (Mode == GameMode.Daily && !daily) SaveCurrentPlayState();
        if (!daily)
        {
            NormalLevelIndex = index;
            savedNormalState = null;
            PlayStateStore.SaveNormal(stateStore, null);
        }
        LoadPlayLevel(index, targetMode, tryRestore: daily);
    }

    void LoadPlayLevel(int index, GameMode targetMode, bool tryRestore)
    {
        if (index < 0 || index >= Levels.Length) return;
        LevelIndex = index;
        Level = Levels[index];
        Mode = targetMode;
        LevelMenu = false;
        HasOrbited = false;
        orbitAccum = 0f;
        resetArmedUntil = 0f;
        MechanicHelpOpen = false;
        touchedFixedAnchor = false;
        movedMovableOnAnchorLevel = false;
        dualAxisMask = 0;
        stuckFixedTaps = 0;
        stuckBlockedHits = 0;
        stuckCueUntil = 0f;
        if (targetMode == GameMode.Normal)
        {
            NormalLevelIndex = index;
            PlayerPrefs.SetString("gecme.level", Level.id);
            PlayerPrefs.Save();
        }
        Studio.LoadPieces(Level);
        ResetLevelState(clearSaved: false);

        bool restored = false;
        if (tryRestore)
        {
            string geoHash = PlayStateStore.ComputeGeometryHash(Level);
            SavedPuzzleState candidate = null;
            bool loaded = targetMode == GameMode.Daily
                ? PlayStateStore.TryLoadDaily(stateStore, Level.id, Level.pieces.Length, DailyDateKey, geoHash, out candidate)
                : PlayStateStore.TryLoadNormal(stateStore, Level.id, Level.pieces.Length, geoHash, out candidate);
            if (loaded && candidate != null && !candidate.Won && candidate.HasProgress)
                restored = ApplySavedState(candidate);
        }
        if (targetMode == GameMode.Normal)
            savedNormalState = restored ? CaptureState() : null;

        Analytics?.TrackLevelStart(Level.id, Level.order, targetMode == GameMode.Daily ? "daily" : "normal", restored);
    }

    public void ContinueNormal()
    {
        int target = ContinueTargetIndex;
        if (Mode == GameMode.Normal && !Won && LevelIndex == target)
        {
            LevelMenu = false;
            return;
        }
        if (Mode == GameMode.Daily)
            SaveCurrentPlayState();
        if (Mode == GameMode.Showcase && suspendedMode == GameMode.Normal && suspendedSession != null
            && !suspendedSession.Won && suspendedLevelIndex == target)
        {
            RestoreSuspendedPlay();
            LevelMenu = false;
            return;
        }
        NormalLevelIndex = target;
        LoadPlayLevel(target, GameMode.Normal, tryRestore: true);
    }

    public void StartDailyLock()
    {
        if (Mode == GameMode.Normal) SaveCurrentPlayState();
        LoadPlayLevel(DailyLevelIndex, GameMode.Daily, tryRestore: true);
    }

    bool HasCurrentProgress()
    {
        if (Puzzle == null) return false;
        if (Freed > 0 || history.Count > 0) return true;
        for (int i = 0; i < Puzzle.Count; i++)
        {
            if (Puzzle.Removed(i) || Mathf.Abs(Puzzle.Offset(i, 0)) > 0.001f) return true;
            if (Puzzle.AxisCount(i) > 1 && Mathf.Abs(Puzzle.Offset(i, 1)) > 0.001f) return true;
        }
        return false;
    }

    SavedPuzzleState CaptureState()
    {
        if (Level == null || Puzzle == null) return null;
        Puzzle.ExportState(out float[] o1, out float[] o2, out bool[] rem);
        var hist = new System.Collections.Generic.List<SavedUndoEntry>(history.Count);
        for (int i = 0; i < history.Count; i++)
        {
            history[i].Puzzle.ExportState(out float[] ho1, out float[] ho2, out bool[] hrem);
            hist.Add(new SavedUndoEntry { Offsets = ho1, Offsets2 = ho2, Removed = hrem, Freed = history[i].Freed, Selected = history[i].Selected });
        }
        var steps = new System.Collections.Generic.List<SavedSolveStep>(solveSteps.Count);
        for (int i = 0; i < solveSteps.Count; i++)
        {
            var s = solveSteps[i];
            steps.Add(new SavedSolveStep { Piece = s.Piece, AxisSlot = s.AxisSlot, From = s.From, To = s.To, OtherOffset = s.OtherOffset, Exited = s.Exited });
        }
        return new SavedPuzzleState
        {
            Version = SavedPuzzleState.CurrentVersion,
            LevelId = Level.id,
            GeometryHash = PlayStateStore.ComputeGeometryHash(Level),
            DailyDate = Mode == GameMode.Daily ? DailyDateKey : "",
            Offsets = o1,
            Offsets2 = o2,
            Removed = rem,
            Freed = Freed,
            Selected = Selected,
            HasOrbited = HasOrbited,
            Won = Won,
            WonFirstTime = WonFirstTime,
            History = hist,
            SolveSteps = steps
        };
    }

    bool ApplySavedState(SavedPuzzleState state)
    {
        if (state == null || Level == null || Puzzle == null) return false;
        if (!Puzzle.TryRestoreState(state.Offsets, state.Offsets2, state.Removed)) return false;

        history.Clear();
        if (state.History != null)
        {
            for (int i = 0; i < state.History.Count; i++)
            {
                var h = state.History[i];
                Motion hm = Level.StartMotion();
                if (!hm.TryRestoreState(h.Offsets, h.Offsets2, h.Removed))
                {
                    history.Clear();
                    break;
                }
                history.Add(new UndoSnapshot { Puzzle = hm, Freed = h.Freed, Selected = h.Selected });
            }
        }

        solveSteps.Clear();
        if (state.SolveSteps != null)
        {
            for (int i = 0; i < state.SolveSteps.Count; i++)
            {
                var st = state.SolveSteps[i];
                solveSteps.Add(new SolveStep { Piece = st.Piece, AxisSlot = st.AxisSlot, From = st.From, To = st.To, OtherOffset = st.OtherOffset, Exited = st.Exited });
            }
        }

        Freed = state.Freed;
        HasOrbited = state.HasOrbited;
        WonFirstTime = state.WonFirstTime;
        Selected = (state.Selected >= 0 && state.Selected < Level.pieces.Length && !Puzzle.Removed(state.Selected) && !Puzzle.Fixed(state.Selected))
            ? state.Selected : -1;

        for (int i = 0; i < Level.pieces.Length; i++)
        {
            Studio.Piece(i).localScale = Vector3.one;
            Studio.Piece(i).localRotation = Quaternion.identity;
            Studio.SetPieceVisual(i, 1f, 0f, true);
            Studio.Place(i, PieceWorldOffset(i), Puzzle.Removed(i));
        }
        Studio.Highlight(Selected);
        if (Won) DisplayParts();
        return true;
    }

    void SaveCurrentPlayState()
    {
        if (Mode != GameMode.Normal && Mode != GameMode.Daily) return;
        if (Level == null || Puzzle == null) return;
        var snap = CaptureState();
        if (Mode == GameMode.Normal)
        {
            savedNormalState = snap;
            PlayStateStore.SaveNormal(stateStore, snap != null && !snap.Won && snap.HasProgress ? snap : null);
        }
        else if (Mode == GameMode.Daily)
        {
            PlayStateStore.SaveDaily(stateStore, snap != null && !snap.Won && snap.HasProgress ? snap : null);
        }
    }

    void SuspendActivePlay()
    {
        if (Mode == GameMode.Normal || Mode == GameMode.Daily)
        {
            SaveCurrentPlayState();
            suspendedMode = Mode;
            suspendedLevelIndex = LevelIndex;
            suspendedSession = CaptureState();
        }
    }

    void RestoreSuspendedPlay()
    {
        GameMode prevMode = suspendedMode == GameMode.Daily ? GameMode.Daily : GameMode.Normal;
        int prevIndex = (suspendedLevelIndex >= 0 && suspendedLevelIndex < Levels.Length) ? suspendedLevelIndex : NormalLevelIndex;
        SavedPuzzleState snap = suspendedSession;
        suspendedSession = null;

        Mode = prevMode;
        LevelIndex = prevIndex;
        Level = Levels[prevIndex];
        resetArmedUntil = 0f;
        MechanicHelpOpen = false;
        Studio.LoadPieces(Level);
        ResetLevelState(clearSaved: false);
        if (snap != null && snap.LevelId == Level.id)
            ApplySavedState(snap);
    }

    void LoadVisualSandbox(int index)
    {
        if (index < 0 || index >= Levels.Length) return;
        LevelIndex = index;
        Level = Levels[index];
        LevelMenu = false;
        resetArmedUntil = 0f;
        MechanicHelpOpen = false;
        Studio.LoadPieces(Level);
        ResetLevelState(clearSaved: false);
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
        int target = Completed(NormalLevelIndex) ? NormalLevelIndex : first;
        OpenShowcaseAt(target);
    }

    public void OpenShowcaseAt(int index)
    {
        if (Levels == null || index < 0 || index >= Levels.Length || !Completed(index))
        {
            Message(GameLocale.T("showcase_empty"), 1.6f);
            return;
        }
        SuspendActivePlay();
        Mode = GameMode.Showcase;
        LoadVisualSandbox(index);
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
                LoadVisualSandbox(idx);
                Feedback?.PlaySelect();
                return;
            }
        }
    }

    public void ExitShowcase(bool playCurrent)
    {
        if (!ShowcaseMode) return;
        int showcasedIndex = LevelIndex;
        if (playCurrent)
        {
            suspendedSession = null;
            LoadLevel(showcasedIndex, false);
            Feedback?.PlaySelect();
        }
        else
        {
            RestoreSuspendedPlay();
            LevelMenu = true;
            Feedback?.PlaySelect();
        }
    }

    public void EnterCinematicMode()
    {
        if (!CinematicMode.IsBuildEnabled) return;
        SuspendActivePlay();
        Mode = GameMode.Cinematic;
        LoadVisualSandbox(LevelIndex);
    }

    public void LoadCinematicLevel(int index)
    {
        if (!CinematicMode.IsBuildEnabled || Mode != GameMode.Cinematic) return;
        LoadVisualSandbox(index);
    }

    public void ResetCinematicLevel()
    {
        if (!CinematicMode.IsBuildEnabled || Mode != GameMode.Cinematic) return;
        ResetLevelState(clearSaved: false);
    }

    public void ExitCinematicMode()
    {
        if (Mode != GameMode.Cinematic) return;
        RestoreSuspendedPlay();
    }

    public void ToggleLevels()
    {
        Release();
        resetArmedUntil = 0f;
        if (ShowcaseMode)
        {
            RestoreSuspendedPlay();
            LevelMenu = true;
            return;
        }
        if (Mode == GameMode.Normal || Mode == GameMode.Daily)
            SaveCurrentPlayState();
        LevelMenu = !LevelMenu;
    }

    void CompleteMechanicTutorial(string tutorialId)
    {
        if (Mode == GameMode.Cinematic || Mode == GameMode.Showcase) return;
        Analytics?.TrackTutorialComplete(tutorialId);
    }

    void Win()
    {
        Feedback.Clear();
        Feedback.PlayWin();
        Studio.Highlight(-1);
        MechanicHelpOpen = false;
        resetArmedUntil = 0f;

        if (Mode == GameMode.Cinematic)
        {
            // Cinematic Mode is completely isolated: never mutates collection, daily completion, tutorials, or analytics.
            winAnim = false;
            winEndPos = null;
            return;
        }

        WonFirstTime = !Completed(LevelIndex);
        PlayerPrefs.SetInt("gecme.done."+Level.id,1);
        if (PlayingDaily || LevelIndex == DailyLevelIndex)
            PlayerPrefs.SetInt("gecme.daily." + DailyDateKey, 1);
        PlayerPrefs.Save();
        if (Level.id == "first-touch") CompleteMechanicTutorial("orbit_basics");
        if (LevelHasAnchor) CompleteMechanicTutorial("fixed_anchor");
        if (LevelHasCaptiveKey) CompleteMechanicTutorial("captive_key");
        if (LevelHasDualAxis) CompleteMechanicTutorial("corner_slide");
        Analytics?.TrackComplete();
        SaveCurrentPlayState();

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

    public void RequestRestart()
    {
        if (Mode == GameMode.Showcase || Mode == GameMode.Cinematic) return;
        if (NeedsResetConfirm && !ResetArmed)
        {
            resetArmedUntil = Time.unscaledTime + 2.6f;
            Feedback?.PlaySelect();
            Message(GameLocale.T("reset_confirm"), 2.6f);
            return;
        }
        resetArmedUntil = 0f;
        Restart();
    }

    public void Restart()
    {
        resetArmedUntil = 0f;
        if (Mode == GameMode.Cinematic)
        {
            ResetCinematicLevel();
            return;
        }
        if (Puzzle != null && !Won) Analytics?.TrackRestart(Freed);
        ResetLevelState(clearSaved: true);
        if (Level != null) Analytics?.TrackLevelStart(Level.id, Level.order, Mode == GameMode.Daily ? "daily" : "normal", false);
    }

    void ResetLevelState(bool clearSaved = true)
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
        MechanicHelpOpen = false;
        resetArmedUntil = 0f;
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
        if (clearSaved)
        {
            if (Mode == GameMode.Normal) { savedNormalState = null; PlayStateStore.SaveNormal(stateStore, null); }
            else if (Mode == GameMode.Daily) PlayStateStore.SaveDaily(stateStore, null);
        }
    }

    public void Undo()
    {
        if (!CanUndo) return;
        resetArmedUntil = 0f;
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
        SaveCurrentPlayState();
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
        resetArmedUntil = 0f;
        activeStepPiece = Selected;
        activeStepSlot = axisSlot;
        activeStepFrom = pendingUndo.Puzzle.Offset(Selected, axisSlot);
        activeStepOther = pendingUndo.Puzzle.AxisCount(Selected) > 1 ? pendingUndo.Puzzle.Offset(Selected, 1 - axisSlot) : 0f;
        if (history.Count >= MaxUndoSteps) history.RemoveAt(0);
        history.Add(pendingUndo);
        pendingUndo = null;
        if (Mode == GameMode.Normal || Mode == GameMode.Daily)
        {
            Analytics?.TrackMove(false);
            if (LevelHasAnchor)
            {
                movedMovableOnAnchorLevel = true;
                if (touchedFixedAnchor) CompleteMechanicTutorial("fixed_anchor");
            }
            if (Selected >= 0 && Puzzle.AxisCount(Selected) > 1)
            {
                dualAxisMask |= (1 << axisSlot);
                if ((dualAxisMask & 3) == 3) CompleteMechanicTutorial("corner_slide");
            }
        }
    }

    void FinalizeActiveStep(float toOffset, bool exited)
    {
        bool meaningful = activeStepPiece >= 0 && (exited || Mathf.Abs(toOffset - activeStepFrom) > 0.01f);
        if (meaningful)
        {
            solveSteps.Add(new SolveStep { Piece = activeStepPiece, AxisSlot = activeStepSlot, From = activeStepFrom, To = toOffset, OtherOffset = activeStepOther, Exited = exited });
            if (!exited && Mathf.Abs(toOffset - activeStepFrom) > 0.25f && LevelHasCaptiveKey && (Mode == GameMode.Normal || Mode == GameMode.Daily))
            {
                CompleteMechanicTutorial("captive_key");
            }
        }
        activeStepPiece = -1;
        if (meaningful && !exited && (Mode == GameMode.Normal || Mode == GameMode.Daily))
            SaveCurrentPlayState();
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
        if (!HintsAvailable || Won || exitAnim || LevelMenu || ShowcaseMode || InCinematic) return;
        resetArmedUntil = 0f;
        Release();
        HintTarget = null;
        HintStatus status = HintSolver.TryNextDetailed(Puzzle, out int piece, out int axisSlot, out float target);
        if (status == HintStatus.SearchLimitReached)
        {
            Message(GameLocale.T("hint_limit"), 3.2f);
            return;
        }
        if (status != HintStatus.Found)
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
        Feedback?.PlayUiTap();
        if (Won)
        {
            Studio.ResetView();
            DisplayParts();
        }
        else
        {
            Studio.ResetViewAnimated();
        }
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
        menuPointerActive = false;
        menuPointerId = -1;
        contactCounted = false;
    }

    bool menuPointerActive;
    int menuPointerId = -1;

    void Begin(int id, Vector2 point,bool orbitOnly=false)
    {
        if (LevelMenu)
        {
            if (!menuPointerActive)
            {
                menuPointerActive = true;
                menuPointerId = id;
                Hud.HandleMenuPointerBegin(point);
            }
            return;
        }
        if (held) return;
        Studio.StopOrbitInertia();
        if (!orbitOnly && Hud.ActionAt(point)) return;
        if (LevelMenu || !Hud.IsStage(point)) return;
        resetArmedUntil = 0f;
        held = true;
        owner = id;
        previous = point;
        bool canPick=!orbitOnly && !Won && !exitAnim && !ShowcaseMode && !InCinematic;
        int exact=canPick?Studio.Pick(point):-1;
        int guideSlot = 0;
        bool guide=canPick && Hud.GuideAt(point, out guideSlot);
        int hit=guide?Selected:exact;
        if (hit >= 0 && Puzzle.Fixed(hit))
        {
            Studio.PulseFixed(hit);
            Feedback.PlayFixedThud();
            Message(GameLocale.T("fixed_notice"), 1.8f);
            touchedFixedAnchor = true;
            stuckFixedTaps++;
            if (stuckFixedTaps >= 2 && !movedMovableOnAnchorLevel)
                stuckCueUntil = Time.unscaledTime + 4.5f;
            if (movedMovableOnAnchorLevel && (Mode == GameMode.Normal || Mode == GameMode.Daily))
                CompleteMechanicTutorial("fixed_anchor");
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
        dragLastDir = 0;
        if (Puzzle.AxisCount(Selected) == 1)
        {
            dragAxisSlot = 0;
            dragStartOffset = Puzzle.Offset(Selected, 0);
            Vector2 projected = Studio.SlideAxisPixels(Selected, 0);
            slide.Begin(id, point.x, point.y, projected.x, projected.y, PointerSlop());
        }
        else if (guide)
        {
            dragAxisSlot = guideSlot;
            dragStartOffset = Puzzle.Offset(Selected, dragAxisSlot);
            Vector2 projected = Studio.SlideAxisPixels(Selected, dragAxisSlot);
            slide.Begin(id, point.x, point.y, projected.x, projected.y, PointerSlop());
        }
        else
        {
            dragAxisSlot = -1;
            dragStartOffset = 0f;
        }
    }
    static float PointerSlop() => Mathf.Max(3f,Mathf.Min(Screen.width,Screen.height)*.008f);

    bool HintIsPartialStop(int piece, int slot)
    {
        if (!HintTarget.HasValue || piece != Selected || slot != HintAxisSlot) return false;
        float rem = HintTarget.Value - Puzzle.Offset(piece, slot);
        int dir = rem >= 0f ? 1 : -1;
        return !Puzzle.CanExit(piece, slot, dir);
    }

    void FinishPointer(int id, Vector2 point)
    {
        if (menuPointerActive && id == menuPointerId)
        {
            menuPointerActive = false;
            menuPointerId = -1;
            Hud.HandleMenuPointerEnd(point);
            return;
        }
        if(!held || id!=owner)return;
        Drag(id,point);
        if(!held)return;
        if (!orbit && !exitAnim && dragMoved && Selected >= 0 && dragAxisSlot >= 0 && dragLastDir != 0)
        {
            if (!HintIsPartialStop(Selected, dragAxisSlot) &&
                Puzzle.ReadyForAutoExit(Selected, dragAxisSlot, dragLastDir, dragStartOffset, onRelease: true))
            {
                StartExitAnimation(Selected, dragAxisSlot, Puzzle.Offset(Selected, dragAxisSlot), dragLastDir);
                return;
            }
            Feedback.PlaySettle();
        }
        if(deferredTap>=0)Select(deferredTap);
        Release();
    }


    void Drag(int id, Vector2 point)
    {
        if (menuPointerActive && id == menuPointerId)
        {
            Hud.HandleMenuPointerDrag(point);
            return;
        }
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
            dragStartOffset = Puzzle.Offset(i, dragAxisSlot);
            Vector2 chosen = Studio.SlideAxisPixels(i, dragAxisSlot);
            slide.Begin(id, deferredPress.x, deferredPress.y, chosen.x, chosen.y, slop);
        }
        float distance = slide.Drag(id, point.x, point.y);
        if (Mathf.Abs(distance) < .00001f) return;
        int slotNow = dragAxisSlot;
        int moveDir = distance > 0f ? 1 : -1;
        float before = Puzzle.Offset(i, slotNow);
        bool hintPartial = HintIsPartialStop(i, slotNow);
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
        if (Mathf.Abs(after - before) > .001f)
        {
            dragLastDir = moveDir;
            stuckBlockedHits = 0;
        }
        if (!autoExit && !removed && !hintPartial && contact.Blockers == 0 &&
            Puzzle.ReadyForAutoExit(i, slotNow, moveDir, dragStartOffset, onRelease: false))
        {
            autoExit = true;
        }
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
                Feedback.PlaySettle();
                Message(GameLocale.T("move_done"), 1.5f);
                Release();
                return;
            }
        }
        if (autoExit)
        {
            StartExitAnimation(i, slotNow, after, moveDir);
            return;
        }
        if (removed)
        {
            FinalizeActiveStep(after, true);
            Feedback.PlayRelease(Freed);
            Freed++;
            OnPieceFreedExperience();
            if (Won) Win();
            else SaveCurrentPlayState();
            Select(-1);
            Message(GameLocale.F("piece_freed", GameLocale.PieceName(Level.pieces[i].name)), 1.5f);
            Release();
        }
        else if (contact.Blockers!=0)
        {
            if (!contactCounted)
            {
                contactCounted = true;
                stuckBlockedHits++;
                if (stuckBlockedHits >= 3 && LevelPrimaryMechanicStage != 0)
                    stuckCueUntil = Time.unscaledTime + 4.5f;
                if (Mode == GameMode.Normal || Mode == GameMode.Daily) Analytics?.TrackContact();
            }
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
        exitDirection = direction;
        float sepTarget = Puzzle.ExitTarget(i, axisSlot, direction);
        exitTo = direction > 0
            ? Mathf.Max(sepTarget + 0.45f, from + 1.35f)
            : Mathf.Min(sepTarget - 0.45f, from - 1.35f);
        exitOtherOffset = Puzzle.AxisCount(i) > 1 ? Puzzle.Offset(i, 1 - axisSlot) : 0f;
        exitElapsed = 0f;
        stuckCueUntil = 0f;
        FinalizeActiveStep(exitTo, true);
        Release();
        Feedback.PlayRelease(Freed);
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
        if (t < 0.28f)
        {
            float pop = t / 0.28f;
            scale = Mathf.Lerp(1f, 1.055f, Mathf.Sin(pop * Mathf.PI * 0.5f));
            flash = Mathf.Lerp(0.85f, 0.32f, pop);
        }
        else if (t < 0.44f)
        {
            scale = 1.055f;
            flash = Mathf.Lerp(0.32f, 0.14f, (t - 0.28f) / 0.16f);
        }
        else
        {
            float u = (t - 0.44f) / 0.56f;
            scale = Mathf.Lerp(1.055f, 0.02f, u * u * (3f - 2f * u));
            flash = Mathf.Lerp(0.14f, 0f, u);
            castShadows = u < 0.45f;
        }
        Vector3 offset = PieceWorldOffset(i, exitAxisSlot, target, exitOtherOffset) + Studio.PieceCenter(i) * (1f - scale);
        Studio.Place(i, offset, false);
        Studio.SetPieceVisual(i, scale, flash, castShadows);
        if(t>=1f)
        {
            Studio.SetPieceVisual(i, 1f, 0f, true);
            Puzzle.Slide(i, exitAxisSlot, exitDirection * float.MaxValue, out _);
            bool removed=Puzzle.FinishExit(i,exitAxisSlot,exitDirection);
            Studio.Place(i,PieceWorldOffset(i,exitAxisSlot,removed?exitTo:exitFrom,exitOtherOffset),removed);
            exitAnim = false;
            exitIndex = -1;
            if (!removed) return;
            Freed++;
            OnPieceFreedExperience();
            if (Won) Win();
            else SaveCurrentPlayState();
            Select(-1);
            Message(GameLocale.F("piece_freed", GameLocale.PieceName(Level.pieces[i].name)), 1.5f);
        }
    }

    void OnPieceFreedExperience()
    {
        if (Mode != GameMode.Normal && Mode != GameMode.Daily) return;
        if (Level != null && Level.id == "first-touch" && HasOrbited) CompleteMechanicTutorial("orbit_basics");
        if (LevelHasAnchor) CompleteMechanicTutorial("fixed_anchor");
    }

    void ComputeDisplayLayout(out Vector3[] targets, out float scale)
    {
        Vector3 right=Studio.Lens.transform.right;
        int count = Level.pieces.Length;
        const float gap=.22f;
        float width = Mathf.Min(6.35f, 1.45f * count + gap * (count - 1));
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
        if(menuPointerActive && menuPointerId==MouseId)
        {
            if(Input.GetMouseButton(0))Drag(MouseId,mouse);
            else if(Input.GetMouseButtonUp(0)) FinishPointer(MouseId,mouse);
        }
        if(held && (owner==MouseId || owner==RightMouseId))
        {
            int button=owner==MouseId?0:1;
            if(Input.GetMouseButton(button))Drag(owner,mouse);
            else if(Input.GetMouseButtonUp(button)) FinishPointer(owner,mouse);
        }
        float wheel=Input.mouseScrollDelta.y;
        if (LevelMenu && wheel != 0f)
            Hud.HandleMenuScroll(wheel * 28f);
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

        if(active==0 && (held || menuPointerActive) && Input.touchCount==1)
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

    void OnApplicationFocus(bool focus)
    {
        if (!focus)
        {
            Interrupt();
            SaveCurrentPlayState();
            Analytics?.Flush();
        }
    }
    void OnApplicationPause(bool paused)
    {
        bool playableActive = (Mode == GameMode.Normal || Mode == GameMode.Daily) && Puzzle != null && !Won;
        if (paused)
        {
            Interrupt();
            SaveCurrentPlayState();
            Analytics?.Pause(Freed, playableActive);
        }
        else
        {
            Analytics?.Resume(playableActive);
        }
    }
    void OnApplicationQuit()
    {
        bool playableActive = (Mode == GameMode.Normal || Mode == GameMode.Daily) && Puzzle != null && !Won;
        SaveCurrentPlayState();
        Analytics?.Quit(Freed, playableActive);
    }
}
