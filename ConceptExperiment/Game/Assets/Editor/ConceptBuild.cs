using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ConceptBuild
{
    const string ScenePath = "Assets/Scenes/ConceptStage.unity";

    static void EnsureScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("ConceptApp");
        root.AddComponent<ConceptGame>();
#if INTERLOCK_QA
        root.AddComponent<ConceptProbe>();
#endif
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    public static void BuildIosSimulatorQa()
    {
        BuildIos("../Builds/iOS-Simulator", iOSSdkVersion.SimulatorSDK, true);
    }

    public static void BuildIosDevice()
    {
        BuildIos("../Builds/iOS-Device", iOSSdkVersion.DeviceSDK, false);
    }

    public static void BuildAndroidApk()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "studio.gecme.concept");
        PlayerSettings.productName = "Geçme Konsept";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "");
        EditorUserBuildSettings.buildAppBundle = false;

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("ConceptApp");
        root.AddComponent<ConceptGame>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        string outPath = "../Builds/Gecme-Konsept.apk";
        Directory.CreateDirectory("../Builds");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"Android APK build failed: {report.summary.result}");
        Debug.Log($"Concept Android APK succeeded -> {outPath}");
    }

    static void BuildIos(string outDir, iOSSdkVersion sdk, bool qa)
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "studio.gecme.concept");
        PlayerSettings.productName = "Geçme Konsept";
        PlayerSettings.iOS.sdkVersion = sdk;
        if (sdk == iOSSdkVersion.SimulatorSDK)
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.iOS, "");

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("ConceptApp");
        root.AddComponent<ConceptGame>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Directory.CreateDirectory(outDir);
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outDir,
            target = BuildTarget.iOS,
            options = BuildOptions.None,
            extraScriptingDefines = qa ? new[] { "INTERLOCK_QA" } : null,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"iOS build failed: {report.summary.result}");
        Debug.Log($"Concept iOS build succeeded -> {outDir} (QA={qa})");
    }
}
