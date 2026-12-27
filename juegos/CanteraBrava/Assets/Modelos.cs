using System.Collections.Generic;
using UnityEngine;

// Todos los modelos 3D del juego, construidos por codigo en estilo low poly.
public static class Modelos
{
    static Shader solido;
    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();

    public static readonly Color Madera = new Color(0.55f, 0.35f, 0.18f);
    public static readonly Color MaderaOscura = new Color(0.36f, 0.22f, 0.11f);
    public static readonly Color Metal = new Color(0.62f, 0.65f, 0.70f);
    public static readonly Color MetalOscuro = new Color(0.25f, 0.27f, 0.31f);
    public static readonly Color Oro = new Color(1f, 0.76f, 0.12f);
    public static readonly Color Diamante = new Color(0.30f, 0.88f, 0.95f);

    public static Material Mat(Color c, float brillo = 0)
    {
        string k = ColorUtility.ToHtmlStringRGB(c) + brillo;
        Material m;
        if (materiales.TryGetValue(k, out m)) return m;
        if (solido == null) solido = Resources.Load<Shader>("Solido");
        m = new Material(solido);
        m.color = c;
        m.SetFloat("_Brillo", brillo);
        materiales[k] = m;
        return m;
    }

    public static Transform Grupo(string nombre, Transform padre, Vector3 pos)
    {
        Transform t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        return t;
    }

    static Transform Pieza(Mesh malla, Transform padre, Vector3 pos, Vector3 escala, Color c, Vector3 giro, float brillo)
    {
        Transform t = Grupo("p", padre, pos);
        t.localScale = escala;
        t.localEulerAngles = giro;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Mat(c, brillo);
        return t;
    }

    public static Transform Caja(Transform padre, Vector3 pos, Vector3 tam, Color c, Vector3 giro = default(Vector3), float brillo = 0)
    { return Pieza(Prisma("caja", 4, 1, 45), padre, pos, tam, c, giro, brillo); }

    // Cilindro de alto "alto" y diametro "d"; punta = 0 hace un cono.
    public static Transform Cilindro(Transform padre, Vector3 pos, float d, float alto, Color c, Vector3 giro = default(Vector3), float punta = 1, float brillo = 0)
    { return Pieza(Prisma("cil" + punta, 10, punta, 0), padre, pos, new Vector3(d, alto, d), c, giro, brillo); }

    public static Transform Piedra(Transform padre, Vector3 pos, Vector3 tam, Color c, int variante, float brillo = 0)
    { return Pieza(MallaPiedra(variante % 6), padre, pos, tam, c, new Vector3(0, variante * 67 % 360, 0), brillo); }

    static void Cara(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
    {
        // Vertices sin compartir para que las caras se vean planas
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) { Vector3 x = b; b = c; c = x; }
        int n = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        t.Add(n); t.Add(n + 1); t.Add(n + 2);
    }

    static Mesh Crear(string clave, List<Vector3> v, List<int> t)
    {
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        mallas[clave] = m;
        return m;
    }

    static Mesh Prisma(string clave, int lados, float punta, float desfase)
    {
        Mesh m;
        if (mallas.TryGetValue(clave, out m)) return m;
        var v = new List<Vector3>(); var t = new List<int>();
        float radio = lados == 4 ? 0.7071068f : 0.5f;
        for (int i = 0; i < lados; i++)
        {
            float a = (desfase + i * 360f / lados) * Mathf.Deg2Rad, b = (desfase + (i + 1) * 360f / lados) * Mathf.Deg2Rad;
            Vector3 d0 = new Vector3(Mathf.Cos(a) * radio, -0.5f, Mathf.Sin(a) * radio);
            Vector3 d1 = new Vector3(Mathf.Cos(b) * radio, -0.5f, Mathf.Sin(b) * radio);
            Vector3 u0 = new Vector3(d0.x * punta, 0.5f, d0.z * punta);
            Vector3 u1 = new Vector3(d1.x * punta, 0.5f, d1.z * punta);
            Cara(v, t, d0, d1, u1);
            if (punta > 0) Cara(v, t, d0, u1, u0);
            Cara(v, t, new Vector3(0, -0.5f, 0), d0, d1);
            if (punta > 0) Cara(v, t, new Vector3(0, 0.5f, 0), u0, u1);
        }
        return Crear(clave, v, t);
    }

