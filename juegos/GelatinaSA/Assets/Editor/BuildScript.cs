using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Juego/Compilar")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        // Material guardado para que el shader se incluya en la compilacion
        if (!File.Exists("Assets/Resources/Base.mat"))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/Resources/Base.mat");

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "Elauullido";
        PlayerSettings.productName = "Gelatina SA";
        PlayerSettings.runInBackground = true;
        // Las primitivas se crean por codigo: no quitar clases del motor
        PlayerSettings.stripEngineCode = false;

        var destino = EditorUserBuildSettings.activeBuildTarget;
        string salida = "Build/GelatinaSA.exe";
        if (destino == BuildTarget.Android)
        {
            salida = "Build/GelatinaSA.apk";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.elauullido.gelatinasa");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.buildAppBundle = false;
        }
        else if (destino == BuildTarget.StandaloneLinux64) salida = "Build/GelatinaSA";
        else { PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; }

        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, salida, destino, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
