using UnityEngine;

public class StudioView : MonoBehaviour
{
    Camera lens;
    Transform[] pieces = new Transform[3];
    MeshFilter[] meshFilters = new MeshFilter[3];
    MeshRenderer[] renderers = new MeshRenderer[3];
    MeshCollider[] colliders = new MeshCollider[3];
    PuzzlePart[] parts;
    TableData level;
    float yaw = -34f;
    float pitch = 21f;
    int highlighted = -1;
    bool emissionEnabled;

    public Camera Lens => lens;

    public void Create(TableData level0)
    {
        level = level0;
        parts = level.pieces;
        for (int i = 0; i < 3; i++)
        {
            var text = Resources.Load<TextAsset>("Piece" + i);
            var mesh = JsonUtility.FromJson<SolidData>(text.text).MakeMesh(parts[i].name);
            var go = new GameObject(parts[i].name);
            go.layer = 8;
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = StudioArt.Enamel(i);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            pieces[i] = go.transform;
            meshFilters[i] = mf;
            renderers[i] = mr;
            colliders[i] = go.GetComponent<MeshCollider>();
        }
        var camGo = new GameObject("StudioCamera");
        camGo.layer = 8;
        camGo.transform.SetParent(transform, false);
        lens = camGo.AddComponent<Camera>();
        lens.orthographic = true;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.tag = "MainCamera";
        StudioArt.Build(lens);
        ApplyCamera();
    }

    public Transform Piece(int i) => pieces[i];

    public void ResetView()
    {
        yaw = -34f;
        pitch = 21f;
        ApplyCamera();
    }

    public void Orbit(Vector2 screenDelta)
    {
        float s = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
        yaw -= (screenDelta.x / s) * 95f;
        pitch = Mathf.Clamp(pitch + (screenDelta.y / s) * 70f, 7f, 72f);
        ApplyCamera();
    }

    public int Pick(Vector2 screenPoint)
    {
        var ray = lens.ScreenPointToRay(screenPoint);
        if (Physics.Raycast(ray, out var hit, 1000f, 1 << 8, QueryTriggerInteraction.Ignore))
        {
            for (int i = 0; i < parts.Length; i++)
                if (hit.transform == pieces[i]) return i;
        }
        return -1;
    }

    public Vector2 AxisPixels(int i)
    {
        var p = pieces[i].position;
        var a = parts[i].axis.Vector;
        var a2 = lens.WorldToScreenPoint(p + a);
        var a1 = lens.WorldToScreenPoint(p);
        return new Vector2(a2.x - a1.x, a2.y - a1.y);
    }

    public void Place(int i, Vector3 offset, bool removed)
    {
        pieces[i].position = offset;
        pieces[i].gameObject.SetActive(!removed);
        Physics.SyncTransforms();
    }

    public void Highlight(int i)
    {
        if (highlighted >= 0 && highlighted < renderers.Length && renderers[highlighted] != null && renderers[highlighted].sharedMaterial != null)
            SetEmission(renderers[highlighted], Color.black);
        highlighted = i;
        if (i >= 0 && i < renderers.Length && renderers[i] != null && renderers[i].sharedMaterial != null)
            SetEmission(renderers[i], StudioArt.ColorOf(i) * 0.12f);
    }

    void SetEmission(MeshRenderer r, Color c)
    {
        var m = r.sharedMaterial;
        if (!emissionEnabled)
        {
            m.EnableKeyword("_EMISSION");
            emissionEnabled = true;
        }
        m.SetColor("_EmissionColor", c);
    }

    void ApplyCamera()
    {
        var orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        var center = new Vector3(0f, -0.1f, 0f);
        lens.transform.rotation = orbitRotation;
        lens.transform.position = center + orbitRotation * Vector3.back * 17f;
        lens.orthographicSize = Mathf.Max(4.8f, 3.5f / lens.aspect);
        lens.nearClipPlane = 0.1f;
        lens.farClipPlane = 65f;
    }

    void OnEnable() => ApplyCamera();
    void OnDisable() => emissionEnabled = false;
    void OnRenderImage(RenderTexture src, RenderTexture dst) => Graphics.Blit(src, dst);
}
