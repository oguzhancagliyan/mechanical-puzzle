using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class StudioArt
{
    static readonly Color[] palette = { Hex("E9674F"), Hex("228783"), Hex("EBAF3E") };
    public static Color ColorOf(int index) => palette[index];
    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    static Material Finish(string name, Color color, float gloss, float metal = 0f)
    {
        var m = new Material(Resources.Load<Material>("StudioFinish")) { name = name, color = color };
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    public static Material Enamel(int i)
    {
        var m = Finish("Saten lake", palette[i], .40f, .08f);
        m.EnableKeyword("_EMISSION");
        return m;
    }

    public static void Build(Camera lens)
    {
        lens.backgroundColor = Hex("F2EFE7");
        lens.allowHDR = false;
        lens.allowMSAA = true;
        QualitySettings.antiAliasing = 4;
        QualitySettings.pixelLightCount = 2;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 38;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowCascades = 2;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("D8E2E6");
        RenderSettings.ambientEquatorColor = Hex("ADB3AF");
        RenderSettings.ambientGroundColor = Hex("86847B");
        RenderSettings.ambientIntensity = .85f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = Reflection();
        RenderSettings.reflectionIntensity = .64f;

        var key = new GameObject("Pencere ışığı").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.rotation = Quaternion.Euler(54, -34, 0);
        key.color = new Color(1f,.96f,.88f);
        key.intensity = 1.17f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = .48f;
        key.shadowBias = .035f;
        key.shadowNormalBias = .11f;
        RenderSettings.sun = key;
        var rim = new GameObject("Dolgu ışığı").AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.transform.rotation = Quaternion.Euler(28, 146, 0);
        rim.color = new Color(.83f,.94f,1f);
        rim.intensity = .43f;

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Sonsuz fon";
        floor.transform.position = new Vector3(0,-2.86f,0);
        floor.transform.localScale = Vector3.one * 70;
        Object.Destroy(floor.GetComponent<Collider>());
        floor.GetComponent<Renderer>().sharedMaterial = Finish("Keten", Hex("EAE7DC"), .12f);
        Disc("Alt bilezik", new [] {new Vector2(3.04f,-2.855f),new Vector2(3.10f,-2.82f),
             new Vector2(3.10f,-2.72f)}, Finish("Grafit", Hex("6F7975"), .30f));
        Disc("Seramik tabla", new [] {new Vector2(3.14f,-2.79f),new Vector2(3.23f,-2.77f),
             new Vector2(3.28f,-2.73f),new Vector2(3.30f,-2.68f),new Vector2(3.30f,-2.60f),
             new Vector2(3.28f,-2.56f),new Vector2(3.24f,-2.53f),new Vector2(3.18f,-2.505f)},
             Finish("Sırlı taş", Hex("E0DDD0"), .31f));
    }

    static Cubemap Reflection()
    {
        const int size = 32;
        var cube = new Cubemap(size, TextureFormat.RGBA32, true);
        for (int f=0; f<6; f++)
        {
            var pixels = new Color[size*size];
            for (int y=0; y<size; y++) for (int x=0; x<size; x++)
            {
                float u=(x+.5f)/size, v=(y+.5f)/size;
                float softbox = Mathf.Exp(-9f*(u-.38f)*(u-.38f) - 28f*(v-.7f)*(v-.7f));
                float level = f==2 ? .88f : f==3 ? .28f : .34f + .57f*softbox;
                pixels[y*size+x] = new Color(level,level*.995f,level*.97f);
            }
            cube.SetPixels(pixels,(CubemapFace)f);
        }
        cube.Apply(true,true);
        return cube;
    }

    static void Disc(string name, Vector2[] profile, Material material)
    {
        const int n=112;
        var v=new List<Vector3>(); var t=new List<int>();
        for (int j=0; j<profile.Length; j++) for(int i=0;i<n;i++)
        {
            float a=2*Mathf.PI*i/n;
            v.Add(new Vector3(profile[j].x*Mathf.Cos(a),profile[j].y,profile[j].x*Mathf.Sin(a)));
            if(j==0) continue;
            int lo=(j-1)*n+i, next=(j-1)*n+(i+1)%n;
            t.AddRange(new[]{lo,lo+n,next+n,lo,next+n,next});
        }
        // Separate cap vertices keep the top planar while the turned rim catches light.
        int start=v.Count;
        for(int i=0;i<n;i++) v.Add(v[(profile.Length-1)*n+i]);
        int center=v.Count;
        v.Add(Vector3.up*profile[profile.Length-1].y);
        for(int i=0;i<n;i++) t.AddRange(new[]{center,start+(i+1)%n,start+i});
        var m=new Mesh { name=name }; m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();
        var go=new GameObject(name);go.AddComponent<MeshFilter>().sharedMesh=m;
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
}
