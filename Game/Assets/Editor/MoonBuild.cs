using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// The experiment has its own scene, assets and save keys. It does not replace the Alpha startup scene.
public static class MoonBuild
{
    const string Folder = "Assets/MoonKey/";
    const string Scene = Folder+"Moon.unity";

    [MenuItem("Geçme/Ay Kapısı/Sahneyi hazırla")]
    public static void Prepare()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game = new GameObject("Ay Kapısı").AddComponent<MoonGame>();
        game.sky = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Sky.shader");
        game.lacquer = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Lacquer.shader");
        game.dawn = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Dawn.shader");
        game.bay = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"MoonBay.png");
        game.eclipse = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Eclipse.shader");
        game.eclipseBay = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"EclipseBay.png");
        game.relic = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Relic.shader");
        game.dawnTitle = AssetDatabase.LoadAssetAtPath<Font>(Folder+"CormorantGaramond-SemiBold.ttf");
        game.miniatures = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Miniatures.png");
        var ids = new[]{
            "dawn","eclipse","shadow","tide","maze","lantern","return","twins","mosaic","orbit",
            "echo","lift","cocoon","auger","duet",
            "kutup","kemer","sarkac","pusula","kervan",
            "kiragi","koz","mercan","kubbe","firtina",
            "buzul","sarnic","can","saat","safak",
            "usturlab","mercek","muhur","mahzen","kopru",
            "cini","kama","terazi","kule","dolunay",
            "emanet","nobet","iskele","medcezir","sedef",
            "yuva","civi","soket","mengene","hazne",
            "gezgin","kavsak","kosegen","labirent","sancak",
            "derin","kademe","esik","dehliz","mihrap",
            "galeri","sundurma","gecit","koridor","hisar",
            "makara","denge","kefe","askida","kantar",
            "percin","otekiyuz","bogum","ciftemuhur","janus",
            "halka","ilmek","zincir","kordugum","sonsuzluk",
            "kefekemer","salkim","dengekapi","salinim","terazitac",
            "ikizpercin","tersyuz","ayna","kilitliayna","kralkapi",
            "dugumyolu","buka","cengel","halat","burma",
            "rasat","goktasi","yildiztaci","aytac","yuzuncuay",
            "billur"
        };
        // 200-level scalable Master Biome backdrop pool: levels without a custom NN_slug.png
        // automatically share a curated museum backdrop (zero WebGL size bloat!).
        string[] biomePool = {
            "41_emanet", "04_tide", "14_auger", "23_mercan", "40_dolunay",
            "31_usturlab", "32_mercek", "34_mahzen", "35_kopru", "36_cini",
            "38_terazi", "39_kule", "26_buzul", "29_saat", "30_safak", "15_duet"
        };
        game.backdrops = new Texture2D[ids.Length];
        for (int i = 2; i < ids.Length; i++)
        {
            string texPath = Folder+"Backdrops/"+(i+1).ToString("00")+"_"+ids[i]+".png";
            if (!File.Exists(Path.GetFullPath(texPath)))
                texPath = Folder+"Backdrops/"+biomePool[(i - 40 + biomePool.Length * 4) % biomePool.Length]+".png";
            var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (imp != null && (imp.maxTextureSize != 2048 || imp.mipmapEnabled || imp.crunchedCompression || imp.textureCompression != TextureImporterCompression.CompressedHQ || imp.compressionQuality != 100 || imp.wrapMode != TextureWrapMode.Clamp || imp.npotScale != TextureImporterNPOTScale.ToNearest))
            {
                imp.maxTextureSize = 2048;
                imp.npotScale = TextureImporterNPOTScale.ToNearest;
                imp.mipmapEnabled = false;
                imp.crunchedCompression = false;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.compressionQuality = 100;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 4;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            game.backdrops[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }
        game.locks = Array.ConvertAll(ids, id => {
            string dir=Folder+"Art/"+id+"/";
            var level=AssetDatabase.LoadAssetAtPath<TextAsset>(dir+"Level.json");
            var pieces=new TextAsset[JsonUtility.FromJson<TableData>(level.text).pieces.Length];
            for(int i=0;i<pieces.Length;i++)pieces[i]=AssetDatabase.LoadAssetAtPath<TextAsset>(dir+"Piece"+i+".json");
            return new MoonGame.Lock { level=level, pieces=pieces };
        });
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"AppIcon.png");
        if(icon!=null)
        {
            var iconImp=AssetImporter.GetAtPath(Folder+"AppIcon.png") as TextureImporter;
            if(iconImp!=null && (iconImp.maxTextureSize!=1024 || iconImp.mipmapEnabled || iconImp.textureCompression!=TextureImporterCompression.Uncompressed || iconImp.alphaSource!=TextureImporterAlphaSource.None))
            {
                iconImp.maxTextureSize=1024;
                iconImp.mipmapEnabled=false;
                iconImp.textureCompression=TextureImporterCompression.Uncompressed;
                iconImp.alphaSource=TextureImporterAlphaSource.None;
                iconImp.SaveAndReimport();
                icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"AppIcon.png");
            }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        }
        EditorSceneManager.SaveScene(scene,Scene);
    }

    public static void Build()
    {
        var product=PlayerSettings.productName;
        var originalSdk=PlayerSettings.iOS.sdkVersion;
        var architecture=PlayerSettings.iOS.simulatorSdkArchitecture;
        var identifier=PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS);
        var androidId=PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
        var androidAab=EditorUserBuildSettings.buildAppBundle;
        var compression=PlayerSettings.WebGL.compressionFormat;
        var fallback=PlayerSettings.WebGL.decompressionFallback;
        try { BuildActiveTarget(); }
        finally
        {
            PlayerSettings.productName=product;
            PlayerSettings.iOS.sdkVersion=originalSdk;
            PlayerSettings.iOS.simulatorSdkArchitecture=architecture;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,identifier);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,androidId);
            EditorUserBuildSettings.buildAppBundle=androidAab;
            PlayerSettings.WebGL.compressionFormat=compression;
            PlayerSettings.WebGL.decompressionFallback=fallback;
            AssetDatabase.SaveAssets();
        }
    }

    static void BuildActiveTarget()
    {
        if (!File.Exists(Scene)) Prepare();
        var target=EditorUserBuildSettings.activeBuildTarget;
        string output=Path.GetFullPath("../Builds/MoonKey");
        Directory.CreateDirectory(output);
        string path;
        switch(target)
        {
            case BuildTarget.WebGL:
                path="Web";
                PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback=true;
                break;
            case BuildTarget.iOS:
                bool device=Array.IndexOf(Environment.GetCommandLineArgs(),"-moonDevice")>=0;
                PlayerSettings.iOS.sdkVersion=device?iOSSdkVersion.DeviceSDK:iOSSdkVersion.SimulatorSDK;
                if(!device)PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
                else PlayerSettings.productName="Moonclasp";
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS,"studio.gecme.moon");
                var appIcon=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"AppIcon.png");
                if(appIcon!=null)PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{appIcon},IconKind.Application);
                path=device?"Device":"Simulator";
                break;
            case BuildTarget.Android:
                bool aab=Array.IndexOf(Environment.GetCommandLineArgs(),"-moonAab")>=0;
                PlayerSettings.productName="Moonclasp";
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"app.moonclasp.game");
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
                EditorUserBuildSettings.buildAppBundle=aab;
                var androidIcon=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"AppIcon.png");
                if(androidIcon!=null)PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{androidIcon},IconKind.Application);
                path=aab?"Moonclasp.aab":"Moonclasp.apk";
                break;
            case BuildTarget.StandaloneOSX:
                PlayerSettings.productName="Moonclasp";
                path="Moonclasp.app";
                break;
            default: throw new InvalidOperationException("Use WebGL, Android, standalone macOS or iOS.");
        }
        var result=BuildPipeline.BuildPlayer(new[]{Scene},Path.Combine(output,path),target,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
        if(target==BuildTarget.WebGL)
            File.Copy("../tools/moon_web.html",Path.Combine(output,path,"index.html"),true);
    }
}
