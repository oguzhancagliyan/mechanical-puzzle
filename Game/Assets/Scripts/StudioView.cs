using UnityEngine;

public class StudioView : MonoBehaviour
{
    public const float MaxPitch = 82f;

    Camera lens;
    Transform[] pieces = new Transform[0];
    MeshFilter[] meshFilters = new MeshFilter[0];
    MeshRenderer[] renderers = new MeshRenderer[0];
    Color[] colors = new Color[0];
    float[] releaseFlash = new float[0];
    Vector3[] centers = new Vector3[0];
    Vector3[] basePositions = new Vector3[0];
    PuzzlePart[] parts;
    TableData level;

    // Controlled zero-roll orbit camera (unlimited 360 horizontal yaw, wide [-82, +82] vertical pitch)
    float yaw = -38f, pitch = 22f;
    float orbitVelYaw, orbitVelPitch;
    bool resetAnimActive;
    float resetAnimElapsed;
    const float ResetAnimDuration = 0.24f;
    float resetFromYaw, resetFromPitch, resetFromZoom;
    float resetToYaw, resetToPitch;

    // Tactile micro-animations: level settle-in, piece selection lift, fixed anchor shudder
    float entryElapsed = 1f;
    const float EntryDuration = 0.19f;
    int popPiece = -1;
    float popElapsed = 1f;
    const float PopDuration = 0.14f;
    int shudderPiece = -1;
    float shudderElapsed = 1f;
    const float ShudderDuration = 0.18f;

    Quaternion orientation = Quaternion.identity;
    Vector3 pivot;
    Bounds puzzleBounds;
    float radius = 1f, zoom = 1f;
    Rect viewport;
    int highlighted = -1;
    uint contact;
    Vector2 trackballCenter;

