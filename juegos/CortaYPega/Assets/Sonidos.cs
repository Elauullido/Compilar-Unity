using System;
using System.Collections.Generic;
using UnityEngine;

// Efectos sinteticos, musica, microfono y compresion de voz
public partial class Juego
{
    public static readonly string[] Efectos = { "Boing", "Ding", "Trompeta triste", "Explosión", "Aplausos", "Pito", "Suspenso", "Pasitos", "Risita", "Tambores", "Magia", "Fallo" };
    static readonly float[] DurEfecto = { .6f, 1, 1.8f, 1.5f, 2, .5f, 2.5f, 1.5f, 1.4f, 1.6f, 1.2f, .7f };
    public const int Hz = 8000;
    readonly AudioClip[] efectos = new AudioClip[12];
    readonly Dictionary<string, AudioClip> voces = new Dictionary<string, AudioClip>();
    AudioSource[] fuentes; AudioSource musica; int sigFuente;

    static float Muestra(int k, float t, System.Random r)
    {
        const float P = Mathf.PI * 2;
        float ruido = (float)r.NextDouble() * 2 - 1;
        float S(float x) => Mathf.Sin(x);
        switch (k)
        {
            case 0: return S(P * (150 * t + 220 * t * t) + 6 * S(30 * t)) * (1 - t / .6f);
            case 1: return (S(P * 1320 * t) + .5f * S(P * 1980 * t)) * .6f * Mathf.Exp(-4 * t);
            case 2: { int i = Mathf.Min(3, (int)(t / .4f)); float f = new float[] { 311, 294, 277, 262 }[i]; float p = (f * t + (i == 3 ? 2 * S(25 * t) : 0)) % 1; return (p - .5f) * .9f * Mathf.Min(1, (1.8f - t) * 3); }
            case 3: return ruido * Mathf.Exp(-3 * t) + S(P * 50 * t) * Mathf.Exp(-2 * t);
            case 4: return ruido * (r.NextDouble() < .12 ? 1 : .08f) * Mathf.Min(1, (2 - t) * 2);
            case 5: return (S(P * 520 * t) > 0 ? .4f : -.4f) * (t < .18f || t > .25f ? 1 : 0);
            case 6: return (S(P * 98 * t) + S(P * 104 * t)) * .4f * Mathf.Min(1, t);
            case 7: return ruido * (t * 8 % 1 < .12f ? .8f : 0);
            case 8: { float q = t * 6 % 1; return S(P * (430 - 90 * q) * q / 6) * (q < .6f ? S(Mathf.PI * q / .6f) : 0) * .8f; }
            case 9: { float q = t < 1.2f ? t * 10 % 1 / 10 : t - 1.2f; return (S(P * 110 * q) + ruido * .5f) * Mathf.Exp(-(t < 1.2f ? 30 : 8) * q); }
            case 10: { int i = (int)(t * 12); float q = t * 12 % 1; return S(P * (660 + i % 5 * 165 + i * 30) * t) * (1 - q) * .5f * (1 - t / 1.2f); }
            default: return (S(P * 160 * t) > 0 ? .5f : -.5f) * (t < .3f || t > .35f ? 1 : 0) * Mathf.Min(1, (.7f - t) * 8);
        }
    }

