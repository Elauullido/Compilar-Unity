using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    static void Guardado(string nombre, System.Action<Material> ajustar)
    {
        var ruta = "Assets/Resources/" + nombre + ".mat";
        if (File.Exists(ruta)) return;
        var m = new Material(Shader.Find("Standard"));
        if (ajustar != null) ajustar(m);
        AssetDatabase.CreateAsset(m, ruta);
    }

    // Icono propio: un candado sobre fondo oscuro
    static Texture2D Icono()
    {
        const int n = 256;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - 128, dy = y - 150;
                var c = new Color(0.05f, 0.05f, 0.06f);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 36 && r < 56 && y >= 150) c = new Color(0.6f, 0.58f, 0.54f);
                if (Mathf.Abs(dx) > 36 && Mathf.Abs(dx) < 56 && y > 125 && y < 150) c = new Color(0.6f, 0.58f, 0.54f);
                if (Mathf.Abs(dx) < 76 && y > 40 && y < 130) c = new Color(0.62f, 0.13f, 0.1f);
                if ((dx * dx + (y - 95) * (y - 95) < 196) || (Mathf.Abs(dx) < 6 && y > 62 && y < 95)) c = Color.black;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        File.WriteAllBytes("Assets/Icono.png", t.EncodeToPNG());
        AssetDatabase.ImportAsset("Assets/Icono.png");
        return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icono.png");
    }

    [MenuItem("Juego/Compilar")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        Guardado("Base", null);
        Guardado("Luz", m => { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", Color.white); });

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        // La niebla queda en la escena para que no se recorte del juego compilado
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "Elauullido";
        PlayerSettings.productName = "Cerrojo";
        PlayerSettings.runInBackground = true;
        PlayerSettings.stripEngineCode = false;
        // Sin pantalla de presentacion del motor
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Icono() }, IconKind.Any);
        PlayerSettings.Android.forceInternetPermission = true;

        var destino = EditorUserBuildSettings.activeBuildTarget;
        string salida = "Build/Cerrojo.exe";
        if (destino == BuildTarget.Android)
        {
            salida = "Build/Cerrojo.apk";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.elauullido.cerrojo");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.buildAppBundle = false;
        }
        else if (destino == BuildTarget.StandaloneLinux64) salida = "Build/Cerrojo";
        else PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, salida, destino, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
