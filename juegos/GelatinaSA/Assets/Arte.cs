using System;
using System.Collections.Generic;
using UnityEngine;

// Texturas, mallas y modelos, todo generado por codigo
public partial class Juego
{
    enum Tex { Liso, Hormigon, Ladrillo, Metal, Madera, Franjas, Piedra, Tela }

    static readonly Dictionary<Tex, Texture2D> texturas = new Dictionary<Tex, Texture2D>();
    static readonly Dictionary<Tex, Texture2D> relieves = new Dictionary<Tex, Texture2D>();
    readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();

    // ---------- Texturas ----------
    static float Ruido(float x, float y, int periodo)
    {
        // Ruido de valores que se repite sin costuras
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return Mathf.Lerp(Mathf.Lerp(Azar(xi, yi, periodo), Azar(xi + 1, yi, periodo), fx), Mathf.Lerp(Azar(xi, yi + 1, periodo), Azar(xi + 1, yi + 1, periodo), fx), fy);
    }

    static float Azar(int a, int b, int periodo)
    {
        a = ((a % periodo) + periodo) % periodo; b = ((b % periodo) + periodo) % periodo;
        int n = a * 374761 + b * 668265;
        n = (n ^ (n >> 13)) * 1274126;
        return ((n ^ (n >> 16)) & 1023) / 1023f;
    }

    static float Fractal(float u, float v, int baseP)
    {
        return Ruido(u * baseP, v * baseP, baseP) * 0.55f + Ruido(u * baseP * 2, v * baseP * 2, baseP * 2) * 0.3f + Ruido(u * baseP * 4, v * baseP * 4, baseP * 4) * 0.15f;
    }

    // Devuelve color (gris o propio) y altura para el relieve
    static void Muestra(Tex t, float u, float v, out Color c, out float h)
    {
        float n = Fractal(u, v, 8), fino = Ruido(u * 64, v * 64, 64);
        float g = 1; h = 0; c = Color.white;
        switch (t)
        {
            case Tex.Hormigon:
            {
                float junta = Mathf.Min(Mathf.Min(u % 0.5f, 0.5f - u % 0.5f), Mathf.Min(v % 0.5f, 0.5f - v % 0.5f));
                g = 0.72f + n * 0.3f + (fino - 0.5f) * 0.14f;
                h = n * 0.3f;
                if (junta < 0.008f) { g *= 0.55f; h = -0.6f; }
                break;
            }
            case Tex.Ladrillo:
            {
                int fila = (int)(v * 8);
                float x = (u * 4 + (fila % 2) * 0.5f) % 1, y = (v * 8) % 1;
                bool junta = x < 0.04f || y < 0.1f;
                int id = (int)(u * 4 + (fila % 2) * 0.5f) % 4;
                float tono = Ruido(id + 0.5f, fila + 0.5f, 64);
                if (junta) { c = new Color(0.72f, 0.7f, 0.66f) * (0.85f + fino * 0.2f); h = -0.5f; }
                else { c = Color.Lerp(new Color(0.58f, 0.24f, 0.18f), new Color(0.78f, 0.4f, 0.26f), tono) * (0.8f + n * 0.4f); h = 0.2f + n * 0.25f; }
                c.a = 1;
                return;
            }
            case Tex.Metal:
            {
                g = 0.82f + Ruido(u * 4, v * 128, 128) * 0.14f + (n - 0.5f) * 0.2f;
                float borde = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                if (borde < 0.015f) { g *= 0.6f; h = -0.5f; }
                float rx = Mathf.Min(Mathf.Abs(u - 0.08f), Mathf.Abs(u - 0.92f)), ry = Mathf.Min(Mathf.Abs(v - 0.08f), Mathf.Abs(v - 0.92f));
                float r = Mathf.Sqrt(rx * rx + ry * ry);
                if (r < 0.035f) { g = 1.05f - r * 8; h = 1 - r * 20; }
                break;
            }
            case Tex.Madera:
            {
                float tabla = Mathf.Floor(u * 4), x = (u * 4) % 1;
                float veta = Mathf.Sin((x * 5 + Fractal(u, v, 4) * 4 + tabla) * Mathf.PI * 2);
                g = 0.8f + veta * 0.1f + (fino - 0.5f) * 0.12f + Ruido(tabla, 0.5f, 4) * 0.18f;
                h = veta * 0.1f;
                if (x < 0.025f) { g *= 0.5f; h = -0.6f; }
                break;
            }
            case Tex.Franjas:
            {
                c = ((u + v) * 4) % 1 < 0.5f ? new Color(1f, 0.78f, 0.08f) : new Color(0.12f, 0.12f, 0.13f);
                c *= 0.85f + n * 0.3f; c.a = 1;
                return;
            }
            case Tex.Piedra:
                g = 0.6f + Fractal(u, v, 6) * 0.6f + (fino - 0.5f) * 0.25f;
                h = Fractal(u, v, 6) * 1.2f;
                break;
            case Tex.Tela:
                g = 0.85f + ((int)(u * 64) + (int)(v * 64)) % 2 * 0.1f + (n - 0.5f) * 0.2f;
                break;
        }
        c = new Color(g, g, g, 1);
    }

