using UnityEngine;

public class StudioView : MonoBehaviour
{
    Camera lens;
    Transform[] pieces = new Transform[0];
    MeshFilter[] meshFilters = new MeshFilter[0];
    MeshRenderer[] renderers = new MeshRenderer[0];
    Color[] colors = new Color[0];
    float[] releaseFlash = new float[0];
    Vector3[] centers = new Vector3[0];
    PuzzlePart[] parts;
    TableData level;
    Quaternion orientation=Quaternion.identity;
    Vector3 pivot;
    Bounds puzzleBounds;
    float radius=1f, zoom=1f;
    Rect viewport;
    int highlighted=-1;
    uint contact;
    Vector2 trackballCenter;

    public float ZoomFactor => zoom;
    public Vector3 Pivot => pivot;

    public Camera Lens => lens;

    public void Create()
    {
        var camGo = new GameObject("StudioCamera");
        camGo.layer = 8;
        camGo.transform.SetParent(transform, false);
        lens = camGo.AddComponent<Camera>();
        lens.orthographic = true;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.tag = "MainCamera";
        StudioArt.Build(lens);

    }

    public void LoadPieces(TableData level0)
    {
        Highlight(-1);
        for(int i=0;i<pieces.Length;i++)
        {
            pieces[i].gameObject.SetActive(false);
            Destroy(meshFilters[i].sharedMesh);
            Destroy(renderers[i].sharedMaterial);
            Destroy(pieces[i].gameObject);
        }
        level = level0;
        parts = level.pieces;
        int count = parts != null ? parts.Length : 0;
        pieces = new Transform[count];
        meshFilters = new MeshFilter[count];
        renderers = new MeshRenderer[count];
        colors = new Color[count];
        releaseFlash = new float[count];
        centers = new Vector3[count];
        highlighted=-1;
        contact=0;
        for (int i = 0; i < count; i++)
        {
            var text = Resources.Load<TextAsset>("Demo/" + level.id + "/Piece" + i);
            var mesh = JsonUtility.FromJson<SolidData>(text.text).MakeMesh(parts[i].name);
            var go = new GameObject(parts[i].name);
            go.layer = 8;
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            colors[i]=ColorUtility.TryParseHtmlString("#"+parts[i].color,out Color color)?color:StudioArt.ColorOf(i);
            var material=parts[i].anchor ? StudioArt.Anchor(colors[i]) : StudioArt.Enamel(i);
            material.color=colors[i];
            if(i==0)puzzleBounds=mesh.bounds;
            else puzzleBounds.Encapsulate(mesh.bounds);
            mr.sharedMaterial=material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            pieces[i] = go.transform;
            meshFilters[i] = mf;
            renderers[i] = mr;
            releaseFlash[i] = 0f;
            centers[i] = mesh.bounds.center;

        }
        ResetView();
    }

    public Color PieceColor(int i) => colors[i];

    public Transform Piece(int i) => pieces[i];
    public Bounds PieceBounds(int i) => renderers[i].bounds;

    public Vector3 PieceCenter(int i) => i >= 0 && i < centers.Length ? centers[i] : Vector3.zero;

    public void SetPieceVisual(int i, float scale, float flash, bool castShadows = true)
    {
        if (i < 0 || i >= pieces.Length || pieces[i] == null) return;
        pieces[i].localScale = Vector3.one * Mathf.Max(0.001f, scale);
        renderers[i].shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        releaseFlash[i] = Mathf.Clamp01(flash);
        UpdateEmission(i);
    }

    public void ResetView()
    {
        orientation=Quaternion.Euler(level.pitch,level.yaw,0f);
        pivot=puzzleBounds.center;
        radius=Mathf.Max(1f,puzzleBounds.extents.magnitude);
        zoom=1f;
        ApplyCamera();
    }

    public void FrameSolution()
    {
        pivot=Vector3.zero;
        radius=3.4f;
        ApplyCamera();
    }

    public void Orbit(Vector2 from,Vector2 to)
    {
        if (from==to) return;
        Vector3 first=Trackball(from), last=Trackball(to);
        orientation=(orientation*Quaternion.FromToRotation(last,first)).normalized;
        ApplyCamera();
    }

    public void AutoRotate(float degrees)
    {
        orientation = (Quaternion.AngleAxis(degrees, Vector3.up) * orientation).normalized;
        ApplyCamera();
    }

