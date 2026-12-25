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
    public Shader eclipse;
    public Texture2D eclipseBay;
    public Shader relic;
    public Texture2D[] backdrops;
    public Font dawnTitle;
    bool Dawn => chapter==0 && screen==ScreenKind.Play;
    bool Eclipse => chapter==1 && screen==ScreenKind.Play;
    bool Relic => chapter>=2 && screen==ScreenKind.Play && relic!=null;
    bool ShowcasePlay => screen==ScreenKind.Play;

    Camera lens;
    AudioSource audioOut, musicOut;
    AudioClip pick, click, contact, chime, release, undoClip, chestClip, uiTap, ambientMusic;
    int harmonicStep;
    // Warm mid-register D-minor pentatonic intervals (A4, C5, D5, F5, D5, C5) — blends seamlessly inside AmbientMusic!
    static readonly float[] harmonicPitches = { .749f, .891f, 1f, 1.189f, 1f, .891f };
    TableData level;
    TableData[] chapters;
    float wonAt, extension;
    MoonDrive motor;
    readonly Stack<MoonDrive> history = new Stack<MoonDrive>();
    readonly TouchOwnership touches = new TouchOwnership();
    readonly List<MeshRenderer> bodies = new List<MeshRenderer>();
    readonly Vector4[] boxes = new Vector4[12], extents = new Vector4[12];
    readonly Vector4[] eclipseBoxes = new Vector4[18], eclipseExtents = new Vector4[18];
    readonly Vector4[] relicBoxes = new Vector4[32], relicExtents = new Vector4[32];
    struct MergedVolume { public int piece; public Vector3 center, size; }
    readonly List<MergedVolume> mergedVolumes = new List<MergedVolume>();
    float eclipseGlow;
    int chapter, selected, owner, arrow, touched, slot;
    bool RearLock => level.id=="shadow" || level.id=="buzul" || level.id=="mahzen";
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
    bool Emanet => level.id=="emanet" || level.id=="nobet" || level.id=="iskele" || level.id=="medcezir" || level.id=="sedef";
    bool PocketLock => level.id=="yuva" || level.id=="civi" || level.id=="soket" || level.id=="mengene" || level.id=="hazne";
    bool Gezgin => level.id=="gezgin" || level.id=="kavsak" || level.id=="kosegen" || level.id=="labirent" || level.id=="sancak";
    bool ArchLock => level.id=="derin" || level.id=="kademe" || level.id=="esik" || level.id=="dehliz" || level.id=="mihrap"
        || level.id=="rasat" || level.id=="goktasi" || level.id=="yildiztaci" || level.id=="yuzuncuay" || level.id=="billur";
    bool SideArch => level.id=="galeri" || level.id=="sundurma" || level.id=="gecit" || level.id=="koridor" || level.id=="hisar";
    bool Counterweight => level.id=="makara" || level.id=="denge" || level.id=="kefe" || level.id=="askida" || level.id=="kantar"
        || level.id=="kefekemer" || level.id=="salkim" || level.id=="dengekapi" || level.id=="salinim" || level.id=="terazitac"
        || level.id=="rasat" || level.id=="goktasi" || level.id=="yildiztaci" || level.id=="yuzuncuay";
    bool JanusLock => level.id=="percin" || level.id=="otekiyuz" || level.id=="bogum" || level.id=="ciftemuhur" || level.id=="janus"
        || level.id=="ikizpercin" || level.id=="tersyuz" || level.id=="ayna" || level.id=="kilitliayna" || level.id=="kralkapi" || level.id=="aytac";
    bool KnotLock => level.id=="halka" || level.id=="ilmek" || level.id=="zincir" || level.id=="kordugum" || level.id=="sonsuzluk"
        || level.id=="dugumyolu" || level.id=="buka" || level.id=="cengel" || level.id=="halat" || level.id=="burma";
    bool RemovableWedge => level.id=="koz" || level.id=="kama" || level.id=="kule";
    bool DawnFinale => level.id=="safak" || level.id=="dolunay";
    bool StarMaze => Maze || level.id=="pusula" || level.id=="mercan" || level.id=="firtina" || level.id=="saat" || level.id=="safak"
        || level.id=="mercek" || level.id=="cini" || level.id=="terazi" || level.id=="dolunay";
    AudioClip[] bells;
    bool AtBack => Vector3.Dot(lens.transform.forward,Vector3.forward)<-.35f;
    bool turning;
    Quaternion turnTarget;
    float zoom, span, startOffset, flashUntil, messageUntil, animationTime, animationFrom, animationTo, levelStartedAt;
    int animating = -1, exitDirection;
    bool undoAnimating;
    MoonDrive undoTargetState;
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
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        Application.targetFrameRate=Mathf.Clamp((int)Math.Round(Screen.currentResolution.refreshRateRatio.value),60,120);
#else
        Application.targetFrameRate=60;