    // Icosaedro subdividido y deformado.
    static Mesh MallaPiedra(int variante)
    {
        string clave = "piedra" + variante;
        Mesh m;
        if (mallas.TryGetValue(clave, out m)) return m;
        float f = (1 + Mathf.Sqrt(5)) / 2;
        Vector3[] p = {
            new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0),
            new Vector3(0, -1, f), new Vector3(0, 1, f), new Vector3(0, -1, -f), new Vector3(0, 1, -f),
            new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1) };
        int[] c = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        System.Func<Vector3, Vector3> deforma = x =>
        {
            x.Normalize();
            float ruido = Mathf.Sin(x.x * 4.1f + variante) * Mathf.Sin(x.y * 3.7f + variante * 2) * Mathf.Sin(x.z * 4.9f + variante * 3);
            return x * (0.52f + ruido * 0.14f);
        };
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < c.Length; i += 3)
        {
            Vector3 a = p[c[i]].normalized, b = p[c[i + 1]].normalized, d = p[c[i + 2]].normalized;
            Vector3 ab = deforma(a + b), bd = deforma(b + d), da = deforma(d + a);
            a = deforma(a); b = deforma(b); d = deforma(d);
            Cara(v, t, a, ab, da); Cara(v, t, ab, b, bd); Cara(v, t, da, bd, d); Cara(v, t, ab, bd, da);
        }
        return Crear(clave, v, t);
    }

    // Veta: roca con trozos de mineral o cristales segun el tipo (0 piedra, 1 cobre, 2 hierro, 3 oro, 4 diamante).
    public static void Veta(Transform raiz, int tipo, int variante)
    {
        Color[] roca = { new Color(0.56f, 0.57f, 0.60f), new Color(0.50f, 0.46f, 0.43f), new Color(0.40f, 0.42f, 0.47f), new Color(0.36f, 0.31f, 0.29f), new Color(0.20f, 0.22f, 0.32f) };
        Color[] mineral = { new Color(0.68f, 0.69f, 0.72f), new Color(0.95f, 0.48f, 0.22f), new Color(0.86f, 0.83f, 0.80f), Oro, Diamante };
        Piedra(raiz, new Vector3(0, 0.55f, 0), new Vector3(1.5f, 1.25f, 1.4f), roca[tipo], variante);
        Piedra(raiz, new Vector3(0.62f, 0.2f, 0.3f), Vector3.one * 0.6f, roca[tipo], variante + 1);
        Piedra(raiz, new Vector3(-0.6f, 0.16f, -0.35f), Vector3.one * 0.45f, roca[tipo], variante + 2);
        var azar = new System.Random(variante * 31 + tipo);
        int cuantos = tipo == 0 ? 3 : 8;
        for (int i = 0; i < cuantos; i++)
        {
            float a = i * Mathf.PI * 2 / cuantos, h = 0.3f + (float)azar.NextDouble() * 0.7f;
            float r = 0.68f - Mathf.Abs(h - 0.55f) * 0.45f;
            Vector3 q = new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
            if (tipo == 4)
                Cilindro(raiz, q * 1.05f, 0.2f, 0.55f, mineral[tipo], new Vector3(Mathf.Sin(a) * 50, 0, -Mathf.Cos(a) * 50), 0, 0.45f);
            else
                Piedra(raiz, q, Vector3.one * (tipo == 0 ? 0.22f : 0.3f), mineral[tipo], variante + i, tipo == 3 ? 0.3f : 0);
        }
    }

    // Herramienta en la mano. El origen es el punto de agarre.
    public static void Herramienta(Transform r, int tipo)
    {
        if (tipo == 3)
        {
            Caja(r, new Vector3(0, 0.02f, -0.02f), new Vector3(0.09f, 0.2f, 0.09f), MetalOscuro, new Vector3(-15, 0, 0));
            Caja(r, new Vector3(0, 0.17f, 0.04f), new Vector3(0.22f, 0.18f, 0.3f), new Color(0.95f, 0.62f, 0.05f));
            Caja(r, new Vector3(0, 0.17f, -0.13f), new Vector3(0.17f, 0.13f, 0.08f), MetalOscuro);
            Cilindro(r, new Vector3(0, 0.17f, 0.24f), 0.17f, 0.1f, Metal, new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++)
                Cilindro(r, new Vector3(0, 0.17f, 0.32f + i * 0.075f), 0.14f - i * 0.028f, 0.09f, i % 2 == 0 ? Metal : MetalOscuro, new Vector3(90, 0, 0), 0.6f);
            return;
        }
        Cilindro(r, new Vector3(0, 0.14f, 0), 0.055f, 0.64f, tipo == 4 ? MetalOscuro : Madera);
        Cilindro(r, new Vector3(0, -0.14f, 0), 0.072f, 0.14f, MaderaOscura);
        if (tipo == 2)
        {
            Caja(r, new Vector3(0, 0.48f, 0), new Vector3(0.18f, 0.18f, 0.34f), MetalOscuro);
            for (int s = -1; s <= 1; s += 2) Caja(r, new Vector3(0, 0.48f, s * 0.19f), new Vector3(0.21f, 0.21f, 0.06f), Metal);
            return;
        }
        Color c = tipo == 0 ? new Color(0.50f, 0.34f, 0.24f) : tipo == 1 ? Metal : Diamante;
        float brillo = tipo == 4 ? 0.35f : 0;
        Caja(r, new Vector3(0, 0.45f, 0), new Vector3(0.09f, 0.11f, 0.14f), tipo == 4 ? Oro : MetalOscuro);
        for (int s = -1; s <= 1; s += 2)
        {
            Caja(r, new Vector3(0, 0.44f, s * 0.14f), new Vector3(0.06f, 0.075f, 0.17f), c, new Vector3(s * 14, 0, 0), brillo);
            Cilindro(r, new Vector3(0, 0.39f, s * 0.27f), 0.065f, 0.15f, c, new Vector3(s * 118, 0, 0), 0, brillo);
        }
    }

    public static void Persona(Transform r, Color camisa, out Transform brazo)
    {
        Color piel = new Color(0.93f, 0.72f, 0.55f), pantalon = new Color(0.22f, 0.26f, 0.38f);
        for (int s = -1; s <= 1; s += 2)
        {
            Caja(r, new Vector3(s * 0.15f, 0.35f, 0), new Vector3(0.22f, 0.7f, 0.26f), pantalon);
            Caja(r, new Vector3(s * 0.15f, 0.07f, 0.06f), new Vector3(0.24f, 0.14f, 0.38f), MaderaOscura);
        }
        Caja(r, new Vector3(0, 1.05f, 0), new Vector3(0.62f, 0.7f, 0.36f), camisa);
        Caja(r, new Vector3(0, 1.63f, 0), new Vector3(0.42f, 0.4f, 0.4f), piel);
        for (int s = -1; s <= 1; s += 2) Caja(r, new Vector3(s * 0.1f, 1.67f, 0.205f), new Vector3(0.07f, 0.07f, 0.02f), MetalOscuro);
        Cilindro(r, new Vector3(0, 1.91f, 0), 0.52f, 0.2f, Oro, default(Vector3), 0.6f);
        Cilindro(r, new Vector3(0, 1.82f, 0), 0.62f, 0.05f, Oro);
        Caja(r, new Vector3(-0.4f, 1.05f, 0), new Vector3(0.16f, 0.65f, 0.2f), camisa);
        brazo = Grupo("brazo", r, new Vector3(0.4f, 1.3f, 0));
        Caja(brazo, new Vector3(0, -0.25f, 0), new Vector3(0.16f, 0.65f, 0.2f), camisa);
        Transform h = Grupo("h", brazo, new Vector3(0, -0.55f, 0.05f));
        h.localEulerAngles = new Vector3(90, 0, 0);
        Herramienta(h, 1);
    }

    // Alcancia con forma de cerdito. Mira hacia -Z.
    public static void Alcancia(Transform r, bool dorada)
    {
        Color c = dorada ? Oro : new Color(0.97f, 0.55f, 0.66f), osc = dorada ? new Color(0.8f, 0.55f, 0.05f) : new Color(0.83f, 0.36f, 0.5f);
        float b = dorada ? 0.3f : 0.05f;
        Piedra(r, new Vector3(0, 0.72f, 0), new Vector3(1.15f, 1f, 1.35f), c, 0, b);
        Piedra(r, new Vector3(0, 0.82f, -0.62f), Vector3.one * 0.72f, c, 3, b);
        Cilindro(r, new Vector3(0, 0.76f, -0.98f), 0.34f, 0.18f, osc, new Vector3(90, 0, 0), 1, b);
        for (int s = -1; s <= 1; s += 2)
        {
            Caja(r, new Vector3(s * 0.08f, 0.76f, -1.075f), new Vector3(0.06f, 0.1f, 0.02f), MaderaOscura);
            Caja(r, new Vector3(s * 0.16f, 0.98f, -0.93f), new Vector3(0.09f, 0.09f, 0.05f), MetalOscuro);
            Cilindro(r, new Vector3(s * 0.27f, 1.19f, -0.56f), 0.24f, 0.3f, osc, new Vector3(0, 0, -s * 25), 0, b);
            for (int z = -1; z <= 1; z += 2) Cilindro(r, new Vector3(s * 0.33f, 0.18f, z * 0.38f), 0.26f, 0.36f, osc, default(Vector3), 1, b);
        }
        Caja(r, new Vector3(0, 1.22f, 0.05f), new Vector3(0.1f, 0.03f, 0.42f), MetalOscuro);
        Cilindro(r, new Vector3(0, 1.34f, 0.05f), 0.32f, 0.05f, Oro, new Vector3(0, 0, 90), 1, 0.4f);
    }

    // Hoyo que se alimenta. Devuelve el aro giratorio.
    public static Transform Hoyo(Transform r)
    {
        Cilindro(r, new Vector3(0, 0.02f, 0), 2.5f, 0.04f, new Color(0.35f, 0.12f, 0.55f), default(Vector3), 1, 0.5f);
        Cilindro(r, new Vector3(0, 0.035f, 0), 2.1f, 0.05f, new Color(0.12f, 0.02f, 0.2f));
        Cilindro(r, new Vector3(0, 0.05f, 0), 1.6f, 0.05f, Color.black);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI * 2 / 14;
            Piedra(r, new Vector3(Mathf.Cos(a) * 1.25f, 0.08f, Mathf.Sin(a) * 1.25f), Vector3.one * 0.34f, new Color(0.34f, 0.28f, 0.4f), i);
        }
        Transform giro = Grupo("giro", r, Vector3.zero);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.PI * 2 / 10, d = 0.45f + (i % 3) * 0.2f;
            Caja(giro, new Vector3(Mathf.Cos(a) * d, 0.12f + (i % 4) * 0.06f, Mathf.Sin(a) * d), Vector3.one * 0.08f,
                new Color(0.75f, 0.4f, 1f), new Vector3(30, i * 36, 45), 1);
        }
        return giro;
    }

    public static void Robot(Transform r, out Transform brazo)
    {
        Color c = new Color(0.95f, 0.62f, 0.08f);
        for (int s = -1; s <= 1; s += 2) Caja(r, new Vector3(s * 0.3f, 0.13f, 0), new Vector3(0.18f, 0.26f, 0.72f), MetalOscuro);
        Caja(r, new Vector3(0, 0.52f, 0), new Vector3(0.55f, 0.52f, 0.46f), c);
        Caja(r, new Vector3(0, 0.99f, 0), new Vector3(0.44f, 0.34f, 0.38f), Metal);
        Caja(r, new Vector3(0, 1.0f, 0.2f), new Vector3(0.3f, 0.1f, 0.03f), Diamante, default(Vector3), 1);
        Cilindro(r, new Vector3(0, 1.28f, 0), 0.04f, 0.24f, MetalOscuro);
        Caja(r, new Vector3(0, 1.43f, 0), Vector3.one * 0.09f, new Color(0.9f, 0.2f, 0.15f), default(Vector3), 0.8f);
        brazo = Grupo("brazo", r, new Vector3(0.37f, 0.68f, 0));
        Caja(brazo, new Vector3(0, -0.16f, 0), new Vector3(0.11f, 0.38f, 0.13f), Metal);
        Transform h = Grupo("h", brazo, new Vector3(0, -0.34f, 0.06f));
        h.localEulerAngles = new Vector3(90, 0, 0);
        h.localScale = Vector3.one * 0.8f;
        Herramienta(h, 1);
    }

    public static void Barril(Transform r, Vector3 p)
    {
        Cilindro(r, p + Vector3.up * 0.55f, 0.85f, 1.1f, Madera);
        for (int i = -1; i <= 1; i += 2) Cilindro(r, p + Vector3.up * (0.55f + i * 0.35f), 0.89f, 0.09f, MetalOscuro);
    }

    public static void Cajon(Transform r, Vector3 p, float t)
    {
        Caja(r, p + Vector3.up * t / 2, Vector3.one * t, Madera);
        for (int i = -1; i <= 1; i += 2) Caja(r, p + Vector3.up * (t / 2 + i * t * 0.42f), new Vector3(t * 1.04f, t * 0.14f, t * 1.04f), MaderaOscura);
    }

    public static void Carreta(Transform r)
    {
        for (int i = 0; i < 9; i++) Caja(r, new Vector3(0, 0.04f, -3 + i * 0.75f), new Vector3(1.7f, 0.07f, 0.22f), MaderaOscura);
        for (int s = -1; s <= 1; s += 2) Caja(r, new Vector3(s * 0.6f, 0.11f, 0), new Vector3(0.1f, 0.08f, 7), Metal);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) Cilindro(r, new Vector3(x * 0.72f, 0.35f, z * 0.6f), 0.5f, 0.14f, MetalOscuro, new Vector3(0, 0, 90));
        Caja(r, new Vector3(0, 0.55f, 0), new Vector3(1.2f, 0.1f, 1.7f), MetalOscuro);
        for (int s = -1; s <= 1; s += 2)
        {
            Caja(r, new Vector3(s * 0.68f, 0.95f, 0), new Vector3(0.1f, 0.8f, 1.8f), Metal, new Vector3(0, 0, -s * 10));
            Caja(r, new Vector3(0, 0.95f, s * 0.88f), new Vector3(1.3f, 0.8f, 0.1f), Metal, new Vector3(s * 10, 0, 0));
        }
        for (int i = 0; i < 9; i++) Piedra(r, new Vector3((i % 3 - 1) * 0.36f, 1.25f + (i == 4 ? 0.2f : 0), (i / 3 - 1) * 0.5f), Vector3.one * 0.5f, i == 4 ? Oro : Metal, i);
    }

    public static void Pino(Transform r, float alto)
    {
        Cilindro(r, new Vector3(0, alto * 0.15f, 0), alto * 0.1f, alto * 0.3f, MaderaOscura);
        for (int i = 0; i < 3; i++)
            Cilindro(r, new Vector3(0, alto * (0.4f + i * 0.2f), 0), alto * (0.55f - i * 0.12f), alto * 0.38f, new Color(0.16f, 0.45f + i * 0.04f, 0.22f), default(Vector3), 0);
    }

    public static void Farol(Transform r)
    {
        Cilindro(r, new Vector3(0, 1.2f, 0), 0.14f, 2.4f, MaderaOscura);
        Caja(r, new Vector3(0, 2.55f, 0), new Vector3(0.28f, 0.34f, 0.28f), new Color(1f, 0.85f, 0.4f), default(Vector3), 0.8f);
        Cilindro(r, new Vector3(0, 2.83f, 0), 0.46f, 0.2f, MetalOscuro, default(Vector3), 0);
    }
}
