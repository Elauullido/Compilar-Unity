using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

// Elegir y guardar archivos en Android y Windows
public static class Archivos
{
    public static bool Ocupado { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject Actividad() =>
        new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");

    static IEnumerator Esperar(AndroidJavaClass sel, Action<string> listo)
    {
        string r = null;
        while (r == null) { yield return new WaitForSecondsRealtime(0.2f); r = sel.GetStatic<string>("resultado"); }
        Ocupado = false;
        listo(r);
    }
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class OFN
    {
        public int lStructSize; public IntPtr hwndOwner, hInstance; public string lpstrFilter, lpstrCustomFilter;
        public int nMaxCustFilter, nFilterIndex; public IntPtr lpstrFile; public int nMaxFile; public IntPtr lpstrFileTitle;
        public int nMaxFileTitle; public string lpstrInitialDir, lpstrTitle; public int Flags; public short nFileOffset, nFileExtension;
        public string lpstrDefExt; public IntPtr lCustData, lpfnHook; public string lpTemplateName; public IntPtr pvReserved;
        public int dwReserved, FlagsEx;
    }
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)] static extern bool GetOpenFileNameW([In, Out] OFN o);
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)] static extern bool GetSaveFileNameW([In, Out] OFN o);

    static string Dialogo(bool guardar, string filtro, string sugerido)
    {
        const int max = 2048;
        var buf = Marshal.AllocHGlobal(max * 2);
        try
        {
            var inicial = (sugerido + "\0").ToCharArray();
            Marshal.Copy(inicial, 0, buf, inicial.Length);
            var o = new OFN { lpstrFilter = filtro, lpstrFile = buf, nMaxFile = max, Flags = 0x8 | (guardar ? 0x2 : 0x1000) };
            o.lStructSize = Marshal.SizeOf(o);
            bool ok = guardar ? GetSaveFileNameW(o) : GetOpenFileNameW(o);
            return ok ? Marshal.PtrToStringUni(buf) : "";
        }
        finally { Marshal.FreeHGlobal(buf); }
    }
#endif

    // tipo: "video" o "zip". Entrega la ruta elegida o "" si se cancela.
    public static void Elegir(MonoBehaviour m, string tipo, string temporal, Action<string> listo)
    {
        if (Ocupado) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        Ocupado = true;
        var sel = new AndroidJavaClass("com.elauullido.doblacho.Selector");
        sel.CallStatic("abrir", Actividad(), tipo == "video" ? "video/*" : "application/zip", temporal);
        m.StartCoroutine(Esperar(sel, listo));
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        listo(Dialogo(false, tipo == "video" ? "Videos\0*.mp4;*.webm;*.mov;*.m4v\0" : "Paquetes .zip\0*.zip\0", ""));
#else
        listo("");
#endif
    }

    public static void Guardar(MonoBehaviour m, string origen, Action<bool> listo)
    {
        if (Ocupado) return;
        var nombre = Path.GetFileName(origen);
        var ext = Path.GetExtension(origen).ToLowerInvariant();
#if UNITY_ANDROID && !UNITY_EDITOR
        Ocupado = true;
        var sel = new AndroidJavaClass("com.elauullido.doblacho.Selector");
        sel.CallStatic("guardar", Actividad(), origen, nombre, ext == ".zip" ? "application/zip" : "video/avi");
        m.StartCoroutine(Esperar(sel, r => listo(r == "ok")));
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
        var destino = Dialogo(true, "Archivo (*" + ext + ")\0*" + ext + "\0", nombre);
        if (destino == "") { listo(false); return; }
        if (Path.GetExtension(destino) == "") destino += ext;
        try { File.Copy(origen, destino, true); listo(true); } catch (IOException) { listo(false); }
#else
        listo(false);
#endif
    }
}
