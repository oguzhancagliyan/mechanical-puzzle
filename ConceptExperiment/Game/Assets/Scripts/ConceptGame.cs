using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Main controller for Geçme — Final Concept Experiment.
// Uses exact production Motion.cs, HintSolver.cs, SlideGesture.cs, TouchOwnership.cs, and ContactFeedback.cs
// with zero physics compromise and isolated PlayerPrefs keys ("gecme.concept.*").
public class ConceptGame : MonoBehaviour
{
    [Serializable]
    public class ArtifactCatalogDto
    {
        public ArtifactMetaDto[] artifacts;
    }

    [Serializable]
    public class ArtifactMetaDto
    {
        public string id;
        public string numeral;
        public string theme;
        public string titleTr;
        public string titleEn;
        public string subTr;
        public string subEn;
        public int optimalMoves;
    }

    [Serializable]
    class LevelDto
    {
        public PieceDto[] pieces;
    }

    [Serializable]
    class PieceDto
    {
        public Vec3IntDto[] cells;
        public Vec3IntDto axis;
        public Vec3IntDto axis2;
        public bool anchor;
    }

    [Serializable]
    class Vec3IntDto
    {
        public int x, y, z;
        public int[] ToArr() => new[] { x, y, z };
        public bool Valid => x != 0 || y != 0 || z != 0;
    }

    struct UndoEntry
    {
        public float[] offsets;
        public float[] offsets2;
        public bool[] removed;
    }

    struct ExitRecord
    {
        public int piece;
        public Vector3 axis;
        public int dir;
    }

    public ConceptStudio Studio { get; private set; }
    public ConceptHud Hud { get; private set; }
    public ConceptAudio Audio { get; private set; }
    public Motion MotionState { get; private set; }
    public int ActiveArtifactIndex { get; private set; }
    public int ArtifactCount => catalog?.artifacts?.Length ?? 0;

    ArtifactCatalogDto catalog;
    int[][][] currentCells;
    bool[] currentAnchors;
    int totalMovable;
    int moveCount;
    bool isSolved;
    bool isReassembling;
    bool hasMadeFirstSlide;

    readonly Stack<UndoEntry> undoStack = new Stack<UndoEntry>();
    readonly List<ExitRecord> exitHistory = new List<ExitRecord>();

    // Touch / Drag state
    int activeFingerId = -1;
    bool pointerDown;
    Vector2 pressPos;
    Vector2 lastPos;
    int pressedPiece = -1;
    int selectedPiece = -1;
    bool isDraggingPiece;
    bool isOrbiting;
    int dragSlot = -1;
    float dragStartOffset;
    float dragAccumPixels;
    bool fixedShudderedThisDrag;
    float lastPinchDist;

    const string PrefLang = "gecme.concept.lang";
    const string PrefLastIdx = "gecme.concept.last";

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        Studio = gameObject.AddComponent<ConceptStudio>();
        Hud = gameObject.AddComponent<ConceptHud>();
        Audio = gameObject.AddComponent<ConceptAudio>();
#if INTERLOCK_QA
        gameObject.AddComponent<ConceptProbe>();
#endif

