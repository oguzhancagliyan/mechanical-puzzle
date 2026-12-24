using System;
using System.Collections.Generic;
using UnityEngine;

// Architectural museum studio renderer for Geçme — Final Concept Experiment.
// - 28-deg telephoto perspective camera with controlled zero-roll 360-deg orbit & zoom
// - 3-point museum lighting (warm key with soft shadows + cool gallery rim + soft under-bounce)
// - Radial studio cyclorama backdrop + circular exhibition plinth (auto-hides when orbiting underneath)
// - 2-submesh hard-surface loader (primary material + contrasting machined hardware accents)
// - Tactile selection sheen, subtle hairline axis guide, fixed-housing micro-shudder, cinematic exit & reassembly
public class ConceptStudio : MonoBehaviour
{
    [Serializable]
    class PieceMeshDto
    {
        public float[] positions;
        public float[] normals;
        public float[] uvs;
        public int[] indices;
        public int[] accentIndices;
    }

    public Camera Cam { get; private set; }
    public Vector3 Center { get; private set; }
    public float Radius { get; private set; }

    const float FieldOfView = 28f;
    const float DefaultYaw = 34f;
    const float DefaultPitch = 25f;
    const float MinPitch = -74f;
    const float MaxPitch = 74f;

    float yaw = DefaultYaw, pitch = DefaultPitch;
    float targetYaw = DefaultYaw, targetPitch = DefaultPitch;
    float velYaw, velPitch;
    float zoom = 1.0f, targetZoom = 1.0f;
    float baseDist = 11f;
    bool victoryTurntable;

    Transform artifactRoot;
    GameObject[] pieceObjs;
    Renderer[] pieceRenderers;
    Material[][] pieceMats;
    Vector3[] pieceBasePos;
    Vector3[] pieceCurrentPos;
    Vector3[] pieceVisualOffset;
    float[] pieceAlpha;
    bool[] pieceExiting;
    Vector3[] pieceExitStart;
    Vector3[] pieceExitEnd;
    float[] pieceExitT;

    // Fixed housing micro-shudder
    int shudderPiece = -1;
    float shudderTime;
    Vector3 shudderDir;

    // Selection & subtle architectural guide rail
    int selectedPiece = -1;
    int hintPiece = -1;
    int hintSlot = 0;
    int hintDir = 1;
    float hintPulse;

    GameObject guideRoot;
    readonly List<GameObject> guideParts = new List<GameObject>();
    Material guideMat;

    Light keyLight, rimLight, bounceLight;
    Camera bgCam;
    GameObject backdropQuad;
    Renderer backdropRen;
    GameObject plinthObj;
    Renderer plinthRen;
    float plinthBaseY;

    const int BackdropLayer = 31;
    ConceptMaterials.Theme currentTheme;

    void Awake()
    {
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 56f;
        QualitySettings.shadowCascades = 4;
        SetupCameraAndLights();
    }

