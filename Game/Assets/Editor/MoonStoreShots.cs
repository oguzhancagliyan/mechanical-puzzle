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
}
