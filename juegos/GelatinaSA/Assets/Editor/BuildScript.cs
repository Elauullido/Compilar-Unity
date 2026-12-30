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
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, ruta);
    }

    static Texture2D Imagen(string ruta)
    {
        AssetDatabase.ImportAsset(ruta);
        var i = (TextureImporter)AssetImporter.GetAtPath(ruta);
        i.textureType = TextureImporterType.Default;
        i.npotScale = TextureImporterNPOTScale.None;
        i.mipmapEnabled = false;
        i.alphaIsTransparency = true;
        i.wrapMode = TextureWrapMode.Clamp;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    // Icono propio y sin la pantalla de "Made with Unity"
    static void Marca(BuildTarget destino)
    {
        Imagen("Assets/Resources/Logo.png");
        var icono = Imagen("Assets/Iconos/icono.png");
        var fondo = Imagen("Assets/Iconos/fondo.png");
        var frente = Imagen("Assets/Iconos/frente.png");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);
        if (destino == BuildTarget.Android)
            foreach (var tipo in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var iconos = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, tipo);
                foreach (var i in iconos)
                    if (i.maxLayerCount > 1) i.SetTextures(fondo, frente);
                    else i.SetTexture(icono);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, tipo, iconos);
            }
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        Debug.Log("Pantalla de Unity activa: " + PlayerSettings.SplashScreen.show);
    }

    [MenuItem("Juego/Compilar")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        // Materiales guardados para que sus variantes de shader se incluyan
        Guardado("Base", null);
        Guardado("Relieve", m => { m.SetTexture("_BumpMap", Texture2D.normalTexture); m.EnableKeyword("_NORMALMAP"); });
        Guardado("Luz", m => { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", Color.white); });
        Guardado("Vidrio", m =>
        {
            m.SetFloat("_Mode", 3);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        });

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Main.unity");

        PlayerSettings.companyName = "Elauullido";
        PlayerSettings.productName = "Gelatina SA";
        PlayerSettings.runInBackground = true;
        // Las primitivas se crean por codigo: no quitar clases del motor
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.Android.forceInternetPermission = true;
        QualitySettings.pixelLightCount = 6;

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

        Marca(destino);

        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var entrada = ps.FindProperty("activeInputHandler");
        if (entrada != null) { entrada.intValue = 0; ps.ApplyModifiedProperties(); }

        var informe = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, salida, destino, BuildOptions.None);
        bool ok = informe.summary.result == BuildResult.Succeeded;
        Debug.Log("Resultado: " + informe.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }
}
