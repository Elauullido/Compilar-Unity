using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    static Texture2D Imagen(string ruta)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    // Icono, nombre y pantalla de carga propios
    static void Apariencia()
    {
        Imagen("Assets/Resources/logo.png");
        Imagen("Assets/Resources/mascota.png");
        var portada = Imagen("Assets/Resources/portada.png");
        var icono = Imagen("Assets/Arte/icono.png");
        var frente = Imagen("Assets/Arte/icono_frente.png");
        var atras = Imagen("Assets/Arte/icono_fondo.png");

        PlayerSettings.companyName = "Elauullido";
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);

        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
        {
            foreach (var tipo in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var iconos = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, tipo);
                foreach (var i in iconos)
                    if (i.maxLayerCount >= 2) i.SetTextures(atras, frente); else i.SetTextures(icono);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, tipo, iconos);
            }
            // imagen que Android muestra mientras arranca el motor
            var s = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var imagen = s.FindProperty("androidSplashScreen");
            if (imagen != null) { imagen.objectReferenceValue = portada; s.ApplyModifiedProperties(); }
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Juego/Compilar")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.productName = "Doblacho";
        PlayerSettings.runInBackground = true;
        var destino = EditorUserBuildSettings.activeBuildTarget;
        bool android = destino == BuildTarget.Android;
        if (android)
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.elauullido.doblacho");
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.buildAppBundle = false;
        }
        else
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
        }
        Apariencia();
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" },
            android ? "Build/Doblacho.apk" : destino == BuildTarget.StandaloneLinux64 ? "Build/Doblacho.x86_64" : "Build/Doblacho.exe",
            destino, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
