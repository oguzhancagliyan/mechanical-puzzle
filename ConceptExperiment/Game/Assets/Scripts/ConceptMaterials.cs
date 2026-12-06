using System;
using UnityEngine;

// Procedural museum-grade PBR material & studio environment library for the Final Concept Experiment.
// Zero paid assets, 100% self-contained procedural albedo, tangent-space normal, smoothness/metallic maps,
// and custom studio softbox reflection cubemap so machined brass, gunmetal steel, walnut, and travertine
// read as tangible physical objects under real-time mobile PBR lighting.
public static class ConceptMaterials
{
    public enum Theme
    {
        Mechanism,
        SecretBox,
        AncientSeal,
    }

    public struct ThemePalette
    {
        public Color SkyTop;
        public Color SkyHorizon;
        public Color PedestalColor;
        public Color KeyLightColor;
        public float KeyLightIntensity;
        public Color RimLightColor;
        public float RimLightIntensity;
        public Color BounceLightColor;
        public float BounceLightIntensity;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public Color HudTextPrimary;
        public Color HudTextMuted;
        public Color HudGlassBg;
        public Color HudGlassBorder;
        public Color HudAccent;
        public bool DarkTheme;
    }

    static Cubemap cachedEnv;
    static Texture2D texMetalNormal, texMetalAlbedo, texWoodNormal, texWoodAlbedo, texStoneNormal, texStoneAlbedo, texCeramicNormal;

    public static ThemePalette PaletteFor(Theme theme)
    {
        switch (theme)
        {
            case Theme.SecretBox:
                return new ThemePalette
                {
                    SkyTop = Hex(0x16120E),
                    SkyHorizon = Hex(0x28211A),
                    PedestalColor = Hex(0x14100D),
                    KeyLightColor = Hex(0xFFF0D9),
                    KeyLightIntensity = 1.68f,
                    RimLightColor = Hex(0xBFD2E8),
                    RimLightIntensity = 0.88f,
                    BounceLightColor = Hex(0xB8875A),
                    BounceLightIntensity = 0.46f,
                    AmbientSky = Hex(0x473D34),
                    AmbientEquator = Hex(0x2E2620),
                    AmbientGround = Hex(0x1A1511),
                    HudTextPrimary = Hex(0xF3ECE2),
                    HudTextMuted = Hex(0xA6998A),
                    HudGlassBg = new Color(0.11f, 0.09f, 0.08f, 0.68f),
                    HudGlassBorder = new Color(0.84f, 0.74f, 0.58f, 0.24f),
                    HudAccent = Hex(0xD2AA5E),
                    DarkTheme = true,
                };

            case Theme.AncientSeal:
                return new ThemePalette
                {
                    SkyTop = Hex(0xD8CEBC),
                    SkyHorizon = Hex(0xEDE6D9),
                    PedestalColor = Hex(0xC9BEA9),
                    KeyLightColor = Hex(0xFFF6E6),
                    KeyLightIntensity = 1.48f,
                    RimLightColor = Hex(0xDAE6F2),
                    RimLightIntensity = 0.65f,
                    BounceLightColor = Hex(0xD9C7AA),
                    BounceLightIntensity = 0.42f,
                    AmbientSky = Hex(0xCFC5B4),
                    AmbientEquator = Hex(0xB9AD9A),
                    AmbientGround = Hex(0x8E8271),
                    HudTextPrimary = Hex(0x25211C),
                    HudTextMuted = Hex(0x6E655A),
                    HudGlassBg = new Color(0.95f, 0.92f, 0.87f, 0.78f),
                    HudGlassBorder = new Color(0.24f, 0.20f, 0.16f, 0.18f),
                    HudAccent = Hex(0x9C553A),
                    DarkTheme = false,
                };

            default: // Mechanism (Watchmaker's Lock)
                return new ThemePalette
                {
                    SkyTop = Hex(0x12151A),
                    SkyHorizon = Hex(0x222731),
                    PedestalColor = Hex(0x12151A),
                    KeyLightColor = Hex(0xFFF3E2),
                    KeyLightIntensity = 1.75f,
                    RimLightColor = Hex(0xB8D4F5),
                    RimLightIntensity = 1.02f,
                    BounceLightColor = Hex(0x9C8668),
                    BounceLightIntensity = 0.45f,
                    AmbientSky = Hex(0x424954),
                    AmbientEquator = Hex(0x2A2F38),
                    AmbientGround = Hex(0x16191F),
                    HudTextPrimary = Hex(0xEFF1F5),
                    HudTextMuted = Hex(0x939BA8),
                    HudGlassBg = new Color(0.10f, 0.12f, 0.15f, 0.72f),
                    HudGlassBorder = new Color(0.84f, 0.72f, 0.46f, 0.26f),
                    HudAccent = Hex(0xD4AE60),
                    DarkTheme = true,
                };
        }
    }

