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
    public bool Won => Freed == Level.pieces.Length;
    public TableHud Hud { get; private set; }

    SlideGesture slide = new SlideGesture();
    const int MouseId = int.MaxValue;
    int owner = -1;
    bool held, orbit, ignoringMulti;
    Vector2 previous;
    float noticeUntil;
    bool exitAnim;
    int exitIndex = -1;
    float exitFrom, exitTo, exitElapsed;
    const float ExitDuration = 0.3f;
    readonly string[] hints = {
        "Mercan tarağı kendi ekseninde dışarı kaydır.",
        "Petrol sürgüyü yatay rayından çıkar.",
        "Önce kehribar pimi yukarı çek."
    };

    void Awake()
    {
        Application.targetFrameRate = 60;
        Input.simulateMouseWithTouches = false;
        Level = JsonUtility.FromJson<TableData>(Resources.Load<TextAsset>("Interlock").text);
        Studio = gameObject.AddComponent<StudioView>();
        Studio.Create(Level);
        Hud = gameObject.AddComponent<TableHud>();
        Hud.Attach(this);
        Restart();
    }

    public void Restart()
    {
        Release();
        exitAnim = false;
        exitIndex = -1;
        Puzzle = Level.StartMotion();
        Selected = -1;
        Freed = 0;
        Notice = "";
        Studio.ResetView();
        for (int i = 0; i < Level.pieces.Length; i++)
        {
            Studio.Piece(i).localScale=Vector3.one;
            Studio.Piece(i).localRotation=Quaternion.identity;
            Studio.Place(i, Vector3.zero, false);
        }
        Studio.Highlight(-1);
    }

    public void Hint()
    {
        if (Won) return;
        int i = 2;
        while (i > 0 && Puzzle.Removed(i)) i--;
        Select(i);
        Message(hints[i], 5);
    }

    void Message(string text, float duration)
    {
        Notice = text;
        noticeUntil = Time.unscaledTime + duration;
    }

    void Select(int i)
    {
        Selected = i;
        Studio.Highlight(i);
    }

    void Release()
    {
        if (held) slide.End(owner);
        held = false;
        orbit = false;
        owner = -1;
    }

    void Begin(int id, Vector2 point)
    {
        if (held) return;
        if (Hud.ActionAt(point)) return;
        if (Won || exitAnim) return;
        held = true;
        owner = id;
        previous = point;
        int i = Studio.Pick(point);
        orbit = i < 0;
        if (orbit) return;
        Notice = "";
        Select(i);
        Vector2 projected = Studio.AxisPixels(i);
        slide.Begin(id, point.x, point.y, projected.x, projected.y, Mathf.Max(3f, Screen.height * .004f));
    }

    void Drag(int id, Vector2 point)
    {
        if (!held || id != owner) return;
        Vector2 delta = point - previous;
        previous = point;
        if (orbit)
        {
            Studio.Orbit(delta);
            return;
        }
        if (exitAnim) return;
        float distance = slide.Drag(id, point.x, point.y);
        if (Mathf.Abs(distance) < .00001f) return;
        int i = Selected;
        float before = Puzzle.Offset(i);
        float targetDistance = distance;
        // Prevent a large drag from jumping past the exit threshold in one step.
        if (targetDistance > 0f && Puzzle.CanExit(i))
        {
            float remaining = 1f - before;
            if (remaining > 0f && targetDistance > remaining) targetDistance = remaining;
        }
        float after = Puzzle.Move(i, targetDistance);
        bool removed = Puzzle.Removed(i);
        Studio.Place(i, Level.pieces[i].axis.Vector * after, removed);
        if (!removed && targetDistance > 0f && before < 1f && Puzzle.CanExit(i) && after >= 1f)
        {
            StartExitAnimation(i, after);
            return;
        }
        if (removed)
        {
            Freed++;
            if (Won) DisplayParts();
            Select(-1);
            Message(Level.pieces[i].name + " ayrıldı.", 1.5f);
            Release();
        }
        else if (Mathf.Abs(after - before) < .00001f && Mathf.Abs(distance) > .008f)
            Message(distance < 0 && before < .001f ? "Diğer yöne kaydır." : "Yolu başka bir parça tutuyor.", 1.2f);
        else if (Mathf.Abs(after-before) > .0001f) Notice = "";
    }

    void StartExitAnimation(int i, float from)
    {
        exitAnim = true;
        exitIndex = i;
        exitFrom = from;
        exitTo = 1f; // Motion.Exit is reached; animate toward the exit marker.
        exitElapsed = 0f;
        held = false; // block further drag movement on the piece/camera via orbit only
        Release();
        Studio.Highlight(i);
    }

    void UpdateExitAnimation(float dt)
    {
        if (!exitAnim) return;
        int i = exitIndex;
        exitElapsed += dt;
        float t = Mathf.Clamp01(exitElapsed / ExitDuration);
        // ease in-out over the 0.3s exit animation
        float eased = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
        // Remaining physical travel from current offset to the exit threshold
        float target = exitFrom + (exitTo - exitFrom) * eased;
        float current = Puzzle.Offset(i);
        float delta = target - current;
        if (Mathf.Abs(delta) > .000001f)
        {
            Puzzle.Move(i, delta);
        }
        float after = Puzzle.Offset(i);
        Studio.Place(i, Level.pieces[i].axis.Vector * after, false);
        if (t >= 1f)
        {
            // Finish the exit through the motion model
            float rest = 1f - Puzzle.Offset(i);
            if (rest > 0f) Puzzle.Move(i, rest);
            float final = Puzzle.Offset(i);
            Studio.Place(i, Level.pieces[i].axis.Vector * final, true);
            exitAnim = false;
            exitIndex = -1;
            Freed++;
            if (Won) DisplayParts();
            Select(-1);
            Message(Level.pieces[i].name + " ayrıldı.", 1.5f);
        }
    }

    void DisplayParts()
    {
        Studio.ResetView();
        // The three released bodies sit side by side on the original turntable.
        Vector3 right=Studio.Lens.transform.right;
        const float gap=.25f, width=5.75f;
        var bounds = new Bounds[Level.pieces.Length];
        var spans = new float[bounds.Length];
        float total=0;
        for(int i=0;i<bounds.Length;i++)
        {
            bounds[i]=Studio.Piece(i).GetComponent<MeshFilter>().sharedMesh.bounds;
            spans[i]=Mathf.Abs(right.x)*bounds[i].size.x+Mathf.Abs(right.z)*bounds[i].size.z;
            total+=spans[i];
        }
        float size=(width-gap*(bounds.Length-1))/total, cursor=-width/2;
        for(int i=0;i<bounds.Length;i++)
        {
            Studio.Piece(i).localScale=Vector3.one*size;
            float span=spans[i]*size;
            Vector3 pos=right*(cursor+span/2)-bounds[i].center*size;
            pos.y=-2.50f-bounds[i].min.y*size;
            Studio.Place(i,pos,false);
            cursor+=span+gap;
        }
    }

    void Update()
    {
        if (Notice.Length != 0 && Time.unscaledTime > noticeUntil) Notice = "";
        UpdateExitAnimation(Time.unscaledDeltaTime);
        if (Input.touchCount > 0)
        {
            if (Input.touchCount > 1) { Release(); ignoringMulti = true; }
            if (ignoringMulti) return;
            Touch t = Input.GetTouch(0);
            switch (t.phase)
            {
                case TouchPhase.Began: TouchStarts++; Begin(t.fingerId, t.position); break;
                case TouchPhase.Moved: Drag(t.fingerId, t.position); break;
                case TouchPhase.Ended:
                    Drag(t.fingerId, t.position);
                    if (held && owner == t.fingerId) Release();
                    break;
                case TouchPhase.Canceled: Release(); break;
            }
            return;
        }
        if (ignoringMulti) { ignoringMulti = false; Release(); }
        if (held && owner != MouseId) Release();
        Vector2 mouse = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) Begin(MouseId, mouse);
        if (Input.GetMouseButton(0)) Drag(MouseId, mouse);
        if (Input.GetMouseButtonUp(0)) { Drag(MouseId, mouse); Release(); }
    }

    void OnApplicationFocus(bool focus) { if (!focus) Release(); }
    void OnApplicationPause(bool paused) { if (paused) Release(); }
}
