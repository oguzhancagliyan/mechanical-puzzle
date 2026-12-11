using System;
using System.Collections.Generic;
using UnityEngine;

// A two-lock vertical slice sharing the Alpha swept-cell motor.
public sealed partial class MoonGame : MonoBehaviour
{
    [Serializable] public class Lock { public TextAsset level; public TextAsset[] pieces; }
    public Lock[] locks;
    public Shader sky, lacquer;

    Camera lens;
    AudioSource audioOut;
    AudioClip pick, click, contact, chime, release;
    TableData level;
    TableData[] chapters;
    float wonAt;
    Motion motor;
    readonly Stack<Motion> history = new Stack<Motion>();
    readonly TouchOwnership touches = new TouchOwnership();
    readonly List<MeshRenderer> bodies = new List<MeshRenderer>();
    readonly Vector4[] boxes = new Vector4[12], extents = new Vector4[12];
    int chapter, selected, owner, arrow, touched;
    float zoom, span, startOffset, flashUntil, messageUntil, animationTime, animationFrom, animationTo;
    int animating = -1;
    bool muted, menu, held, rotating, moved, bumped, hinted, escaping, seenOrbit;
    uint flash;
    KeyPath.Step hint;
    string message;
    Vector2 press, last, slideVector, pair;
    Quaternion orientation;
    Motion before;
    const string Save = "moon.key.";
    bool Won => motor.Removed(0);

    void Start()
    {
        Application.targetFrameRate=60;
        Input.simulateMouseWithTouches=false;
        lens=new GameObject("Moon camera").AddComponent<Camera>();
        lens.orthographic=true;
        lens.clearFlags=CameraClearFlags.SolidColor;
        lens.allowHDR=false;
        lens.gameObject.AddComponent<AudioListener>();
        var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(backdrop.GetComponent<Collider>());
        backdrop.transform.SetParent(lens.transform,false);
        backdrop.transform.localPosition=Vector3.forward*30;
        backdrop.GetComponent<Renderer>().sharedMaterial=new Material(sky);
        audioOut=gameObject.AddComponent<AudioSource>();
        pick=Resources.Load<AudioClip>("Audio/Select");
        click=Resources.Load<AudioClip>("Audio/Settle");
        contact=Resources.Load<AudioClip>("Audio/Contact");
        chime=Resources.Load<AudioClip>("Audio/Win");
        release=Resources.Load<AudioClip>("Audio/Release");
        muted=PlayerPrefs.GetInt(Save+"mute")==1;
        chapters=Array.ConvertAll(locks,l=>JsonUtility.FromJson<TableData>(l.level.text));
        SetupHud();
        Load(0);
    }

    void Play(AudioClip clip) { if(!muted && clip)audioOut.PlayOneShot(clip,.65f); }

    void Load(int index)
    {
        chapter=index;
        foreach(var body in bodies)
        {
            body.gameObject.SetActive(false);
            Destroy(body.GetComponent<MeshFilter>().sharedMesh);
            Destroy(body.sharedMaterial);
            Destroy(body.gameObject);
        }
        bodies.Clear();
        level=chapters[index];
        for(int i=0;i<level.pieces.Length;i++)
        {
            var part=level.pieces[i];
            var mesh=JsonUtility.FromJson<SolidData>(locks[index].pieces[i].text).MakeMesh(part.name);
            var go=new GameObject(part.name);
            go.layer=8;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshCollider>().sharedMesh=mesh;
            // The finger can grab the empty centre of the bow. Physics sweeps still use only solid cells.
            if(i==0)
            {
                var handle=go.AddComponent<BoxCollider>();
                handle.center=Vector3.left*3;
                handle.size=Vector3.one;
            }
            var body=go.AddComponent<MeshRenderer>();
            var mat=new Material(lacquer);
            mat.color=StudioArt.Hex(part.color);
            mat.SetFloat("_Kind",i);
            body.sharedMaterial=mat;
            bodies.Add(body);
        }
        motor=level.StartMotion();
        history.Clear();
        selected=index==0?2:-1;
        held=menu=hinted=escaping=false;
        animating=-1;
        messageUntil=flashUntil=0;
        ResetCamera();
        Sync();
    }

