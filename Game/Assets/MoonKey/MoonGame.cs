using System;
using System.Collections.Generic;
using UnityEngine;

// Keys and loose shells share the same swept-cell motor. The gold key ends the level.
public sealed partial class MoonGame : MonoBehaviour
{
    [Serializable] public class Lock { public TextAsset level; public TextAsset[] pieces; }
    public Lock[] locks;
    public Shader sky, lacquer;
    public Texture2D miniatures;
    public Shader dawn;
    public Texture2D bay;
    public Font dawnTitle;
    bool Dawn => chapter==0 && screen==ScreenKind.Play;

    Camera lens;
    AudioSource audioOut;
    AudioClip pick, click, contact, chime, release;
    TableData level;
    TableData[] chapters;
    float wonAt, extension;
    MoonDrive motor;
    readonly Stack<MoonDrive> history = new Stack<MoonDrive>();
    readonly TouchOwnership touches = new TouchOwnership();
    readonly List<MeshRenderer> bodies = new List<MeshRenderer>();
    readonly Vector4[] boxes = new Vector4[12], extents = new Vector4[12];
    int chapter, selected, owner, arrow, touched, slot;
    bool RearLock => level.id=="shadow";
    bool Shuttle => level.id=="tide";
    bool Maze => level.id=="maze";
    bool Lantern => level.id=="lantern";
    bool Hook => level.id=="return";
    bool Twins => level.id=="twins";
    bool Mosaic => level.id=="mosaic";
    bool Orrery => level.id=="orbit";
    bool Echo => level.id=="echo";
    bool Lift => level.id=="lift";
    bool Cocoon => level.id=="cocoon";
    bool Auger => level.id=="auger";
    bool Duet => level.id=="duet";
    AudioClip[] bells;
    bool AtBack => Vector3.Dot(lens.transform.forward,Vector3.forward)<-.35f;
    bool turning;
    Quaternion turnTarget;
    float zoom, span, startOffset, flashUntil, messageUntil, animationTime, animationFrom, animationTo;
    int animating = -1, exitDirection;
    bool muted, held, rotating, moved, bumped, hinted, escaping, seenOrbit;
    uint flash;
    KeyPath.Step hint;
    string message;
    Vector2 press, last, slideVector, pair;
    Quaternion orientation;
    MoonDrive before;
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
        SetupCollection();
        Home();
    }

    void Play(AudioClip clip) { if(!muted && clip)audioOut.PlayOneShot(clip,.65f); }

    void MakeBells()
    {
        float[] notes={392,440,493.88f,587.33f,659.26f,784};
        bells=new AudioClip[notes.Length];
        var samples=new float[8000];
        for(int i=0;i<notes.Length;i++)
        {
            for(int j=0;j<samples.Length;j++)
            {
                float t=j/24000f;
                float phase=2*Mathf.PI*notes[i]*t;
                samples[j]=Mathf.Min(1,300*t)*Mathf.Exp(-17*t)*(.34f*Mathf.Sin(phase)+.09f*Mathf.Sin(phase*2.01f));
            }
            bells[i]=AudioClip.Create("Yankı",samples.Length,1,24000,false);
            bells[i].SetData(samples,0);
        }
    }

    void Load(int index)
    {
        chapter=index;
        night.SetFloat("_Dawn",Dawn?1:0);
        if(Dawn)night.SetTexture("_Bay",bay);
        foreach(var body in bodies)
        {
            body.gameObject.SetActive(false);
            Destroy(body.GetComponent<MeshFilter>().sharedMesh);
            Destroy(body.sharedMaterial);
            Destroy(body.gameObject);
        }
        bodies.Clear();
        level=chapters[index];
        chapterLabel="BÖLÜM  "+(index+1).ToString("00");
        winCaption=index==0?"İlk anahtar senin.":level.title+" çözüldü.";
        for(int i=0;i<level.pieces.Length;i++)
        {
            var part=level.pieces[i];
            var mesh=JsonUtility.FromJson<SolidData>(locks[index].pieces[i].text).MakeMesh(part.name);
            var go=new GameObject(part.name);
            go.layer=8;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshCollider>().sharedMesh=mesh;
            // The finger can grab the empty centre of the bow. Physics sweeps still use only solid cells.
            if(i==0 || (Twins && i==2))
            {
                var handle=go.AddComponent<BoxCollider>();
                handle.center=i==2?new Vector3(1,4,-2):Vector3.left*(Orrery?5:3);
                handle.size=Vector3.one;
            }
            var body=go.AddComponent<MeshRenderer>();
            var mat=new Material(Dawn?dawn:lacquer);
            mat.color=StudioArt.Hex(part.color);
            mat.SetFloat("_Kind",i);
            mat.SetFloat("_Lock",index+1);
            body.sharedMaterial=mat;
            bodies.Add(body);
        }
        motor=new MoonDrive(Orrery?null:level.StartMotion(),level.id);
        if(Echo && bells==null)MakeBells();
        journal.Clear();
        history.Clear();
        selected=index==0?2:(Maze || Lift || Auger || Duet)?0:-1;
        held=hinted=escaping=turning=false;
        animating=-1;
        messageUntil=flashUntil=0;
        ResetCamera();
        Sync();
    }

    void ResetCamera()
    {
        turning=false;
        orientation=Maze?Quaternion.Euler(10,-10,0):Shuttle?Quaternion.Euler(17,-18,0):
            RearLock?Quaternion.Euler(14,-24,0):Quaternion.Euler(22,-29,0);
        if(Lantern)orientation=Quaternion.Euler(12,-15,0);
        if(Hook)orientation=Quaternion.Euler(23,-36,0);
        if(Twins)orientation=Quaternion.Euler(12,-16,0);
        if(Mosaic || Orrery)orientation=Quaternion.Euler(8,-10,0);
        if(Echo)orientation=Quaternion.Euler(13,-14,0);
        if(Lift || Duet)orientation=Quaternion.Euler(7,-9,0);
        if(Cocoon)orientation=Quaternion.Euler(19,-32,0);
        if(Auger)orientation=Quaternion.Euler(23,-42,0);
        zoom=1;
        extension=KeyExtension();
        FrameCamera();
    }

    // Open the framing only after release so the dragged pin stays under the finger.
    float KeyExtension() => (Maze || Shuttle || Mosaic || Lantern || Orrery || chapter>=10) && !Won ? Mathf.Clamp(-motor.Offset(0),0,4) : 0;

    void FrameCamera()
    {
        float width=chapter==0?9.1f:RearLock?9.9f:Shuttle?12f:Maze?11.8f:10.94f;
        if(Lantern || Mosaic)width=12;
        if(Twins)width=10.5f;
        if(Orrery)width=13.2f;
        if(Echo || Lift || Auger || Duet)width=12.7f;
        if(Cocoon)width=11.6f;
        width+=extension*(Maze || Mosaic || Lantern || Orrery || chapter>=10?.96f:.58f);
        lens.orthographicSize=Mathf.Max(width/lens.aspect,12.8f)*.5f/zoom;
        Vector3 center=chapter==0?new Vector3(-.8f,-.73f,0):new Vector3(-.91f,-.7f,-.3f);
        if(RearLock)center=new Vector3(-.76f,-.5f,0);
        if(Shuttle)center=new Vector3(.05f,-.5f,.5f);
        if(Maze)center=new Vector3(.5f,0,-.45f);
        if(Lantern)center=new Vector3(.8f,0,0);
        if(Mosaic)center=Vector3.zero;
        if(Hook)center=new Vector3(.35f,0,-.4f);
        if(Twins)center=new Vector3(-.65f,.85f,-.6f);
        if(Orrery)center=new Vector3(-.4f,0,0);
        if(Echo)center=new Vector3(1,1.4f,0);
        if(Lift)center=new Vector3(.55f,.5f,0);
        if(Cocoon)center=new Vector3(.05f,.45f,0);
        if(Auger)center=new Vector3(.7f,-.35f,0);
        if(Duet)center=new Vector3(.6f,0,0);
        center.x-=extension*.53f;
        float shift=(Screen.safeArea.center.y/Screen.height-.5f)*2*lens.orthographicSize;
        lens.transform.SetPositionAndRotation(center-orientation*new Vector3(0,shift,24),orientation);
    }

    void Orbit(Vector2 change)
    {
        if(change.sqrMagnitude<.01f)return;
        if(Showcase && !spun)
        {
            orientation=lens.transform.rotation;
            spun=true;
        }
        float speed=190f/Mathf.Min(Screen.width,Screen.height);
        orientation=(orientation*Quaternion.AngleAxis(change.magnitude*speed,
            new Vector3(-change.y, change.x,0))).normalized;
        seenOrbit=true;
        if(!Showcase)FrameCamera();
    }

    void Sync()
    {
        for(int i=0;i<bodies.Count;i++)
        {
            bodies[i].gameObject.SetActive(!motor.Removed(i));
            if(Auger && i==0)
            {
                bodies[i].transform.SetPositionAndRotation(Vector3.right*motor.Offset(i),
                    Quaternion.AngleAxis(90*motor.Offset(i,1),Vector3.right));
                continue;
            }
            if(motor.Dial(i))
            {
                var spin=Quaternion.AngleAxis(90*motor.Angle(i),Vector3.forward);
                bodies[i].transform.SetPositionAndRotation(Vector3.right-spin*Vector3.right,spin);
                continue;
            }
            bodies[i].transform.localPosition=level.pieces[i].axis.Vector*motor.Offset(i)
                +level.pieces[i].AxisVector(1)*motor.Offset(i,1);
        }
        int count=0;
        void Volume(int i,Vector3 p,Vector3 size)
        {
            p+=bodies[i].transform.position;
            boxes[count]=new Vector4(p.x,p.y,p.z,i);
            extents[count++]=size*.5f;
        }
        if(Dawn)
        {
            // Match the open bow, fork and slider foot for contact shadows through the cutouts.
            Volume(0,new Vector3(-4,0,0),Vector3.one);
            Volume(0,new Vector3(-3,1,0),new Vector3(3,1,1));
            Volume(0,new Vector3(-3,-1,0),new Vector3(3,1,1));
            Volume(0,Vector3.zero,new Vector3(5,1,1));
            Volume(0,new Vector3(2,-1,0),Vector3.one);
            Volume(1,new Vector3(-.5f,-2,0),new Vector3(2,1,1));
            Volume(1,new Vector3(0,-1,1),new Vector3(3,5,1));
            Volume(1,new Vector3(0,1,0),new Vector3(3,1,1));
            Volume(1,new Vector3(0,-3,-.5f),new Vector3(3,1,2));
            Volume(1,new Vector3(-1,-.5f,-1),new Vector3(1,4,1));
            Volume(2,new Vector3(1,.5f,-1),new Vector3(1,4,1));
            Volume(2,new Vector3(1,-1,0),Vector3.one);
        }
        else if(chapter>=5)
        {
            Volume(0,new Vector3(0,0,0),new Vector3(5,1,1));
            if(!Auger)Volume(1,new Vector3(1,0,Lantern?2:1),new Vector3(5,6,1));
            for(int i=2;i<bodies.Count;i++)
            {
                if(motor.Removed(i) || motor.Dial(i) || Auger)continue;
                var b=bodies[i].GetComponent<MeshFilter>().sharedMesh.bounds;
                Volume(i,b.center,b.size);
            }
        }
        else if(Shuttle)
        {
            Volume(0,Vector3.right,new Vector3(7,1,1));
            Volume(0,new Vector3(4,0,-1),Vector3.one);
            Volume(1,new Vector3(1,-.5f,2),new Vector3(5,6,1));
            for(int end=-1;end<=1;end+=2)
            {
                Volume(2,new Vector3(1,end*2,-1),new Vector3(5,1,1));
                Volume(2,new Vector3(1+end*2,-.5f,-1),new Vector3(1,2,1));
            }
            Volume(2,new Vector3(1,1,-1),Vector3.one);
        }
        else if(Maze)
        {
            Volume(0,Vector3.right,new Vector3(7,1,1));
            Volume(0,new Vector3(4,0,-1.5f),new Vector3(1,1,2));
            Volume(1,new Vector3(2,0,1),new Vector3(7,7,1));
            Volume(2,new Vector3(1.5f,.5f,-2),new Vector3(2,2,1));
        }
        else
        {
            Volume(0,Vector3.zero,new Vector3(5,1,1));
            Volume(0,new Vector3(2,-1,0),Vector3.one);
            if(RearLock)Volume(1,new Vector3(0,-.5f,-1),new Vector3(5,6,1));
            else
            {
                Volume(1,new Vector3(0,-1,1),new Vector3(3,5,1));
                Volume(1,Vector3.up,new Vector3(3,1,1));
                Volume(1,new Vector3(0,-3,-.5f),new Vector3(3,1,2));
            }
            for(int i=2;i<bodies.Count;i++)
            {
                var b=bodies[i].GetComponent<MeshFilter>().sharedMesh.bounds;
                Volume(i,b.center,b.size);
            }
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
        journal.Undo();
        Store();
        selected=chapter==0 && history.Count==0?2:-1;
        hinted=false;
        messageUntil=flashUntil=0;
        Sync();
        Play(click);
    }

    void Suggest()
    {
        if(!KeyPath.Next(motor,out hint))return;
        if(RearLock && !AtBack && hint.Piece!=0)
        {
            turning=true;
            turnTarget=Quaternion.Euler(11,165,0);
        }
        selected=hint.Piece;
        hinted=true;
        messageUntil=0;
        Play(pick);
    }

    Vector2 Project(int i,int lane=0)
    {
        var axis=motor.Dial(i)?Vector3.left:level.pieces[i].AxisVector(lane);
        var delta=lens.WorldToScreenPoint(axis)-lens.WorldToScreenPoint(Vector3.zero);
        var slide=GuideMath.Axis(delta.x,delta.y,Vector3.Dot(axis,lens.transform.forward),
            Mathf.Min(Screen.width,Screen.height));
        return new Vector2(slide.X,slide.Y);
    }

    int Pick(Vector2 p)
    {
        if(Physics.Raycast(lens.ScreenPointToRay(p),out var hit,100,1<<8))
        {
            // Keep the exposed star easy to grab even when its projected face is small.
            if(Maze && hit.transform==bodies[1].transform && lens.transform.forward.z>.7f)
            {
                var pin=bodies[0].transform.position+new Vector3(4,0,-2.5f);
                if(Vector2.Distance(p,lens.WorldToScreenPoint(pin))<22*scale)return 0;
            }
            for(int i=0;i<bodies.Count;i++)if(hit.transform==bodies[i].transform)return i;
        }
        return -1;
    }

    void Begin(int id,Vector2 p)
    {
        if(held || turning || animating>=0 || ActionAt(GuiPoint(p)) || Won)return;
        owner=id;
        press=last=p;
        held=true;
        moved=bumped=false;
        if(Showcase)
        {
            rotating=true;
            return;
        }
        arrow=ArrowAt(GuiPoint(p),out slot);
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
        slideVector=Project(selected,slot);
        if(motor.Dial(selected))
        {
            if(arrow!=0)slideVector=Project(selected)*1.75f;
            else
            {
                // A dial follows the tangent at the grab point even when the camera is rolled.
                var ray=lens.ScreenPointToRay(p);
                var plane=new Plane(Vector3.forward,new Vector3(1,0,-1.46f));
                if(plane.Raycast(ray,out float dist))
                {
                    var radial=ray.GetPoint(dist)-new Vector3(1,0,-1.46f);
                    var tangent=Vector3.Cross(Vector3.forward,radial).normalized;
                    Vector2 v=lens.WorldToScreenPoint(tangent)-lens.WorldToScreenPoint(Vector3.zero);
                    if(v.sqrMagnitude>1)slideVector=v.normalized*scale*72;
                }
            }
        }
        startOffset=motor.Offset(selected,slot);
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
        // Lock the gesture to the projected rail on the first deliberate motion.
        if(!moved && !rotating && arrow==0 && Lift && selected==0)
        {
            for(int car=2;car<=3;car++)
            {
                if(!motor.Carrying(car))continue;
                Vector2 pull=p-press;
                var vertical=Project(car);
                if(Mathf.Abs(Vector2.Dot(pull,vertical.normalized))<=Mathf.Abs(Vector2.Dot(pull,slideVector.normalized)))break;
                selected=car;
                slideVector=vertical;
                hinted=false;
                startOffset=motor.Offset(car);
                break;
            }
        }
        if(!moved && !rotating && arrow==0 && motor.AxisCount(selected)>1)
        {
            var pull=p-press;
            var other=Project(selected,1);
            if(Mathf.Abs(Vector2.Dot(pull,other.normalized))>Mathf.Abs(Vector2.Dot(pull,slideVector.normalized)))
            {
                slot=1;
                slideVector=other;
                startOffset=motor.Offset(selected,slot);
            }
        }
        moved=true;
        if(rotating)Orbit(p-last);
        else
        {
            float delta=Vector2.Dot(p-last,slideVector)/slideVector.sqrMagnitude;
            if(Mathf.Abs(delta)>.0001f)
            {
                float from=motor.Offset(selected,slot);
                if(motor.Dial(selected) || motor.Turning(selected,slot))delta=Mathf.Clamp(from+delta,startOffset-1,startOffset+1)-from;
                float at=motor.Slide(selected,slot,delta,out bool exit,out var hit);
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
            if(Showcase)return;
            if(!moved && !cancel)
            {
                if(touched>=0)Status("Gövde sabit · Sürükleyerek çevir");
                else {selected=-1;hinted=false;}
            }
            return;
        }
        if(cancel){motor=before;Sync();return;}
        if(!moved && arrow==0)
        {
            if(!Echo || selected<2)return;
            if(motor.CanSlide(selected,1))arrow=1;
            else if(motor.CanSlide(selected,-1))arrow=-1;
            else {Status("Anahtar tuşu tutuyor");Play(contact);return;}
        }
        float now=motor.Offset(selected,slot);
        float delta=moved?now-startOffset:arrow;
        int dir=delta<0?-1:1;
        float target=Mathf.Round(now);
        bool toExit=(selected==0 || Twins && selected==2 || Cocoon) && Mathf.Abs(delta)>.39f && motor.CanExit(selected,slot,dir);
        if(toExit)target=motor.ExitTarget(selected,slot,dir);
        else if(!moved)
        {
            var probe=motor.Copy();
            bool notch=motor.Dial(selected) || motor.Turning(selected,slot) || Lantern && selected>1 || Mosaic && selected>1;
            float travel=hinted?hint.Target-now:notch?dir:dir*32;
            target=probe.Slide(selected,slot,travel,out _,out var hit);
            // Arrow taps on the maze stop at the next junction, even on a straight rail.
            if(!hinted && motor.AxisCount(selected)>1)
            {
                var cursor=motor.Copy();
                for(int n=1;n<Mathf.Abs(target-now);n++)
                {
                    cursor.Slide(selected,slot,dir,out _);
                    if(cursor.CanSlide(selected,1-slot,1) || cursor.CanSlide(selected,1-slot,-1))
                    {
                        target=cursor.Offset(selected,slot);
                        break;
                    }
                }
            }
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
        exitDirection=dir;
        if(escaping)Play(release);
    }

    void Settled()
    {
        Record(false);
        if(Echo && selected>=2)Play(bells[selected-2]);
        else Play(click);
        if(motor.CanExit(0,-1))selected=0;
        else if(Lift && selected==0 && motor.Carrying(2))selected=2;
        else if(Lift && selected==0 && motor.Carrying(3))selected=3;
        else if(Lift && selected>1 && motor.Carrying(selected) && (motor.CanSlide(0,1) || motor.CanSlide(0,-1)))selected=0;
        else if(Echo)selected=-1;
        else if(Twins && motor.CanExit(2,1))selected=2;
        else if(Shuttle && selected==0 && motor.Offset(0)<0)
        {
            selected=-1;
            Status("Bir diş açıldı, diğeri kapandı");
        }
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
        motor.Slide(i,slot,value-motor.Offset(i,slot),out _);
        if(t>=1)
        {
            motor.Slide(i,slot,animationTo-motor.Offset(i,slot),out _);
            animating=-1;
            if(escaping && motor.FinishExit(i,slot,exitDirection))
            {
                if(i!=0)
                {
                    Record(true);
                    selected=-1;
                    escaping=false;
                    Play(click);
                    Status(Cocoon?level.pieces[i].name+" çıktı":"Gümüş anahtar çıktı");
                    Sync();
                    return;
                }
                wonAt=Time.unscaledTime;
                flashUntil=0;
                Play(chime);
                selected=-1;
                Award();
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
        if(Maze || Shuttle || Lantern || Mosaic || Orrery || chapter>=10)size*=.8f;
        key.localScale=Vector3.one*size*Mathf.SmoothStep(.16f,1,t/.45f);
        key.rotation=camera.rotation*Quaternion.Euler(14,Mathf.Sin(t*1.5f)*20,22);
        key.position=camera.position+camera.forward*24+camera.up*(.13f*Mathf.Sin(t*2))
            +key.right*key.localScale.x*(Maze || Shuttle || Lantern || Lift || Duet || Auger?0:Echo?-.5f:Mosaic?.5f:Orrery?2.5f:1);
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
        if((mode==3 || mode==4) && (screen==ScreenKind.Play || screen==ScreenKind.Exhibit) && !Won && !turning)
        {
            float distance=Vector2.Distance(a.position,b.position);
            var center=(a.position+b.position)*.5f;
            if(mode==4)
            {
                zoom=Mathf.Clamp(zoom*distance/Mathf.Max(span,1),.74f,1.45f);
                Orbit(center-pair);
                if(!Showcase)FrameCamera();
            }
            span=distance;
            pair=center;
        }
    }

    void Update()
    {
        Layout();
        LayoutCollection();
        if(!held && animating<0)
            extension=Mathf.MoveTowards(extension,KeyExtension(),Time.unscaledDeltaTime*11);
        if(turning)
        {
            orientation=Quaternion.RotateTowards(orientation,turnTarget,Time.unscaledDeltaTime*285);
            turning=Quaternion.Angle(orientation,turnTarget)>.05f;
        }
        if(Showcase)ShowpieceCamera();
        else if(screen==ScreenKind.Play)FrameCamera();
        if(animating>=0)Animate();
        if(screen==ScreenKind.Play && Won)PresentKey();
        if(Input.touchCount>0)ReadTouches();
        else
        {
            touches.Update(0,0,0);
            var mouse=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0))Begin(-1,mouse);
            if(Input.GetMouseButton(0))Drag(-1,mouse);
            if(Input.GetMouseButtonUp(0)){Drag(-1,mouse);End(-1);}
            if(!held && (screen==ScreenKind.Play || screen==ScreenKind.Exhibit) && !Won && !turning)zoom=Mathf.Clamp(zoom*Mathf.Exp(.1f*Input.mouseScrollDelta.y),.74f,1.45f);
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
        if(!focus){End(owner,true);touches.Cancel();PlayerPrefs.Save();}
    }
}