    public float ZoomFactor => zoom;
    public Vector3 Pivot => pivot;
    public Camera Lens => lens;
    public float CameraYaw => yaw;
    public float CameraPitch => pitch;
    public float CameraRoll => orientation.eulerAngles.z;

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
        for (int i = 0; i < pieces.Length; i++)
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
        basePositions = new Vector3[count];
        highlighted = -1;
        contact = 0;
        popPiece = -1;
        shudderPiece = -1;
        entryElapsed = 0f;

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
            colors[i] = ColorUtility.TryParseHtmlString("#" + parts[i].color, out Color color) ? color : StudioArt.ColorOf(i);
            bool isWood = parts[i].anchor && parts[i].name != null &&
                (parts[i].name.IndexOf("Ahşap", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 parts[i].name.IndexOf("Wood", System.StringComparison.OrdinalIgnoreCase) >= 0);
            var material = parts[i].anchor ? StudioArt.Anchor(colors[i], isWood) : StudioArt.Enamel(i);
            material.color = colors[i];
            if (i == 0) puzzleBounds = mesh.bounds;
            else puzzleBounds.Encapsulate(mesh.bounds);
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            pieces[i] = go.transform;
            meshFilters[i] = mf;
            renderers[i] = mr;
            releaseFlash[i] = 0f;
            centers[i] = mesh.bounds.center;
            basePositions[i] = Vector3.zero;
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

    public void PulseFixed(int piece)
    {
        if (piece < 0 || piece >= pieces.Length || pieces[piece] == null) return;
        shudderPiece = piece;
        shudderElapsed = 0f;
        UpdateEmission(piece);
    }

    static float WrapAngle(float deg)
    {
        deg %= 360f;
        if (deg > 180f) deg -= 360f;
        if (deg <= -180f) deg += 360f;
        return deg;
    }

    void DefaultAngles(out float dYaw, out float dPitch)
    {
        dYaw = level != null ? level.yaw : -38f;
        dPitch = level != null ? level.pitch : 22f;
        if (Mathf.Abs(dYaw) < 1f && Mathf.Abs(dPitch) < 1f) { dYaw = -38f; dPitch = 22f; }
        dPitch = Mathf.Clamp(dPitch, -MaxPitch, MaxPitch);
    }

    public void ResetView()
    {
        StopOrbitInertia();
        resetAnimActive = false;
        DefaultAngles(out yaw, out pitch);
        orientation = Quaternion.Euler(pitch, yaw, 0f);
        pivot = puzzleBounds.center;
        radius = Mathf.Max(1f, puzzleBounds.extents.magnitude);
        zoom = 1f;
        ApplyCamera();
    }

    public void ResetViewAnimated()
    {
        StopOrbitInertia();
        DefaultAngles(out resetToYaw, out resetToPitch);
        resetFromYaw = yaw;
        resetFromPitch = pitch;
        resetFromZoom = zoom;
        // Shortest angular path around horizontal circle
        float diff = WrapAngle(resetToYaw - resetFromYaw);
        resetToYaw = resetFromYaw + diff;
        resetAnimElapsed = 0f;
        resetAnimActive = true;
        pivot = puzzleBounds.center;
        radius = Mathf.Max(1f, puzzleBounds.extents.magnitude);
    }

    public void FrameSolution()
    {
        StopOrbitInertia();
        resetAnimActive = false;
        pivot = Vector3.zero;
        radius = 2.95f;
        ApplyCamera();
    }

    public void StopOrbitInertia()
    {
        orbitVelYaw = 0f;
        orbitVelPitch = 0f;
    }

    // Controlled zero-roll orbit: horizontal drag rotates around world Y (unlimited 360),
    // vertical drag tilts elevation within [-82, +82] with zero camera roll and zero pole flips.
    public void Orbit(Vector2 from, Vector2 to)
    {
        if (from == to) return;
        resetAnimActive = false;
        float minDim = Mathf.Max(1f, Mathf.Min(viewport.width > 0 ? viewport.width : Screen.width,
            viewport.height > 0 ? viewport.height : Screen.height));
        float degPerPx = 215f / minDim;
        Vector2 delta = to - from;
        float dYaw = delta.x * degPerPx;
        float dPitch = -delta.y * degPerPx;
        yaw = WrapAngle(yaw + dYaw);
        pitch = Mathf.Clamp(pitch + dPitch, -MaxPitch, MaxPitch);
        orientation = Quaternion.Euler(pitch, yaw, 0f);
        float dt = Mathf.Max(0.008f, Time.unscaledDeltaTime);
        float instYaw = Mathf.Clamp(dYaw / dt, -260f, 260f);
        float instPitch = Mathf.Clamp(dPitch / dt, -200f, 200f);
        orbitVelYaw = Mathf.Lerp(orbitVelYaw, instYaw, 0.45f);
        orbitVelPitch = Mathf.Lerp(orbitVelPitch, instPitch, 0.45f);
        ApplyCamera();
    }

    public void AutoRotate(float degrees)
    {
        resetAnimActive = false;
        yaw = WrapAngle(yaw + degrees);
        orientation = Quaternion.Euler(pitch, yaw, 0f);
        ApplyCamera();
    }

    public void Zoom(float ratio)
    {
        if (ratio <= 0f || float.IsNaN(ratio) || float.IsInfinity(ratio)) return;
        resetAnimActive = false;
        zoom = Mathf.Clamp(zoom * ratio, .72f, 2.1f);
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
        Vector2 projected = AxisPixels(piece, axisSlot);
        float facing = Vector3.Dot(parts[piece].AxisVector(axisSlot), lens.transform.forward);
        return GuideMath.Axis(projected.x, projected.y, facing, Mathf.Min(Screen.width, Screen.height));
    }

    public Vector2 SlideAxisPixels(int piece, int axisSlot = 0)
    {
        var axis = GuideAxis(piece, axisSlot);
        return new Vector2(axis.X, axis.Y);
    }

    public void Place(int i, Vector3 offset, bool removed)
    {
        if (i < 0 || i >= pieces.Length || pieces[i] == null) return;
        basePositions[i] = offset;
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
        if (piece == highlighted) return;
        highlighted = piece;
        if (piece >= 0 && piece < pieces.Length)
        {
            popPiece = piece;
            popElapsed = 0f;
        }
        for (int i = 0; i < renderers.Length; i++) UpdateEmission(i);
    }

    public void ShowContact(uint blockedBy)
    {
        uint changed = contact ^ blockedBy;
        contact = blockedBy;
        for (int i = 0; i < renderers.Length; i++)
            if ((changed & (1u << i)) != 0) UpdateEmission(i);
    }

    void UpdateEmission(int i)
    {
        if (renderers == null || i < 0 || i >= renderers.Length || renderers[i] == null) return;
        Color color = Color.black;
        if (i == highlighted) color = colors[i] * .20f;
        if ((contact & (1u << i)) != 0) color += StudioArt.Hex("83DBD5") * .45f;
        color += StudioArt.Hex("FFF6E5") * (releaseFlash[i] * 0.42f);
        if (i == shudderPiece && shudderElapsed < ShudderDuration)
        {
            float pulse = 1f - shudderElapsed / ShudderDuration;
            color += StudioArt.Hex("E8B078") * (pulse * 0.28f);
        }
        var material = renderers[i].sharedMaterial;
        material.SetColor("_EmissionColor", color);
        float dim = parts != null && i < parts.Length && parts[i].anchor ? .06f : .24f;
        material.color = highlighted >= 0 && i != highlighted ? Color.Lerp(colors[i], Color.black, dim) : colors[i];
    }

    void ApplyCamera()
    {
        if (lens == null) return;
        viewport = Screen.safeArea;
        float width = Mathf.Max(1f, Screen.width), height = Mathf.Max(1f, Screen.height);
        float aspect = width / height;
        float usableWidth = Mathf.Max(.1f, viewport.width / width * .91f);
        float usableHeight = Mathf.Max(.1f, viewport.height / height * .61f);
        lens.orthographicSize = Mathf.Max(radius / (aspect * usableWidth), radius / usableHeight) / zoom;
        trackballCenter = new Vector2(viewport.center.x, viewport.yMin + viewport.height * .47f);
        float units = 2f * lens.orthographicSize / height;
        Vector2 shift = (trackballCenter - new Vector2(width, height) * .5f) * units;
        lens.transform.SetPositionAndRotation(pivot - orientation * new Vector3(shift.x, shift.y, 22), orientation);
        lens.nearClipPlane = .1f;
        lens.farClipPlane = 65f;
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        bool cameraDirty = viewport != Screen.safeArea;

        // Smooth camera reset glide
        if (resetAnimActive)
        {
            resetAnimElapsed += dt;
            float t = Mathf.Clamp01(resetAnimElapsed / ResetAnimDuration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            yaw = WrapAngle(Mathf.Lerp(resetFromYaw, resetToYaw, ease));
            pitch = Mathf.Clamp(Mathf.Lerp(resetFromPitch, resetToPitch, ease), -MaxPitch, MaxPitch);
            zoom = Mathf.Lerp(resetFromZoom, 1f, ease);
            orientation = Quaternion.Euler(pitch, yaw, 0f);
            cameraDirty = true;
            if (t >= 1f) resetAnimActive = false;
        }
        // Subtle damped orbit inertia on release (short decay so it never fights precision taps)
        else if (Mathf.Abs(orbitVelYaw) > 1.2f || Mathf.Abs(orbitVelPitch) > 1.2f)
        {
            yaw = WrapAngle(yaw + orbitVelYaw * dt);
            pitch = Mathf.Clamp(pitch + orbitVelPitch * dt, -MaxPitch, MaxPitch);
            float damp = Mathf.Exp(-14f * dt);
            orbitVelYaw *= damp;
            orbitVelPitch *= damp;
            if (Mathf.Abs(orbitVelYaw) <= 1.2f) orbitVelYaw = 0f;
            if (Mathf.Abs(orbitVelPitch) <= 1.2f) orbitVelPitch = 0f;
            orientation = Quaternion.Euler(pitch, yaw, 0f);
            cameraDirty = true;
        }

        if (cameraDirty) ApplyCamera();

        // Gentle level settle-in animation
        if (entryElapsed < EntryDuration && pieces.Length > 0)
        {
            entryElapsed += dt;
            float t = Mathf.Clamp01(entryElapsed / EntryDuration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float s = Mathf.Lerp(0.94f, 1f, ease);
            for (int i = 0; i < pieces.Length; i++)
                if (pieces[i] != null && pieces[i].gameObject.activeSelf)
                    pieces[i].localScale = Vector3.one * s;
        }

        // Tactile selection lift pulse
        if (popPiece >= 0 && popPiece < pieces.Length && popElapsed < PopDuration)
        {
            popElapsed += dt;
            float t = Mathf.Clamp01(popElapsed / PopDuration);
            float bump = Mathf.Sin(t * Mathf.PI) * 0.032f;
            if (pieces[popPiece] != null && pieces[popPiece].gameObject.activeSelf)
                pieces[popPiece].localScale = Vector3.one * (1f + bump);
            if (t >= 1f)
            {
                if (pieces[popPiece] != null) pieces[popPiece].localScale = Vector3.one;
                popPiece = -1;
            }
        }

        // Fixed anchor locked micro-shudder (unmistakably bolted solid)
        if (shudderPiece >= 0 && shudderPiece < pieces.Length && shudderElapsed < ShudderDuration)
        {
            shudderElapsed += dt;
            float t = Mathf.Clamp01(shudderElapsed / ShudderDuration);
            float amp = (1f - t) * 0.035f;
            float wave = Mathf.Sin(t * Mathf.PI * 4f) * amp;
            Vector3 rightDir = lens != null ? lens.transform.right : Vector3.right;
            if (pieces[shudderPiece] != null)
            {
                pieces[shudderPiece].position = basePositions[shudderPiece] + rightDir * wave;
                UpdateEmission(shudderPiece);
            }
            if (t >= 1f)
            {
                if (pieces[shudderPiece] != null) pieces[shudderPiece].position = basePositions[shudderPiece];
                int finished = shudderPiece;
                shudderPiece = -1;
                UpdateEmission(finished);
            }
        }
    }
}
