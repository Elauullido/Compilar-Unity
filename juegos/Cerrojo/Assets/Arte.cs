using System;
using System.Collections.Generic;
using UnityEngine;

// Texturas, materiales, mallas, letreros y sonidos: todo se genera al arrancar
public partial class Juego
{
    Material matBase, matLuz;
    Shader shaderTexto;
    Font fuenteTexto, fuenteTitulo;
    Material matTexto;
    Texture2D texAzulejo, texMuro, texSuelo, texMetal, texOxido, texMadera, texPapel;
    readonly Texture2D[] texSimbolos = new Texture2D[4];
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    Mesh mallaAro;

    static readonly Color[] TonoLlave = { new Color(0.85f, 0.12f, 0.1f), new Color(0.15f, 0.4f, 0.95f), new Color(0.95f, 0.8f, 0.1f), new Color(0.15f, 0.75f, 0.25f) };

    static float Ruido(float x, float y, int octavas)
    {
        float t = 0, a = 0.5f;
        for (int i = 0; i < octavas; i++) { t += a * Mathf.PerlinNoise(x, y); x *= 2.13f; y *= 2.13f; a *= 0.5f; }
        return t;
    }

    static Texture2D Pintar(int lado, Func<float, float, Color> f)
    {
        var t = new Texture2D(lado, lado, TextureFormat.RGBA32, true);
        var p = new Color32[lado * lado];
        for (int y = 0; y < lado; y++)
            for (int x = 0; x < lado; x++) p[y * lado + x] = f((float)x / lado, (float)y / lado);
        t.SetPixels32(p);
        t.Apply(true);
        return t;
    }

    void CrearTexturas()
    {
        texMuro = Pintar(256, (u, v) =>
        {
            float n = Ruido(u * 9, v * 9, 4), mancha = Ruido(u * 3 + 7, v * 3 + 2, 3);
            float fila = Mathf.Floor(v * 4), bx = u * 2 + (fila % 2) * 0.5f;
            bool junta = Mathf.Repeat(v * 4, 1) < 0.035f || Mathf.Repeat(bx, 1) < 0.018f;
            float c = 0.34f + n * 0.4f - Mathf.Max(0, mancha - 0.5f) * 0.8f;
            if (junta) c *= 0.55f;
            return new Color(c, c * 0.98f, c * 0.95f, 1);
        });
        texAzulejo = Pintar(256, (u, v) =>
        {
            float c = 0.62f + Ruido(u * 30, v * 30, 2) * 0.16f;
            float mugre = Mathf.SmoothStep(0.42f, 0.7f, Ruido(u * 5 + 21, v * 4 + 13, 4));
            var color = Color.Lerp(new Color(c * 0.92f, c, c * 0.9f), new Color(0.24f, 0.17f, 0.08f), mugre);
            if (Mathf.Repeat(u * 6, 1) < 0.05f || Mathf.Repeat(v * 4, 1) < 0.05f) color *= 0.38f;
            // chorreados de oxido
            float chorro = Ruido(u * 24, v * 1.5f, 3);
            if (chorro > 0.62f) color = Color.Lerp(color, new Color(0.3f, 0.12f, 0.05f), (chorro - 0.62f) * 3);
            color.a = 1;
            return color;
        });
        texSuelo = Pintar(256, (u, v) =>
        {
            float c = 0.22f + Ruido(u * 14, v * 14, 4) * 0.35f;
            if (Mathf.Repeat(u * 3, 1) < 0.015f || Mathf.Repeat(v * 3, 1) < 0.015f) c *= 0.5f;
            float grieta = Mathf.Abs(Ruido(u * 5 + 11, v * 5, 3) - 0.45f);
            if (grieta < 0.008f) c *= 0.45f;
            return new Color(c, c, c * 1.02f, 1);
        });
        texMetal = Pintar(128, (u, v) =>
        {
            float c = 0.55f + Ruido(u * 3, v * 40, 3) * 0.4f;
            return new Color(c, c, c, 1);
        });
        texOxido = Pintar(128, (u, v) =>
        {
            float c = 0.45f + Ruido(u * 12, v * 12, 4) * 0.5f;
            float o = Mathf.SmoothStep(0.38f, 0.6f, Ruido(u * 5 + 3, v * 5 + 9, 4));
            return Color.Lerp(new Color(c, c, c), new Color(c * 0.85f, c * 0.45f, c * 0.22f), o);
        });
        texMadera = Pintar(128, (u, v) =>
        {
            float veta = Ruido(u * 2, v * 30, 3);
            float c = 0.6f + veta * 0.5f;
            if (Mathf.Repeat(v * 5, 1) < 0.04f) c *= 0.5f;
            return new Color(c, c * 0.92f, c * 0.85f, 1);
        });
        texPapel = Pintar(128, (u, v) =>
        {
            float c = 0.75f + Ruido(u * 8, v * 8, 4) * 0.3f;
            return new Color(c, c * 0.95f, c * 0.82f, 1);
        });
        // Simbolos de las palancas: circulo, triangulo, cuadrado y cruz
        for (int s = 0; s < 4; s++)
        {
            int k = s;
            texSimbolos[s] = Pintar(128, (u, v) =>
            {
                float x = u - 0.5f, y = v - 0.5f;
                bool dentro = k == 0 ? x * x + y * y < 0.16f
                    : k == 1 ? y > -0.32f && y < 0.38f - Mathf.Abs(x) * 1.7f
                    : k == 2 ? Mathf.Abs(x) < 0.33f && Mathf.Abs(y) < 0.33f
                    : (Mathf.Abs(x) < 0.13f && Mathf.Abs(y) < 0.4f) || (Mathf.Abs(y) < 0.13f && Mathf.Abs(x) < 0.4f);
                return dentro ? TonoLlave[k] : new Color(0.06f, 0.06f, 0.06f);
            });
        }
        mallaAro = Aro(0.5f, 0.09f, 24, 8);
    }