    void ResetCamera()
    {
        orientation=Quaternion.Euler(22,-29,0);
        zoom=1;
        FrameCamera();
    }

    void FrameCamera()
    {
        float width=chapter==0?9.1f:10.94f;
        lens.orthographicSize=Mathf.Max(width/lens.aspect,12.8f)*.5f/zoom;
        Vector3 center=chapter==0?new Vector3(-.8f,-.73f,0):new Vector3(-.91f,-.7f,-.3f);
        float shift=(Screen.safeArea.center.y/Screen.height-.5f)*2*lens.orthographicSize;
        lens.transform.SetPositionAndRotation(center-orientation*new Vector3(0,shift,24),orientation);
    }

    void Orbit(Vector2 change)
    {
        if(change.sqrMagnitude<.01f)return;
        float speed=190f/Mathf.Min(Screen.width,Screen.height);
        orientation=(orientation*Quaternion.AngleAxis(change.magnitude*speed,
            new Vector3(-change.y, change.x,0))).normalized;
        seenOrbit=true;
        FrameCamera();
    }

    void Sync()
    {
        for(int i=0;i<bodies.Count;i++)
        {
            bodies[i].gameObject.SetActive(!motor.Removed(i));
            bodies[i].transform.localPosition=level.pieces[i].axis.Vector*motor.Offset(i);
        }
        int count=0;
        void Volume(int i,Vector3 p,Vector3 size)
        {
            p+=bodies[i].transform.position;
            boxes[count]=new Vector4(p.x,p.y,p.z,i);
            extents[count++]=size*.5f;
        }
        Volume(0,new Vector3(0,0,0),new Vector3(5,1,1));
        Volume(0,new Vector3(2,-1,0),Vector3.one);
        Volume(1,new Vector3(0,-1,1),new Vector3(3,5,1));
        Volume(1,Vector3.up,new Vector3(3,1,1));
        Volume(1,new Vector3(0,-3,-.5f),new Vector3(3,1,2));
        for(int i=2;i<bodies.Count;i++)
        {
            var b=bodies[i].GetComponent<MeshFilter>().sharedMesh.bounds;
            Volume(i,b.center,b.size);
        }
        foreach(var body in bodies)
        {
            var m=body.sharedMaterial;
            m.SetVectorArray("_LockVolumes",boxes);
            m.SetVectorArray("_LockExtents",extents);
            m.SetInt("_LockCount",count);
        }
        Physics.SyncTransforms();
    }

    void Status(string text)
    {
        message=text;
        messageUntil=Time.unscaledTime+1.8f;
    }

    void Undo()
    {
        if(history.Count==0)return;
        motor=history.Pop();
        selected=chapter==0 && history.Count==0?2:-1;
        hinted=false;
        messageUntil=flashUntil=0;
        Sync();
        Play(click);
    }

    void Suggest()
    {
        if(!KeyPath.Next(motor,out hint))return;
        selected=hint.Piece;
        hinted=true;
        messageUntil=0;
        Play(pick);
    }

    Vector2 Project(int i)
    {
        var axis=level.pieces[i].axis.Vector;
        var delta=lens.WorldToScreenPoint(axis)-lens.WorldToScreenPoint(Vector3.zero);
        var slide=GuideMath.Axis(delta.x,delta.y,Vector3.Dot(axis,lens.transform.forward),
            Mathf.Min(Screen.width,Screen.height));
        return new Vector2(slide.X,slide.Y);
    }

    int Pick(Vector2 p)
    {
        if(Physics.Raycast(lens.ScreenPointToRay(p),out var hit,100,1<<8))
            for(int i=0;i<bodies.Count;i++)if(hit.transform==bodies[i].transform)return i;
        return -1;
    }

