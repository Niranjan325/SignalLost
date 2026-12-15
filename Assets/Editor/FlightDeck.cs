using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class FlightDeck
{
    const string ScenePath = "Assets/SignalLost.unity";
    static FlightDeck()
    {
        EditorApplication.delayCall += Setup;
    }

    static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("Kestrel | Flight deck").AddComponent<SignalLost>();
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.productName = "Signal Lost";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Signal Lost/Check mission")]
    static void Verify()
    {
        MissionChecks.Run();
        Debug.Log("Survival mission checks passed");
    }

    [MenuItem("Signal Lost/Build Mac app")]
    public static void Build()
    {
        BuildPipeline.BuildPlayer(new[]{ScenePath},"Build/SignalLost.app",BuildTarget.StandaloneOSX,BuildOptions.None);
    }
}