    void SetupCameraAndLights()
    {
        Cam = Camera.main;
        if (Cam == null)
        {
            var go = new GameObject("StudioCamera");
            Cam = go.AddComponent<Camera>();
            go.tag = "MainCamera";
        }
        Cam.orthographic = false;
        Cam.fieldOfView = FieldOfView;
        Cam.nearClipPlane = 0.3f;
        Cam.farClipPlane = 240f;
        Cam.clearFlags = CameraClearFlags.Depth;
        Cam.cullingMask = ~(1 << BackdropLayer);
        Cam.depth = 0;
        Cam.allowHDR = true;
        Cam.allowMSAA = true;

        // Dedicated background camera rendering ONLY the radial studio cyclorama on layer 31.
        // Guarantees zero Z-clipping and zero overdraw at any camera distance or zoom!
        var bgGo = new GameObject("BackdropCamera");
        bgCam = bgGo.AddComponent<Camera>();
        bgCam.orthographic = true;
        bgCam.orthographicSize = 1f;
        bgCam.nearClipPlane = 0.1f;
        bgCam.farClipPlane = 20f;
        bgCam.clearFlags = CameraClearFlags.SolidColor;
        bgCam.cullingMask = (1 << BackdropLayer);
        bgCam.depth = -10;
        bgCam.allowHDR = false;

        // Destroy any leftover scene lights
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            Destroy(l.gameObject);

        keyLight = MakeLight("KeyLight", LightType.Directional, new Vector3(44f, -34f, 0f), true);
        keyLight.shadows = LightShadows.Soft;
        keyLight.shadowStrength = 0.68f;
        keyLight.shadowBias = 0.02f;
        keyLight.shadowNormalBias = 0.22f;
        keyLight.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;

        rimLight = MakeLight("RimLight", LightType.Directional, new Vector3(24f, 148f, 0f), false);
        bounceLight = MakeLight("BounceLight", LightType.Directional, new Vector3(-50f, 30f, 0f), false);

        // Full-screen radial museum backdrop quad on Layer 31 parented to bgCam
        backdropQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdropQuad.name = "StudioBackdrop";
        backdropQuad.layer = BackdropLayer;
        Destroy(backdropQuad.GetComponent<Collider>());
        backdropQuad.transform.SetParent(bgCam.transform, false);
        backdropQuad.transform.localPosition = new Vector3(0f, 0f, 5f);
        backdropQuad.transform.localScale = new Vector3(6f, 6f, 1f);
        backdropRen = backdropQuad.GetComponent<Renderer>();
        backdropRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        backdropRen.receiveShadows = false;
    }

