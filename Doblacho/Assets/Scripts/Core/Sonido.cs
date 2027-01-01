using System;
using System.Collections.Generic;

// Procesamiento de audio (mono, float entre -1 y 1)
public static class Sonido
{
    public const int Hz = 16000;
    public static readonly string[] Efectos = { "Normal", "Ardilla", "Gigante", "Robot", "Eco", "Radio" };

    public static float[] Remuestrear(float[] a, int de, int para)
    {
        if (de == para || a.Length == 0) return a;
        var r = new float[(int)((long)a.Length * para / de)];
        for (int i = 0; i < r.Length; i++)
        {
            double p = (double)i * de / para;
            int j = (int)p; float f = (float)(p - j);
            r[i] = a[j] * (1 - f) + a[Math.Min(j + 1, a.Length - 1)] * f;
        }
        return r;
    }

    // Cambia el tono sin cambiar la duracion (mezcla de granos)
    static float[] Tono(float[] a, float factor)
    {
        const int grano = 640, paso = grano / 2;
        var r = new float[a.Length];
        for (int ini = -paso; ini < a.Length; ini += paso)
            for (int k = 0; k < grano; k++)
            {
                int i = ini + k;
                if (i < 0 || i >= a.Length) continue;
                float p = ini + k * factor;
                int j = (int)p;
                if (j < 0 || j + 1 >= a.Length) continue;
                float w = 0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * k / grano);
                r[i] += (a[j] + (a[j + 1] - a[j]) * (p - j)) * w;
            }
        return r;
    }

    public static float[] Efecto(float[] a, int efecto)
    {
        float[] r;
        switch (efecto)
        {
            case 1: r = Tono(a, 1.55f); break;
            case 2: r = Tono(a, 0.68f); break;
            case 3:
                r = new float[a.Length];
                for (int i = 0; i < a.Length; i++) r[i] = a[i] * (float)Math.Sin(2 * Math.PI * 60 * i / Hz) * 1.6f;
                break;
            case 4:
                r = (float[])a.Clone();
                int d = Hz / 6;
                for (int i = d; i < r.Length; i++) r[i] += r[i - d] * 0.45f;
                break;
            case 5:
                r = new float[a.Length];
                float bajo = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    bajo += 0.25f * (a[i] - bajo);
                    r[i] = Math.Max(-0.35f, Math.Min(0.35f, (a[i] - bajo) * 4)) * 1.8f;
                }
                break;
            default: r = (float[])a.Clone(); break;
        }
        for (int i = 0; i < r.Length; i++) r[i] = Math.Max(-1, Math.Min(1, r[i]));
        return r;
    }

    // mu-law: 1 byte por muestra
    public static byte[] Comprimir(float[] a, int desde, int n)
    {
        var r = new byte[n];
        for (int i = 0; i < n; i++)
        {
            float x = Math.Max(-1, Math.Min(1, a[desde + i]));
            double y = Math.Log(1 + 255 * Math.Abs(x)) / Math.Log(256);
            r[i] = (byte)((x < 0 ? 128 : 0) | (int)Math.Round(y * 127));
        }
        return r;
    }

    public static float[] Descomprimir(byte[] b, int desde, int n)
    {
        var r = new float[n];
        for (int i = 0; i < n; i++)
        {
            int v = b[desde + i];
            double x = (Math.Pow(256, (v & 127) / 127.0) - 1) / 255;
            r[i] = (float)(v >= 128 ? -x : x);
        }
        return r;
    }

    public static float Volumen(float[] a, int desde, int n)
    {
        if (a == null || desde < 0 || desde >= a.Length) return 0;
        n = Math.Min(n, a.Length - desde);
        double s = 0;
        for (int i = 0; i < n; i++) s += a[desde + i] * a[desde + i];
        return (float)Math.Sqrt(s / Math.Max(1, n));
    }

    // Busca los tramos con sonido en una onda de 20 valores por segundo
    public static List<float[]> Tramos(IList<float> onda)
    {
        var r = new List<float[]>();
        if (onda.Count == 0) return r;
        var orden = new List<float>(onda);
        orden.Sort();
        float umbral = Math.Max(0.015f, orden[(int)(orden.Count * 0.9f)] * 0.25f);
        int ini = -1, fin = -1;
        for (int i = 0; i <= onda.Count + 8; i++)
        {
            if (i < onda.Count && onda[i] > umbral) { if (ini < 0) ini = i; fin = i; }
            if (ini >= 0 && (i - fin > 7 || i - ini >= 200 || i >= onda.Count + 8))
            {
                if (fin - ini >= 7) r.Add(new[] { ini / 20f, (fin + 1) / 20f });
                ini = -1;
            }
        }
        return r;
    }

    // Efectos de escena generados: 1 boing, 2 campana, 3 golpe, 4 alarma
    public static float[] Ruido(int tipo)
    {
        var r = new float[Hz / 2];
        var azar = new Random(tipo);
        double fase = 0;
        for (int i = 0; i < r.Length; i++)
        {
            double t = (double)i / Hz, env = 1 - (double)i / r.Length, f = 440;
            if (tipo == 1) f = 180 + 500 * t + 60 * Math.Sin(t * 60);
            else if (tipo == 2) f = t < 0.12 ? 880 : 1320;
            else if (tipo == 4) f = (int)(t * 8) % 2 == 0 ? 700 : 950;
            fase += 2 * Math.PI * f / Hz;
            double v = Math.Sin(fase);
            if (tipo == 3) v = (azar.NextDouble() * 2 - 1) * env * env * env;
            r[i] = (float)(v * env * 0.25);
        }
        return r;
    }
}