    public static void ApplyStudioEnvironment(Theme theme)
    {
        var p = PaletteFor(theme);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = p.AmbientSky;
        RenderSettings.ambientEquatorColor = p.AmbientEquator;
        RenderSettings.ambientGroundColor = p.AmbientGround;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = StudioReflectionCubemap();
        RenderSettings.reflectionIntensity = theme == Theme.AncientSeal ? 0.82f : 1.15f;
    }

    public static Material[] PieceMaterials(Theme theme, int pieceIdx, bool isAnchor)
    {
        EnsureTextures();
        if (theme == Theme.Mechanism)
        {
            if (isAnchor)
            {
                // Sandblasted dark gunmetal steel casing + machined brass corner bolts & trim
                var body = MakePbr(Hex(0x313740), 0.76f, 0.40f, texMetalAlbedo, texMetalNormal, 0.24f, 2.2f);
                var acc = MakePbr(Hex(0xCFA85A), 0.90f, 0.72f, texMetalAlbedo, texMetalNormal, 0.12f, 3.0f);
                return new[] { body, acc };
            }
            Color[] metals = { Hex(0xCEA654), Hex(0xB86A45), Hex(0xA4AEBA), Hex(0x45607D), Hex(0xD9C28A) };
            Color[] rails = { Hex(0x2A3038), Hex(0xC2C9D2), Hex(0xD4AF62), Hex(0xD4AF62), Hex(0x362B22) };
            int k = (pieceIdx - 1 + metals.Length) % metals.Length;
            var mBody = MakePbr(metals[k], 0.86f, 0.66f, texMetalAlbedo, texMetalNormal, 0.20f, 2.4f);
            var mAcc = MakePbr(rails[k], 0.88f, 0.74f, texMetalAlbedo, texMetalNormal, 0.10f, 3.0f);
            return new[] { mBody, mAcc };
        }

        if (theme == Theme.SecretBox)
        {
            if (isAnchor)
            {
                // Deep oiled American walnut casing + flush-mounted satin brass corner brackets
                var body = MakePbr(Hex(0x523726), 0.05f, 0.40f, texWoodAlbedo, texWoodNormal, 0.48f, 1.8f);
                var acc = MakePbr(Hex(0xCCA556), 0.90f, 0.72f, texMetalAlbedo, texMetalNormal, 0.12f, 3.0f);
                return new[] { body, acc };
            }
            // Authentic Japanese marquetry wood species + final concealed brass key
            Color[] woods = { Hex(0xC99F68), Hex(0x8C4B35), Hex(0xD8C39E), Hex(0x3A312B), Hex(0xCFA754) };
            Color[] inlays = { Hex(0x452F20), Hex(0xD4AE60), Hex(0x523827), Hex(0xCFA85A), Hex(0x3B2A1E) };
            int k = (pieceIdx - 1 + woods.Length) % woods.Length;
            bool isBrassKey = (k == 4);
            var wBody = isBrassKey
                ? MakePbr(woods[k], 0.88f, 0.70f, texMetalAlbedo, texMetalNormal, 0.18f, 2.5f)
                : MakePbr(woods[k], 0.04f, 0.46f, texWoodAlbedo, texWoodNormal, 0.40f, 2.0f);
            var wAcc = MakePbr(inlays[k], isBrassKey ? 0.12f : 0.84f, isBrassKey ? 0.42f : 0.68f,
                texMetalAlbedo, texMetalNormal, 0.14f, 2.8f);
            return new[] { wBody, wAcc };
        }

        // AncientSeal (Travertine + Ceramic + Antique Bronze)
        if (isAnchor)
        {
            var body = MakePbr(Hex(0xCFC4B2), 0.02f, 0.24f, texStoneAlbedo, texStoneNormal, 0.56f, 1.8f);
            var acc = MakePbr(Hex(0x7B603F), 0.82f, 0.52f, texMetalAlbedo, texMetalNormal, 0.24f, 2.5f);
            return new[] { body, acc };
        }
        Color[] seals = { Hex(0x335875), Hex(0xAD563C), Hex(0x567B6B), Hex(0x3A3E44), Hex(0xA6814D) };
        float[] smooth = { 0.76f, 0.34f, 0.68f, 0.44f, 0.58f };
        float[] metallic = { 0.08f, 0.03f, 0.06f, 0.10f, 0.84f };
        int s = (pieceIdx - 1 + seals.Length) % seals.Length;
        bool isStone = (s == 1 || s == 3);
        bool isBronze = (s == 4);
        var sBody = MakePbr(seals[s], metallic[s], smooth[s],
            isBronze ? texMetalAlbedo : (isStone ? texStoneAlbedo : texMetalAlbedo),
            isBronze ? texMetalNormal : (isStone ? texStoneNormal : texCeramicNormal),
            isStone ? 0.38f : 0.18f, 2.0f);
        var sAcc = MakePbr(isBronze ? Hex(0x34373D) : Hex(0x9E7B4A), 0.82f, 0.56f, texMetalAlbedo, texMetalNormal, 0.18f, 2.8f);
        return new[] { sBody, sAcc };
    }