#endif
        Input.simulateMouseWithTouches=false;
        MoonConfig.Load();
        MoonLoc.EnsureInit();
        MoonHaptics.Prepare();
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
        musicOut=gameObject.AddComponent<AudioSource>();
        musicOut.loop=true;
        musicOut.playOnAwake=false;
        musicOut.volume=0f;
        pick=Resources.Load<AudioClip>("Audio/Select");
        click=Resources.Load<AudioClip>("Audio/Settle");
        contact=Resources.Load<AudioClip>("Audio/Contact");
        chime=Resources.Load<AudioClip>("Audio/Win");
        release=Resources.Load<AudioClip>("Audio/Release");
        undoClip=Resources.Load<AudioClip>("Audio/Undo");
        chestClip=Resources.Load<AudioClip>("Audio/ChestOpen");
        uiTap=Resources.Load<AudioClip>("Audio/UiTap");
        ambientMusic=Resources.Load<AudioClip>("Audio/AmbientMusic");
        muted=PlayerPrefs.GetInt(Save+"mute")==1;
        if(ambientMusic)
        {
            musicOut.clip=ambientMusic;
            if(!muted)musicOut.Play();
        }
        chapters=Array.ConvertAll(locks,l=>JsonUtility.FromJson<TableData>(l.level.text));
        SetupHud();
        SetupCollection();
        MoonTelemetry.StartSession(total, MoonLoc.Code);
        Home();
    }

    string LockTitle(int idx) => idx>=0 && idx<chapters.Length ? MoonLoc.LockTitle(chapters[idx].id, chapters[idx].title) : "";
    string CurrentLockTitle() => level!=null ? MoonLoc.LockTitle(level.id, level.title) : "";
    string SeriesName(int idx) => idx>=0 && idx<series.Length ? MoonLoc.Series(idx, series[idx]) : "";
    string InstrumentName(int idx) => idx>=0 && idx<instruments.Length ? MoonLoc.Instrument(idx, instruments[idx]) : "";
    string SkinName(int idx) => idx>=0 && idx<skinNames.Length ? MoonLoc.Skin(idx, skinNames[idx]) : "";

    void RefreshLocaleStrings()
    {
        if(captions!=null && chapters!=null)
            for(int i=0;i<chapters.Length;i++)
                captions[i]=MoonLoc.T("BÖLÜM  ","LEVEL  ")+numbers[i];
        if(level!=null)
        {
            chapterLabel=MoonLoc.T("BÖLÜM  ","LEVEL  ")+(chapter+1).ToString("00");
            winCaption=chapter==0
                ? MoonLoc.T("İlk anahtar senin.","The first key is yours.")
                : MoonLoc.T(CurrentLockTitle()+" çözüldü.", CurrentLockTitle()+" unlocked.");
            exhibitAction=PlayerPrefs.HasKey(Trail)?MoonLoc.T("Devam et","Continue"):MoonLoc.T("Tekrar oyna","Replay");
        }
        RefreshProgress();
        if(screen==ScreenKind.Play)SetupTutorialForLevel();
    }

    void Play(AudioClip clip, float vol = .48f, float pitch = 1f)
    {
        if(muted || !clip)return;
        audioOut.pitch=pitch;
        audioOut.PlayOneShot(clip, vol);
    }
    void PlayUi() { Play(uiTap ? uiTap : pick, .42f, 1f); MoonHaptics.Selection(); }
    void EnsureMusic()
    {
        if(!musicOut || !ambientMusic)return;
        if(muted){ if(musicOut.isPlaying)musicOut.Pause(); return; }
        if(!musicOut.isPlaying)musicOut.Play();
    }
    void TickMusic()
    {
        if(!musicOut || !ambientMusic)return;
        float target=muted ? 0f : (screen==ScreenKind.Play && Won) ? .14f : modal==ModalKind.AdPlaying ? .06f : .28f;
        musicOut.volume=Mathf.MoveTowards(musicOut.volume, target, Time.unscaledDeltaTime * .45f);
        if(muted && musicOut.isPlaying && musicOut.volume<=.005f)musicOut.Pause();
        else if(!muted && !musicOut.isPlaying && (Input.GetMouseButtonDown(0) || Input.touchCount>0))musicOut.Play();
    }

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
        eclipseGlow=0;
        bool hasBackdrop=backdrops!=null && index<backdrops.Length && backdrops[index]!=null;
        night.SetFloat("_Dawn",Dawn?1:Eclipse?2:(Relic && hasBackdrop)?index+1:0);
        night.SetFloat("_EclipseGlow",0);
        if(Dawn)night.SetTexture("_Bay",bay);
        else if(Eclipse)night.SetTexture("_Bay",eclipseBay);
        else if(Relic && hasBackdrop)
        {
            night.SetTexture("_Bay",backdrops[index]);
            ApplySkyTheme(index);
        }
        foreach(var body in bodies)
        {
            body.gameObject.SetActive(false);
            Destroy(body.GetComponent<MeshFilter>().sharedMesh);
            Destroy(body.sharedMaterial);
            Destroy(body.gameObject);
        }
        bodies.Clear();
        level=chapters[index];
        chapterLabel=MoonLoc.T("BÖLÜM  ","LEVEL  ")+(index+1).ToString("00");
        winCaption=index==0
            ? MoonLoc.T("İlk anahtar senin.","The first key is yours.")
            : MoonLoc.T(CurrentLockTitle()+" çözüldü.", CurrentLockTitle()+" unlocked.");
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
                handle.center=i==2?new Vector3(1,4,-2):Vector3.left*(Orrery?5:(Emanet||PocketLock||Gezgin||ArchLock||SideArch||Counterweight||JanusLock||KnotLock)?4:3);
                handle.size=Vector3.one;
            }
            var body=go.AddComponent<MeshRenderer>();
            var mat=new Material(Dawn?dawn:Eclipse?eclipse:Relic?relic:lacquer);
            var col=StudioArt.Hex(part.color);
            mat.color=col;
            mat.SetFloat("_Kind",i);
            mat.SetFloat("_Lock",index+1);
            if(Relic)ConfigureRelicMaterial(mat,index,i,part,col,mesh.bounds);
            body.sharedMaterial=mat;
            bodies.Add(body);
        }
        BuildMergedVolumes();
        ApplyActiveSkinToMaterials();
        motor=new MoonDrive(Orrery || Emanet?null:level.StartMotion(),level.id);
        if(Echo && bells==null)MakeBells();
        journal.Clear();
        history.Clear();
        selected=index==0?2:(StarMaze || Lift || Auger || Duet)?0:-1;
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
        if(chapter>=15)
        {
            switch(level.id)
            {
                case "kutup":   orientation=Quaternion.Euler(18,-28,0); break;
                case "kemer":   orientation=Quaternion.Euler(17,-24,0); break;
                case "sarkac":  orientation=Quaternion.Euler(17,-25,0); break;
                case "pusula":  orientation=Quaternion.Euler(10,-11,0); break;
                case "kervan":  orientation=Quaternion.Euler(16,-22,0); break;
                case "kiragi":  orientation=Quaternion.Euler(20,-32,0); break;
                case "koz":     orientation=Quaternion.Euler(15,-22,0); break;
                case "mercan":  orientation=Quaternion.Euler(8,-10,0); break;
                case "kubbe":   orientation=Quaternion.Euler(12,-16,0); break;
                case "firtina": orientation=Quaternion.Euler(9,-11,0); break;
                case "buzul":   orientation=Quaternion.Euler(14,-24,0); break;
                case "sarnic":  orientation=Quaternion.Euler(14,-20,0); break;
                case "can":     orientation=Quaternion.Euler(21,-34,0); break;
                case "saat":    orientation=Quaternion.Euler(8,-10,0); break;
                case "safak":   orientation=Quaternion.Euler(11,-15,0); break;
                case "usturlab": orientation=Quaternion.Euler(16,-24,0); break;
                case "mercek":   orientation=Quaternion.Euler(10,-12,0); break;
                case "muhur":    orientation=Quaternion.Euler(19,-30,0); break;
                case "mahzen":   orientation=Quaternion.Euler(14,-24,0); break;
                case "kopru":    orientation=Quaternion.Euler(16,-22,0); break;
                case "cini":     orientation=Quaternion.Euler(8,-10,0); break;
                case "kama":     orientation=Quaternion.Euler(15,-22,0); break;
                case "terazi":   orientation=Quaternion.Euler(9,-12,0); break;
                case "kule":     orientation=Quaternion.Euler(18,-28,0); break;
                case "dolunay":  orientation=Quaternion.Euler(11,-14,0); break;
                case "emanet":
                case "nobet":
                case "iskele":
                case "medcezir":
                case "sedef":    orientation=Quaternion.Euler(10,-12,0); break;
                case "yuva":
                case "civi":
                case "soket":
                case "mengene":
                case "hazne":
                case "gezgin":
                case "kavsak":
                case "kosegen":
                case "labirent":
                case "sancak":   orientation=Quaternion.Euler(11,-14,0); break;
                case "derin":
                case "kademe":
                case "esik":
                case "dehliz":
                case "mihrap":   orientation=Quaternion.Euler(14,-20,0); break;
                case "galeri":
                case "sundurma":
                case "gecit":
                case "koridor":
                case "hisar":    orientation=Quaternion.Euler(13,-22,0); break;
                case "makara":
                case "denge":
                case "kefe":
                case "askida":
                case "kantar":
                case "kefekemer":
                case "salkim":
                case "dengekapi":
                case "salinim":
                case "terazitac": orientation=Quaternion.Euler(10,-12,0); break;
                case "rasat":
                case "goktasi":
                case "yildiztaci":
                case "yuzuncuay": orientation=Quaternion.Euler(14,-20,0); break;
                case "billur": orientation=Quaternion.Euler(15,-22,0); break;
                case "percin":
                case "otekiyuz":
                case "bogum":
                case "ciftemuhur":
                case "janus":
                case "ikizpercin":
                case "tersyuz":
                case "ayna":
                case "kilitliayna":
                case "kralkapi":
                case "aytac":    orientation=Quaternion.Euler(15,-24,0); break;
                case "halka":
                case "ilmek":
                case "zincir":
                case "kordugum":
                case "sonsuzluk":
                case "dugumyolu":
                case "buka":
                case "cengel":
                case "halat":
                case "burma":    orientation=Quaternion.Euler(18,-28,0); break;
                default:         orientation=Quaternion.Euler(14,-20,0); break;
            }
        }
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
        if(chapter>=15)
        {
            switch(level.id)
            {
                case "kutup":   width=11.6f; break;
                case "kemer":   width=13.2f; break;
                case "sarkac":  width=13.2f; break;
                case "pusula":  width=12.2f; break;
                case "kervan":  width=13.2f; break;
                case "kiragi":  width=12.4f; break;
                case "koz":     width=13.2f; break;
                case "mercan":  width=11.8f; break;
                case "kubbe":   width=12.6f; break;
                case "firtina": width=12.2f; break;
                case "buzul":   width=10.6f; break;
                case "sarnic":  width=13.4f; break;
                case "can":     width=13.0f; break;
                case "saat":    width=12.8f; break;
                case "safak":   width=12.6f; break;
                case "usturlab": width=12.0f; break;
                case "mercek":   width=12.2f; break;
                case "muhur":    width=12.6f; break;
                case "mahzen":   width=10.6f; break;
                case "kopru":    width=13.6f; break;
                case "cini":     width=11.8f; break;
                case "kama":     width=13.6f; break;
                case "terazi":   width=13.0f; break;
                case "kule":     width=13.8f; break;
                case "dolunay":  width=14.0f; break;
                case "emanet":
                case "nobet":
                case "iskele":
                case "medcezir":
                case "sedef":    width=13.6f; break;
                case "yuva":     width=13.4f; break;
                case "civi":     width=13.8f; break;
                case "soket":    width=13.4f; break;
                case "mengene":  width=13.8f; break;
                case "hazne":    width=13.8f; break;
                case "gezgin":
                case "kavsak":
                case "kosegen":  width=13.4f; break;
                case "labirent":
                case "sancak":   width=13.8f; break;
                case "derin":
                case "kademe":
                case "esik":
                case "dehliz":
                case "mihrap":   width=14.0f; break;
                case "galeri":
                case "sundurma":
                case "gecit":
                case "koridor":
                case "hisar":    width=14.2f; break;
                case "makara":
                case "denge":
                case "kefe":
                case "askida":
                case "kantar":
                case "kefekemer":
                case "salkim":
                case "dengekapi":
                case "salinim":
                case "terazitac": width=13.8f; break;
                case "rasat":
                case "goktasi":
                case "yildiztaci":
                case "yuzuncuay": width=14.0f; break;
                case "billur": width=13.8f; break;
                case "percin":
                case "otekiyuz":
                case "bogum":
                case "ciftemuhur":
                case "janus":
                case "ikizpercin":
                case "tersyuz":
                case "ayna":
                case "kilitliayna":
                case "kralkapi":
                case "aytac":    width=14.0f; break;
                case "halka":
                case "ilmek":
                case "zincir":
                case "kordugum":
                case "sonsuzluk":
                case "dugumyolu":
                case "buka":
                case "cengel":
                case "halat":
                case "burma":    width=15.4f; break;
                default:
                    if(bodies.Count>0)
                    {
                        var bb=bodies[0].bounds;
                        foreach(var b in bodies)bb.Encapsulate(b.bounds);
                        width=Mathf.Clamp(bb.size.magnitude*1.12f,11.0f,15.2f);
                    }
                    break;
            }
        }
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
        if(chapter>=15)
        {
            switch(level.id)
            {
                case "kutup":   center=new Vector3(0f,0f,0f); break;
                case "kemer":   center=new Vector3(.75f,0f,0f); break;
                case "sarkac":  center=new Vector3(.75f,0f,0f); break;
                case "pusula":  center=new Vector3(.45f,0f,-.35f); break;
                case "kervan":  center=new Vector3(.65f,0f,0f); break;
                case "kiragi":  center=new Vector3(.35f,0f,-.4f); break;
                case "koz":     center=new Vector3(.65f,.35f,-.2f); break;
                case "mercan":  center=new Vector3(0f,0f,-.35f); break;
                case "kubbe":   center=new Vector3(.55f,0f,0f); break;
                case "firtina": center=new Vector3(.45f,0f,-.35f); break;
                case "buzul":   center=new Vector3(-.35f,0f,0f); break;
                case "sarnic":  center=new Vector3(.75f,0f,0f); break;
                case "can":     center=new Vector3(.85f,0f,-.4f); break;
                case "saat":    center=new Vector3(.45f,0f,-.2f); break;
                case "safak":   center=new Vector3(.35f,.35f,-.3f); break;
                case "usturlab": center=new Vector3(.35f,0f,-.2f); break;
                case "mercek":   center=new Vector3(.45f,0f,-.35f); break;
                case "muhur":    center=new Vector3(.45f,.35f,-.5f); break;
                case "mahzen":   center=new Vector3(-.35f,-.25f,0f); break;
                case "kopru":    center=new Vector3(1.1f,0f,-.2f); break;
                case "cini":     center=new Vector3(0f,0f,-.35f); break;
                case "kama":     center=new Vector3(1.1f,.25f,-.25f); break;
                case "terazi":   center=new Vector3(.45f,0f,-.4f); break;
                case "kule":     center=new Vector3(1.1f,.25f,-.55f); break;
                case "dolunay":  center=new Vector3(1.25f,.35f,-.45f); break;
                case "emanet":
                case "nobet":
                case "iskele":
                case "medcezir":
                case "sedef":    center=new Vector3(.2f,0f,-.45f); break;
                case "yuva":     center=new Vector3(.6f,0f,-.4f); break;
                case "civi":     center=new Vector3(.6f,-.1f,-.6f); break;
                case "soket":    center=new Vector3(.6f,0f,-.4f); break;
                case "mengene":  center=new Vector3(.6f,.1f,-.6f); break;
                case "hazne":    center=new Vector3(.6f,0f,-.6f); break;
                case "gezgin":
                case "kavsak":
                case "kosegen":  center=new Vector3(.6f,0f,-.4f); break;
                case "labirent":
                case "sancak":   center=new Vector3(.6f,0f,-.6f); break;
                case "derin":
                case "kademe":
                case "esik":
                case "dehliz":
                case "mihrap":   center=new Vector3(.6f,.1f,-.8f); break;
                case "galeri":
                case "sundurma":
                case "gecit":
                case "koridor":
                case "hisar":    center=new Vector3(.7f,0f,-.8f); break;
                case "makara":
                case "denge":
                case "kefe":
                case "askida":
                case "kantar":
                case "kefekemer":
                case "salkim":
                case "dengekapi":
                case "salinim":
                case "terazitac": center=new Vector3(.6f,.15f,-.6f); break;
                case "rasat":
                case "goktasi":
                case "yildiztaci":
                case "yuzuncuay": center=new Vector3(.6f,.1f,-.8f); break;
                case "billur": center=new Vector3(.6f,.1f,-.8f); break;
                case "percin":
                case "otekiyuz":
                case "bogum":
                case "ciftemuhur":
                case "janus":
                case "ikizpercin":
                case "tersyuz":
                case "ayna":
                case "kilitliayna":
                case "kralkapi":
                case "aytac":    center=new Vector3(.6f,0f,0f); break;
                case "halka":
                case "ilmek":
                case "zincir":
                case "kordugum":
                case "sonsuzluk":
                case "dugumyolu":
                case "buka":
                case "cengel":
                case "halat":
                case "burma":    center=new Vector3(.8f,0f,0f); break;
                default:
                    if(bodies.Count>0)
                    {
                        var bb=bodies[0].bounds;
                        foreach(var b in bodies)bb.Encapsulate(b.bounds);
                        center=bb.center;
                    }
                    break;
            }
        }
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
            if(Emanet)
            {
                if(i==0){bodies[i].transform.SetPositionAndRotation(Vector3.right*motor.Offset(0),Quaternion.identity);continue;}
                if(i==1){bodies[i].transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);continue;}
                if(i==2 || i==3)
                {
                    var pivot=new Vector3(i==2?-1f:2f,0f,-1f);
                    var spin=Quaternion.AngleAxis(90*motor.Offset(i),Vector3.forward);
                    bodies[i].transform.SetPositionAndRotation(pivot-spin*pivot,spin);
                    continue;
                }
                if(i==4)
                {
                    var posA=new Vector3(-1f,0f,-1f)+Quaternion.AngleAxis(90*motor.Offset(2),Vector3.forward)*Vector3.right;
                    var posB=new Vector3(2f,0f,-1f)+Quaternion.AngleAxis(90*motor.Offset(3),Vector3.forward)*Vector3.right;
                    var pearlPos=Vector3.Lerp(posA,posB,motor.Offset(4));
                    bodies[i].transform.SetPositionAndRotation(pearlPos-new Vector3(0f,0f,-1f),Quaternion.identity);
                    continue;
                }
                if(i==motor.EmanetPinPiece)
                {
                    bodies[i].transform.SetPositionAndRotation(Vector3.right*3f*motor.Offset(i),Quaternion.identity);
                    continue;
                }
                if(i==motor.EmanetBridgePiece)
                {
                    bodies[i].transform.SetPositionAndRotation(Vector3.up*2f*motor.Offset(i),Quaternion.identity);
                    continue;
                }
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
        var targetBoxes=Eclipse?eclipseBoxes:Relic?relicBoxes:boxes;
        var targetExtents=Eclipse?eclipseExtents:Relic?relicExtents:extents;
        void Volume(int i,Vector3 p,Vector3 size)
        {
            if(count>=targetBoxes.Length)return;
            var tr=bodies[i].transform;
            Vector3 wp=tr.TransformPoint(p);
            Vector3 ws=tr.rotation==Quaternion.identity?size:new Vector3(
                Mathf.Abs(tr.right.x)*size.x+Mathf.Abs(tr.up.x)*size.y+Mathf.Abs(tr.forward.x)*size.z,
                Mathf.Abs(tr.right.y)*size.x+Mathf.Abs(tr.up.y)*size.y+Mathf.Abs(tr.forward.y)*size.z,
                Mathf.Abs(tr.right.z)*size.x+Mathf.Abs(tr.up.z)*size.y+Mathf.Abs(tr.forward.z)*size.z);
            targetBoxes[count]=new Vector4(wp.x,wp.y,wp.z,i);
            targetExtents[count++]=ws*.5f;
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
        else if(Eclipse)
        {
            // Exact 18-volume decomposition across all 5 moving/fixed pieces of Tutulma.
            Volume(0,new Vector3(-4,0,0),Vector3.one);
            Volume(0,new Vector3(-3,1,0),new Vector3(3,1,1));
            Volume(0,new Vector3(-3,-1,0),new Vector3(3,1,1));
            Volume(0,Vector3.zero,new Vector3(5,1,1));
            Volume(0,new Vector3(2,-1,0),Vector3.one);
            Volume(1,new Vector3(-.5f,-3,0),new Vector3(4,1,3));
            Volume(1,new Vector3(0,-1,1),new Vector3(3,5,1));
            Volume(1,new Vector3(0,1,0),new Vector3(3,1,1));
            Volume(1,new Vector3(0,-2,0),Vector3.one);
            Volume(1,new Vector3(-2,-2,-.5f),new Vector3(1,1,4));
            Volume(1,new Vector3(3,-2,-.5f),new Vector3(1,1,4));
            Volume(1,new Vector3(2,-2,1),Vector3.one);
            Volume(2,new Vector3(1,.5f,-1),new Vector3(1,4,1));
            Volume(2,new Vector3(1,-1,0),Vector3.one);
            Volume(3,new Vector3(-1,.5f,-1),new Vector3(1,4,1));
            Volume(3,new Vector3(-1,-1,0),Vector3.one);
            Volume(4,new Vector3(0,-2,-2),new Vector3(3,1,1));
            Volume(4,new Vector3(-.5f,-2,-1),new Vector3(2,1,1));
        }
        else if(Relic)
        {
            // Exact auto-merged 3D volumes across all cells of every active piece (L03-L15).
            foreach(var v in mergedVolumes)
            {
                if(motor.Removed(v.piece))continue;
                Volume(v.piece,v.center,v.size);
            }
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
            m.SetVectorArray("_LockVolumes",targetBoxes);
            m.SetVectorArray("_LockExtents",targetExtents);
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
        if(history.Count==0 || animating>=0 || modal!=ModalKind.None)return;
        var prev=history.Pop();
        journal.Undo();
        Store();
        selected=chapter==0 && history.Count==0?2:-1;
        hinted=false;
        messageUntil=flashUntil=0;
        // Animate single-piece reverse undo for crisp mechanical juice!
        int movedPiece=-1, movedSlot=0, changedCount=0;
        for(int i=0;i<motor.Count;i++)
        {
            if(motor.Removed(i)!=prev.Removed(i)){changedCount=99;break;}
            for(int l=0;l<motor.AxisCount(i);l++)
            {
                if(Mathf.Abs(motor.Offset(i,l)-prev.Offset(i,l))>.01f)
                {
                    movedPiece=i;movedSlot=l;changedCount++;
                }
            }
        }
        Play(undoClip?undoClip:click);
        MoonHaptics.Selection();
        MoonTelemetry.Simple("undo_used", chapter, level!=null?level.id:"");
        if(changedCount==1 && movedPiece>=0 && !Echo && !Lift)
        {
            slot=movedSlot;
            animationFrom=motor.Offset(movedPiece,movedSlot);
            animationTo=prev.Offset(movedPiece,movedSlot);
            animationTime=Time.unscaledTime;
            animating=movedPiece;
            undoAnimating=true;
            undoTargetState=prev;
            escaping=false;
            return;
        }
        motor=prev;
        Sync();
    }

    void Suggest()
    {
        if(!KeyPath.Next(motor,out hint))return;
        // Never double-charge if the current step is already highlighted!
        if(!hinted && !masterPack)
        {
            if(attemptHintsLeft<=0)
            {
                modal=ModalKind.OutOfHints;
                Play(contact);
                MoonHaptics.Warning();
                MoonTelemetry.Simple("hint_depleted", chapter, level!=null?level.id:"");
                return;
            }
            attemptHintsLeft--;
            SaveEconomy();
        }
        if(RearLock && !AtBack && hint.Piece!=0)
        {
            turning=true;
            turnTarget=Quaternion.Euler(11,165,0);
        }
        selected=hint.Piece;
        hinted=true;
        messageUntil=0;
        Play(pick);
        MoonHaptics.Selection();
        MoonTelemetry.Simple("hint_used", chapter, level!=null?level.id:"", attemptHintsLeft.ToString());
    }

    Vector2 Project(int i,int lane=0)
    {
        var axis=motor.Rotary(i)?Vector3.left:level.pieces[i].AxisVector(lane);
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
        if(held || turning || animating>=0)return;
        if(modal!=ModalKind.None){HandleModalTap(GuiPoint(p));return;}
        if(screen==ScreenKind.Home)
        {
            if(BeginAtlasDrag(p))
            {
                owner=id;press=last=p;held=true;moved=false;
                return;
            }
            BrowseAtlas(GuiPoint(p));
            return;
        }
        if(ActionAt(GuiPoint(p)) || Won)return;
        if(bouncePiece>=0){bouncePiece=-1;Sync();}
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
        int candidate=arrow!=0?selected:touched;
        if(TutorialBlocksPiece(candidate)){held=false;return;}
        if(arrow==0 && selected!=touched)
        {
            selected=touched;
            hinted=false;
            Play(pick);
            MoonHaptics.Pick();
        }
        messageUntil=0;
        slideVector=Project(selected,slot);
        if(motor.Rotary(selected))
        {
            if(arrow!=0)slideVector=Project(selected)*1.75f;
            else
            {
                // A dial follows the tangent at the grab point even when the camera is rolled.
                var dialCenter=Emanet?new Vector3(selected==2?-1f:2f,0f,-1f):new Vector3(1,0,-1.46f);
                var ray=lens.ScreenPointToRay(p);
                var plane=new Plane(Vector3.forward,dialCenter);
                if(plane.Raycast(ray,out float dist))
                {
                    var radial=ray.GetPoint(dist)-dialCenter;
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
        SpawnWorldSparks(new Vector3(hit.X,hit.Y,hit.Z), 4, false);
        Play(contact);
        MoonHaptics.Blocked();
        for(int i=0;i<bodies.Count;i++)
            if((flash & (1u<<i))!=0)
            {
                Status(i==1
                    ? MoonLoc.T("Sabit gövdeye dayandı","Blocked by the lock body")
                    : MoonLoc.T(level.pieces[i].name+" yolu kapatıyor","Path blocked by another piece"));
                break;
            }
    }

    void Drag(int id,Vector2 p)
    {
        if(!held || id!=owner)return;
        if(atlasDragging){UpdateAtlasDrag(p);last=p;return;}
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
                if(motor.Rotary(selected) || motor.Turning(selected,slot))delta=Mathf.Clamp(from+delta,startOffset-1,startOffset+1)-from;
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
        if(atlasDragging)
        {
            bool wasDrag=EndAtlasDrag(last);
            if(!wasDrag && !cancel)BrowseAtlas(GuiPoint(press));
            return;
        }
        if(rotating)
        {
            if(Showcase)return;
            if(!moved && !cancel)
            {
                if(touched>=0)Status(MoonLoc.T("Gövde sabit · Sürükleyerek çevir","Body is fixed · Drag to rotate"));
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
            else {Status(MoonLoc.T("Anahtar tuşu tutuyor","The key is holding this bar"));Play(contact);MoonHaptics.Blocked();return;}
        }
        float now=motor.Offset(selected,slot);
        float delta=moved?now-startOffset:arrow;
        int dir=delta<0?-1:1;
        float target=Mathf.Round(now);
        bool toExit=(selected==0 || (Twins || RemovableWedge || DawnFinale) && selected==2 || Cocoon) && Mathf.Abs(delta)>.39f && motor.CanExit(selected,slot,dir);
        if(toExit)target=motor.ExitTarget(selected,slot,dir);
        else if(!moved)
        {
            var probe=motor.Copy();
            bool notch=motor.Rotary(selected) || motor.Turning(selected,slot) || Lantern && selected>1 || Mosaic && selected>1;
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
        if(escaping){Play(release, .56f);MoonHaptics.Release();}
    }

    void Settled()
    {
        Record(false);
        OnCommittedMove();
        TutorialOnMoveCommitted(selected);
        if(Echo && selected>=2)Play(bells[selected-2], .60f, 1f);
        else
        {
            // Authentic anti-fatigue Foley micro-variation (±4% pitch, ±8% gain — no cheap toy xylophone!)
            float p=UnityEngine.Random.Range(.96f, 1.04f);
            float v=UnityEngine.Random.Range(.48f, .56f);
            Play(click, v, p);
        }
        MoonHaptics.Detent(motor.Rotary(selected) ? .55f : .72f);
        if(selected>=0 && selected<bodies.Count)
        {
            SpawnWorldSparks(bodies[selected].bounds.center, 7, false);
            TriggerSettleBounce(selected, slot, motor.Offset(selected, slot) - startOffset);
        }
        if(motor.CanExit(0,-1))selected=0;
        else if(Emanet && motor.EmanetCanTransferNow())selected=4;
        else if(Lift && selected==0 && motor.Carrying(2))selected=2;
        else if(Lift && selected==0 && motor.Carrying(3))selected=3;
        else if(Lift && selected>1 && motor.Carrying(selected) && (motor.CanSlide(0,1) || motor.CanSlide(0,-1)))selected=0;
        else if(Echo)selected=-1;
        else if((Twins || RemovableWedge || DawnFinale) && motor.CanExit(2,1))selected=2;
        else if(Shuttle && selected==0 && motor.Offset(0)<0)
        {
            selected=-1;
            Status(MoonLoc.T("Bir diş açıldı, diğeri kapandı","One tooth opened, the other closed"));
        }
        else if(selected==0 && chapter==1)
        {
            selected=-1;
            if(motor.Offset(0)==-2)Status(MoonLoc.T("Anahtar mavi sürgüye dayandı","Key stopped at the blue slider"));
        }
    }

    void Animate()
    {
        int i=animating;
        float dur=undoAnimating?.14f:escaping?.48f:.16f;
        float t=Mathf.Clamp01((Time.unscaledTime-animationTime)/dur);
        float value=Mathf.SmoothStep(animationFrom,animationTo,t);
        if(undoAnimating)
        {
            motor.Slide(i,slot,value-motor.Offset(i,slot),out _);
            if(t>=1)
            {
                motor=undoTargetState;
                undoTargetState=null;
                undoAnimating=false;
                animating=-1;
            }
            Sync();
            return;
        }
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
                    OnCommittedMove();
                    selected=-1;
                    escaping=false;
                    Play(click);
                    MoonHaptics.Release();
                    Status((Cocoon || RemovableWedge || DawnFinale)
                        ? MoonLoc.T(level.pieces[i].name+" çıktı","Piece released")
                        : MoonLoc.T("Gümüş anahtar çıktı","Silver key released"));
                    Sync();
                    return;
                }
                wonAt=Time.unscaledTime;
                flashUntil=0;
                TutorialOnMoveCommitted(0);
                SpawnGuiSparks(new Vector2(mid, (top + bottom) * 0.5f), 18, true);
                Play(chime, .78f);
                MoonHaptics.Success();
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
        TickLives();
        TickAdPlayback();
        TickMusic();
        if(!held && animating<0)
            extension=Mathf.MoveTowards(extension,KeyExtension(),Time.unscaledDeltaTime*11);
        if(turning)
        {
            orientation=Quaternion.RotateTowards(orientation,turnTarget,Time.unscaledDeltaTime*285);
            turning=Quaternion.Angle(orientation,turnTarget)>.05f;
        }
        if(screen==ScreenKind.Home)TickAtlas();
        else if(Showcase)
        {
            ShowpieceCamera();
            TickExhibitReplay();
        }
        else if(screen==ScreenKind.Play)FrameCamera();
        if(animating>=0)Animate();
        else ApplySettleBounce();
        if(screen==ScreenKind.Play && Won)PresentKey();
        if(Input.touchCount>0)ReadTouches();
        else
        {
            touches.Update(0,0,0);
            var mouse=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0))Begin(-1,mouse);
            if(Input.GetMouseButton(0))Drag(-1,mouse);
            if(Input.GetMouseButtonUp(0)){Drag(-1,mouse);End(-1);}
            if(screen==ScreenKind.Home && Mathf.Abs(Input.mouseScrollDelta.y)>.01f)AtlasScrollWheel(Input.mouseScrollDelta.y);
            else if(!held && (screen==ScreenKind.Play || screen==ScreenKind.Exhibit) && !Won && !turning)zoom=Mathf.Clamp(zoom*Mathf.Exp(.1f*Input.mouseScrollDelta.y),.74f,1.45f);
        }
        if(Eclipse || Relic)
        {
            float targetGlow=Won?1f:Mathf.Clamp01(-motor.Offset(0)/5f)*.22f;
            eclipseGlow=Mathf.MoveTowards(eclipseGlow,targetGlow,Time.unscaledDeltaTime*(Won?1.35f:2.5f));
            night.SetFloat("_EclipseGlow",eclipseGlow);
        }
        for(int i=0;i<bodies.Count;i++)
        {
            var mat=bodies[i].sharedMaterial;
            float light=selected<0?0:i==selected?1:-.5f;
            mat.SetFloat("_Light",Mathf.MoveTowards(mat.GetFloat("_Light"),light,Time.deltaTime*7));
            mat.SetFloat("_Flash",(flash&(1u<<i))==0?0:Mathf.Clamp01((flashUntil-Time.unscaledTime)*3));
            if(Eclipse)mat.SetFloat("_EclipseGlow",eclipseGlow);
            else if(Relic)mat.SetFloat("_UnlockGlow",eclipseGlow);
        }
    }

    void OnApplicationFocus(bool focus)
    {
        if(!focus){End(owner,true);touches.Cancel();PlayerPrefs.Save();}
    }

    // Per-level world lighting harmony, optical material assignment & auto-merged 3D shadow volumes (L03-L15).
    void ApplySkyTheme(int index)
    {
        // (fxFamily: 0=celestial halo, 1=water/ripple, 2=lanterns/fireflies, 3=aurora; focalX, focalY, 0)
        Vector4 fx=new Vector4(0,.34f,.72f,0);
        Color tint=new Color(1,.78f,.38f,1);
        switch(index)
        {
            case 2: fx=new Vector4(0,.29f,.71f,0); tint=new Color(.76f,.84f,1f,1); break;     // shadow: silver moon
            case 3: fx=new Vector4(1,.27f,.72f,0); tint=new Color(.24f,.96f,.94f,1); break;   // tide: bioluminescent surf
            case 4: fx=new Vector4(0,.25f,.76f,0); tint=new Color(1f,.84f,.45f,1); break;     // maze: desert star
            case 5: fx=new Vector4(2,.50f,.64f,0); tint=new Color(1f,.72f,.34f,1); break;     // lantern: sky lanterns
            case 6: fx=new Vector4(2,.27f,.71f,0); tint=new Color(1f,.68f,.35f,1); break;     // return: autumn citadel
            case 7: fx=new Vector4(0,.77f,.72f,0); tint=new Color(.96f,.86f,.68f,1); break;   // twins: gold & silver
            case 8: fx=new Vector4(2,.21f,.70f,0); tint=new Color(1f,.78f,.36f,1); break;     // mosaic: courtyard lanterns
            case 9: fx=new Vector4(0,.25f,.69f,0); tint=new Color(.92f,.80f,.52f,1); break;   // orbit: ringed planet
            case 10: fx=new Vector4(1,.32f,.72f,0); tint=new Color(.68f,.58f,1f,1); break;    // echo: crystal cavern
            case 11: fx=new Vector4(0,.29f,.72f,0); tint=new Color(.94f,.88f,.66f,1); break;  // lift: cloud viaduct
            case 12: fx=new Vector4(2,.27f,.71f,0); tint=new Color(.82f,.96f,.52f,1); break;  // cocoon: firefly conservatory
            case 13: fx=new Vector4(1,.86f,.69f,0); tint=new Color(.42f,.90f,.92f,1); break;  // auger: spiral lighthouse
            case 14: fx=new Vector4(3,.52f,.72f,0); tint=new Color(.34f,.96f,.78f,1); break;  // duet: twin aurora finale
            case 15: fx=new Vector4(0,.16f,.82f,0); tint=new Color(.68f,.88f,1f,1); break;    // kutup: arctic North Star
            case 16: fx=new Vector4(1,.50f,.72f,0); tint=new Color(.32f,.92f,.76f,1); break;  // kemer: aqueduct emerald water
            case 17: fx=new Vector4(2,.22f,.74f,0); tint=new Color(1f,.80f,.42f,1); break;    // sarkac: clocktower dusk sparks
            case 18: fx=new Vector4(0,.18f,.82f,0); tint=new Color(.96f,.84f,.48f,1); break;  // pusula: cloud terrace crescent
            case 19: fx=new Vector4(2,.68f,.70f,0); tint=new Color(1f,.76f,.36f,1); break;    // kervan: caravanserai lanterns
            case 20: fx=new Vector4(0,.78f,.80f,0); tint=new Color(.62f,.94f,.98f,1); break;  // kiragi: frost lunar halo
            case 21: fx=new Vector4(2,.28f,.72f,0); tint=new Color(1f,.48f,.22f,1); break;    // koz: volcanic basalt embers
            case 22: fx=new Vector4(1,.50f,.84f,0); tint=new Color(.24f,.96f,.94f,1); break;  // mercan: sunken reef shafts
            case 23: fx=new Vector4(1,.30f,.72f,0); tint=new Color(1f,.80f,.38f,1); break;    // kubbe: Bosphorus golden water
            case 24: fx=new Vector4(0,.22f,.78f,0); tint=new Color(.74f,.72f,1f,1); break;    // firtina: tempest violet flash
            case 25: fx=new Vector4(3,.50f,.72f,0); tint=new Color(.56f,.90f,1f,1); break;    // buzul: polar cathedral aurora
            case 26: fx=new Vector4(1,.50f,.74f,0); tint=new Color(1f,.72f,.32f,1); break;    // sarnic: basilica candlelight
            case 27: fx=new Vector4(0,.54f,.70f,0); tint=new Color(1f,.74f,.62f,1); break;    // can: mountain pre-dawn mist
            case 28: fx=new Vector4(0,.50f,.71f,0); tint=new Color(1f,.76f,.38f,1); break;    // saat: desert sundial twilight
            case 29: fx=new Vector4(0,.34f,.70f,0); tint=new Color(1f,.82f,.52f,1); break;    // safak: grand Aegean sunrise!
            case 30: fx=new Vector4(1,.72f,.72f,0); tint=new Color(1f,.82f,.46f,1); break;    // usturlab: midnight brass bay
            case 31: fx=new Vector4(0,.50f,.72f,0); tint=new Color(.46f,.86f,1f,1); break;    // mercek: sapphire glass dome
            case 32: fx=new Vector4(2,.14f,.58f,0); tint=new Color(1f,.54f,.34f,1); break;    // muhur: velvet archive sconces
            case 33: fx=new Vector4(0,.80f,.80f,0); tint=new Color(.76f,.86f,1f,1); break;    // mahzen: silver canyon moon
            case 34: fx=new Vector4(1,.50f,.72f,0); tint=new Color(.34f,.92f,.78f,1); break;  // kopru: emerald strait lanterns
            case 35: fx=new Vector4(1,.50f,.74f,0); tint=new Color(.30f,.88f,.96f,1); break;  // cini: Iznik reflection pool
            case 36: fx=new Vector4(2,.50f,.68f,0); tint=new Color(1f,.48f,.24f,1); break;    // kama: volcanic forge embers
            case 37: fx=new Vector4(0,.66f,.74f,0); tint=new Color(1f,.78f,.44f,1); break;    // terazi: desert twilight balance
            case 38: fx=new Vector4(2,.50f,.70f,0); tint=new Color(.56f,.88f,1f,1); break;    // kule: cloud-sea spire lanterns
            case 39: fx=new Vector4(0,.74f,.74f,0); tint=new Color(.88f,.94f,1f,1); break;    // dolunay: grand silver full moon!
            case 40: fx=new Vector4(1,.74f,.77f,0); tint=new Color(.74f,.96f,.98f,1); break;  // emanet: pearlescent Aegean cove!
            case 100: fx=new Vector4(1,.25f,.68f,0); tint=new Color(.68f,.90f,1f,1); break;   // billur: crystal observatory pool!
            default:
                // 200-level scalable biome FX cycle
                int b = index % 4;
                fx = new Vector4(b, .28f + (index % 5) * .11f, .72f, 0);
                Color[] palette = {
                    new Color(.74f,.96f,.98f,1), new Color(.34f,.94f,.88f,1),
                    new Color(1f,.80f,.44f,1), new Color(.78f,.84f,1f,1),
                    new Color(.96f,.74f,.54f,1), new Color(.46f,.88f,1f,1)
                };
                tint = palette[index % palette.Length];
                break;
        }
        night.SetVector("_ThemeFX",fx);
        night.SetColor("_ThemeTint",tint);
    }

    static void ThemeLights(int index, out Color keyLight, out Color rimLight)
    {
        keyLight=new Color(1.22f,.98f,.76f,1);
        rimLight=new Color(.14f,.34f,.68f,1);
        switch(index)
        {
            case 2: keyLight=new Color(1.06f,1.08f,1.24f,1); rimLight=new Color(.30f,.24f,.66f,1); break; // shadow: silver-violet
            case 3: keyLight=new Color(1.14f,1.02f,.88f,1); rimLight=new Color(.08f,.56f,.66f,1); break;  // tide: turquoise rim
            case 4: keyLight=new Color(1.28f,.98f,.68f,1); rimLight=new Color(.12f,.42f,.64f,1); break;   // maze: golden starlight
            case 5: keyLight=new Color(1.30f,.94f,.66f,1); rimLight=new Color(.38f,.22f,.58f,1); break;   // lantern: warm amber dusk
            case 6: keyLight=new Color(1.26f,.92f,.66f,1); rimLight=new Color(.18f,.30f,.58f,1); break;   // return: autumn copper
            case 7: keyLight=new Color(1.24f,1.00f,.74f,1); rimLight=new Color(.24f,.46f,.82f,1); break;  // twins: gold vs silver
            case 8: keyLight=new Color(1.24f,.98f,.72f,1); rimLight=new Color(.12f,.36f,.78f,1); break;   // mosaic: royal sapphire
            case 9: keyLight=new Color(1.22f,.98f,.74f,1); rimLight=new Color(.20f,.38f,.78f,1); break;   // orbit: cosmic indigo
            case 10: keyLight=new Color(1.12f,1.00f,1.18f,1); rimLight=new Color(.24f,.54f,.76f,1); break;// echo: amethyst-cyan
            case 11: keyLight=new Color(1.18f,1.04f,.86f,1); rimLight=new Color(.22f,.42f,.74f,1); break; // lift: high-altitude moon
            case 12: keyLight=new Color(1.22f,1.04f,.76f,1); rimLight=new Color(.12f,.52f,.52f,1); break; // cocoon: firefly emerald
            case 13: keyLight=new Color(1.24f,1.02f,.74f,1); rimLight=new Color(.08f,.46f,.62f,1); break; // auger: beacon & sea teal
            case 14: keyLight=new Color(1.18f,1.06f,.86f,1); rimLight=new Color(.14f,.64f,.58f,1); break; // duet: aurora emerald-gold
            case 15: keyLight=new Color(1.08f,1.10f,1.24f,1); rimLight=new Color(.16f,.52f,.86f,1); break;// kutup: polar cobalt-silver
            case 16: keyLight=new Color(1.24f,1.00f,.74f,1); rimLight=new Color(.12f,.56f,.58f,1); break; // kemer: emerald aqueduct
            case 17: keyLight=new Color(1.26f,.96f,.70f,1); rimLight=new Color(.32f,.24f,.68f,1); break;  // sarkac: plum clocktower gold
            case 18: keyLight=new Color(1.24f,1.02f,.76f,1); rimLight=new Color(.18f,.44f,.86f,1); break; // pusula: royal cloud navy
            case 19: keyLight=new Color(1.30f,.96f,.66f,1); rimLight=new Color(.36f,.24f,.68f,1); break;  // kervan: desert amber-violet
            case 20: keyLight=new Color(1.08f,1.12f,1.22f,1); rimLight=new Color(.24f,.68f,.78f,1); break;// kiragi: crystalline frost mint
            case 21: keyLight=new Color(1.32f,.84f,.58f,1); rimLight=new Color(.56f,.20f,.18f,1); break;  // koz: obsidian volcanic ember
            case 22: keyLight=new Color(1.12f,1.10f,.98f,1); rimLight=new Color(.10f,.66f,.74f,1); break; // mercan: deep turquoise reef
            case 23: keyLight=new Color(1.28f,1.00f,.70f,1); rimLight=new Color(.16f,.40f,.84f,1); break; // kubbe: sapphire & dome gold
            case 24: keyLight=new Color(1.10f,1.06f,1.26f,1); rimLight=new Color(.36f,.36f,.78f,1); break;// firtina: tempest electric-violet
            case 25: keyLight=new Color(1.14f,1.08f,1.20f,1); rimLight=new Color(.28f,.62f,.82f,1); break;// buzul: glacier polar-rose
            case 26: keyLight=new Color(1.32f,.94f,.62f,1); rimLight=new Color(.42f,.28f,.24f,1); break;  // sarnic: warm marble candlelight
            case 27: keyLight=new Color(1.26f,.98f,.84f,1); rimLight=new Color(.44f,.30f,.62f,1); break;  // can: mountain lavender-peach
            case 28: keyLight=new Color(1.30f,.96f,.68f,1); rimLight=new Color(.42f,.26f,.52f,1); break;  // saat: desert apricot-plum
            case 29: keyLight=new Color(1.34f,1.02f,.74f,1); rimLight=new Color(.58f,.38f,.54f,1); break; // safak: grand rose-gold dawn
            case 30: keyLight=new Color(1.26f,1.02f,.76f,1); rimLight=new Color(.16f,.40f,.78f,1); break; // usturlab: antique brass navy
            case 31: keyLight=new Color(1.10f,1.10f,1.24f,1); rimLight=new Color(.14f,.58f,.88f,1); break;// mercek: observatory sapphire
            case 32: keyLight=new Color(1.28f,.92f,.68f,1); rimLight=new Color(.46f,.22f,.48f,1); break;  // muhur: crimson-bronze dusk
            case 33: keyLight=new Color(1.08f,1.12f,1.24f,1); rimLight=new Color(.24f,.40f,.72f,1); break;// mahzen: silver moonstone
            case 34: keyLight=new Color(1.22f,1.04f,.78f,1); rimLight=new Color(.10f,.58f,.58f,1); break; // kopru: emerald strait mist
            case 35: keyLight=new Color(1.16f,1.08f,.94f,1); rimLight=new Color(.10f,.62f,.78f,1); break; // cini: Iznik cobalt-turquoise
            case 36: keyLight=new Color(1.32f,.86f,.60f,1); rimLight=new Color(.54f,.20f,.20f,1); break;  // kama: basalt forge copper
            case 37: keyLight=new Color(1.30f,.98f,.70f,1); rimLight=new Color(.40f,.26f,.56f,1); break;  // terazi: amber desert dusk
            case 38: keyLight=new Color(1.14f,1.06f,1.22f,1); rimLight=new Color(.24f,.56f,.82f,1); break;// kule: amethyst-cyan spire
            case 39: keyLight=new Color(1.18f,1.16f,1.28f,1); rimLight=new Color(.24f,.52f,.92f,1); break;// dolunay: grand silver full moon
            case 40: keyLight=new Color(1.16f,1.14f,1.24f,1); rimLight=new Color(.18f,.66f,.78f,1); break;// emanet: iridescent pearl & sea
            case 100: keyLight=new Color(1.26f,1.08f,.84f,1); rimLight=new Color(.24f,.64f,1.02f,1); break;// billur: warm crystal lantern + sapphire moonlight rim!
            default:
                Color[] keys = {
                    new Color(1.16f,1.14f,1.24f,1), new Color(1.24f,1.02f,.78f,1),
                    new Color(1.14f,1.08f,1.24f,1), new Color(1.26f,.98f,.74f,1)
                };
                Color[] rims = {
                    new Color(.16f,.64f,.78f,1), new Color(.14f,.54f,.64f,1),
                    new Color(.26f,.46f,.88f,1), new Color(.34f,.28f,.64f,1)
                };
                keyLight = keys[index % keys.Length];
                rimLight = rims[index % rims.Length];
                break;
        }
    }

    static float ClassifyMaterial(int index, int pieceIdx, Color col)
    {
        if(pieceIdx==0)return 0f; // Brushed antique brass key
        if(pieceIdx==1)return 1f; // Matte-satin hammered astronomical housing
        if((index==7 || index==29 || index==36 || index==38 || index==39) && pieceIdx==2)return 7f; // Silver keys, wedges, caps & lunar seals!
        Color.RGBToHSV(col,out float h,out float s,out float v);
        if(s<.25f && v>.75f)return 7f;            // Silver/platinum
        if(h<.028f || h>.84f)return 2f;           // Ruby / crimson / rose-coral lacquer
        if(h<.14f)return 6f;                      // Warm amber-topaz / burnt copper (Turuncu!)
        if(h<.49f)return 4f;                      // Imperial emerald-jade / peridot
        if(h<.69f)return 3f;                      // Celestial lapis-sapphire with gold flecks
        return 5f;                                // Luminous imperial amethyst
    }

    void ConfigureRelicMaterial(Material mat, int index, int pieceIdx, PuzzlePart part, Color col, Bounds bounds)
    {
        mat.SetFloat("_Mat",ClassifyMaterial(index,pieceIdx,col));
        mat.SetVector("_BoxCenter",new Vector4(bounds.center.x,bounds.center.y,bounds.center.z,0));
        mat.SetVector("_BoxHalf",new Vector4(bounds.extents.x,bounds.extents.y,bounds.extents.z,0));
        var ax=part.axis.Vector;
        bool multi=part.AxisVector(1).sqrMagnitude>.5f || motor!=null && motor.Rotary(pieceIdx);
        mat.SetVector("_MoveAxis",new Vector4(Mathf.Abs(ax.x),Mathf.Abs(ax.y),Mathf.Abs(ax.z),multi?1f:0f));
        ThemeLights(index,out var kl,out var rl);
        mat.SetColor("_TintKey",kl);
        mat.SetColor("_TintRim",rl);
    }

    void BuildMergedVolumes()
    {
        mergedVolumes.Clear();
        if(!Relic)return;
        for(int i=0;i<level.pieces.Length;i++)
        {
            var cells=level.pieces[i].cells;
            if(cells==null || cells.Length==0)continue;
            var set=new HashSet<Vector3Int>();
            foreach(var c in cells)set.Add(new Vector3Int(c.x,c.y,c.z));
            while(set.Count>0 && mergedVolumes.Count<32)
            {
                Vector3Int min=default;
                bool first=true;
                foreach(var c in set)
                {
                    if(first || c.x<min.x || (c.x==min.x && (c.y<min.y || (c.y==min.y && c.z<min.z))))
                    { min=c; first=false; }
                }
                int x1=min.x;
                while(set.Contains(new Vector3Int(x1+1,min.y,min.z)))x1++;
                int y1=min.y;
                while(true)
                {
                    bool ok=true;
                    for(int x=min.x;x<=x1;x++)if(!set.Contains(new Vector3Int(x,y1+1,min.z))){ok=false;break;}
                    if(!ok)break;
                    y1++;
                }
                int z1=min.z;
                while(true)
                {
                    bool ok=true;
                    for(int x=min.x;x<=x1 && ok;x++)
                        for(int y=min.y;y<=y1;y++)
                            if(!set.Contains(new Vector3Int(x,y,z1+1))){ok=false;break;}
                    if(!ok)break;
                    z1++;
                }
                for(int x=min.x;x<=x1;x++)
                    for(int y=min.y;y<=y1;y++)
                        for(int z=min.z;z<=z1;z++)
                            set.Remove(new Vector3Int(x,y,z));
                mergedVolumes.Add(new MergedVolume {
                    piece=i,
                    center=new Vector3((min.x+x1)*.5f,(min.y+y1)*.5f,(min.z+z1)*.5f),
                    size=new Vector3(x1-min.x+1,y1-min.y+1,z1-min.z+1)
                });
            }
        }
    }
}