    void Begin(int id,Vector2 p)
    {
        if(held || animating>=0 || ActionAt(GuiPoint(p)) || menu || Won)return;
        owner=id;
        press=last=p;
        held=true;
        moved=bumped=false;
        arrow=ArrowAt(GuiPoint(p));
        touched=Pick(p);
        rotating=arrow==0 && (touched<0 || motor.Fixed(touched));
        if(rotating)return;
        if(arrow==0 && selected!=touched)
        {
            selected=touched;
            hinted=false;
            Play(pick);
        }
        messageUntil=0;
        slideVector=Project(selected);
        startOffset=motor.Offset(selected);
        before=motor.Copy();
    }

    void Block(Motion.Contact hit)
    {
        if(bumped || hit.Blockers==0)return;
        bumped=true;
        flash=hit.Blockers;
        flashUntil=Time.unscaledTime+.48f;
        Play(contact);
        for(int i=0;i<bodies.Count;i++)
            if((flash & (1u<<i))!=0)
            {
                Status(i==1?"Sabit gövdeye dayandı":level.pieces[i].name+" yolu kapatıyor");
                break;
            }
    }

    void Drag(int id,Vector2 p)
    {
        if(!held || id!=owner)return;
        if(!moved && (p-press).magnitude<6*scale)return;
        moved=true;
        if(rotating)Orbit(p-last);
        else
        {
            float delta=Vector2.Dot(p-last,slideVector)/slideVector.sqrMagnitude;
            if(Mathf.Abs(delta)>.0001f)
            {
                float from=motor.Offset(selected);
                float at=motor.Slide(selected,delta,out bool exit,out var hit);
                if(Mathf.Abs(at-from)>.001f){bumped=false;messageUntil=0;}
                if(hit.Blockers!=0)Block(hit);
                Sync();
                if(exit)End(id);
            }
        }
        last=p;
    }

    void End(int id,bool cancel=false)
    {
        if(!held || id!=owner)return;
        held=false;
        if(rotating)
        {
            if(!moved && !cancel)
            {
                if(touched>=0)Status("Gövde sabit · Sürükleyerek çevir");
                else {selected=-1;hinted=false;}
            }
            return;
        }
        if(cancel){motor=before;Sync();return;}
        if(!moved && arrow==0)return;
        float now=motor.Offset(selected);
        float delta=moved?now-startOffset:arrow;
        int dir=delta<0?-1:1;
        float target=Mathf.Round(now);
        bool toExit=selected==0 && Mathf.Abs(delta)>.39f && motor.CanExit(selected,dir);
        if(toExit)target=motor.ExitTarget(selected,dir);
        else if(!moved)
        {
            var probe=motor.Copy();
            float travel=hinted?hint.Target-now:dir*32;
            target=probe.Slide(selected,travel,out _,out var hit);
            if(target==now)Block(hit);
        }
        if(target!=startOffset)
        {
            history.Push(before);
            hinted=false;
            messageUntil=0;
        }
        if(target==now && !toExit)
        {
            if(now!=startOffset)Settled();
            return;
        }
        animationTime=Time.unscaledTime;
        animationFrom=now;
        animationTo=target;
        animating=selected;
        escaping=toExit;
        if(escaping)Play(release);
    }

    void Settled()
    {
        Play(click);
        if(motor.CanExit(0,-1))selected=0;
        else if(selected==0 && chapter==1)
        {
            selected=-1;
            if(motor.Offset(0)==-2)Status("Anahtar mavi sürgüye dayandı");
        }
    }