    public static Material PedestalMaterial(Theme theme)
    {
        EnsureTextures();
        var p = PaletteFor(theme);
        var mat = MakePbr(p.PedestalColor, 0.05f, theme == Theme.AncientSeal ? 0.22f : 0.28f,
            texStoneAlbedo, texStoneNormal, 0.16f, 0.45f);
        return mat;
    }

    public static Material GuideRailMaterial(Theme theme)
    {
        var mat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color"));
        mat.color = theme == Theme.AncientSeal
            ? new Color(0.55f, 0.32f, 0.18f, 0.82f)
            : new Color(0.88f, 0.74f, 0.44f, 0.86f);
        return mat;
    }

    static Material MakePbr(Color tint, float metallic, float smoothness, Texture2D albedo, Texture2D normal, float bumpScale, float tile)
    {
        Shader sh = Shader.Find("Standard");
        Material baseMat = Resources.Load<Material>("StudioFinish");
        Material m = baseMat != null ? new Material(baseMat) : new Material(sh);
        m.shader = sh;
        m.color = tint;
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Glossiness", smoothness);
        m.SetTexture("_MainTex", albedo);
        m.SetTextureScale("_MainTex", new Vector2(tile, tile));
        m.SetTexture("_BumpMap", normal);
        m.SetTextureScale("_BumpMap", new Vector2(tile, tile));
        m.SetFloat("_BumpScale", bumpScale);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        return m;
    }

    static void EnsureTextures()
    {
        if (texMetalAlbedo != null) return;
        BuildBrushedMetal(256, out texMetalAlbedo, out texMetalNormal);
        BuildWalnutWood(256, out texWoodAlbedo, out texWoodNormal);
        BuildTravertineStone(256, out texStoneAlbedo, out texStoneNormal);
        BuildCeramicNormal(128, out texCeramicNormal);
    }