    Light MakeLight(string name, LightType type, Vector3 euler, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.rotation = Quaternion.Euler(euler);
        var l = go.AddComponent<Light>();
        l.type = type;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    public void BuildArtifact(string resourceFolder, ConceptMaterials.Theme theme, Motion motion, int[][][] cells, bool[] anchors)
    {
        currentTheme = theme;
        ConceptMaterials.ApplyStudioEnvironment(theme);
        var pal = ConceptMaterials.PaletteFor(theme);

        if (bgCam != null) bgCam.backgroundColor = pal.SkyTop;
        Cam.backgroundColor = pal.SkyTop;
        keyLight.color = pal.KeyLightColor;
        keyLight.intensity = pal.KeyLightIntensity;
        keyLight.shadowStrength = theme == ThemeForLightShadow(theme) ? 0.42f : 0.72f;
        rimLight.color = pal.RimLightColor;
        rimLight.intensity = pal.RimLightIntensity;
        bounceLight.color = pal.BounceLightColor;
        bounceLight.intensity = pal.BounceLightIntensity;

        UpdateBackdrop(pal);

        if (artifactRoot != null) Destroy(artifactRoot.gameObject);
        if (plinthObj != null) Destroy(plinthObj);
        if (guideRoot != null) Destroy(guideRoot);

        artifactRoot = new GameObject("ArtifactRoot").transform;

        // Compute exact bounding box center & radius
        Vector3 bMin = new Vector3(999, 999, 999);
        Vector3 bMax = new Vector3(-999, -999, -999);
        for (int p = 0; p < cells.Length; p++)
        foreach (var c in cells[p])
        {
            bMin = Vector3.Min(bMin, new Vector3(c[0] - 0.5f, c[1] - 0.5f, c[2] - 0.5f));
            bMax = Vector3.Max(bMax, new Vector3(c[0] + 0.5f, c[1] + 0.5f, c[2] + 0.5f));
        }
        Center = (bMin + bMax) * 0.5f;
        Radius = Mathf.Max(1.6f, (bMax - bMin).magnitude * 0.5f);

        // Compute framing distance for telephoto 28-deg portrait view (~65% viewport width!)
        float aspect = Mathf.Max(0.42f, (float)Screen.width / Mathf.Max(1, Screen.height));
        float vFovRad = FieldOfView * Mathf.Deg2Rad;
        float hFovRad = 2f * Mathf.Atan(Mathf.Tan(vFovRad * 0.5f) * aspect);
        float fitRad = Mathf.Min(vFovRad, hFovRad);
        baseDist = (Radius * 1.18f) / Mathf.Tan(fitRad * 0.5f);
        if (backdropQuad != null)
            backdropQuad.transform.localScale = new Vector3(Mathf.Max(2.2f, aspect * 2.2f), 2.2f, 1f);

        int n = cells.Length;
        pieceObjs = new GameObject[n];
        pieceRenderers = new Renderer[n];
        pieceMats = new Material[n][];
        pieceBasePos = new Vector3[n];
        pieceCurrentPos = new Vector3[n];
        pieceVisualOffset = new Vector3[n];
        pieceAlpha = new float[n];
        pieceExiting = new bool[n];
        pieceExitStart = new Vector3[n];
        pieceExitEnd = new Vector3[n];
        pieceExitT = new float[n];

        for (int i = 0; i < n; i++)
        {
            var ta = Resources.Load<TextAsset>($"{resourceFolder}/Piece{i}");
            if (ta == null)
            {
                Debug.LogError($"Missing mesh {resourceFolder}/Piece{i}");
                continue;
            }
            var dto = JsonUtility.FromJson<PieceMeshDto>(ta.text);
            var mesh = BuildSubmesh(dto, $"Piece{i}");

            var go = new GameObject($"Piece_{i}");
            go.transform.SetParent(artifactRoot, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = ConceptMaterials.PieceMaterials(theme, i, anchors[i]);
            mr.sharedMaterials = (dto.accentIndices != null && dto.accentIndices.Length > 0) ? mats : new[] { mats[0] };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;

            pieceObjs[i] = go;
            pieceRenderers[i] = mr;
            pieceMats[i] = mats;
            pieceBasePos[i] = Vector3.zero;
            pieceCurrentPos[i] = Vector3.zero;
            pieceAlpha[i] = 1f;
        }

        // Smooth 64-segment museum exhibition plinth below the artifact (zero jagged facets, crisp real soft shadows!)
        plinthObj = new GameObject("ExhibitionPlinth");
        plinthBaseY = bMin.y - 0.44f;
        plinthObj.transform.position = new Vector3(Center.x, plinthBaseY, Center.z);
        var pmf = plinthObj.AddComponent<MeshFilter>();
        pmf.sharedMesh = BuildSmoothPlinthMesh(Radius * 1.18f, 0.16f, 64);
        plinthRen = plinthObj.AddComponent<MeshRenderer>();
        plinthRen.sharedMaterial = ConceptMaterials.PedestalMaterial(theme);
        plinthRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        plinthRen.receiveShadows = true;

        guideMat = ConceptMaterials.GuideRailMaterial(theme);
        guideRoot = new GameObject("GuideRail");

        ResetCamera(true);
        ClearSelection();
        ClearHint();
        victoryTurntable = false;
    }

    static ConceptMaterials.Theme ThemeForLightShadow(ConceptMaterials.Theme t) => ConceptMaterials.Theme.AncientSeal;

    void UpdateBackdrop(ConceptMaterials.ThemePalette pal)
    {
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var cols = new Color[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S * 2f - 1f;
            float v = (y + 0.5f) / S * 2f - 1f;
            // Slightly elevated radial spotlight behind the artifact
            float r = Mathf.Sqrt(u * u * 0.95f + (v - 0.08f) * (v - 0.08f) * 1.15f);
            float t = Mathf.SmoothStep(0f, 1.15f, r);
            Color c = Color.Lerp(pal.SkyHorizon, pal.SkyTop, t);
            // Subtle warm museum glow right behind the object
            float halo = Mathf.Exp(-r * r * 3.8f) * (pal.DarkTheme ? 0.07f : 0.05f);
            c += new Color(halo * 1.15f, halo * 1.05f, halo * 0.92f, 0f);
            c.a = 1f;
            cols[y * S + x] = c;
        }
        tex.SetPixels(cols);
        tex.Apply();
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;
        mat.color = Color.white;
        backdropRen.sharedMaterial = mat;
    }

    static Mesh BuildSmoothPlinthMesh(float radius, float height, int segs)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        // Top face (flat disk with slight chamfer at outer edge)
        float bevel = 0.045f;
        float topR = radius - bevel;
        int topCenter = 0;
        verts.Add(new Vector3(0f, 0f, 0f));
        norms.Add(Vector3.up);
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            verts.Add(new Vector3(ca * topR, 0f, sa * topR));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f + ca * 0.45f, 0.5f + sa * 0.45f));
        }
        for (int i = 0; i < segs; i++)
        {
            tris.Add(topCenter);
            tris.Add(1 + i + 1);
            tris.Add(1 + i);
        }

        // Chamfer ring (topR, 0) -> (radius, -bevel)
        int bStart = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector3 n = new Vector3(ca, 0.85f, sa).normalized;
            verts.Add(new Vector3(ca * topR, 0f, sa * topR));
            norms.Add(n);
            uvs.Add(new Vector2((float)i / segs, 0.9f));
            verts.Add(new Vector3(ca * radius, -bevel, sa * radius));
            norms.Add(n);
            uvs.Add(new Vector2((float)i / segs, 0.7f));
        }
        for (int i = 0; i < segs; i++)
        {
            int k = bStart + i * 2;
            tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
            tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
        }

        // Side skirt (radius, -bevel) -> (radius, -height)
        int sStart = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float a = (float)i / segs * Mathf.PI * 2f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector3 n = new Vector3(ca, 0f, sa);
            verts.Add(new Vector3(ca * radius, -bevel, sa * radius));
            norms.Add(n);
            uvs.Add(new Vector2((float)i / segs, 0.7f));
            verts.Add(new Vector3(ca * radius, -height, sa * radius));
            norms.Add(n);
            uvs.Add(new Vector2((float)i / segs, 0f));
        }
        for (int i = 0; i < segs; i++)
        {
            int k = sStart + i * 2;
            tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
            tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
        }

        var m = new Mesh { name = "SmoothPlinth" };
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    static Mesh BuildSubmesh(PieceMeshDto dto, string name)
    {
        int vc = dto.positions.Length / 3;
        var verts = new Vector3[vc];
        var norms = new Vector3[vc];
        var uvs = new Vector2[vc];
        for (int i = 0; i < vc; i++)
        {
            verts[i] = new Vector3(dto.positions[i * 3], dto.positions[i * 3 + 1], dto.positions[i * 3 + 2]);
            norms[i] = new Vector3(dto.normals[i * 3], dto.normals[i * 3 + 1], dto.normals[i * 3 + 2]);
            uvs[i] = new Vector2(dto.uvs[i * 2], dto.uvs[i * 2 + 1]);
        }
        var m = new Mesh { name = name };
        if (vc > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = verts;
        m.normals = norms;
        m.uv = uvs;
        bool hasAcc = dto.accentIndices != null && dto.accentIndices.Length > 0;
        m.subMeshCount = hasAcc ? 2 : 1;
        m.SetTriangles(dto.indices, 0);
        if (hasAcc) m.SetTriangles(dto.accentIndices, 1);
        m.RecalculateBounds();
        return m;
    }

    public void ResetCamera(bool instant = false)
    {
        targetYaw = DefaultYaw;
        targetPitch = DefaultPitch;
        targetZoom = 1.0f;
        velYaw = 0f;
        velPitch = 0f;
        if (instant)
        {
            yaw = targetYaw;
            pitch = targetPitch;
            zoom = targetZoom;
            ApplyCameraTransform();
        }
    }

    public void SetCameraAngles(float newYaw, float newPitch, float newZoom = 1f, bool instant = true)
    {
        targetYaw = newYaw;
        targetPitch = Mathf.Clamp(newPitch, MinPitch, MaxPitch);
        targetZoom = Mathf.Clamp(newZoom, 0.72f, 1.38f);
        velYaw = velPitch = 0f;
        if (instant)
        {
            yaw = targetYaw;
            pitch = targetPitch;
            zoom = targetZoom;
            ApplyCameraTransform();
        }
    }

    public void OrbitDrag(Vector2 pixelDelta)
    {
        float sens = 0.28f;
        float dy = pixelDelta.x * sens;
        float dp = -pixelDelta.y * sens;
        targetYaw += dy;
        targetPitch = Mathf.Clamp(targetPitch + dp, MinPitch, MaxPitch);
        velYaw = dy / Mathf.Max(0.008f, Time.deltaTime);
        velPitch = dp / Mathf.Max(0.008f, Time.deltaTime);
    }

    public void ReleaseOrbit()
    {
        velYaw = Mathf.Clamp(velYaw, -180f, 180f);
        velPitch = Mathf.Clamp(velPitch, -120f, 120f);
    }

    public void PinchZoom(float scaleDelta)
    {
        targetZoom = Mathf.Clamp(targetZoom * scaleDelta, 0.72f, 1.38f);
    }

    public void SetVictoryTurntable(bool active) => victoryTurntable = active;

    public int RaycastPiece(Vector2 screenPos)
    {
        if (Cam == null || pieceObjs == null) return -1;
        Ray ray = Cam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            for (int i = 0; i < pieceObjs.Length; i++)
                if (pieceObjs[i] == hit.collider.gameObject) return i;
        }
        return -1;
    }

    public void SetSelection(int pieceIdx, Motion motion)
    {
        selectedPiece = pieceIdx;
        RefreshEmissions();
        RebuildGuide(motion);
    }

    public void ClearSelection()
    {
        selectedPiece = -1;
        RefreshEmissions();
        ClearGuideObjects();
    }

    public void ShowHint(int pieceIdx, int slot, int dir, Motion motion)
    {
        hintPiece = pieceIdx;
        hintSlot = slot;
        hintDir = dir;
        hintPulse = 0f;
        selectedPiece = pieceIdx;
        RefreshEmissions();
        RebuildGuide(motion);
    }

    public void ClearHint()
    {
        hintPiece = -1;
        RefreshEmissions();
    }

    public void TriggerFixedShudder(int pieceIdx, Vector2 dragScreenDelta)
    {
        shudderPiece = pieceIdx;
        shudderTime = 0.22f;
        Vector3 right = Cam.transform.right;
        Vector3 up = Cam.transform.up;
        Vector3 d = right * dragScreenDelta.x + up * dragScreenDelta.y;
        shudderDir = d.sqrMagnitude > 0.001f ? d.normalized : right;
    }

    public void TriggerExitAnimation(int pieceIdx, Vector3 axis, int dir)
    {
        if (pieceObjs == null || pieceIdx < 0 || pieceIdx >= pieceObjs.Length) return;
        pieceExiting[pieceIdx] = true;
        pieceExitStart[pieceIdx] = pieceCurrentPos[pieceIdx];
        pieceExitEnd[pieceIdx] = pieceCurrentPos[pieceIdx] + axis.normalized * (dir * (Radius * 2.2f + 2.4f));
        pieceExitT[pieceIdx] = 0f;
        var col = pieceObjs[pieceIdx].GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    static Vector3 LaneVec(int lane) => lane == 0 ? Vector3.right : (lane == 1 ? Vector3.up : Vector3.forward);

    public void SyncMotion(Motion motion, bool snapAll = false)
    {
        if (pieceObjs == null || motion == null) return;
        for (int i = 0; i < pieceObjs.Length; i++)
        {
            if (motion.Removed(i))
            {
                if (snapAll)
                {
                    pieceExiting[i] = false;
                    pieceObjs[i].SetActive(false);
                }
                continue;
            }
            pieceExiting[i] = false;
            pieceObjs[i].SetActive(true);
            var col = pieceObjs[i].GetComponent<Collider>();
            if (col != null) col.enabled = true;

            Vector3 target = Vector3.zero;
            for (int sl = 0; sl < motion.AxisCount(i); sl++)
                target += LaneVec(motion.AxisLane(i, sl)) * motion.Offset(i, sl);
            pieceCurrentPos[i] = target;
            if (snapAll) pieceObjs[i].transform.localPosition = target;
        }
        if (selectedPiece >= 0) RebuildGuide(motion);
    }

    public void SetReassemblePose(int pieceIdx, Vector3 pos, bool visible)
    {
        if (pieceObjs == null || pieceIdx < 0 || pieceIdx >= pieceObjs.Length) return;
        pieceExiting[pieceIdx] = false;
        pieceObjs[pieceIdx].SetActive(visible);
        pieceCurrentPos[pieceIdx] = pos;
        pieceObjs[pieceIdx].transform.localPosition = pos;
    }

    void RefreshEmissions()
    {
        if (pieceMats == null) return;
        Color selCol = currentTheme == ConceptMaterials.Theme.AncientSeal
            ? new Color(0.16f, 0.11f, 0.06f)
            : new Color(0.18f, 0.14f, 0.07f);
        Color hintCol = new Color(0.32f, 0.24f, 0.08f);

        for (int i = 0; i < pieceMats.Length; i++)
        {
            if (pieceMats[i] == null) continue;
            Color em = Color.black;
            if (i == hintPiece) em = hintCol * (0.65f + 0.35f * Mathf.Sin(hintPulse * 5.2f));
            else if (i == selectedPiece) em = selCol;
            foreach (var m in pieceMats[i])
                if (m != null) m.SetColor("_EmissionColor", em);
        }
    }

    void ClearGuideObjects()
    {
        foreach (var g in guideParts) if (g != null) Destroy(g);
        guideParts.Clear();
    }

    void RebuildGuide(Motion motion)
    {
        ClearGuideObjects();
        if (motion == null || selectedPiece < 0 || selectedPiece >= pieceObjs.Length) return;
        if (motion.Fixed(selectedPiece) || motion.Removed(selectedPiece)) return;

        var ren = pieceRenderers[selectedPiece];
        if (ren == null) return;
        Bounds b = ren.bounds;
        Vector3 c = b.center;

        int ac = motion.AxisCount(selectedPiece);
        for (int sl = 0; sl < ac; sl++)
        {
            Vector3 dir = LaneVec(motion.AxisLane(selectedPiece, sl));
            float ext = Mathf.Abs(Vector3.Dot(b.extents, dir));

            bool isHintAxis = (selectedPiece == hintPiece && sl == hintSlot);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                if (isHintAxis && sign != hintDir) continue;
                Vector3 start = c + dir * (sign * (ext + 0.24f));
                Vector3 end = start + dir * (sign * (isHintAxis ? 0.96f : 0.58f));
                CreateHairlineArrow(start, end, dir * sign, isHintAxis ? 0.054f : 0.034f);
            }
        }
    }

    void CreateHairlineArrow(Vector3 start, Vector3 end, Vector3 dir, float thickness)
    {
        Vector3 mid = (start + end) * 0.5f;
        float len = Vector3.Distance(start, end);
        var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(shaft.GetComponent<Collider>());
        shaft.transform.SetParent(guideRoot.transform, false);
        shaft.transform.position = mid;
        shaft.transform.up = dir;
        shaft.transform.localScale = new Vector3(thickness, len * 0.5f, thickness);
        shaft.GetComponent<Renderer>().sharedMaterial = guideMat;
        shaft.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        guideParts.Add(shaft);

        var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(tip.GetComponent<Collider>());
        tip.transform.SetParent(guideRoot.transform, false);
        tip.transform.position = end;
        tip.transform.localScale = Vector3.one * (thickness * 2.5f);
        tip.GetComponent<Renderer>().sharedMaterial = guideMat;
        tip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        guideParts.Add(tip);
    }

    void Update()
    {
        float dt = Mathf.Min(0.05f, Time.deltaTime);

        if (victoryTurntable)
        {
            targetYaw += dt * 16f;
        }
        else if (Mathf.Abs(velYaw) > 0.5f || Mathf.Abs(velPitch) > 0.5f)
        {
            targetYaw += velYaw * dt;
            targetPitch = Mathf.Clamp(targetPitch + velPitch * dt, MinPitch, MaxPitch);
            float damp = Mathf.Exp(-7.5f * dt);
            velYaw *= damp;
            velPitch *= damp;
        }

        float smooth = 1f - Mathf.Exp(-14f * dt);
        yaw = Mathf.Lerp(yaw, targetYaw, smooth);
        pitch = Mathf.Lerp(pitch, targetPitch, smooth);
        zoom = Mathf.Lerp(zoom, targetZoom, smooth);
        ApplyCameraTransform();

        if (plinthObj != null)
        {
            // Hide plinth smoothly if user orbits underneath to inspect lower faces
            plinthObj.SetActive(pitch > -14f);
        }

        if (hintPiece >= 0)
        {
            hintPulse += dt;
            RefreshEmissions();
        }

        if (shudderTime > 0f)
        {
            shudderTime = Mathf.Max(0f, shudderTime - dt);
        }

        if (pieceObjs != null)
        {
            for (int i = 0; i < pieceObjs.Length; i++)
            {
                if (pieceObjs[i] == null || !pieceObjs[i].activeSelf) continue;
                if (pieceExiting[i])
                {
                    pieceExitT[i] += dt * 2.5f;
                    float t = Mathf.Clamp01(pieceExitT[i]);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    pieceObjs[i].transform.localPosition = Vector3.Lerp(pieceExitStart[i], pieceExitEnd[i], ease);
                    if (t >= 1f)
                    {
                        pieceExiting[i] = false;
                        pieceObjs[i].SetActive(false);
                    }
                }
                else
                {
                    Vector3 off = Vector3.zero;
                    if (i == shudderPiece && shudderTime > 0f)
                    {
                        float s = Mathf.Sin(shudderTime * 68f) * (shudderTime / 0.22f) * 0.042f;
                        off = shudderDir * s;
                    }
                    pieceObjs[i].transform.localPosition = Vector3.Lerp(
                        pieceObjs[i].transform.localPosition, pieceCurrentPos[i] + off, 1f - Mathf.Exp(-26f * dt));
                }
            }
        }
    }

    void ApplyCameraTransform()
    {
        if (Cam == null) return;
        // Recompute baseDist dynamically on screen resize
        float aspect = Mathf.Max(0.42f, (float)Screen.width / Mathf.Max(1, Screen.height));
        float vFovRad = FieldOfView * Mathf.Deg2Rad;
        float hFovRad = 2f * Mathf.Atan(Mathf.Tan(vFovRad * 0.5f) * aspect);
        float fitRad = Mathf.Min(vFovRad, hFovRad);
        baseDist = (Radius * 1.18f) / Mathf.Tan(fitRad * 0.5f);
        if (backdropQuad != null)
            backdropQuad.transform.localScale = new Vector3(Mathf.Max(2.2f, aspect * 2.2f), 2.2f, 1f);

        float dist = baseDist * zoom;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        // Zero-roll controlled orbit around artifact center (slightly lower offset to balance top title & bottom dock)
        Vector3 lookTarget = Center + Vector3.up * 0.08f;
        Cam.transform.position = lookTarget + rot * new Vector3(0f, 0f, -dist);
        Cam.transform.LookAt(lookTarget, Vector3.up);
    }
}
