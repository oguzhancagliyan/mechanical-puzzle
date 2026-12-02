using UnityEngine;
using UnityEngine.Rendering;

public static class StudioArt
{
    static readonly Color[] palette = {
        Hex("E9674F"), Hex("228783"), Hex("EBAF3E"),
        Hex("6A4C93"), Hex("2E8B57"), Hex("D1495B"),
        Hex("3E7CB1"), Hex("F2A104"), Hex("5B8E7D"),
        Hex("8E5572"), Hex("4C6A92"), Hex("C96F2E")
    };
    public static Color ColorOf(int index) => palette[Mathf.Clamp(index, 0, palette.Length - 1)];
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
        var m = Finish("Saten lake", ColorOf(i), .40f, .08f);
        m.EnableKeyword("_EMISSION");
        return m;
    }

    public static Material Anchor(Color color)
    {
        var m = Finish("Sabit gövde", color, .08f, 0f);
        m.EnableKeyword("_EMISSION");
        return m;
    }

    public static void Build(Camera lens)
    {
        lens.backgroundColor = Hex("F1EDE5");
        lens.allowHDR = false;
        lens.allowMSAA = true;
        QualitySettings.antiAliasing = 4;
        QualitySettings.pixelLightCount = 2;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowCascades = 2;
        QualitySettings.shadowDistance = 42f;
        QualitySettings.shadowProjection = ShadowProjection.CloseFit;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("D8DDE4");
        RenderSettings.ambientEquatorColor = Hex("A8B0B8");
        RenderSettings.ambientGroundColor = Hex("747A82");
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = Reflection();
        RenderSettings.reflectionIntensity = .64f;

        var key = new GameObject("Pencere ışığı").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.SetParent(lens.transform,false);
        key.transform.localRotation = Quaternion.Euler(28,-31,0);
        key.color = new Color(1f,.96f,.88f);
        key.intensity = 1.24f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.42f;
        key.shadowBias = 0.02f;
        key.shadowNormalBias = 0.28f;
        key.shadowNearPlane = 0.2f;
        RenderSettings.sun = key;
        var rim = new GameObject("Dolgu ışığı").AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.transform.SetParent(lens.transform,false);
        rim.transform.localRotation = Quaternion.Euler(-18,148,0);
        rim.color = new Color(.83f,.94f,1f);
        rim.intensity = .43f;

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

}
