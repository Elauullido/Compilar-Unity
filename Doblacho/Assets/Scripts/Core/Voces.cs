using System;
using System.Collections.Generic;
using System.Linq;

// Encuentra las lineas habladas en un audio (16 kHz mono) y agrupa las que suenan a la misma persona
public static class Voces
{
    public const float Umbral = 1.25f; // distancia desde la que dos grupos se consideran personas distintas
    const int Ventana = 512, Paso = 160, Bandas = 26, Coef = 13;

    public class Tramo { public float inicio, fin; public int voz; public float[] huella; }

    public static List<float> Onda(float[] a)
    {
        var r = new List<float>(a.Length / 800 + 1);
        for (int i = 0; i < a.Length; i += 800) r.Add(Sonido.Volumen(a, i, 800));
        return r;
    }

    public static List<Tramo> Analizar(float[] a, List<float> onda)
    {
        var r = Sonido.Tramos(onda).Select(t => new Tramo { inicio = t[0], fin = t[1] }).ToList();
        var filtros = Filtros();
        foreach (var t in r) t.huella = Huella(a, (int)(t.inicio * Sonido.Hz), (int)(t.fin * Sonido.Hz), filtros);
        var v = Agrupar(r.Select(t => t.huella).ToList(), r.Select(t => t.fin - t.inicio).ToList(), 0);
        for (int i = 0; i < r.Count; i++) r[i].voz = v[i];
        return r;
    }

    // huella = 12 coeficientes del timbre + el tono (en octavas)
    static float[] Huella(float[] a, int desde, int hasta, float[][] filtros)
    {
        hasta = Math.Min(hasta, a.Length);
        var suma = new double[Coef];
        var tonos = new List<float>();
        var energias = new List<float>();
        for (int i = desde; i + Ventana <= hasta; i += Paso) energias.Add(Sonido.Volumen(a, i, Ventana));
        float corte = energias.Count > 0 ? energias.Max() * 0.25f : 0;
        int usados = 0, n = 0;
        var re = new double[Ventana]; var im = new double[Ventana]; var banda = new double[Bandas];
        for (int i = desde; i + Ventana <= hasta; i += Paso, n++)
        {
            if (energias[n] < corte) continue;
            for (int k = 0; k < Ventana; k++)
            {
                double x = a[i + k] - (i + k > 0 ? 0.97 * a[i + k - 1] : 0);
                re[k] = x * (0.54 - 0.46 * Math.Cos(2 * Math.PI * k / (Ventana - 1)));
                im[k] = 0;
            }
            Fourier(re, im);
            for (int b = 0; b < Bandas; b++)
            {
                double e = 1e-9;
                for (int k = 0; k < filtros[b].Length; k++) if (filtros[b][k] > 0) e += filtros[b][k] * (re[k] * re[k] + im[k] * im[k]);
                banda[b] = Math.Log(e);
            }
            for (int c = 1; c < Coef; c++)
                for (int b = 0; b < Bandas; b++) suma[c] += banda[b] * Math.Cos(Math.PI * c * (b + 0.5) / Bandas);
            usados++;
            if (n % 3 == 0) { float f = Tono(a, i, hasta); if (f > 0) tonos.Add((float)Math.Log(f, 2)); }
        }
        var h = new float[Coef];
        for (int c = 1; c < Coef; c++) h[c - 1] = usados > 0 ? (float)(suma[c] / usados) : 0;
        tonos.Sort();
        h[Coef - 1] = tonos.Count > 2 ? tonos[tonos.Count / 2] : 0;
        return h;
    }

    // Frecuencia fundamental por autocorrelacion (70 a 400 Hz), 0 si no es voz clara
    static float Tono(float[] a, int desde, int hasta)
    {
        const int largo = 640;
        if (desde + largo + 230 > hasta) return 0;
        var r = new double[230];
        double mejor = 0;
        for (int d = 40; d < 230; d++)
        {
            double s = 0, e1 = 1e-9, e2 = 1e-9;
            for (int k = 0; k < largo; k += 2)
            {
                float x = a[desde + k], y = a[desde + k + d];
                s += x * y; e1 += x * x; e2 += y * y;
            }
            r[d] = s / Math.Sqrt(e1 * e2);
            if (r[d] > mejor) mejor = r[d];
        }
        if (mejor < 0.45) return 0;
        // el primer pico fuerte, para no caer una octava abajo
        for (int d = 41; d < 229; d++)
            if (r[d] > mejor * 0.88 && r[d] >= r[d - 1] && r[d] >= r[d + 1]) return Sonido.Hz / (float)d;
        return 0;
    }

    public static float Distancia(IList<float> a, IList<float> b)
    {
        double s = 0;
        for (int i = 0; i < Coef - 1; i++) { double d = a[i] - b[i]; s += d * d; }
        double tono = a[Coef - 1] > 0 && b[Coef - 1] > 0 ? Math.Abs(a[Coef - 1] - b[Coef - 1]) : 0;
        return (float)(Math.Sqrt(s) / 30 + tono / 0.6);
    }

    // Junta las lineas mas parecidas. cuantas = 0 decide solo. Las voces se numeran por orden de aparicion.
    public static int[] Agrupar(IList<float[]> huellas, IList<float> duraciones, int cuantas)
    {
        var grupos = Enumerable.Range(0, huellas.Count).Select(i => new List<int> { i }).ToList();
        while (grupos.Count > 1)
        {
            if (cuantas > 0 && grupos.Count <= cuantas) break;
            int x = 0, y = 1; float mejor = float.MaxValue;
            for (int i = 0; i < grupos.Count; i++)
                for (int j = i + 1; j < grupos.Count; j++)
                {
                    float s = 0, peso = 0;
                    foreach (var p in grupos[i])
                        foreach (var q in grupos[j])
                        {
                            float w = duraciones[p] * duraciones[q];
                            s += Distancia(huellas[p], huellas[q]) * w; peso += w;
                        }
                    if (s / peso < mejor) { mejor = s / peso; x = i; y = j; }
                }
            if (cuantas == 0 && mejor > Umbral && grupos.Count <= 6) break;
            grupos[x].AddRange(grupos[y]);
            grupos.RemoveAt(y);
        }
        var r = new int[huellas.Count];
        var orden = grupos.OrderBy(g => g.Min()).ToList();
        for (int v = 0; v < orden.Count; v++) foreach (var i in orden[v]) r[i] = v;
        return r;
    }

    static float[][] Filtros()
    {
        Func<double, double> mel = f => 2595 * Math.Log10(1 + f / 700), hz = m => 700 * (Math.Pow(10, m / 2595) - 1);
        var puntos = Enumerable.Range(0, Bandas + 2).Select(i => hz(mel(100) + (mel(7000) - mel(100)) * i / (Bandas + 1)) * Ventana / Sonido.Hz).ToArray();
        var r = new float[Bandas][];
        for (int b = 0; b < Bandas; b++)
        {
            r[b] = new float[Ventana / 2];
            for (int k = 0; k < Ventana / 2; k++)
                r[b][k] = (float)Math.Max(0, Math.Min((k - puntos[b]) / (puntos[b + 1] - puntos[b]), (puntos[b + 2] - k) / (puntos[b + 2] - puntos[b + 1])));
        }
        return r;
    }

    static void Fourier(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j |= bit;
            if (i < j) { var t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len, wr = Math.Cos(ang), wi = Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = a + len / 2;
                    double vr = re[b] * cr - im[b] * ci, vi = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - vr; im[b] = im[a] - vi; re[a] += vr; im[a] += vi;
                    double t = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = t;
                }
            }
        }
    }
}
