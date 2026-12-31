using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "Elauullido";
        PlayerSettings.productName = "Corta y Pega";
        PlayerSettings.runInBackground = true;
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;

        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var destino = EditorUserBuildSettings.activeBuildTarget;
        var salida = destino == BuildTarget.StandaloneLinux64 ? "Build/CortaYPega" : "Build/CortaYPega.exe";
        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, salida, destino, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