        Hud.Turkish = PlayerPrefs.GetInt(PrefLang, 1) == 1;
        Hud.OnReset += () => LoadArtifact(ActiveArtifactIndex);
        Hud.OnUndo += PerformUndo;
        Hud.OnHint += PerformHint;
        Hud.OnReassemble += StartReassemble;
        Hud.OnNextArtifact += () =>
        {
            int next = ArtifactCount > 1 ? (ActiveArtifactIndex + 1) % ArtifactCount : ActiveArtifactIndex;
            LoadArtifact(next);
        };
        Hud.OnSelectArtifact += idx =>
        {
            if (idx >= 0 && idx < ArtifactCount) LoadArtifact(idx);
        };
        Hud.OnToggleLang += () =>
        {
            Hud.Turkish = !Hud.Turkish;
            PlayerPrefs.SetInt(PrefLang, Hud.Turkish ? 1 : 0);
            PlayerPrefs.Save();
        };
    }

    void Start()
    {
        var catAsset = Resources.Load<TextAsset>("Artifacts/Catalog");
        if (catAsset == null)
        {
            Debug.LogError("Missing Resources/Artifacts/Catalog.json");
            return;
        }
        catalog = JsonUtility.FromJson<ArtifactCatalogDto>(catAsset.text);
        int startIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefLastIdx, 0), 0, Mathf.Max(0, ArtifactCount - 1));
        LoadArtifact(startIdx);
    }

    public void LoadArtifact(int index)
    {
        if (catalog == null || catalog.artifacts == null || index < 0 || index >= catalog.artifacts.Length) return;
        StopAllCoroutines();
        isReassembling = false;
        isSolved = false;
        ActiveArtifactIndex = index;
        PlayerPrefs.SetInt(PrefLastIdx, index);
        PlayerPrefs.Save();

        var meta = catalog.artifacts[index];
        string folder = $"Artifacts/{meta.id}";
        var levelAsset = Resources.Load<TextAsset>($"{folder}/Level");
        if (levelAsset == null)
        {
            Debug.LogError($"Missing {folder}/Level.json");
            return;
        }
        var dto = JsonUtility.FromJson<LevelDto>(levelAsset.text);
        int n = dto.pieces.Length;
        currentCells = new int[n][][];
        var axes = new int[n][];
        var axes2 = new int[n][];
        currentAnchors = new bool[n];
        totalMovable = 0;

        for (int i = 0; i < n; i++)
        {
            var p = dto.pieces[i];
            currentCells[i] = new int[p.cells.Length][];
            for (int j = 0; j < p.cells.Length; j++) currentCells[i][j] = p.cells[j].ToArr();
            axes[i] = p.axis.ToArr();
            axes2[i] = (p.axis2 != null && p.axis2.Valid) ? p.axis2.ToArr() : null;
            currentAnchors[i] = p.anchor;
            if (!p.anchor) totalMovable++;
        }

        MotionState = new Motion(currentCells, axes, currentAnchors, axes2);
        var theme = ParseTheme(meta.theme);
        Audio.SetTheme(theme);
        Studio.BuildArtifact(folder, theme, MotionState, currentCells, currentAnchors);
        Studio.SyncMotion(MotionState, true);

        undoStack.Clear();
        exitHistory.Clear();
        moveCount = 0;
        selectedPiece = -1;
        Hud.Configure(theme, index, ArtifactCount, meta.numeral,
            meta.titleTr, meta.titleEn, meta.subTr, meta.subEn, totalMovable, meta.optimalMoves);
        SyncHud();
    }

    static ConceptMaterials.Theme ParseTheme(string t)
    {
        if (string.Equals(t, "secretbox", StringComparison.OrdinalIgnoreCase)) return ConceptMaterials.Theme.SecretBox;
        if (string.Equals(t, "ancientseal", StringComparison.OrdinalIgnoreCase)) return ConceptMaterials.Theme.AncientSeal;
        return ConceptMaterials.Theme.Mechanism;
    }

    void SyncHud()
    {
        int freed = 0;
        if (MotionState != null)
            for (int i = 0; i < MotionState.Count; i++)
                if (!MotionState.Fixed(i) && MotionState.Removed(i)) freed++;
        Hud.UpdateProgress(freed, moveCount, undoStack.Count > 0, isSolved, isReassembling);
    }

    static Vector3 LaneVec(int lane) => lane == 0 ? Vector3.right : (lane == 1 ? Vector3.up : Vector3.forward);

    void PushUndo()
    {
        if (MotionState == null) return;
        MotionState.ExportState(out float[] o1, out float[] o2, out bool[] rem);
        undoStack.Push(new UndoEntry { offsets = o1, offsets2 = o2, removed = rem });
    }

    public void PerformUndo()
    {
        if (undoStack.Count == 0 || isReassembling || MotionState == null) return;
        var e = undoStack.Pop();
        MotionState.TryRestoreState(e.offsets, e.offsets2, e.removed);
        isSolved = false;
        Studio.SetVictoryTurntable(false);
        Studio.ClearHint();
        Studio.ClearSelection();
        selectedPiece = -1;
        Studio.SyncMotion(MotionState, true);
        Audio.PlaySelect();
        SyncHud();
    }

    public void PerformHint()
    {
        if (MotionState == null || isSolved || isReassembling) return;
        var status = HintSolver.TryNextDetailed(MotionState, out int piece, out int slot, out float target, out _);
        if (status == HintStatus.Found)
        {
            int dir = target >= MotionState.Offset(piece, slot) ? 1 : -1;
            selectedPiece = piece;
            Studio.ShowHint(piece, slot, dir, MotionState);
            Audio.PlaySelect();
        }
        else if (status == HintStatus.SearchLimitReached)
        {
            Hud.ShowWhisper(Hud.Turkish ? "Bir hamle geri al ya da baştan dene" : "Undo a step or reset to find a clear path");
        }
    }

    // Executes one optimal HintSolver step cleanly (also used by ConceptProbe for deterministic QA/video!)
    public bool ExecuteOptimalStep()
    {
        if (MotionState == null || isSolved || isReassembling) return false;
        var status = HintSolver.TryNextDetailed(MotionState, out int piece, out int slot, out float target, out _);
        if (status != HintStatus.Found) return false;
        PushUndo();
        Studio.ClearHint();
        selectedPiece = piece;
        Studio.SetSelection(piece, MotionState);

        float before = MotionState.Offset(piece, slot);
        float delta = target - before;
        int dir = delta >= 0 ? 1 : -1;
        MotionState.Slide(piece, slot, delta, out bool autoExit);
        if (autoExit || MotionState.ReadyForAutoExit(piece, slot, dir, before, true))
        {
            Vector3 axV = LaneVec(MotionState.AxisLane(piece, slot));
            MotionState.Slide(piece, slot, dir * float.MaxValue, out _);
            MotionState.FinishExit(piece, slot, dir);
            exitHistory.Add(new ExitRecord { piece = piece, axis = axV, dir = dir });
            Studio.TriggerExitAnimation(piece, axV, dir);
            Audio.PlayExit();
            selectedPiece = -1;
            Studio.ClearSelection();
        }
        else
        {
            Studio.SyncMotion(MotionState, false);
            Audio.PlayStop();
        }
        moveCount++;
        hasMadeFirstSlide = true;
        CheckWin();
        SyncHud();
        return true;
    }

    void CheckWin()
    {
        if (MotionState != null && MotionState.Won && !isSolved)
        {
            isSolved = true;
            selectedPiece = -1;
            Studio.ClearSelection();
            Studio.ClearHint();
            Studio.SetVictoryTurntable(true);
            Audio.PlayWin();
        }
    }

    public void StartReassemble()
    {
        if (isReassembling) return;
        StartCoroutine(ReassembleRoutine());
    }

    IEnumerator ReassembleRoutine()
    {
        isReassembling = true;
        Studio.SetVictoryTurntable(false);
        Studio.ResetCamera(false);
        SyncHud();

        // Hide all movables first, keep fixed anchor visible
        for (int i = 0; i < currentAnchors.Length; i++)
            if (!currentAnchors[i]) Studio.SetReassemblePose(i, Vector3.zero, false);

        // Animate freed pieces sliding back into the housing in reverse extraction order!
        var order = new List<ExitRecord>(exitHistory);
        if (order.Count == 0)
        {
            for (int i = 0; i < currentAnchors.Length; i++)
                if (!currentAnchors[i])
                    order.Add(new ExitRecord { piece = i, axis = LaneVec(MotionState.AxisLane(i, 0)), dir = 1 });
        }

        for (int k = order.Count - 1; k >= 0; k--)
        {
            var rec = order[k];
            Vector3 startPos = rec.axis.normalized * (rec.dir * (Studio.Radius * 1.9f + 1.8f));
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 3.1f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
                Studio.SetReassemblePose(rec.piece, Vector3.Lerp(startPos, Vector3.zero, e), true);
                yield return null;
            }
            Studio.SetReassemblePose(rec.piece, Vector3.zero, true);
            Audio.PlayStop();
            yield return new WaitForSeconds(0.08f);
        }

        yield return new WaitForSeconds(0.28f);
        LoadArtifact(ActiveArtifactIndex);
    }

    void Update()
    {
        if (isReassembling || MotionState == null)
        {
            Audio.UpdateSlide(0f);
            return;
        }
        HandleInput();
    }

    void HandleInput()
    {
        // Multi-touch pinch zoom
        if (Input.touchCount >= 2)
        {
            var t0 = Input.GetTouch(0);
            var t1 = Input.GetTouch(1);
            float dist = Vector2.Distance(t0.position, t1.position);
            if (lastPinchDist > 1f && dist > 1f)
                Studio.PinchZoom(lastPinchDist / dist);
            lastPinchDist = dist;
            CancelDrag();
            return;
        }
        lastPinchDist = 0f;

        bool hasTouch = Input.touchCount == 1;
        bool down = hasTouch ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
        bool held = hasTouch ? (Input.GetTouch(0).phase == TouchPhase.Moved || Input.GetTouch(0).phase == TouchPhase.Stationary) : Input.GetMouseButton(0);
        bool up = hasTouch ? (Input.GetTouch(0).phase == TouchPhase.Ended || Input.GetTouch(0).phase == TouchPhase.Canceled) : Input.GetMouseButtonUp(0);
        Vector2 pos = hasTouch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

        if (down)
        {
            if (Hud.PointOverHud(pos)) return;
            pointerDown = true;
            pressPos = lastPos = pos;
            isDraggingPiece = false;
            isOrbiting = false;
            dragSlot = -1;
            dragAccumPixels = 0f;
            fixedShudderedThisDrag = false;
            pressedPiece = isSolved ? -1 : Studio.RaycastPiece(pos);
        }
        else if (held && pointerDown)
        {
            Vector2 delta = pos - lastPos;
            Vector2 total = pos - pressPos;
            lastPos = pos;

            if (!isDraggingPiece && !isOrbiting && total.magnitude > 9f)
            {
                if (pressedPiece >= 0 && !MotionState.Removed(pressedPiece))
                {
                    if (MotionState.Fixed(pressedPiece))
                    {
                        // Fixed housing: tactile micro-shudder + seamlessly allow orbiting around the housing!
                        if (!fixedShudderedThisDrag)
                        {
                            fixedShudderedThisDrag = true;
                            Studio.TriggerFixedShudder(pressedPiece, total);
                            Audio.PlayFixedTap();
                            if (!hasMadeFirstSlide)
                                Hud.ShowWhisper(Hud.Turkish ? "Dış gövde sabit — sürgüleri yokla" : "Outer casing is fixed — test the sliding bolts");
                        }
                        isOrbiting = true;
                    }
                    else
                    {
                        // Choose best axis aligned with drag direction (or fall back to orbit if drag is orthogonal)
                        int bestSlot = PickSlideSlot(pressedPiece, total, out float alignment);
                        if (bestSlot >= 0 && alignment > 0.42f)
                        {
                            isDraggingPiece = true;
                            dragSlot = bestSlot;
                            selectedPiece = pressedPiece;
                            dragStartOffset = MotionState.Offset(pressedPiece, dragSlot);
                            PushUndo();
                            Studio.ClearHint();
                            Studio.SetSelection(pressedPiece, MotionState);
                        }
                        else
                        {
                            isOrbiting = true;
                        }
                    }
                }
                else
                {
                    isOrbiting = true;
                }
            }

            if (isOrbiting)
            {
                Studio.OrbitDrag(delta);
                Audio.UpdateSlide(0f);
            }
            else if (isDraggingPiece && dragSlot >= 0)
            {
                Vector3 worldAxis = LaneVec(MotionState.AxisLane(pressedPiece, dragSlot));
                float worldUnitsPerPx = EstimateUnitsPerPixel(pressedPiece, worldAxis, out Vector2 screenAxisDir);
                float signedPx = Vector2.Dot(delta, screenAxisDir);
                float worldDelta = signedPx * worldUnitsPerPx;
                if (Mathf.Abs(worldDelta) > 0.0005f)
                {
                    float prevOff = MotionState.Offset(pressedPiece, dragSlot);
                    float reached = MotionState.Slide(pressedPiece, dragSlot, worldDelta, out bool autoExit);
                    float actualMoved = Mathf.Abs(reached - prevOff);
                    Audio.UpdateSlide(actualMoved / Mathf.Max(0.008f, Time.deltaTime));
                    Studio.SyncMotion(MotionState, false);

                    if (autoExit)
                    {
                        int exitDir = worldDelta >= 0 ? 1 : -1;
                        CompleteExit(pressedPiece, dragSlot, exitDir);
                        CancelDrag();
                        return;
                    }
                    else if (actualMoved < 0.001f && Mathf.Abs(worldDelta) > 0.03f && dragAccumPixels < 1f)
                    {
                        dragAccumPixels = 1f;
                        Audio.PlayStop();
                    }
                }
            }
        }
        else if (up && pointerDown)
        {
            if (isDraggingPiece && dragSlot >= 0)
            {
                float cur = MotionState.Offset(pressedPiece, dragSlot);
                float moved = cur - dragStartOffset;
                int dir = moved >= 0 ? 1 : -1;
                if (Mathf.Abs(moved) > 0.14f && MotionState.ReadyForAutoExit(pressedPiece, dragSlot, dir, dragStartOffset, true))
                {
                    CompleteExit(pressedPiece, dragSlot, dir);
                }
                else
                {
                    // Snap cleanly to nearest valid integer cell step
                    float snapped = Mathf.Round(cur);
                    MotionState.Slide(pressedPiece, dragSlot, snapped - cur, out bool ae);
                    if (ae) CompleteExit(pressedPiece, dragSlot, dir);
                    else
                    {
                        float finalOff = MotionState.Offset(pressedPiece, dragSlot);
                        if (Mathf.Abs(finalOff - dragStartOffset) > 0.25f)
                        {
                            moveCount++;
                            hasMadeFirstSlide = true;
                            Audio.PlayStop();
                        }
                        else if (undoStack.Count > 0)
                        {
                            undoStack.Pop(); // No net move -> don't pollute undo stack
                        }
                        Studio.SyncMotion(MotionState, false);
                    }
                }
                SyncHud();
            }
            else if (isOrbiting)
            {
                Studio.ReleaseOrbit();
            }
            else
            {
                // Pure tap!
                if (pressedPiece >= 0 && !MotionState.Removed(pressedPiece))
                {
                    if (MotionState.Fixed(pressedPiece))
                    {
                        Studio.TriggerFixedShudder(pressedPiece, Vector2.right);
                        Audio.PlayFixedTap();
                        if (!hasMadeFirstSlide)
                            Hud.ShowWhisper(Hud.Turkish ? "Dış gövde sabit — sürgüleri yokla" : "Outer casing is fixed — test the sliding bolts");
                    }
                    else
                    {
                        selectedPiece = (selectedPiece == pressedPiece) ? -1 : pressedPiece;
                        if (selectedPiece >= 0) { Studio.SetSelection(selectedPiece, MotionState); Audio.PlaySelect(); }
                        else Studio.ClearSelection();
                    }
                }
                else
                {
                    selectedPiece = -1;
                    Studio.ClearSelection();
                }
            }
            CancelDrag();
        }
        else
        {
            Audio.UpdateSlide(0f);
        }
    }

    void CompleteExit(int piece, int slot, int dir)
    {
        Vector3 axisV = LaneVec(MotionState.AxisLane(piece, slot));
        MotionState.Slide(piece, slot, dir * float.MaxValue, out _);
        MotionState.FinishExit(piece, slot, dir);
        exitHistory.Add(new ExitRecord { piece = piece, axis = axisV, dir = dir });
        Studio.TriggerExitAnimation(piece, axisV, dir);
        Audio.PlayExit();
        moveCount++;
        hasMadeFirstSlide = true;
        selectedPiece = -1;
        Studio.ClearSelection();
        CheckWin();
        SyncHud();
    }

    void CancelDrag()
    {
        pointerDown = false;
        isDraggingPiece = false;
        isOrbiting = false;
        dragSlot = -1;
        Audio.UpdateSlide(0f);
    }

    int PickSlideSlot(int piece, Vector2 dragVec, out float bestAlign)
    {
        bestAlign = 0f;
        int best = -1;
        Vector2 dNorm = dragVec.normalized;
        int ac = MotionState.AxisCount(piece);
        for (int sl = 0; sl < ac; sl++)
        {
            EstimateUnitsPerPixel(piece, LaneVec(MotionState.AxisLane(piece, sl)), out Vector2 screenDir);
            float al = Mathf.Abs(Vector2.Dot(dNorm, screenDir));
            if (al > bestAlign) { bestAlign = al; best = sl; }
        }
        return best;
    }

    float EstimateUnitsPerPixel(int piece, Vector3 worldAxis, out Vector2 screenAxisDir)
    {
        Vector3 p0 = Studio.Center;
        Vector3 s0 = Studio.Cam.WorldToScreenPoint(p0);
        Vector3 s1 = Studio.Cam.WorldToScreenPoint(p0 + worldAxis);
        Vector2 diff = new Vector2(s1.x - s0.x, s1.y - s0.y);
        float pxPerUnit = Mathf.Max(24f, diff.magnitude);
        screenAxisDir = diff.sqrMagnitude > 1e-4f ? diff.normalized : Vector2.right;
        return 1f / pxPerUnit;
    }
}
