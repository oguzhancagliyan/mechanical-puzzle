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

    public TableData[] Levels { get; private set; }
    public int LevelIndex { get; private set; }
    public bool LevelMenu { get; private set; }
    public bool HintsAvailable => Level.order <= 5;
    public bool HasNext => LevelIndex+1 < Levels.Length;
    public bool Completed(int index) => PlayerPrefs.GetInt("gecme.done."+Levels[index].id)==1;

    public ContactFeedback Feedback { get; private set; }
    public float? HintTarget { get; private set; }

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
    bool exitAnim;
    int exitIndex = -1, exitDirection;
    float exitFrom, exitTo, exitElapsed;
    const float ExitDuration = 0.3f;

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
        Hud = gameObject.AddComponent<TableHud>();
        Hud.Attach(this);
        int resume=Array.FindIndex(Levels,l=>l.id==PlayerPrefs.GetString("gecme.level"));
        LoadLevel(Math.Max(0,resume));
    }

    public void LoadLevel(int index)
    {
        if(index<0 || index>=Levels.Length) return;
        LevelIndex=index;
        Level=Levels[index];
        LevelMenu=false;
        PlayerPrefs.SetString("gecme.level",Level.id);
        PlayerPrefs.Save();
        Studio.LoadPieces(Level);
        Restart();
    }

    public void ToggleLevels()
    {
        Release();
        LevelMenu=!LevelMenu;
    }

    void Win()
    {
        PlayerPrefs.SetInt("gecme.done."+Level.id,1);
        PlayerPrefs.Save();
        DisplayParts();
    }

    public void Restart()
    {
        Release();
        exitAnim = false;
        exitIndex = -1;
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
            Studio.Place(i, Vector3.zero, false);
        }
        Studio.Highlight(-1);
    }

    public void Hint()
    {
        if (!HintsAvailable || Won || exitAnim || LevelMenu) return;
        Release();
        HintTarget = null;
        if (!HintSolver.TryNext(Puzzle, out int piece, out float target))
        {
            Message("Bir çözüm yolu bulunamadı.", 4);
            return;
        }
        Select(piece);
        HintTarget = target;
        Notice = "";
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
        if (Selected != i) HintTarget = null;
        Selected = i;
        Studio.Highlight(i);
    }

    void Release()
    {
        if (held) slide.End(owner);
        Feedback.Release();
        held = false;
        orbit = false;
        owner = -1;
        deferredTap=-1;
    }

    void Begin(int id, Vector2 point,bool orbitOnly=false)
    {
        if (held) return;
        if (!orbitOnly && Hud.ActionAt(point)) return;
        if (LevelMenu || !Hud.IsStage(point)) return;
        held = true;
        owner = id;
        previous = point;
        bool canPick=!orbitOnly && !Won && !exitAnim;
        int exact=canPick?Studio.Pick(point):-1;
        bool guide=canPick && Hud.GuideAt(point);
        int hit=guide?Selected:exact;
        // A drag belongs to the guide; a tap can select the visible piece beneath it.
        deferredTap=guide && exact!=hit?exact:-1;
        deferredPress=point;
        if(hit>=0)Select(hit);
        orbit=hit<0;
        if(orbit)return;
        Notice = "";
        Vector2 projected = Studio.SlideAxisPixels(Selected);
        slide.Begin(id, point.x, point.y, projected.x, projected.y, PointerSlop());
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
            return;
        }
        if (exitAnim) return;
        if(deferredTap>=0)
        {
            float slop=PointerSlop();
            if((point-deferredPress).sqrMagnitude>=slop*slop)deferredTap=-1;
        }
        float distance = slide.Drag(id, point.x, point.y);
        if (Mathf.Abs(distance) < .00001f) return;
        int i = Selected;
        float before = Puzzle.Offset(i);
        if (HintTarget.HasValue)
        {
            float remaining = HintTarget.Value - before;
            if (distance * remaining > 0f)
                distance = Mathf.Sign(distance) * Mathf.Min(Mathf.Abs(distance), Mathf.Abs(remaining));
            else
                HintTarget = null;
        }
        float after = Puzzle.Slide(i, distance, out bool autoExit,out Motion.Contact contact);
        Feedback.Observe(contact);
        bool removed = Puzzle.Removed(i);
        Studio.Place(i, Level.pieces[i].axis.Vector * after, removed);
        if (HintTarget.HasValue && Mathf.Abs(after - HintTarget.Value) < .00001f)
        {
            HintTarget = null;
            if (!autoExit)
            {
                Message("Hamle tamamlandı.", 1.5f);
                Release();
                return;
            }
        }
        if (autoExit)
        {
            StartExitAnimation(i, after,distance>0?1:-1);
            return;
        }
        if (removed)
        {
            Freed++;
            if (Won) Win();
            Select(-1);
            Message(Level.pieces[i].name + " ayrıldı.", 1.5f);
            Release();
        }
        else if (contact.Blockers!=0)
            Message("Temas · Bir parça yolu tutuyor", .8f);
        else if (Mathf.Abs(after-before) > .0001f) Notice = "";
    }

    void StartExitAnimation(int i,float from,int direction)
    {
        exitAnim = true;
        exitIndex = i;
        exitFrom = from;
        exitDirection=direction;
        exitTo=from+direction*.65f;
        exitElapsed = 0f;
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
        // The physical piece already cleared the slab; only its visual
        // position moves outward while the user sees the release.
        float target=exitFrom+(exitTo-exitFrom)*eased;
        Studio.Place(i,Level.pieces[i].axis.Vector*target,false);
        if(t>=1f)
        {
            bool removed=Puzzle.FinishExit(i,exitDirection);
            Studio.Place(i,Level.pieces[i].axis.Vector*(removed?exitTo:exitFrom),removed);
            exitAnim = false;
            exitIndex = -1;
            if (!removed) return;
            Freed++;
            if (Won) Win();
            Select(-1);
            Message(Level.pieces[i].name + " ayrıldı.", 1.5f);
        }
    }

    void DisplayParts()
    {
        Studio.FrameSolution();
        // Lay the released bodies along the current view across the floating stage.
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
        float size=(width-gap*(count-1))/total, cursor=-width/2;
        for(int i=0;i<count;i++)
        {
            Studio.Piece(i).localScale=Vector3.one*size;
            float span=spans[i]*size;
            Vector3 pos=right*(cursor+span/2)-bounds[i].center*size;
            Studio.Place(i,pos,false);
            cursor+=span+gap;
        }
    }

    void Update()
    {
        if (Notice.Length != 0 && Time.unscaledTime > noticeUntil) Notice = "";
        UpdateExitAnimation(Time.unscaledDeltaTime);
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
        if(pairMode==1)Studio.Orbit(pairCenter,center);
        else if(pairSpan>1f && span>1f)Studio.Zoom(span/pairSpan);
        pairCenter=center;
        pairSpan=span;
    }

    void Interrupt()
    {
        Release();
        touchOwnership.Cancel();
    }

    void OnApplicationFocus(bool focus) { if (!focus) Interrupt(); }
    void OnApplicationPause(bool paused) { if (paused) Interrupt(); }
}
