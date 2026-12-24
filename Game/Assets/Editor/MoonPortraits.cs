using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Bake once from the shipped solids. Opening the collection never loads fifteen physics rigs.
static class MoonPortraits
{
    const int W=384,H=300,Columns=8;
    const string Folder="Assets/MoonKey/";

    [MenuItem("Geçme/Ay Kapısı/Koleksiyon görsellerini üret")]
    public static void Bake()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene(Folder+"Moon.unity");
        var game=Object.FindFirstObjectByType<MoonGame>();
        int rows=(game.locks.Length+Columns-1)/Columns;
        var atlas=new Texture2D(W*Columns,H*rows,TextureFormat.RGBA32,false);
        var cam=new GameObject("Portrait").AddComponent<Camera>();
        cam.orthographic=true;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.clear;
        cam.allowHDR=false;
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,8);
        cam.targetTexture=rt;
        try
        {
            for(int n=0;n<game.locks.Length;n++)
            {
                Render(cam,game.locks[n],game.lacquer);
                RenderTexture.active=rt;
                atlas.ReadPixels(new Rect(0,0,W,H),n%Columns*W,(rows-1-n/Columns)*H,false);
            }
            File.WriteAllBytes(Folder+"Miniatures.png",atlas.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=old;
            Object.DestroyImmediate(cam.gameObject);
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(atlas);
        }
        string path=Folder+"Miniatures.png";
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.maxTextureSize=4096;
        importer.npotScale=TextureImporterNPOTScale.ToNearest;
        importer.mipmapEnabled=false;
        importer.alphaIsTransparency=true;
        importer.filterMode=FilterMode.Bilinear;
        importer.crunchedCompression=false;
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.compressionQuality=100;
        importer.SaveAndReimport();
        game.miniatures=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        EditorSceneManager.SaveScene(scene);
    }

    static void Render(Camera cam,MoonGame.Lock asset,Shader shader)
    {
        var data=JsonUtility.FromJson<TableData>(asset.level.text);
        bool round=data.id=="orbit";
        Quaternion view=Quaternion.Euler(data.order>=9?12:19,data.order>=9?-15:-27,0);
        if(data.id=="auger")view=Quaternion.Euler(25,-40,0);
        var root=new GameObject(data.title);
        var bounds=new Bounds();
        for(int i=0;i<data.pieces.Length;i++)
        {
            var model=JsonUtility.FromJson<SolidData>(asset.pieces[i].text).MakeMesh("Preview");
            var part=new GameObject();
            part.transform.SetParent(root.transform);
            if(round && i>=2)part.transform.RotateAround(Vector3.right,Vector3.forward,i==2?90:i==4?180:0);
            var mat=new Material(shader);
            mat.color=StudioArt.Hex(data.pieces[i].color);
            mat.SetFloat("_Kind",i);
            mat.SetFloat("_Lock",data.order);
            part.AddComponent<MeshFilter>().sharedMesh=model;
            part.AddComponent<MeshRenderer>().sharedMaterial=mat;
            foreach(var v in model.vertices)bounds.Encapsulate(Quaternion.Inverse(view)*part.transform.TransformPoint(v));
        }
        cam.orthographicSize=1.065f*Mathf.Max(bounds.extents.y,bounds.extents.x*H/W);
        cam.transform.SetPositionAndRotation(view*(bounds.center-Vector3.forward*25),view);
        cam.Render();
        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            Object.DestroyImmediate(renderer.sharedMaterial);
            Object.DestroyImmediate(renderer.GetComponent<MeshFilter>().sharedMesh);
        }
        Object.DestroyImmediate(root);
    }
}
