using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Saca el audio de un video con Media Foundation de Windows, sin reproducirlo. Mono a 16 kHz.
public static class AudioWindows
{
    [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr r, uint modo);
    [DllImport("mfplat.dll")] static extern int MFStartup(uint version, uint flags);
    [DllImport("mfplat.dll")] static extern int MFShutdown();
    [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr tipo);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string url, IntPtr attr, out IntPtr lector);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Seleccionar(IntPtr self, uint flujo, int si);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int TipoActual(IntPtr self, uint flujo, out IntPtr tipo);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int PonerTipo(IntPtr self, uint flujo, IntPtr reservado, IntPtr tipo);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Leer_(IntPtr self, uint flujo, uint flags, out uint real, out uint estado, out long tiempo, out IntPtr muestra);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int PonerGuid(IntPtr self, ref Guid clave, ref Guid valor);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int PonerNumero(IntPtr self, ref Guid clave, uint valor);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int DarNumero(IntPtr self, ref Guid clave, out uint valor);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Juntar(IntPtr self, out IntPtr buffer);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Bloquear(IntPtr self, out IntPtr datos, out uint maximo, out uint largo);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Soltar(IntPtr self);

    // metodo numero "indice" de la tabla virtual de un objeto COM
    static T M<T>(IntPtr objeto, int indice) =>
        (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(objeto), indice * IntPtr.Size), typeof(T));

    static void Ok(int hr, string paso) { if (hr < 0) throw new Exception(paso + " (0x" + hr.ToString("X8") + ")"); }

    public static float[] Leer(string ruta)
    {
        var mayor = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        var sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        var audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        var pcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        var canalesK = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        var hzK = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        var bitsK = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        const uint PrimerAudio = 0xFFFFFFFD, Todos = 0xFFFFFFFE;

        CoInitializeEx(IntPtr.Zero, 0);
        Ok(MFStartup(0x00020070, 0), "iniciar");
        IntPtr lector = IntPtr.Zero, tipo = IntPtr.Zero, actual = IntPtr.Zero;
        try
        {
            Ok(MFCreateSourceReaderFromURL(ruta, IntPtr.Zero, out lector), "abrir video");
            M<Seleccionar>(lector, 4)(lector, Todos, 0);
            Ok(M<Seleccionar>(lector, 4)(lector, PrimerAudio, 1), "buscar audio");
            Ok(MFCreateMediaType(out tipo), "tipo");
            Ok(M<PonerGuid>(tipo, 24)(tipo, ref mayor, ref audio), "tipo audio");
            Ok(M<PonerGuid>(tipo, 24)(tipo, ref sub, ref pcm), "tipo pcm");
            Ok(M<PonerNumero>(tipo, 21)(tipo, ref bitsK, 16), "bits");
            Ok(M<PonerTipo>(lector, 7)(lector, PrimerAudio, IntPtr.Zero, tipo), "formato de salida");
            Ok(M<TipoActual>(lector, 6)(lector, PrimerAudio, out actual), "formato real");
            Ok(M<DarNumero>(actual, 7)(actual, ref hzK, out uint hz), "frecuencia");
            Ok(M<DarNumero>(actual, 7)(actual, ref canalesK, out uint canales), "canales");

            var r = new List<float>();
            long fase = 0; float suma = 0; int cuantas = 0;
            var bloque = new short[0];
            while (r.Count < 16000 * 900)
            {
                Ok(M<Leer_>(lector, 9)(lector, PrimerAudio, 0, out _, out uint estado, out _, out IntPtr muestra), "leer");
                if (muestra != IntPtr.Zero)
                {
                    Ok(M<Juntar>(muestra, 41)(muestra, out IntPtr buffer), "buffer");
                    Ok(M<Bloquear>(buffer, 3)(buffer, out IntPtr datos, out _, out uint largo), "bloquear");
                    int n = (int)largo / 2;
                    if (bloque.Length < n) bloque = new short[n];
                    Marshal.Copy(datos, bloque, 0, n);
                    M<Soltar>(buffer, 4)(buffer);
                    Marshal.Release(buffer);
                    Marshal.Release(muestra);
                    for (int i = 0; i + canales <= n; i += (int)canales)
                    {
                        float v = 0;
                        for (int c = 0; c < canales; c++) v += bloque[i + c] / 32768f;
                        suma += v / canales; cuantas++; fase += 16000;
                        if (fase < hz) continue;
                        float m = suma / cuantas;
                        while (fase >= hz) { fase -= hz; r.Add(m); }
                        suma = 0; cuantas = 0;
                    }
                }
                if ((estado & 2) != 0) break; // fin del video
            }
            return r.ToArray();
        }
        finally
        {
            if (actual != IntPtr.Zero) Marshal.Release(actual);
            if (tipo != IntPtr.Zero) Marshal.Release(tipo);
            if (lector != IntPtr.Zero) Marshal.Release(lector);
            MFShutdown();
        }
    }
}
