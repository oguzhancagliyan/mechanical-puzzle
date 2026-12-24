using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PrototypeBuild
{
    const string ScenePath = "Assets/Scenes/UcluKilit.unity";

    public static void Prepare()
    {
        const string finish="Assets/Resources/StudioFinish.mat";
        if(!File.Exists(finish))
        {
            var template=new Material(Shader.Find("Standard")) {name="Studio finish"};
            template.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(template,finish);
        }
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Üçlü kilit").AddComponent<InterlockGame>();
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="Gecme Studio";
        PlayerSettings.productName="Geçme";
        PlayerSettings.bundleVersion="0.1.0";
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.statusBarHidden=true;
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Brand/Gecme.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
        PlayerSettings.defaultScreenWidth=520;
        PlayerSettings.defaultScreenHeight=780;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        foreach(var target in new[]{NamedBuildTarget.Standalone,NamedBuildTarget.iOS,NamedBuildTarget.Android})
            PlayerSettings.SetApplicationIdentifier(target,"studio.gecme.interlock");
        foreach (var path in Directory.GetFiles("Assets/Resources/Thumbnails", "*.png"))
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && (imp.mipmapEnabled || imp.wrapMode != TextureWrapMode.Clamp || imp.textureCompression != TextureImporterCompression.Uncompressed))
            {
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }
        AssetDatabase.SaveAssets();
    }

    public static void Mac() => Build(BuildTarget.StandaloneOSX,"Geçme.app");
    public static void Android()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
        EditorUserBuildSettings.buildAppBundle=false;
        Build(BuildTarget.Android,"Gecme.apk");
    }
    public static void iPhone()
    {
        PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;
        Build(BuildTarget.iOS,"iOS-Device");
    }

    public static void WebGL()
    {
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true;
        PlayerSettings.WebGL.dataCaching=true;
        Build(BuildTarget.WebGL,"AlphaWeb");
    }

    public static void Simulator()
    {
        var originalSdk=PlayerSettings.iOS.sdkVersion;
        var originalArchitecture=PlayerSettings.iOS.simulatorSdkArchitecture;
        PlayerSettings.iOS.sdkVersion=iOSSdkVersion.SimulatorSDK;
        PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
        try {Build(BuildTarget.iOS,"iOS-Simulator");}
        finally
        {
            PlayerSettings.iOS.sdkVersion=originalSdk;
            PlayerSettings.iOS.simulatorSdkArchitecture=originalArchitecture;
            AssetDatabase.SaveAssets();
        }
    }

    static void Build(BuildTarget target,string file)
    {
        Prepare();
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds"));
        string overrideDir=Environment.GetEnvironmentVariable("GECME_BUILD_DIR");
        if (!string.IsNullOrEmpty(overrideDir)) dir=Path.GetFullPath(overrideDir);
        Directory.CreateDirectory(dir);
        var options=new BuildPlayerOptions{scenes=new[]{ScenePath},target=target,
            locationPathName=Path.Combine(dir,file),options=BuildOptions.None};
        var defines = new System.Collections.Generic.List<string>();
        if(Environment.GetEnvironmentVariable("GECME_QA_BUILD")=="1")
            defines.Add("INTERLOCK_QA");
        if(Environment.GetEnvironmentVariable("GECME_DEV_TOOLS")=="1")
            defines.Add("GECME_DEV_TOOLS");
        if(defines.Count>0)
            options.extraScriptingDefines=defines.ToArray();
        var report=BuildPipeline.BuildPlayer(options);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
        Debug.Log("PLAYABLE "+report.summary.outputPath);
    }
}
