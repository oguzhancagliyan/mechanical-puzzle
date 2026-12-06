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

    static Texture2D stoneAlbedo, stoneBump, woodAlbedo, woodBump;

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

    // Crisp satin lacquer finish for movable interlocking pieces — distinct sheen vs matte stone/wood anchors.
    public static Material Enamel(int i)
    {
        var m = Finish("Saten lake", ColorOf(i), .62f, .06f);
        m.EnableKeyword("_EMISSION");
        return m;
    }

    // Tactile matte stone or brushed timber finish for immovable fixed frames.
    public static Material Anchor(Color color, bool isWood = false)
    {
        EnsureAnchorTextures();
        var m = Finish(isWood ? "Ahşap gövde" : "Taş gövde", color, .06f, 0f);
        m.mainTexture = isWood ? woodAlbedo : stoneAlbedo;
        m.SetTexture("_BumpMap", isWood ? woodBump : stoneBump);
        m.SetFloat("_BumpScale", isWood ? 0.58f : 0.72f);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_EMISSION");
        return m;
    }

    static float Hash2(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
        }
    }

    static float ValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int ix0 = ((x0 % period) + period) % period;
        int iy0 = ((y0 % period) + period) % period;
        int ix1 = (ix0 + 1) % period;
        int iy1 = (iy0 + 1) % period;
        float a = Hash2(ix0, iy0, seed), b = Hash2(ix1, iy0, seed);
        float c = Hash2(ix0, iy1, seed), d = Hash2(ix1, iy1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static Texture2D BuildBumpFromHeight(float[,] height, int size, float strength)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float hl = height[(x - 1 + size) % size, y];
            float hr = height[(x + 1) % size, y];
            float hd = height[x, (y - 1 + size) % size];
            float hu = height[x, (y + 1) % size];
            Vector3 n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
            px[y * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
        }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return tex;
    }

    static void EnsureAnchorTextures()
    {
        if (stoneAlbedo != null && woodAlbedo != null) return;
        const int S = 128;

        // 1. Honed porous stone (travertine mineral flecks + subtle recessed micro-pores)
        stoneAlbedo = new Texture2D(S, S, TextureFormat.RGBA32, true);
        stoneAlbedo.wrapMode = TextureWrapMode.Repeat;
        stoneAlbedo.filterMode = FilterMode.Bilinear;
        var sHeight = new float[S, S];
        var sPx = new Color[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (float)x / S, v = (float)y / S;
            float n1 = ValueNoise(u * 8f, v * 8f, 8, 11);
            float n2 = ValueNoise(u * 24f, v * 24f, 24, 23);
            float n3 = ValueNoise(u * 48f, v * 48f, 48, 37);
            float strata = Mathf.Sin((v * 6f + n1 * 1.1f) * Mathf.PI * 2f) * 0.045f;
            float poreRaw = ValueNoise(u * 32f, v * 16f, 32, 53);
            float pore = poreRaw < 0.16f ? -(0.16f - poreRaw) * 1.55f : 0f;
            float shade = Mathf.Clamp(0.95f + (n1 - 0.5f) * 0.16f + (n2 - 0.5f) * 0.12f + (n3 - 0.5f) * 0.08f + strata + pore, 0.58f, 1.06f);
            sHeight[x, y] = shade;
            sPx[y * S + x] = new Color(shade, shade * 0.992f, shade * 0.978f, 1f);
        }
        stoneAlbedo.SetPixels(sPx);
        stoneAlbedo.Apply(true, true);
        stoneBump = BuildBumpFromHeight(sHeight, S, 3.6f);

        // 2. Brushed architectural wood grain (calm organic timber fibers & warm bands)
        woodAlbedo = new Texture2D(S, S, TextureFormat.RGBA32, true);
        woodAlbedo.wrapMode = TextureWrapMode.Repeat;
        woodAlbedo.filterMode = FilterMode.Bilinear;
        var wHeight = new float[S, S];
        var wPx = new Color[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (float)x / S, v = (float)y / S;
            float warp = ValueNoise(u * 4f, v * 4f, 4, 71) * 0.55f + ValueNoise(u * 12f, v * 6f, 12, 83) * 0.18f;
            float ring = Mathf.Sin((u * 9f + warp * 2.2f) * Mathf.PI * 2f);
            float band = (ring * 0.5f + 0.5f);
            band = band * band * 0.22f;
            float fiber = (ValueNoise(u * 64f, v * 8f, 64, 97) - 0.5f) * 0.14f;
            float vesselRaw = ValueNoise(u * 48f, v * 12f, 48, 109);
            float vessel = vesselRaw < 0.12f ? -(0.12f - vesselRaw) * 1.15f : 0f;
            float shade = Mathf.Clamp(0.84f + band + fiber + vessel, 0.56f, 1.06f);
            wHeight[x, y] = shade;
            wPx[y * S + x] = new Color(shade * 1.01f, shade * 0.985f, shade * 0.945f, 1f);
        }
        woodAlbedo.SetPixels(wPx);
        woodAlbedo.Apply(true, true);
        woodBump = BuildBumpFromHeight(wHeight, S, 3.2f);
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
        RenderSettings.reflectionIntensity = .70f;

        var key = new GameObject("Pencere ışığı").AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.SetParent(lens.transform, false);
        key.transform.localRotation = Quaternion.Euler(28, -31, 0);
        key.color = new Color(1f, .96f, .88f);
        key.intensity = 1.24f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.42f;
        key.shadowBias = 0.02f;
        key.shadowNormalBias = 0.28f;
        key.shadowNearPlane = 0.2f;
        RenderSettings.sun = key;
        var rim = new GameObject("Dolgu ışığı").AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.transform.SetParent(lens.transform, false);
        rim.transform.localRotation = Quaternion.Euler(-18, 148, 0);
        rim.color = new Color(.83f, .94f, 1f);
        rim.intensity = .44f;
    }

    static Cubemap Reflection()
    {
        const int size = 32;
        var cube = new Cubemap(size, TextureFormat.RGBA32, true);
        for (int f = 0; f < 6; f++)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                float softbox = Mathf.Exp(-9f * (u - .38f) * (u - .38f) - 28f * (v - .7f) * (v - .7f));
                float level = f == 2 ? .90f : f == 3 ? .28f : .34f + .58f * softbox;
                pixels[y * size + x] = new Color(level, level * .995f, level * .97f);
            }
            cube.SetPixels(pixels, (CubemapFace)f);
        }
        cube.Apply(true, true);
        return cube;
    }
}