    void Animate()
    {
        int i=animating;
        float t=Mathf.Clamp01((Time.unscaledTime-animationTime)/(escaping?.48f:.16f));
        float value=Mathf.SmoothStep(animationFrom,animationTo,t);
        motor.Slide(i,value-motor.Offset(i),out _);
        if(t>=1)
        {
            motor.Slide(i,animationTo-motor.Offset(i),out _);
            animating=-1;
            if(escaping && motor.FinishExit(i,animationTo<animationFrom?-1:1))
            {
                wonAt=Time.unscaledTime;
                flashUntil=0;
                Play(chime);
                selected=-1;
                PlayerPrefs.SetInt(Save+level.id,1);
                PlayerPrefs.Save();
            }
            else if(animationTo!=startOffset)Settled();
            escaping=false;
        }
        Sync();
    }

    void PresentKey()
    {
        var key=bodies[0].transform;
        float t=Time.unscaledTime-wonAt;
        if(!key.gameObject.activeSelf)
        {
            for(int i=1;i<bodies.Count;i++)bodies[i].gameObject.SetActive(false);
            bodies[0].sharedMaterial.SetInt("_LockCount",0);
            key.gameObject.SetActive(true);
        }
        var camera=lens.transform;
        float size=Mathf.Min(lens.orthographicSize*lens.aspect*.214f,lens.orthographicSize*.126f);
        key.localScale=Vector3.one*size*Mathf.SmoothStep(.16f,1,t/.45f);
        key.rotation=camera.rotation*Quaternion.Euler(14,Mathf.Sin(t*1.5f)*20,22);
        key.position=camera.position+camera.forward*24+camera.up*(.13f*Mathf.Sin(t*2))
            +key.right*key.localScale.x;
    }

    void ReadTouches()
    {
        Touch a=default,b=default;
        int count=0;
        for(int i=0;i<Input.touchCount;i++)
        {
            var t=Input.GetTouch(i);
            if(t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled)
            {
                if(Input.touchCount==1)
                {
                    if(t.phase==TouchPhase.Ended)Drag(t.fingerId,t.position);
                    End(t.fingerId,t.phase==TouchPhase.Canceled);
                }
                continue;
            }
            if(count++==0)a=t; else b=t;
        }
        int mode=touches.Update(count,a.fingerId,b.fingerId);
        if(mode==1 && a.phase==TouchPhase.Began)Begin(a.fingerId,a.position);
        if(mode==2)Drag(a.fingerId,a.position);
        if(mode==3 || mode==0)End(owner,true);
        if((mode==3 || mode==4) && !menu && !Won)
        {
            float distance=Vector2.Distance(a.position,b.position);
            var center=(a.position+b.position)*.5f;
            if(mode==4)
            {
                zoom=Mathf.Clamp(zoom*distance/Mathf.Max(span,1),.74f,1.45f);
                Orbit(center-pair);
                FrameCamera();
            }
            span=distance;
            pair=center;
        }
    }

    void Update()
    {
        Layout();
        FrameCamera();
        if(animating>=0)Animate();
        if(Won)PresentKey();
        if(Input.touchCount>0)ReadTouches();
        else
        {
            touches.Update(0,0,0);
            var mouse=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0))Begin(-1,mouse);
            if(Input.GetMouseButton(0))Drag(-1,mouse);
            if(Input.GetMouseButtonUp(0)){Drag(-1,mouse);End(-1);}
            if(!held && !menu && !Won)zoom=Mathf.Clamp(zoom*Mathf.Exp(.1f*Input.mouseScrollDelta.y),.74f,1.45f);
        }
        for(int i=0;i<bodies.Count;i++)
        {
            var mat=bodies[i].sharedMaterial;
            float light=selected<0?0:i==selected?1:-.5f;
            mat.SetFloat("_Light",Mathf.MoveTowards(mat.GetFloat("_Light"),light,Time.deltaTime*7));
            mat.SetFloat("_Flash",(flash&(1u<<i))==0?0:Mathf.Clamp01((flashUntil-Time.unscaledTime)*3));
        }
    }

    void OnApplicationFocus(bool focus)
    {
        if(!focus){End(owner,true);touches.Cancel();}
    }
}