    static Cubemap StudioReflectionCubemap()
    {
        if (cachedEnv != null) return cachedEnv;
        const int S = 64;
        var cm = new Cubemap(S, TextureFormat.RGBA32, true);
        CubemapFace[] faces =
        {
            CubemapFace.PositiveX, CubemapFace.NegativeX,
            CubemapFace.PositiveY, CubemapFace.NegativeY,
            CubemapFace.PositiveZ, CubemapFace.NegativeZ,
        };
        Vector3 keyDir = new Vector3(0.55f, 0.70f, 0.45f).normalized;
        Vector3 rimDir = new Vector3(-0.72f, 0.38f, -0.58f).normalized;
        Vector3 topStrip = new Vector3(-0.15f, 0.94f, 0.30f).normalized;

        for (int fi = 0; fi < 6; fi++)
        {
            var cols = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2f - 1f;
                float v = (y + 0.5f) / S * 2f - 1f;
                Vector3 d = FaceDir(faces[fi], u, v).normalized;

                // Architectural studio gradient: dark gallery walls + subtle warm floor bounce
                float h = Mathf.Clamp01(d.y * 0.5f + 0.5f);
                Color c = Color.Lerp(new Color(0.08f, 0.08f, 0.09f), new Color(0.24f, 0.26f, 0.30f), h);

                // Large warm key softbox panel (gives broad satin highlights on curved bevels!)
                float kd = Mathf.Clamp01(Vector3.Dot(d, keyDir));
                float keyBox = Mathf.SmoothStep(0.76f, 0.91f, kd);
                c += new Color(1.45f, 1.32f, 1.12f) * keyBox;

                // Cool narrow architectural rim softbox strip
                float rd = Mathf.Clamp01(Vector3.Dot(d, rimDir));
                float rimBox = Mathf.SmoothStep(0.84f, 0.95f, rd);
                c += new Color(0.85f, 1.05f, 1.32f) * rimBox;

                // Overhead subtle soft diffuser
                float td = Mathf.Clamp01(Vector3.Dot(d, topStrip));
                float topBox = Mathf.SmoothStep(0.80f, 0.96f, td);
                c += new Color(0.58f, 0.56f, 0.54f) * topBox;

                // Crisp architectural horizon band so vertical chamfers gleam sharply
                float horizon = Mathf.Exp(-Mathf.Pow((d.y - 0.06f) * 5.5f, 2f));
                c += new Color(0.22f, 0.21f, 0.20f) * horizon;

                c.a = 1f;
                cols[y * S + x] = c;
            }
            cm.SetPixels(cols, faces[fi]);
        }
        cm.Apply(true);
        cachedEnv = cm;
        return cm;
    }

    static Vector3 FaceDir(CubemapFace face, float u, float v)
    {
        switch (face)
        {
            case CubemapFace.PositiveX: return new Vector3(1, -v, -u);
            case CubemapFace.NegativeX: return new Vector3(-1, -v, u);
            case CubemapFace.PositiveY: return new Vector3(u, 1, v);
            case CubemapFace.NegativeY: return new Vector3(u, -1, -v);
            case CubemapFace.PositiveZ: return new Vector3(u, -v, 1);
            default: return new Vector3(-u, -v, -1);
        }
    }

    static void BuildBrushedMetal(int n, out Texture2D albedo, out Texture2D normal)
    {
        float[] h = new float[n * n];
        var cols = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            float streak = Hash(y * 19 + 7) * 0.55f + Hash(y * 53 + 13) * 0.45f;
            for (int x = 0; x < n; x++)
            {
                float fine = ValueNoise(x * 0.06f, y * 0.85f, 11);
                float micro = ValueNoise(x * 0.35f, y * 0.35f, 29);
                float val = streak * 0.45f + fine * 0.40f + micro * 0.15f;
                h[y * n + x] = val;
                float tone = Mathf.Lerp(0.88f, 1.05f, val);
                cols[y * n + x] = new Color(tone, tone, tone, 1f);
            }
        }
        albedo = MakeTex(n, cols, true);
        normal = HeightToNormal(n, h, 1.4f);
    }

    static void BuildWalnutWood(int n, out Texture2D albedo, out Texture2D normal)
    {
        float[] h = new float[n * n];
        var cols = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float fx = (float)x / n;
            float fy = (float)y / n;
            float warp = ValueNoise(fx * 5f, fy * 3f, 41) * 0.42f + ValueNoise(fx * 11f, fy * 7f, 67) * 0.14f;
            float rings = Mathf.Sin((fx * 14f + warp * 5.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float fiber = ValueNoise(fx * 42f, fy * 6f, 89);
            float pore = ValueNoise(fx * 64f, fy * 14f, 103);
            float vessel = pore < 0.18f ? -0.35f : 0f;
            float val = Mathf.Clamp01(rings * 0.58f + fiber * 0.32f + 0.10f + vessel);
            h[y * n + x] = val;
            float r = Mathf.Lerp(0.68f, 1.06f, val);
            float g = Mathf.Lerp(0.64f, 1.03f, val);
            float b = Mathf.Lerp(0.60f, 0.98f, val);
            cols[y * n + x] = new Color(r, g, b, 1f);
        }
        albedo = MakeTex(n, cols, true);
        normal = HeightToNormal(n, h, 2.4f);
    }

    static void BuildTravertineStone(int n, out Texture2D albedo, out Texture2D normal)
    {
        float[] h = new float[n * n];
        var cols = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float fx = (float)x / n;
            float fy = (float)y / n;
            float strata = ValueNoise(fx * 4f, fy * 18f, 131) * 0.55f + ValueNoise(fx * 10f, fy * 36f, 157) * 0.25f;
            float mineral = ValueNoise(fx * 28f, fy * 28f, 191) * 0.20f;
            float pitNoise = ValueNoise(fx * 16f, fy * 46f, 223);
            float pit = pitNoise < 0.14f ? -0.45f : 0f;
            float val = Mathf.Clamp01(strata + mineral + pit);
            h[y * n + x] = val;
            float tone = Mathf.Lerp(0.76f, 1.05f, val);
            cols[y * n + x] = new Color(tone, tone * 0.99f, tone * 0.96f, 1f);
        }
        albedo = MakeTex(n, cols, true);
        normal = HeightToNormal(n, h, 2.8f);
    }

    static void BuildCeramicNormal(int n, out Texture2D normal)
    {
        float[] h = new float[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float fx = (float)x / n;
            float fy = (float)y / n;
            h[y * n + x] = ValueNoise(fx * 8f, fy * 8f, 251) * 0.7f + ValueNoise(fx * 22f, fy * 22f, 277) * 0.3f;
        }
        normal = HeightToNormal(n, h, 0.75f);
    }

    static Texture2D MakeTex(int n, Color[] cols, bool srgb)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true, !srgb);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        t.SetPixels(cols);
        t.Apply(true);
        return t;
    }

    static Texture2D HeightToNormal(int n, float[] h, float strength)
    {
        var cols = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float hl = h[y * n + ((x - 1 + n) % n)];
            float hr = h[y * n + ((x + 1) % n)];
            float hd = h[((y - 1 + n) % n) * n + x];
            float hu = h[((y + 1) % n) * n + x];
            Vector3 nor = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
            cols[y * n + x] = new Color(nor.x * 0.5f + 0.5f, nor.y * 0.5f + 0.5f, nor.z * 0.5f + 0.5f, 1f);
        }
        return MakeTex(n, cols, false);
    }

    static float ValueNoise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x);
        int yi = Mathf.FloorToInt(y);
        float tx = x - xi;
        float ty = y - yi;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        float a = Hash2(xi, yi, seed);
        float b = Hash2(xi + 1, yi, seed);
        float c = Hash2(xi, yi + 1, seed);
        float d = Hash2(xi + 1, yi + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    static float Hash(int v)
    {
        unchecked
        {
            uint x = (uint)v * 747796405u + 2891336453u;
            x = ((x >> ((int)(x >> 28) + 4)) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x & 0xFFFFu) / 65535f;
        }
    }

    static float Hash2(int x, int y, int seed)
    {
        return Hash((x & 255) * 374761 + (y & 255) * 668265 + seed * 9187);
    }

    static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