    Vector3 Trackball(Vector2 point)
    {
        float size=Mathf.Max(1f,Mathf.Min(viewport.width,viewport.height)*.46f);
        Vector2 plane=(point-trackballCenter)/size;
        float distance=plane.sqrMagnitude;
        // The hyperbolic rim keeps drags outside the sphere smooth.
        float depth=distance<.5f ? Mathf.Sqrt(1f-distance) : .5f/Mathf.Sqrt(distance);
        return new Vector3(plane.x,plane.y,-depth).normalized;
    }

    public void Zoom(float ratio)
    {
        if(ratio<=0f || float.IsNaN(ratio) || float.IsInfinity(ratio))return;
        zoom=Mathf.Clamp(zoom*ratio,.72f,2.1f);
        ApplyCamera();
    }

    public int Pick(Vector2 screenPoint)
    {
        if (lens == null || parts == null) return -1;
        var ray = lens.ScreenPointToRay(screenPoint);
        if (Physics.Raycast(ray, out var hit, 1000f, 1 << 8, QueryTriggerInteraction.Ignore))
        {
            for (int i = 0; i < parts.Length; i++)
                if (hit.transform == pieces[i]) return i;
        }
        return -1;
    }

    public Vector2 AxisPixels(int i, int axisSlot = 0)
    {
        if (lens == null || i < 0 || i >= pieces.Length || pieces[i] == null || parts == null || i >= parts.Length)
            return Vector2.zero;
        var p = pieces[i].position;
        var a = parts[i].AxisVector(axisSlot);
        var a2 = lens.WorldToScreenPoint(p + a);
        var a1 = lens.WorldToScreenPoint(p);
        return new Vector2(a2.x - a1.x, a2.y - a1.y);
    }

    public GuideMath.SlideAxis GuideAxis(int piece, int axisSlot = 0)
    {
        Vector2 projected=AxisPixels(piece, axisSlot);
        float facing=Vector3.Dot(parts[piece].AxisVector(axisSlot),lens.transform.forward);
        return GuideMath.Axis(projected.x,projected.y,facing,Mathf.Min(Screen.width,Screen.height));
    }

    public Vector2 SlideAxisPixels(int piece, int axisSlot = 0)
    {
        var axis=GuideAxis(piece, axisSlot);
        return new Vector2(axis.X,axis.Y);
    }

    public void Place(int i, Vector3 offset, bool removed)
    {
        if (i < 0 || i >= pieces.Length || pieces[i] == null) return;
        pieces[i].position = offset;
        pieces[i].gameObject.SetActive(!removed);
        if (removed)
        {
            releaseFlash[i] = 0f;
            renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        Physics.SyncTransforms();
    }

    public void Highlight(int piece)
    {
        if(piece==highlighted) return;
        highlighted=piece;
        for(int i=0;i<renderers.Length;i++) UpdateEmission(i);
    }

    public void ShowContact(uint blockedBy)
    {
        uint changed=contact^blockedBy;
        contact=blockedBy;
        for(int i=0;i<renderers.Length;i++)
            if((changed & (1u<<i))!=0)UpdateEmission(i);
    }

    void UpdateEmission(int i)
    {
        Color color=Color.black;
        if(i==highlighted)color=colors[i]*.18f;
        if((contact & (1u<<i))!=0)color+=StudioArt.Hex("83DBD5")*.45f;
        color += StudioArt.Hex("FFF6E5") * (releaseFlash[i] * 0.42f);
        var material=renderers[i].sharedMaterial;
        material.SetColor("_EmissionColor",color);
        float dim = parts != null && i < parts.Length && parts[i].anchor ? .10f : .25f;
        material.color=highlighted>=0 && i!=highlighted?Color.Lerp(colors[i],Color.black,dim):colors[i];
    }

    void ApplyCamera()
    {
        if(lens==null)return;
        viewport=Screen.safeArea;
        float width=Mathf.Max(1f,Screen.width),height=Mathf.Max(1f,Screen.height);
        float aspect=width/height;
        float usableWidth=Mathf.Max(.1f,viewport.width/width*.91f);
        float usableHeight=Mathf.Max(.1f,viewport.height/height*.61f);
        lens.orthographicSize=Mathf.Max(radius/(aspect*usableWidth),radius/usableHeight)/zoom;
        trackballCenter=new Vector2(viewport.center.x,viewport.yMin+viewport.height*.47f);
        float units=2f*lens.orthographicSize/height;
        Vector2 shift=(trackballCenter-new Vector2(width,height)*.5f)*units;
        lens.transform.SetPositionAndRotation(pivot-orientation*new Vector3(shift.x,shift.y,22),orientation);
        lens.nearClipPlane=.1f;
        lens.farClipPlane=65f;
    }

    void LateUpdate()
    {
        if(viewport!=Screen.safeArea)ApplyCamera();
    }
}