    // Una textura por cuadro, calculada en todos los nucleos
    System.Collections.IEnumerator CrearTexturas()
    {
        const int N = 256;
        foreach (Tex t in Enum.GetValues(typeof(Tex)))
        {
            if (t == Tex.Liso || texturas.ContainsKey(t)) continue;
            var cs = new Color[N * N];
            var hs = new float[N * N];
            var cual = t;
            System.Threading.Tasks.Parallel.For(0, N, y =>
            {
                for (int x = 0; x < N; x++) Muestra(cual, x / (float)N, y / (float)N, out cs[y * N + x], out hs[y * N + x]);
            });
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels(cs); tex.Apply();
            texturas[t] = tex;
            var ns = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = hs[y * N + (x + 1) % N] - hs[y * N + (x + N - 1) % N];
                    float dy = hs[((y + 1) % N) * N + x] - hs[((y + N - 1) % N) * N + x];
                    var nv = new Vector3(-dx * 2, -dy * 2, 1).normalized;
                    ns[y * N + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1);
                }
            var rel = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            rel.SetPixels(ns); rel.Apply();
            relieves[t] = rel;
            yield return null;
        }
    }

    // ---------- Materiales ----------
    Material Mat(Color c, Tex t = Tex.Liso, float brillo = 0.2f, float metal = 0)
    {
        string k = "o" + (int)t + ColorUtility.ToHtmlStringRGBA(c) + brillo + "_" + metal;
        Material m;
        if (mats.TryGetValue(k, out m)) return m;
        m = new Material(Resources.Load<Material>(t == Tex.Liso ? "Base" : "Relieve")) { color = c };
        if (t != Tex.Liso) { m.mainTexture = texturas[t]; m.SetTexture("_BumpMap", relieves[t]); }
        m.SetFloat("_Glossiness", brillo);
        m.enableInstancing = true;
        m.SetFloat("_Metallic", metal);
        return mats[k] = m;
    }

    Material Gel(Color c)
    {
        string k = "g" + ColorUtility.ToHtmlStringRGBA(c);
        Material m;
        if (mats.TryGetValue(k, out m)) return m;
        m = new Material(Resources.Load<Material>("Vidrio")) { color = new Color(c.r, c.g, c.b, 0.72f) };
        m.SetFloat("_Glossiness", 0.9f);
        m.enableInstancing = true;
        return mats[k] = m;
    }

    Material Brillante(Color c, float fuerza = 1)
    {
        string k = "l" + ColorUtility.ToHtmlStringRGBA(c) + fuerza;
        Material m;
        if (mats.TryGetValue(k, out m)) return m;
        m = new Material(Resources.Load<Material>("Luz")) { color = c };
        m.SetColor("_EmissionColor", c * fuerza);
        return mats[k] = m;
    }

    // ---------- Mallas ----------
    // Caja con los bordes redondeados; las UV van en metros para que la textura no se estire
    Mesh CajaRedonda(Vector3 s, float radio, float escalaUV)
    {
        string k = "c" + s.x + "," + s.y + "," + s.z + "," + radio + "," + escalaUV;
        Mesh m;
        if (mallas.TryGetValue(k, out m)) return m;
        radio = Mathf.Min(radio, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.49f);
        var vs = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        var h = s / 2;
        for (int cara = 0; cara < 6; cara++)
        {
            int eje = cara / 2; float signo = cara % 2 == 0 ? 1 : -1;
            int a = (eje + 1) % 3, b = (eje + 2) % 3;
            var us = Cortes(h[a], radio); var ws = Cortes(h[b], radio);
            int inicio = vs.Count;
            foreach (float w in ws)
                foreach (float u in us)
                {
                    var p = Vector3.zero; p[eje] = h[eje] * signo; p[a] = u; p[b] = w;
                    var centro = new Vector3(Mathf.Clamp(p.x, -h.x + radio, h.x - radio), Mathf.Clamp(p.y, -h.y + radio, h.y - radio), Mathf.Clamp(p.z, -h.z + radio, h.z - radio));
                    var n = (p - centro).normalized;
                    if (radio <= 0) { n = Vector3.zero; n[eje] = signo; centro = p; }
                    vs.Add(centro + n * radio); ns.Add(n);
                    uv.Add((eje == 0 ? new Vector2(p.z, p.y) : eje == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * escalaUV);
                }
            int cols = us.Count;
            for (int j = 0; j < ws.Count - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int q = inicio + j * cols + i;
                    if (signo > 0) tr.AddRange(new[] { q, q + 1, q + cols + 1, q, q + cols + 1, q + cols });
                    else tr.AddRange(new[] { q, q + cols + 1, q + 1, q, q + cols, q + cols + 1 });
                }
        }
        m = new Mesh();
        m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
        m.RecalculateTangents();
        return mallas[k] = m;
    }

    static List<float> Cortes(float h, float r)
    {
        if (r <= 0) return new List<float> { -h, h };
        return new List<float> { -h, -h + r * 0.3f, -h + r, h - r, h - r * 0.3f, h };
    }

    // Figura de revolucion: perfil (radio, altura) de abajo hacia arriba
    Mesh Torno(string clave, int lados, params Vector2[] perfil)
    {
        Mesh m;
        if (mallas.TryGetValue(clave, out m)) return m;
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        bool facetas = lados <= 8;
        for (int i = 0; i < lados; i++)
        {
            float a0 = i * Mathf.PI * 2 / lados, a1 = (i + 1) * Mathf.PI * 2 / lados;
            if (!facetas && i > 0) continue;
            int columnas = facetas ? 1 : lados;
            int inicio = vs.Count;
            for (int p = 0; p < perfil.Length; p++)
                for (int k = 0; k <= columnas; k++)
                {
                    float a = facetas ? (k == 0 ? a0 : a1) : k * Mathf.PI * 2 / lados;
                    vs.Add(new Vector3(Mathf.Cos(a) * perfil[p].x, perfil[p].y, Mathf.Sin(a) * perfil[p].x));
                    uv.Add(new Vector2((facetas ? i + k : k) / (float)lados * 4, p / (float)(perfil.Length - 1) * 2));
                }
            int c = columnas + 1;
            for (int p = 0; p < perfil.Length - 1; p++)
                for (int k = 0; k < columnas; k++)
                {
                    int q = inicio + p * c + k;
                    tr.AddRange(new[] { q, q + c, q + c + 1, q, q + c + 1, q + 1 });
                }
        }
        m = new Mesh();
        m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
        m.RecalculateNormals(); m.RecalculateTangents();
        return mallas[clave] = m;
    }

    Mesh Toro(float R, float r)
    {
        string k = "t" + R + "," + r;
        if (mallas.ContainsKey(k)) return mallas[k];
        var p = new Vector2[13];
        for (int i = 0; i <= 12; i++) { float a = -i * Mathf.PI * 2 / 12; p[i] = new Vector2(R + Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
        // El perfil se recorre en sentido contrario para que las caras miren hacia fuera
        Array.Reverse(p);
        return Torno(k, 24, p);
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    // ---------- Piezas ----------
    Transform Grupo(string n, Vector3 pos, Transform padre = null)
    {
        var t = new GameObject(n).transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        return t;
    }

    Transform Malla(Mesh m, Material mat, Vector3 pos, Transform padre, bool sombra = true)
    {
        var t = Grupo("p", pos, padre);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        if (!sombra) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    Transform Caja(Material m, Vector3 pos, Vector3 s, Transform padre, float radio = 0.04f, float uv = 0.5f) => Malla(CajaRedonda(s, radio, uv), m, pos, padre);

    Transform Bola(Material m, Vector3 pos, Vector3 escala, Transform padre)
    {
        var t = Malla(mallaBola, m, pos, padre);
        t.localScale = escala;
        return t;
    }
    Mesh mallaBola;

    Transform Cilindro(Material m, Vector3 pos, float radio, float alto, Transform padre, int lados = 20)
    {
        var t = Malla(Torno("cil" + lados, lados, V(0, -0.5f), V(0.94f, -0.5f), V(1, -0.47f), V(1, 0.47f), V(0.94f, 0.5f), V(0, 0.5f)), m, pos, padre);
        t.localScale = new Vector3(radio, alto, radio);
        return t;
    }

    Transform Cono(Material m, Vector3 pos, float radio, float alto, Transform padre)
    {
        var t = Malla(Torno("cono", 12, V(0, 0), V(1, 0), V(0.05f, 1)), m, pos, padre);
        t.localScale = new Vector3(radio, alto, radio);
        return t;
    }

    static Quaternion Rot(float x, float y, float z) => Quaternion.Euler(x, y, z);
    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    // ---------- Modelos ----------
    Material Acero => Mat(Hex(0x9aa3b2), Tex.Metal, 0.55f, 0.6f);
    Material Oscuro => Mat(Hex(0x3a3f4b), Tex.Metal, 0.4f, 0.5f);
    Material Amarillo => Mat(Color.white, Tex.Franjas, 0.3f);
    Material Negro => Mat(Hex(0x15151a), Tex.Liso, 0.7f);
    Material Blanco => Mat(Hex(0xf5f5f5), Tex.Liso, 0.6f);
    Material Madera => Mat(Hex(0xb57a43), Tex.Madera, 0.15f);
    Material Oro => Mat(Hex(0xffc83d), Tex.Liso, 0.85f, 0.8f);
    static readonly Color[] ColorBicho = { Hex(0x4ddb45), Hex(0xff5ea8), Hex(0x3db4ff), Hex(0xa64dff), Hex(0xff6a1f), Hex(0x2b2f8f) };

    Transform ModeloBicho(int tipo, bool oro, Transform padre)
    {
        var cuerpo = Grupo("Cuerpo", Vector3.zero, padre);
        var color = oro ? Hex(0xffc425) : ColorBicho[tipo];
        var domo = Torno("gota", 24, V(0, 0), V(0.5f, 0), V(0.62f, 0.08f), V(0.63f, 0.22f), V(0.57f, 0.45f), V(0.47f, 0.66f), V(0.32f, 0.83f), V(0.16f, 0.92f), V(0, 0.95f));
        // Nucleo opaco dentro de una cascara translucida
        Bola(Mat(color * 0.7f, Tex.Liso, 0.6f), new Vector3(0, 0.32f, 0.04f), new Vector3(0.6f, 0.45f, 0.6f), cuerpo);
        Malla(domo, oro ? Oro : Gel(color), Vector3.zero, cuerpo);
        foreach (float x in new[] { -0.2f, 0.2f })
        {
            Bola(Blanco, new Vector3(x, 0.56f, -0.47f), new Vector3(0.27f, 0.31f, 0.18f), cuerpo);
            Bola(Negro, new Vector3(x * 0.92f, 0.55f, -0.55f), new Vector3(0.14f, 0.18f, 0.07f), cuerpo);
            Bola(Brillante(Color.white), new Vector3(x * 0.92f + 0.035f, 0.6f, -0.59f), Vector3.one * 0.045f, cuerpo);
            Bola(Mat(color * 0.75f, Tex.Liso, 0.8f), new Vector3(x * 0.75f, 0.06f, -0.45f), new Vector3(0.28f, 0.13f, 0.3f), cuerpo);
        }
        Malla(Toro(0.09f, 0.022f), Negro, new Vector3(0, 0.33f, -0.61f), cuerpo).localRotation = Rot(90, 0, 0);
        if (tipo == 0)
        {
            Cilindro(Mat(Hex(0x2e7d32)), new Vector3(0, 1.02f, 0), 0.025f, 0.18f, cuerpo);
            foreach (float x in new[] { -1f, 1f }) Bola(Mat(Hex(0x66bb3a), Tex.Liso, 0.4f), new Vector3(x * 0.11f, 1.12f, 0), new Vector3(0.22f, 0.05f, 0.13f), cuerpo).localRotation = Rot(0, 0, x * 25);
        }
        if (tipo == 1)
        {
            var lazo = Mat(Hex(0xffffff), Tex.Tela);
            foreach (float x in new[] { -1f, 1f }) Cono(lazo, new Vector3(x * 0.22f, 0.93f, 0), 0.11f, 0.22f, cuerpo).localRotation = Rot(0, 0, x * 90);
            Bola(Mat(Hex(0xd81b60)), new Vector3(0, 0.93f, 0), Vector3.one * 0.13f, cuerpo);
        }
        if (tipo == 2)
        {
            var hielo = Mat(Hex(0xdff6ff), Tex.Liso, 0.95f, 0.2f);
            for (int i = -2; i <= 2; i++) Cono(hielo, new Vector3(i * 0.17f, 0.86f - Mathf.Abs(i) * 0.1f, 0.05f), 0.08f, 0.35f - Mathf.Abs(i) * 0.06f, cuerpo).localRotation = Rot(0, 0, -i * 22);
        }
        if (tipo == 3)
        {
            var cuerno = Mat(Hex(0xfff0c8), Tex.Liso, 0.5f);
            foreach (float x in new[] { -1f, 1f }) Cono(cuerno, new Vector3(x * 0.3f, 0.77f, -0.05f), 0.12f, 0.4f, cuerpo).localRotation = Rot(0, 0, -x * 35);
            for (int i = 0; i < 7; i++) Bola(Mat(Hex(0x7b1fa2), Tex.Liso, 0.85f), new Vector3(Mathf.Sin(i * 2.4f) * 0.48f, 0.25f + i * 0.07f, 0.12f + Mathf.Abs(Mathf.Cos(i * 2.4f)) * 0.36f), Vector3.one * 0.17f, cuerpo);
        }
        if (tipo == 4)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                Cono(Brillante(i % 2 == 0 ? Hex(0xffc21a) : Hex(0xff3d00)), new Vector3(Mathf.Cos(a) * 0.22f, 0.82f, Mathf.Sin(a) * 0.22f), 0.11f, 0.3f + (i % 3) * 0.1f, cuerpo);
            }
            foreach (float x in new[] { -0.2f, 0.2f }) Caja(Negro, new Vector3(x, 0.77f, -0.5f), new Vector3(0.24f, 0.06f, 0.06f), cuerpo, 0.02f).localRotation = Rot(0, 0, x > 0 ? 18 : -18);
        }
        if (tipo == 5)
        {
            for (int i = 0; i < 16; i++) Bola(Brillante(i % 3 == 0 ? Hex(0xffe066) : Color.white), new Vector3(Mathf.Sin(i * 2.4f) * (0.5f - i * 0.018f), 0.15f + i * 0.048f, Mathf.Cos(i * 2.4f) * (0.5f - i * 0.018f)), Vector3.one * (0.035f + (i % 3) * 0.012f), cuerpo);
            Malla(Toro(0.78f, 0.035f), Brillante(Hex(0xb388ff)), new Vector3(0, 0.45f, 0), cuerpo).localRotation = Rot(14, 0, 12);
        }
        if (oro)
        {
            Cilindro(Oro, new Vector3(0, 0.99f, 0), 0.2f, 0.1f, cuerpo);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Cono(Oro, new Vector3(Mathf.Cos(a) * 0.17f, 1.02f, Mathf.Sin(a) * 0.17f), 0.05f, 0.18f, cuerpo); }
            Bola(Brillante(Hex(0xff2d55)), new Vector3(0, 0.99f, -0.2f), Vector3.one * 0.07f, cuerpo);
        }
        return cuerpo;
    }

    Transform ModeloGelatina(Color color, Vector3 pos)
    {
        var t = Grupo("Gelatina", pos);
        var charco = Torno("charco", 18, V(0, 0), V(0.34f, 0), V(0.4f, 0.06f), V(0.34f, 0.17f), V(0.18f, 0.24f), V(0, 0.26f));
        Malla(charco, Gel(color), Vector3.zero, t);
        foreach (float x in new[] { -0.1f, 0.1f })
        {
            Caja(Negro, new Vector3(x, 0.24f, -0.1f), new Vector3(0.11f, 0.025f, 0.03f), t, 0).localRotation = Rot(0, 45, 0);
            Caja(Negro, new Vector3(x, 0.24f, -0.1f), new Vector3(0.11f, 0.025f, 0.03f), t, 0).localRotation = Rot(0, -45, 0);
        }
        return t;
    }

    Transform ModeloCubo(Color color, Vector3 pos)
    {
        var t = Grupo("Cubo", pos);
        Caja(Gel(color), new Vector3(0, 0.17f, 0), Vector3.one * 0.34f, t, 0.08f);
        Caja(Mat(color * 0.75f, Tex.Liso, 0.7f), new Vector3(0, 0.17f, 0), Vector3.one * 0.18f, t, 0.05f);
        return t;
    }

    void ModeloTrituradora(Trit maquina)
    {
        var t = maquina.raiz = Grupo("Trituradora", maquina.pos);
        var pintura = Mat(Hex(0x2f7f8f), Tex.Metal, 0.5f, 0.35f);
        foreach (float x in new[] { -0.95f, 0.95f })
            foreach (float z in new[] { -0.75f, 0.75f }) Caja(Oscuro, new Vector3(x, 0.2f, z), new Vector3(0.28f, 0.4f, 0.28f), t);
        Caja(pintura, new Vector3(0, 0.75f, 0), new Vector3(2.3f, 0.85f, 1.9f), t, 0.12f, 1);
        Caja(Amarillo, new Vector3(0, 0.45f, 0), new Vector3(2.34f, 0.18f, 1.94f), t, 0.03f, 1);
        // Tolva
        var tolva = Torno("tolva", 4, V(0, 0), V(1.15f, 0), V(1.75f, 0.7f), V(1.62f, 0.7f), V(1.08f, 0.14f), V(0, 0.14f));
        Malla(tolva, Acero, new Vector3(0, 1.17f, 0), t).localRotation = Rot(0, 45, 0);
        maquina.rodillo1 = Rodillo(t, -0.33f);
        maquina.rodillo2 = Rodillo(t, 0.33f);
        // Motor, chimenea, medidor y boca de salida
        Cilindro(Oscuro, new Vector3(-1.4f, 0.85f, 0), 0.4f, 0.6f, t).localRotation = Rot(0, 0, 90);
        for (int i = 0; i < 3; i++) Malla(Toro(0.4f, 0.04f), Acero, new Vector3(-1.25f - i * 0.16f, 0.85f, 0), t).localRotation = Rot(0, 0, 90);
        Cilindro(Oscuro, new Vector3(-0.85f, 1.7f, 0.85f), 0.14f, 1.3f, t);
        Cilindro(Acero, new Vector3(-0.85f, 2.4f, 0.85f), 0.2f, 0.12f, t);
        Cilindro(Blanco, new Vector3(0.6f, 0.85f, -0.97f), 0.2f, 0.06f, t).localRotation = Rot(90, 0, 0);
        Caja(Mat(Hex(0xd32f2f)), new Vector3(0.6f, 0.9f, -1.01f), new Vector3(0.025f, 0.15f, 0.02f), t, 0).localRotation = Rot(0, 0, 35);
        Bola(Brillante(Hex(0x39ff6a)), new Vector3(-0.2f, 0.9f, -0.97f), Vector3.one * 0.12f, t);
        Bola(Brillante(Hex(0xff3b30)), new Vector3(-0.45f, 0.9f, -0.97f), Vector3.one * 0.12f, t);
        Caja(Negro, new Vector3(1.16f, 0.7f, 0), new Vector3(0.05f, 0.4f, 0.8f), t);
        Caja(Acero, new Vector3(1.45f, 0.45f, 0), new Vector3(0.75f, 0.06f, 0.75f), t).localRotation = Rot(0, 0, -28);
        // Bandeja de salida
        var b = maquina.bandejaT = Grupo("Bandeja", maquina.salida);
        // La boca mira hacia la bandeja
        if (maquina.salida.x < maquina.pos.x) t.localRotation = Rot(0, 180, 0);
        Caja(Acero, new Vector3(0, 0.08f, 0), new Vector3(1.7f, 0.1f, 1.7f), b);
        foreach (float x in new[] { -0.85f, 0.85f }) Caja(Amarillo, new Vector3(x, 0.18f, 0), new Vector3(0.1f, 0.14f, 1.8f), b, 0.03f, 1);
        foreach (float z in new[] { -0.85f, 0.85f }) Caja(Amarillo, new Vector3(0, 0.18f, z), new Vector3(1.8f, 0.14f, 0.1f), b, 0.03f, 1);
    }

    Transform Rodillo(Transform padre, float z)
    {
        var r = Grupo("Rodillo", new Vector3(0, 1.62f, z), padre);
        Cilindro(Acero, Vector3.zero, 0.22f, 1.7f, r).localRotation = Rot(0, 0, 90);
        for (int i = 0; i < 20; i++)
        {
            float a = i * 144f;
            var giro = Rot(a, 0, 0);
            Cono(Mat(Hex(0xe04a3a), Tex.Metal, 0.6f, 0.5f), new Vector3(-0.76f + i * 0.08f, 0, 0) + giro * Vector3.up * 0.2f, 0.07f, 0.2f, r).localRotation = giro;
        }
        return r;
    }

    Transform ModeloAgujero(Vector3 pos)
    {
        var t = Grupo("Agujero", pos);
        var piedra1 = Mat(Hex(0x8d8894), Tex.Piedra, 0.1f);
        var piedra2 = Mat(Hex(0x6f6a78), Tex.Piedra, 0.1f);
        for (int capa = 0; capa < 2; capa++)
            for (int i = 0; i < 14; i++)
            {
                float a = (i + capa * 0.5f) * Mathf.PI * 2 / 14;
                Caja((i + capa) % 2 == 0 ? piedra1 : piedra2, new Vector3(Mathf.Cos(a) * 1.3f, 0.14f + capa * 0.27f, Mathf.Sin(a) * 1.3f), new Vector3(0.56f, 0.27f, 0.36f), t, 0.07f, 1)
                    .localRotation = Rot(0, 90 - a * Mathf.Rad2Deg, 0);
            }
        Cilindro(Mat(Hex(0x050308), Tex.Liso, 0), new Vector3(0, 0.05f, 0), 1.18f, 0.08f, t, 28);
        for (int i = 0; i < 3; i++) Malla(Toro(1.0f - i * 0.3f, 0.025f), Brillante(Hex(0x8a2bff), 1 - i * 0.3f), new Vector3(0, 0.1f, 0), t, false);
        foreach (float x in new[] { -1.5f, 1.5f }) Caja(Madera, new Vector3(x, 1.2f, 0), new Vector3(0.2f, 2.4f, 0.2f), t, 0.04f, 1);
        Caja(Madera, new Vector3(0, 2.4f, 0), new Vector3(3.4f, 0.22f, 0.22f), t, 0.04f, 1);
        Caja(Mat(Hex(0x2e7d32), Tex.Madera), new Vector3(0, 2.02f, 0), new Vector3(1.3f, 0.5f, 0.1f), t, 0.05f, 1);
        foreach (float x in new[] { -0.5f, 0.5f }) Cilindro(Oscuro, new Vector3(x, 2.3f, 0), 0.015f, 0.2f, t);
        return t;
    }

    // Cinta de la bandeja al agujero; se construye a lo largo del eje z local
    void ModeloCinta(Trit maquina, Vector3 hueco)
    {
        var dir = hueco - maquina.salida; dir.y = 0;
        maquina.finCinta = hueco - dir.normalized * 1.45f;
        var t = maquina.cinta = Grupo("Cinta", maquina.salida);
        t.localRotation = Quaternion.LookRotation(dir);
        float z0 = 0.95f, z1 = Plano(maquina.salida, maquina.finCinta), largo = z1 - z0;
        Caja(Mat(Hex(0x222228), Tex.Tela), new Vector3(0, 0.38f, z0 + largo / 2), new Vector3(0.75f, 0.1f, largo), t, 0.03f, 2);
        foreach (float d in new[] { -0.42f, 0.42f }) Caja(Acero, new Vector3(d, 0.42f, z0 + largo / 2), new Vector3(0.07f, 0.14f, largo), t);
        foreach (float z in new[] { z0, z1 }) Cilindro(Oscuro, new Vector3(0, 0.38f, z), 0.12f, 0.9f, t).localRotation = Rot(0, 0, 90);
        for (float z = z0 + 0.3f; z < z1; z += 1.1f)
            foreach (float d in new[] { -0.33f, 0.33f }) Caja(Oscuro, new Vector3(d, 0.18f, z), new Vector3(0.1f, 0.36f, 0.1f), t);
        for (float z = z0 + 0.2f; z < z1; z += 0.5f) maquina.rayas.Add(Caja(Mat(Hex(0xffc107)), new Vector3(0, 0.436f, z), new Vector3(0.6f, 0.012f, 0.08f), t, 0));
    }

    Transform pulidora;
    void MostrarPulidora(bool activa)
    {
        if (pulidora == null)
        {
            var t = pulidora = Grupo("Pulidora", new Vector3(-7.6f, 0, 2));
            var chapa = Mat(Hex(0x8e44ad), Tex.Metal, 0.7f, 0.4f);
            Caja(chapa, new Vector3(0, 0.55f, 0), new Vector3(1.4f, 1.1f, 1.2f), t, 0.18f, 1);
            Caja(Amarillo, new Vector3(0, 0.2f, 0), new Vector3(1.45f, 0.16f, 1.25f), t, 0.03f, 1);
            Cilindro(Gel(Hex(0x9ff3ff)), new Vector3(0, 1.45f, 0), 0.42f, 0.7f, t);
            Bola(Brillante(Hex(0xffe27a), 1.2f), new Vector3(0, 1.45f, 0), Vector3.one * 0.35f, t);
            Cilindro(Acero, new Vector3(0, 1.85f, 0), 0.46f, 0.12f, t);
            for (int i = 0; i < 3; i++) Malla(Toro(0.44f, 0.025f), Oro, new Vector3(0, 1.2f + i * 0.22f, 0), t);
        }
        pulidora.gameObject.SetActive(activa);
    }

    void ModeloTienda()
    {
        var t = Grupo("Tienda", PosTienda);
        Caja(Madera, new Vector3(0, 0.95f, 0), new Vector3(2.6f, 0.12f, 1), t, 0.03f, 1);
        foreach (float x in new[] { -1.15f, 1.15f })
            foreach (float z in new[] { -0.38f, 0.38f }) Caja(Oscuro, new Vector3(x, 0.45f, z), new Vector3(0.12f, 0.9f, 0.12f), t);
        Caja(Mat(Hex(0x8d5a32), Tex.Madera), new Vector3(0, 0.45f, -0.3f), new Vector3(2.3f, 0.55f, 0.08f), t, 0.02f, 1);
        // Computadora
        Caja(Mat(Hex(0xd8d2bd), Tex.Liso, 0.4f), new Vector3(0, 1.45f, -0.1f), new Vector3(1, 0.75f, 0.35f), t, 0.08f);
        Caja(Brillante(Hex(0x1de9b6), 0.8f), new Vector3(0, 1.47f, 0.08f), new Vector3(0.82f, 0.55f, 0.02f), t, 0);
        for (int i = 0; i < 4; i++) Caja(Negro, new Vector3(-0.15f + (i % 2) * 0.07f, 1.62f - i * 0.1f, 0.092f), new Vector3(0.4f - (i % 2) * 0.1f, 0.035f, 0.01f), t, 0);
        Cilindro(Oscuro, new Vector3(0, 1.05f, -0.1f), 0.14f, 0.1f, t);
        Caja(Oscuro, new Vector3(0, 1.04f, 0.3f), new Vector3(0.75f, 0.05f, 0.25f), t);
        Cilindro(Mat(Hex(0xe53935), Tex.Liso, 0.7f), new Vector3(0.95f, 1.12f, 0.1f), 0.1f, 0.22f, t);
        // Herramientas colgadas en la pared
        Caja(Mat(Hex(0x6d4c41), Tex.Madera), new Vector3(0, 2.4f, -0.55f), new Vector3(2.6f, 1.1f, 0.08f), t, 0.02f, 1);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.95f + i * 0.63f;
            Cilindro(Madera, new Vector3(x, 2.3f, -0.46f), 0.035f, 0.65f, t);
            Caja(i % 2 == 0 ? Acero : Mat(Hex(0xc62828), Tex.Metal, 0.5f, 0.4f), new Vector3(x, 2.65f, -0.46f), new Vector3(0.3f - i * 0.03f, 0.16f, 0.1f), t, 0.04f);
        }
    }

    void ModeloChancho()
    {
        var t = Grupo("Chancho", PosChancho);
        t.localRotation = Rot(0, -125, 0);
        var piel = Mat(Hex(0xf48fb1), Tex.Liso, 0.45f);
        var piel2 = Mat(Hex(0xe06c96), Tex.Liso, 0.45f);
        Caja(Madera, new Vector3(0, 0.12f, 0), new Vector3(1.9f, 0.24f, 1.9f), t, 0.05f, 1);
        foreach (float x in new[] { -0.4f, 0.4f })
            foreach (float z in new[] { -0.3f, 0.35f }) Cilindro(piel2, new Vector3(x, 0.45f, z), 0.17f, 0.45f, t);
        Bola(piel, new Vector3(0, 1.05f, 0), new Vector3(1.45f, 1.25f, 1.5f), t);
        Caja(Mat(Hex(0x263238), Tex.Tela), new Vector3(0, 0.82f, 0.02f), new Vector3(1.38f, 0.5f, 1.35f), t, 0.24f, 2);
        Bola(piel, new Vector3(0, 1.75f, 0.35f), new Vector3(1, 0.95f, 0.95f), t);
        Cilindro(piel2, new Vector3(0, 1.66f, 0.85f), 0.22f, 0.2f, t).localRotation = Rot(90, 0, 0);
        foreach (float x in new[] { -1f, 1f })
        {
            Bola(Negro, new Vector3(x * 0.08f, 1.66f, 0.96f), new Vector3(0.07f, 0.11f, 0.03f), t);
            Bola(Negro, new Vector3(x * 0.2f, 1.93f, 0.76f), Vector3.one * 0.11f, t);
            Cono(piel2, new Vector3(x * 0.33f, 2.08f, 0.3f), 0.17f, 0.34f, t).localRotation = Rot(10, 0, -x * 30);
        }
        Malla(Toro(0.14f, 0.022f), Oro, new Vector3(0.2f, 1.93f, 0.82f), t).localRotation = Rot(90, 0, 0);
        Cilindro(Negro, new Vector3(0, 2.24f, 0.28f), 0.4f, 0.06f, t);
        Cilindro(Negro, new Vector3(0, 2.5f, 0.28f), 0.26f, 0.5f, t);
        Cilindro(Mat(Hex(0xc62828)), new Vector3(0, 2.34f, 0.28f), 0.268f, 0.1f, t);
        Caja(Oro, new Vector3(0, 1.3f, 0.72f), new Vector3(0.14f, 0.34f, 0.05f), t);
        Malla(Toro(0.13f, 0.04f), piel2, new Vector3(0, 1.15f, -0.82f), t).localRotation = Rot(20, 0, 90);
        for (int i = 0; i < 9; i++) Cilindro(Oro, new Vector3(0.72f + (i % 3) * 0.08f, 0.27f + (i / 3) * 0.07f, 0.62f - (i % 2) * 0.1f), 0.13f, 0.05f, t);
    }

    // ---------- Herramientas en la mano ----------
    Transform Mano(Transform padre, Vector3 pos)
    {
        var g = Grupo("Mano", pos, padre);
        var guante = Mat(Hex(0xf2a33a), Tex.Tela, 0.1f);
        Caja(guante, Vector3.zero, new Vector3(0.09f, 0.085f, 0.11f), g, 0.035f, 6);
        Caja(guante, new Vector3(-0.045f, 0.02f, 0.03f), new Vector3(0.035f, 0.035f, 0.08f), g, 0.016f, 6);
        // Antebrazo que sale de la pantalla
        var brazo = Grupo("Brazo", new Vector3(0, -0.02f, -0.04f), g);
        brazo.localRotation = Rot(-74, 22, 0);
        Cilindro(guante, new Vector3(0, 0, -0.05f), 0.047f, 0.07f, brazo).localRotation = Rot(90, 0, 0);
        Cilindro(Mat(Hex(0x2e4a8a), Tex.Tela), new Vector3(0, 0, -0.27f), 0.04f, 0.4f, brazo).localRotation = Rot(90, 0, 0);
        return g;
    }

    Transform ModeloMazo(Transform padre)
    {
        var t = Grupo("Mazo", Vector3.zero, padre);
        Cilindro(Madera, new Vector3(0, 0.19f, 0), 0.028f, 0.52f, t);
        for (int i = 0; i < 4; i++) Malla(Toro(0.031f, 0.008f), Negro, new Vector3(0, -0.02f + i * 0.028f, 0), t);
        var cabeza = Grupo("Cabeza", new Vector3(0, 0.46f, 0), t);
        Caja(Acero, Vector3.zero, new Vector3(0.15f, 0.15f, 0.25f), cabeza, 0.03f, 4);
        Caja(Amarillo, Vector3.zero, new Vector3(0.157f, 0.157f, 0.08f), cabeza, 0.01f, 5);
        foreach (float z in new[] { -0.135f, 0.135f }) Caja(Oscuro, new Vector3(0, 0, z), new Vector3(0.17f, 0.17f, 0.045f), cabeza, 0.02f, 4);
        Mano(t, new Vector3(0.01f, 0.02f, 0));
        return t;
    }

    Transform ModeloAspiradora(Transform padre)
    {
        var t = Grupo("Aspiradora", Vector3.zero, padre);
        var rojo = Mat(Hex(0xe53935), Tex.Metal, 0.7f, 0.3f);
        Cilindro(rojo, Vector3.zero, 0.09f, 0.3f, t).localRotation = Rot(90, 0, 0);
        Bola(rojo, new Vector3(0, 0, -0.15f), new Vector3(0.18f, 0.18f, 0.1f), t);
        Cilindro(Oscuro, new Vector3(0, 0, 0.23f), 0.045f, 0.18f, t).localRotation = Rot(90, 0, 0);
        var boca = Torno("boca", 18, V(0.045f, 0), V(0.05f, 0.03f), V(0.11f, 0.13f), V(0.095f, 0.13f), V(0.035f, 0.03f));
        Malla(boca, Amarillo, new Vector3(0, 0, 0.3f), t).localRotation = Rot(90, 0, 0);
        for (int i = 0; i < 3; i++) Malla(Toro(0.092f, 0.01f), Acero, new Vector3(0, 0, -0.08f + i * 0.08f), t).localRotation = Rot(90, 0, 0);
        Cilindro(Gel(Hex(0x80deea)), new Vector3(0, 0.12f, -0.03f), 0.05f, 0.16f, t).localRotation = Rot(90, 0, 0);
        Caja(Negro, new Vector3(0, -0.11f, -0.02f), new Vector3(0.05f, 0.11f, 0.06f), t, 0.015f);
        Mano(t, new Vector3(0, -0.14f, -0.03f));
        return t;
    }

    Transform ModeloRayo(Transform padre)
    {
        var t = Grupo("Rayo", Vector3.zero, padre);
        Caja(Mat(Hex(0x455a9c), Tex.Metal, 0.7f, 0.6f), Vector3.zero, new Vector3(0.12f, 0.13f, 0.28f), t, 0.045f, 4);
        Cilindro(Acero, new Vector3(0, 0.01f, 0.25f), 0.025f, 0.25f, t).localRotation = Rot(90, 0, 0);
        for (int i = 0; i < 4; i++) Malla(Toro(0.065f - i * 0.008f, 0.012f), Mat(Hex(0xd9822b), Tex.Liso, 0.8f, 0.9f), new Vector3(0, 0.01f, 0.17f + i * 0.055f), t).localRotation = Rot(90, 0, 0);
        Bola(Brillante(Hex(0x59f3ff), 1.3f), new Vector3(0, 0.01f, 0.4f), Vector3.one * 0.075f, t);
        Cilindro(Brillante(Hex(0x59f3ff)), new Vector3(0, 0.09f, -0.02f), 0.028f, 0.16f, t).localRotation = Rot(90, 0, 0);
        Caja(Negro, new Vector3(0, -0.11f, -0.06f), new Vector3(0.05f, 0.11f, 0.06f), t, 0.015f);
        Mano(t, new Vector3(0, -0.14f, -0.07f));
        return t;
    }

    void ModeloRobot(Transform t, bool cazador)
    {
        var chapa = Mat(cazador ? Hex(0xe0533d) : Hex(0xeceff1), Tex.Metal, 0.7f, 0.3f);
        if (cazador)
        {
            Cilindro(Madera, new Vector3(0.45f, 0.75f, 0.2f), 0.035f, 0.6f, t).localRotation = Rot(35, 0, 0);
            Caja(Acero, new Vector3(0.45f, 1.02f, 0.39f), new Vector3(0.18f, 0.18f, 0.3f), t, 0.04f).localRotation = Rot(35, 0, 0);
            foreach (float x in new[] { -0.2f, 0.2f }) Cono(Negro, new Vector3(x, 0.78f, 0), 0.07f, 0.22f, t).localRotation = Rot(0, 0, -x * 120);
        }
        Caja(chapa, new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.5f, 0.55f), t, 0.16f, 1);
        Caja(Negro, new Vector3(0, 0.6f, 0.27f), new Vector3(0.42f, 0.22f, 0.04f), t, 0.02f);
        foreach (float x in new[] { -0.09f, 0.09f }) Bola(Brillante(Hex(0x29e7ff)), new Vector3(x, 0.6f, 0.295f), Vector3.one * 0.08f, t);
        Cilindro(Acero, new Vector3(0, 0.89f, 0), 0.015f, 0.18f, t);
        Bola(Brillante(Hex(0xff5252)), new Vector3(0, 1, 0), Vector3.one * 0.08f, t);
        foreach (float x in new[] { -0.34f, 0.34f })
        {
            Caja(Negro, new Vector3(x, 0.17f, 0), new Vector3(0.18f, 0.3f, 0.65f), t, 0.08f);
            Cilindro(Acero, new Vector3(x * 1.3f, 0.17f, 0), 0.08f, 0.03f, t).localRotation = Rot(0, 0, 90);
            Caja(Acero, new Vector3(x * 1.05f, 0.5f, 0.22f), new Vector3(0.08f, 0.08f, 0.35f), t, 0.03f);
        }
    }

    // Companeros de sala
    Transform ModeloAvatar(int id)
    {
        var t = Grupo("Avatar", new Vector3(0, 0, 1.8f));
        var color = new[] { Hex(0x1e88e5), Hex(0xfb8c00), Hex(0x8e24aa), Hex(0x43a047) }[id % 4];
        var ropa = Mat(color, Tex.Tela);
        var piel = Mat(Hex(0xffcc9c), Tex.Liso, 0.3f);
        foreach (float x in new[] { -0.17f, 0.17f }) Caja(Mat(Hex(0x37302c), Tex.Tela), new Vector3(x, 0.35f, 0), new Vector3(0.22f, 0.7f, 0.26f), t, 0.08f, 3);
        Caja(ropa, new Vector3(0, 1.02f, 0), new Vector3(0.64f, 0.68f, 0.38f), t, 0.16f, 3);
        foreach (float x in new[] { -0.42f, 0.42f }) { Caja(ropa, new Vector3(x, 1.05f, 0), new Vector3(0.17f, 0.56f, 0.2f), t, 0.08f, 3); Bola(piel, new Vector3(x, 0.72f, 0), Vector3.one * 0.17f, t); }
        Bola(piel, new Vector3(0, 1.6f, 0), Vector3.one * 0.46f, t);
        Bola(Mat(color * 0.8f, Tex.Liso, 0.6f), new Vector3(0, 1.74f, 0), new Vector3(0.52f, 0.28f, 0.52f), t);
        Caja(Mat(color * 0.8f), new Vector3(0, 1.72f, 0.27f), new Vector3(0.3f, 0.05f, 0.22f), t, 0.02f);
        foreach (float x in new[] { -0.09f, 0.09f }) Bola(Negro, new Vector3(x, 1.62f, 0.22f), Vector3.one * 0.06f, t);
        Caja(Mat(Hex(0x6d4c41), Tex.Tela), new Vector3(0, 1.05f, -0.3f), new Vector3(0.46f, 0.55f, 0.24f), t, 0.1f, 3);
        return t;
    }

    // ---------- La nave ----------
    Transform sala;

    void ConstruirSala()
    {
        if (sala != null) Destroy(sala.gameObject);
        sala = Grupo("Sala", Vector3.zero);
        float w = Ancho, d = Largo, alto = 4.6f, mx = w / 2;
        var piso = Mat(Hex(0xa7a39c), Tex.Hormigon, 0.35f);
        var muro = Mat(Color.white, Tex.Ladrillo, 0.05f);
        var zocalo = Mat(Hex(0x4a5568), Tex.Metal, 0.3f, 0.3f);
        Caja(piso, new Vector3(0, -0.25f, d / 2), new Vector3(w, 0.5f, d), sala, 0, 0.28f);
        // Cada ampliacion tiene su franja de color en el piso
        for (int i = 1; i <= nivelSala; i++)
        {
            var z0 = ZonaZ[i];
            var tinte = Mat(Color.Lerp(Hex(0xa7a39c), ColorBicho[i], 0.35f), Tex.Hormigon, 0.35f);
            Caja(tinte, new Vector3(0, 0.004f, (z0.x + z0.y) / 2), new Vector3(w - 0.1f, 0.01f, z0.y - z0.x), sala, 0, 0.28f);
            Caja(Amarillo, new Vector3(0, 0.012f, z0.x), new Vector3(w - 0.1f, 0.012f, 0.25f), sala, 0, 1);
        }
        Pared(muro, new Vector3(0, alto / 2, -0.25f), new Vector3(w + 1, alto, 0.5f));
        Pared(muro, new Vector3(0, alto / 2, d + 0.25f), new Vector3(w + 1, alto, 0.5f));
        foreach (float s in new[] { -1f, 1f })
        {
            Pared(muro, new Vector3(s * (mx + 0.25f), alto / 2, d / 2), new Vector3(0.5f, alto, d));
            Pared(zocalo, new Vector3(s * (mx - 0.04f), 0.3f, d / 2), new Vector3(0.1f, 0.6f, d));
            // Tuberias, ventanas y columnas
            Cilindro(Mat(Hex(0xb0682f), Tex.Metal, 0.6f, 0.7f), new Vector3(s * (mx - 0.22f), 3.5f, d / 2), 0.1f, d, sala).localRotation = Rot(90, 0, 0);
            for (float z = 4; z < d - 1; z += 5)
            {
                Caja(Oscuro, new Vector3(s * (mx - 0.02f), 2.4f, z), new Vector3(0.08f, 1.3f, 1.9f), sala);
                Caja(Brillante(Hex(0x8fc8f5), 0.65f), new Vector3(s * (mx - 0.07f), 2.4f, z), new Vector3(0.03f, 1.1f, 1.7f), sala, 0);
                Caja(Oscuro, new Vector3(s * (mx - 0.1f), 2.4f, z), new Vector3(0.03f, 1.1f, 0.07f), sala, 0);
                Caja(Oscuro, new Vector3(s * (mx - 0.1f), 2.4f, z), new Vector3(0.03f, 0.07f, 1.7f), sala, 0);
            }
            for (float z = 1.5f; z < d; z += 5) Caja(zocalo, new Vector3(s * (mx - 0.15f), alto / 2, z), new Vector3(0.3f, alto, 0.4f), sala, 0.04f, 1);
        }
        Pared(zocalo, new Vector3(0, 0.3f, 0.04f), new Vector3(w, 0.6f, 0.1f));
        Pared(zocalo, new Vector3(0, 0.3f, d - 0.04f), new Vector3(w, 0.6f, 0.1f));
        Pared(Mat(Hex(0x55505a), Tex.Madera, 0.05f), new Vector3(0, alto + 0.1f, d / 2), new Vector3(w, 0.2f, d));
        for (float z = 3; z < d; z += 5)
        {
            Caja(Oscuro, new Vector3(0, alto - 0.1f, z), new Vector3(w, 0.22f, 0.3f), sala, 0.02f, 1).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (float x in new[] { -w / 4, w / 4 })
            {
                Cilindro(Negro, new Vector3(x, alto - 0.45f, z), 0.015f, 0.55f, sala);
                Malla(Torno("pantalla", 18, V(0.48f, 0), V(0.3f, 0.2f), V(0.08f, 0.3f), V(0, 0.3f)), Mat(Hex(0x2e7d5b), Tex.Metal, 0.5f, 0.4f), new Vector3(x, alto - 1, z), sala, false);
                Bola(Brillante(Hex(0xfff2c2), 1.2f), new Vector3(x, alto - 0.95f, z), new Vector3(0.45f, 0.22f, 0.45f), sala);
            }
        }
        // Luces calidas
        for (float z = 5; z < d; z += 9)
        {
            var l = Grupo("Foco", new Vector3(0, 3.4f, z), sala).gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.range = 13; l.intensity = 0.55f; l.color = Hex(0xffdcae);
        }
        // Cajas y barriles en las esquinas del fondo
        foreach (float s in new[] { -1f, 1f })
        {
            var c = new Vector3(s * (mx - 0.75f), 0, d - 0.8f);
            Caja(Madera, c + new Vector3(0, 0.5f, 0), Vector3.one, sala, 0.04f, 1).localRotation = Rot(0, s * 12, 0);
            Caja(Madera, c + new Vector3(0, 1.32f, 0), Vector3.one * 0.64f, sala, 0.03f, 1.5f).localRotation = Rot(0, -s * 25, 0);
            var barril = c + new Vector3(-s * 1.1f, 0.55f, 0.1f);
            Cilindro(Mat(s > 0 ? Hex(0x1565c0) : Hex(0xc62828), Tex.Metal, 0.5f, 0.4f), barril, 0.4f, 1.1f, sala);
            foreach (float y in new[] { -0.3f, 0.3f }) Malla(Toro(0.41f, 0.025f), Acero, barril + Vector3.up * y, sala);
        }
        // La nave no se mueve: se dibuja junta, con muchas menos llamadas
        StaticBatchingUtility.Combine(sala.gameObject);
    }

    void Pared(Material m, Vector3 pos, Vector3 s) =>
        Caja(m, pos, s, sala, 0, 0.45f).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
}