    void CrearSonidos()
    {
        var r = new System.Random(3);
        for (int k = 0; k < efectos.Length; k++)
        {
            var d = new float[(int)(DurEfecto[k] * 22050)];
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(Muestra(k, i / 22050f, r), -1, 1) * .6f;
            efectos[k] = AudioClip.Create(Efectos[k], d.Length, 1, 22050, false);
            efectos[k].SetData(d, 0);
        }
        fuentes = new AudioSource[16];
        for (int i = 0; i < fuentes.Length; i++) fuentes[i] = gameObject.AddComponent<AudioSource>();
        // musica de fondo alegre para el menu
        const int N = 22050 * 8;
        var m = new float[N];
        int[] notas = { 0, 4, 7, 12, 9, 7, 4, 7, 5, 9, 12, 17, 7, 11, 14, 11 };
        int[] bajos = { 0, 0, 5, 7 };
        for (int i = 0; i < N; i++)
        {
            float t = i / 22050f; int paso = (int)(t * 4) % 32; float q = t * 4 % 1;
            float f = 392 * Mathf.Pow(2, notas[paso % 16] / 12f), b = 98 * Mathf.Pow(2, bajos[(paso / 8) % 4] / 12f);
            m[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-5 * q) * (paso % 4 == 3 ? 0 : .5f) + Mathf.Sin(2 * Mathf.PI * b * t) * Mathf.Exp(-2.5f * (t * 2 % 1)) * .7f) * .35f;
        }
        var c = AudioClip.Create("musica", N, 1, 22050, false); c.SetData(m, 0);
        musica = gameObject.AddComponent<AudioSource>(); musica.clip = c; musica.loop = true; musica.volume = .25f;
    }

    AudioSource Sonar(AudioClip c, float vol = 1, float tono = 1, float desde = 0)
    {
        if (c == null || desde >= c.length) return null;
        var f = fuentes[sigFuente = (sigFuente + 1) % fuentes.Length];
        f.Stop(); f.clip = c; f.volume = Mathf.Clamp01(vol); f.pitch = tono; f.time = Mathf.Max(0, desde); f.Play();
        return f;
    }

    void Callar() { foreach (var f in fuentes) f.Stop(); }

    // ---------- voz: IMA ADPCM, 4 bits por muestra ----------
    static readonly int[] Pasos = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
    static readonly int[] Saltos = { -1, -1, -1, -1, 2, 4, 6, 8 };

    static void Paso(int n, ref int valor, ref int ind)
    {
        int paso = Pasos[ind], d = paso >> 3;
        if ((n & 4) != 0) d += paso;
        if ((n & 2) != 0) d += paso >> 1;
        if ((n & 1) != 0) d += paso >> 2;
        valor = Mathf.Clamp(valor + ((n & 8) != 0 ? -d : d), -32768, 32767);
        ind = Mathf.Clamp(ind + Saltos[n & 7], 0, 88);
    }

    static string Comprimir(float[] x)
    {
        var b = new byte[(x.Length + 1) / 2];
        int valor = 0, ind = 0;
        for (int i = 0; i < x.Length; i++)
        {
            int dif = (int)(Mathf.Clamp(x[i], -1, 1) * 32767) - valor, n = 0;
            if (dif < 0) { n = 8; dif = -dif; }
            n |= Mathf.Min(7, dif * 4 / Pasos[ind]);
            Paso(n, ref valor, ref ind);
            b[i / 2] |= (byte)(i % 2 == 0 ? n : n << 4);
        }
        return Convert.ToBase64String(b);
    }

    static float[] Descomprimir(string s)
    {
        var b = Convert.FromBase64String(s);
        var x = new float[b.Length * 2];
        int valor = 0, ind = 0;
        for (int i = 0; i < x.Length; i++)
        {
            Paso(i % 2 == 0 ? b[i / 2] & 15 : b[i / 2] >> 4, ref valor, ref ind);
            x[i] = valor / 32768f;
        }
        return x;
    }

    AudioClip Voz(Recurso r)
    {
        AudioClip c;
        if (voces.TryGetValue(r.id, out c)) return c;
        var x = Descomprimir(r.datos);
        if (x.Length == 0) return null;
        c = AudioClip.Create("voz", x.Length, 1, Hz, false); c.SetData(x, 0);
        return voces[r.id] = c;
    }

    // ---------- microfono ----------
    AudioClip micClip; float micInicio;
    bool Grabando => micClip != null;

    bool EmpezarMic(int segundos)
    {
        if (Microphone.devices.Length == 0) return false;
        micClip = Microphone.Start(null, false, segundos, 44100);
        micInicio = Time.realtimeSinceStartup;
        return micClip != null;
    }

    Recurso PararMic()
    {
        if (micClip == null) return null;
        float dur = Mathf.Min(micClip.length, Time.realtimeSinceStartup - micInicio);
        Microphone.End(null);
        var todo = new float[micClip.samples * micClip.channels];
        micClip.GetData(todo, 0);
        int canales = micClip.channels; float razon = micClip.frequency / (float)Hz;
        micClip = null;
        var x = new float[Mathf.Max(2, (int)(dur * Hz))];
        for (int i = 0; i < x.Length; i++)
        {
            float s = 0; int n = 0;
            for (int k = (int)(i * razon); k < (int)((i + 1) * razon) && k * canales < todo.Length; k++) { s += todo[k * canales]; n++; }
            x[i] = n > 0 ? s / n : 0;
        }
        return new Recurso { id = NuevoId(), tipo = 2, dur = dur, datos = Comprimir(x) };
    }
}