    // Material con textura, color y repeticion (se reutilizan)
    Material Mat(Color color, Texture2D tex = null, float rx = 1, float ry = 1, float brillo = 0.1f, float metal = 0)
    {
        string clave = ColorUtility.ToHtmlStringRGB(color) + (tex == null ? 0 : tex.GetInstanceID()) + "/" + rx + "/" + ry + "/" + brillo + "/" + metal;
        if (materiales.TryGetValue(clave, out var m)) return m;
        m = new Material(matBase) { color = color, mainTexture = tex };
        m.mainTextureScale = new Vector2(rx, ry);
        m.SetFloat("_Glossiness", brillo);
        m.SetFloat("_Metallic", metal);
        materiales[clave] = m;
        return m;
    }

    // Material que brilla solo (lamparas y pantallas)
    Material Brillante(Color color, float fuerza = 1)
    {
        var m = new Material(matLuz) { color = color };
        m.SetColor("_EmissionColor", color * fuerza);
        return m;
    }

    Transform Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Material m, bool solido = false)
    {
        var go = GameObject.CreatePrimitive(tipo);
        if (!solido) { var c = go.GetComponent<Collider>(); if (c != null) DestroyImmediate(c); }
        go.GetComponent<Renderer>().sharedMaterial = m;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        return go.transform;
    }

    Transform Grupo(Transform padre, Vector3 pos, string nombre = "g")
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        return t;
    }

    static Toque Tocable(Transform t, string clase, int a, int b, Vector3 tam, Vector3 centro = default)
    {
        var c = t.gameObject.AddComponent<BoxCollider>();
        var e = t.localScale;
        c.size = new Vector3(tam.x / e.x, tam.y / e.y, tam.z / e.z);
        c.center = new Vector3(centro.x / e.x, centro.y / e.y, centro.z / e.z);
        var q = t.gameObject.AddComponent<Toque>();
        q.clase = clase; q.a = a; q.b = b;
        return q;
    }

    TextMesh Letrero(Transform padre, Vector3 pos, float giro, string texto, float alto, Color color, bool titulo = false)
    {
        var go = new GameObject("letrero");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, giro, 0);
        var t = go.AddComponent<TextMesh>();
        var f = titulo ? fuenteTitulo : fuenteTexto;
        t.font = f;
        t.fontSize = 72;
        t.characterSize = alto * 10f / 72f;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = color;
        t.text = texto;
        go.GetComponent<MeshRenderer>().sharedMaterial = MatTexto(f);
        return t;
    }

    readonly Dictionary<Font, Material> matTextos = new Dictionary<Font, Material>();
    Material MatTexto(Font f)
    {
        if (matTextos.TryGetValue(f, out var m)) return m;
        m = new Material(shaderTexto) { mainTexture = f.material.mainTexture };
        matTextos[f] = m;
        return m;
    }

    void TexturaLetras(Font f) { if (matTextos.TryGetValue(f, out var m)) m.mainTexture = f.material.mainTexture; }

    static Mesh Aro(float radio, float grosor, int n, int m)
    {
        var v = new Vector3[(n + 1) * (m + 1)];
        var nor = new Vector3[v.Length];
        var tri = new List<int>();
        for (int i = 0; i <= n; i++)
            for (int j = 0; j <= m; j++)
            {
                float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI * 2 / m;
                var centro = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radio;
                var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
                v[i * (m + 1) + j] = centro + d * grosor;
                nor[i * (m + 1) + j] = d;
                if (i < n && j < m)
                {
                    int p = i * (m + 1) + j, q = p + m + 1;
                    tri.AddRange(new[] { p, q, p + 1, p + 1, q, q + 1 });
                }
            }
        var malla = new Mesh { vertices = v, normals = nor, triangles = tri.ToArray(), uv = new Vector2[v.Length] };
        return malla;
    }

    Transform CrearAro(Transform padre, Vector3 pos, float diametro, Material m)
    {
        var go = new GameObject("aro");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * diametro;
        go.AddComponent<MeshFilter>().sharedMesh = mallaAro;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    // ---------- Sonidos ----------
    AudioSource altavoz, fondo;
    readonly Dictionary<string, AudioClip> sonidos = new Dictionary<string, AudioClip>();

    static AudioClip Onda(string nombre, float dur, Func<float, float, float> f)
    {
        const int hz = 22050;
        var d = new float[(int)(dur * hz)];
        var azar = new System.Random(nombre.GetHashCode());
        float suave = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / hz;
            suave += ((float)azar.NextDouble() * 2 - 1 - suave) * 0.25f;
            d[i] = Mathf.Clamp(f(t, suave), -1, 1);
        }
        var c = AudioClip.Create(nombre, d.Length, 1, hz, false);
        c.SetData(d, 0);
        return c;
    }

    static float Seno(float hz, float t) => Mathf.Sin(t * hz * Mathf.PI * 2);

    void CrearSonidos()
    {
        altavoz = gameObject.AddComponent<AudioSource>();
        fondo = gameObject.AddComponent<AudioSource>();
        Action<string, float, Func<float, float, float>> s = (n, d, f) => sonidos[n] = Onda(n, d, f);
        s("coger", 0.12f, (t, r) => Seno(420 + t * 2500, t) * Mathf.Exp(-t * 30) * 0.5f);
        s("soltar", 0.2f, (t, r) => (r * 0.8f + Seno(110, t)) * Mathf.Exp(-t * 22) * 0.6f);
        s("trampilla", 0.45f, (t, r) => (r * Mathf.Exp(-t * 14) + Seno(310, t) * Seno(47, t) * Mathf.Exp(-t * 7)) * 0.6f);
        s("metal", 0.6f, (t, r) => (Seno(523, t) + Seno(847, t) * 0.6f + Seno(1391, t) * 0.3f) * Mathf.Exp(-t * 9) * 0.3f);
        s("error", 0.5f, (t, r) => Mathf.Sign(Seno(96, t)) * 0.25f * Mathf.Min(1, (0.5f - t) * 10));
        s("listo", 0.7f, (t, r) => (Seno(t < 0.18f ? 392 : 587, t) + Seno(t < 0.18f ? 196 : 294, t)) * Mathf.Exp(-t * 4) * 0.25f);
        s("tecla", 0.07f, (t, r) => Seno(980, t) * Mathf.Exp(-t * 40) * 0.4f);
        s("palanca", 0.25f, (t, r) => r * (Mathf.Exp(-t * 35) + (t > 0.1f ? Mathf.Exp(-(t - 0.1f) * 40) : 0)) * 0.9f);
        s("crear", 0.8f, (t, r) => (r * 0.5f + Seno(300 + t * 700, t) * 0.4f) * Mathf.Sin(t / 0.8f * Mathf.PI) * 0.6f);
        s("trapo", 0.9f, (t, r) => r * Mathf.Abs(Seno(3.2f, t)) * 0.7f);
        s("vapor", 1.4f, (t, r) => r * Mathf.Exp(-t * 2.2f) * 0.8f);
        s("puerta", 1.8f, (t, r) => (r * 0.7f + Seno(62, t) + Seno(93, t) * 0.5f) * Mathf.Min(1, t * 6) * Mathf.Min(1, (1.8f - t) * 3) * 0.35f);
        s("latido", 0.45f, (t, r) => (Seno(55, t) * Mathf.Exp(-t * 18) + (t > 0.2f ? Seno(48, t) * Mathf.Exp(-(t - 0.2f) * 18) : 0)) * 0.9f);
        s("paso", 0.11f, (t, r) => r * Mathf.Exp(-t * 45) * 0.7f);
        // Zumbido de fondo sin saltos (periodos enteros en 8 s)
        fondo.clip = Onda("ambiente", 8, (t, r) =>
            (Seno(48, t) * 0.5f + Seno(72.25f, t) * 0.3f + Seno(96.125f, t) * 0.15f) * (0.6f + 0.4f * Seno(0.25f, t)) * 0.35f
            + r * 0.04f * (1 - Seno(0.125f, t)));
        fondo.loop = true;
        fondo.Play();
    }

    void Sonar(string nombre, float volumen = 1)
    {
        if (altavoz != null && sonidos.TryGetValue(nombre, out var c)) altavoz.PlayOneShot(c, volumen);
    }
}
