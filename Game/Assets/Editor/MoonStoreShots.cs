using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Headless 8x-MSAA high-resolution 3D hero lock renderer for Moonclasp App Store & Google Play screenshots.
// Outputs clean 1200x1200 transparent RGBA renders to ../docs/store/renders/<slug>.png.
public static class MoonStoreShots
{
    const int Size = 1200;
    const string Folder = "Assets/MoonKey/";
    static readonly string[] HeroIds = { "dawn", "emanet", "derin", "makara", "halka" };

    [MenuItem("Geçme/Ay Kapısı/Mağaza 3B renderlarını üret")]
    public static void RenderHeroes()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Folder + "Moon.unity");
        var game = Object.FindFirstObjectByType<MoonGame>();
        string outDir = Path.GetFullPath("../docs/store/renders");
        Directory.CreateDirectory(outDir);

        var cam = new GameObject("StoreShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.allowHDR = false;
        var old = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8);
        cam.targetTexture = rt;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);

        try
        {
            foreach (string heroId in HeroIds)
            {
                int found = -1;
                for (int i = 0; i < game.locks.Length; i++)
                {
                    var d = JsonUtility.FromJson<TableData>(game.locks[i].level.text);
                    if (d.id == heroId) { found = i; break; }
                }
                if (found < 0) continue;
                RenderLock(cam, game.locks[found], game.lacquer, heroId);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, heroId + ".png"), tex.EncodeToPNG());
            }
        }
        finally
        {
            RenderTexture.active = old;
            Object.DestroyImmediate(cam.gameObject);
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);
        }
    }

    static void RenderLock(Camera cam, MoonGame.Lock asset, Shader shader, string heroId)
    {
        var data = JsonUtility.FromJson<TableData>(asset.level.text);
        Quaternion view = heroId == "dawn" ? Quaternion.Euler(19, -27, -4)
            : heroId == "emanet" ? Quaternion.Euler(15, -20, -3)
            : heroId == "derin" ? Quaternion.Euler(20, -28, -2)
            : heroId == "makara" ? Quaternion.Euler(14, -18, -2)
            : Quaternion.Euler(14, 24, -2);

        var root = new GameObject(data.title);
        var bounds = new Bounds();
        for (int i = 0; i < data.pieces.Length; i++)
        {
            var model = JsonUtility.FromJson<SolidData>(asset.pieces[i].text).MakeMesh("StoreHero");
            var part = new GameObject();
            part.transform.SetParent(root.transform);
            var mat = new Material(shader);
            mat.color = StudioArt.Hex(data.pieces[i].color);
            mat.SetFloat("_Kind", i);
            mat.SetFloat("_Lock", data.order);
            mat.SetFloat("_Crest", 1f);
            part.AddComponent<MeshFilter>().sharedMesh = model;
            part.AddComponent<MeshRenderer>().sharedMaterial = mat;
            foreach (var v in model.vertices)
                bounds.Encapsulate(Quaternion.Inverse(view) * part.transform.TransformPoint(v));
        }
        cam.orthographicSize = 1.08f * Mathf.Max(bounds.extents.y, bounds.extents.x);
        cam.transform.SetPositionAndRotation(view * (bounds.center - Vector3.forward * 25), view);
        cam.Render();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            Object.DestroyImmediate(r.sharedMaterial);
            Object.DestroyImmediate(r.GetComponent<MeshFilter>().sharedMesh);
        }
        Object.DestroyImmediate(root);
    }

    // Side-by-side Relic.shader visual craft proof: L100 (classic Relic) vs L101 (game-studio 3D Craft Palette v2).
    public static void RenderCraftCompare()
    {
        EditorSceneManager.OpenScene(Folder + "Moon.unity");
        var game = Object.FindFirstObjectByType<MoonGame>();
        string outDir = Path.GetFullPath("../docs/store/renders");
        Directory.CreateDirectory(outDir);
        int W = 680, H = 920;
        var cam = new GameObject("CompareCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.035f, .042f, .11f, 1f);
        cam.allowHDR = false;
        var old = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8);
        cam.targetTexture = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        try
        {
            foreach (int idx in new[] { 99, 100 })
            {
                if (idx >= game.locks.Length) continue;
                var asset = game.locks[idx];
                var data = JsonUtility.FromJson<TableData>(asset.level.text);
                var bg = new GameObject("Bg");
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.transform.SetParent(bg.transform);
                var bgMat = new Material(Shader.Find("Unlit/Texture"));
                bgMat.mainTexture = game.backdrops[idx];
                quad.GetComponent<MeshRenderer>().sharedMaterial = bgMat;

                Quaternion view = Quaternion.Euler(15, -22, 0);
                var root = new GameObject(data.id);
                var bounds = new Bounds();
                var vols = new Vector4[32];
                var exts = new Vector4[32];
                int vCount = 0;
                for (int i = 0; i < data.pieces.Length; i++)
                {
                    var part = data.pieces[i];
                    var model = JsonUtility.FromJson<SolidData>(asset.pieces[i].text).MakeMesh("Cmp");
                    var go = new GameObject();
                    go.transform.SetParent(root.transform);
                    var mat = new Material(game.relic);
                    var c = StudioArt.Hex(part.color);
                    mat.color = c;
                    mat.SetFloat("_Kind", i);
                    mat.SetFloat("_Lock", data.order);
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    float cls = i == 0 ? 0f : i == 1 ? 1f : (s < .25f && v > .75f) ? 7f : (h < .028f || h > .84f) ? 2f : h < .14f ? 6f : h < .49f ? 4f : h < .69f ? 3f : 5f;
                    mat.SetFloat("_Mat", cls);
                    mat.SetVector("_BoxCenter", new Vector4(model.bounds.center.x, model.bounds.center.y, model.bounds.center.z, 0));
                    mat.SetVector("_BoxHalf", new Vector4(model.bounds.extents.x, model.bounds.extents.y, model.bounds.extents.z, 0));
                    var ax = part.axis.Vector;
                    mat.SetVector("_MoveAxis", new Vector4(Mathf.Abs(ax.x), Mathf.Abs(ax.y), Mathf.Abs(ax.z), part.AxisVector(1).sqrMagnitude > .5f ? 1f : 0f));
                    mat.SetColor("_TintKey", idx == 100 ? new Color(1.26f, 1.08f, .84f, 1f) : new Color(1.16f, 1.14f, 1.24f, 1f));
                    mat.SetColor("_TintRim", idx == 100 ? new Color(.24f, .64f, 1.02f, 1f) : new Color(.16f, .64f, .78f, 1f));
                    go.AddComponent<MeshFilter>().sharedMesh = model;
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    foreach (var vert in model.vertices) bounds.Encapsulate(Quaternion.Inverse(view) * vert);
                    if (vCount < 32)
                    {
                        vols[vCount] = new Vector4(model.bounds.center.x, model.bounds.center.y, model.bounds.center.z, i);
                        exts[vCount] = new Vector4(model.bounds.extents.x, model.bounds.extents.y, model.bounds.extents.z, 0);
                        vCount++;
                    }
                }
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial.SetInt("_LockCount", vCount);
                    r.sharedMaterial.SetVectorArray("_LockVolumes", vols);
                    r.sharedMaterial.SetVectorArray("_LockExtents", exts);
                }
                cam.orthographicSize = 1.22f * Mathf.Max(bounds.extents.y, bounds.extents.x * H / W);
                cam.transform.SetPositionAndRotation(view * (bounds.center - Vector3.forward * 25), view);
                quad.transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 45, cam.transform.rotation);
                quad.transform.localScale = new Vector3(cam.orthographicSize * 2f * W / H, cam.orthographicSize * 2f, 1f);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, "compare_" + data.id + ".png"), tex.EncodeToPNG());
                Object.DestroyImmediate(bgMat);
                Object.DestroyImmediate(bg);
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    Object.DestroyImmediate(r.sharedMaterial);
                    Object.DestroyImmediate(r.GetComponent<MeshFilter>().sharedMesh);
                }
                Object.DestroyImmediate(root);
            }
        }
        finally
        {
            RenderTexture.active = old;
            Object.DestroyImmediate(cam.gameObject);
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
