using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Juego/Compilar EXE")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        // Material guardado para que el shader se incluya en el .exe
        if (!File.Exists("Assets/Resources/Base.mat"))
            AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/Resources/Base.mat");

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.runInBackground = true;
        var destino = EditorUserBuildSettings.activeBuildTarget;
        bool android = destino == BuildTarget.Android;
        if (android)
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.elauullido.minaonline");
            PlayerSettings.productName = "Mina Online";
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.buildAppBundle = false;
        }
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" },
            android ? "Build/MinaOnline.apk" : "Build/MinaOnline.exe",
            android ? BuildTarget.Android : BuildTarget.StandaloneWindows64, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
