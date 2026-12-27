using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Gelatina S.A.: aplasta, carga, tritura, tira al agujero, mejora y paga la deuda.
public partial class Juego : MonoBehaviour
{
    const double Deuda = 250000;

    class Bicho { public Transform t, cuerpo; public int tipo; public bool oro; public double hp, max; public Vector3 meta; public float salto, dolor; }
    class Cosa { public Transform t; public bool cubo; public double valor; public Vector3 desde; public float vuelo = 1; public bool reservada; }
    class Volando { public Cosa c; public Vector3 desde, hasta; public float t; public Action fin; }
    class Robot { public Transform t; public Cosa meta; public readonly List<Cosa> carga = new List<Cosa>(); }
    class Texto { public Vector3 p; public string s; public float t; public Color c; }
    class Trozo { public Transform t; public Vector3 v; public float vida; }

    static readonly string[] NombreZona = { "Pradera", "Chicle", "Glaciar", "Uva" };
    static readonly Color[] ColorBicho = { new Color(0.35f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.65f), new Color(0.25f, 0.65f, 1f), new Color(0.65f, 0.3f, 0.95f) };
    static readonly double[] VidaBicho = { 3, 16, 80, 400 };
    static readonly double[] ValorBicho = { 2, 10, 48, 230 };
    static readonly double[] CosteZona = { 0, 250, 3000, 22000 };
    // x minimo, x maximo, z minimo, z maximo
    static readonly Rect BaseR = Rect.MinMaxRect(-15, -12, 15, 7);
    static readonly Rect[] ZonaR = {
        Rect.MinMaxRect(-8, 6.8f, 8, 21), Rect.MinMaxRect(-24, 7, -7.8f, 21),
        Rect.MinMaxRect(7.8f, 7, 24, 21), Rect.MinMaxRect(-10, 20.8f, 10, 36) };
    static readonly Vector3[] PadZona = { Vector3.zero, new Vector3(-5.8f, 0, 14), new Vector3(5.8f, 0, 14), new Vector3(0, 0, 18.5f) };

    static readonly Vector3 PosTrit = new Vector3(-8, 0, -1);
    static readonly Vector3 EntradaTrit = new Vector3(-8, 0, 2);
    static readonly Vector3 SalidaTrit = new Vector3(-4.3f, 0, -1);
    static readonly Vector3 PosAgujero = new Vector3(7, 0, -1);
    static readonly Vector3 PosTienda = new Vector3(0, 0, -8.5f);
    static readonly Vector3 PosChancho = new Vector3(10, 0, -8);

    // Estado guardado
    double dinero, pagado;
    float tiempoJugado;
    bool ganado;
    int prestigio;
    bool[] zonas = { true, false, false, false };
    double[] abonado = new double[4];

    Camera cam;
    Material baseMat;
    readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
    Transform jugador, modelo, brazo, cabezaMartillo, mochila, rodillo1, rodillo2, cinta, anillo;
    Transform[] vallas = new Transform[4], pads = new Transform[4];
    readonly List<Bicho> bichos = new List<Bicho>();
    readonly List<Cosa> suelo = new List<Cosa>();
    readonly List<Cosa> carga = new List<Cosa>();
    readonly List<Cosa> bandeja = new List<Cosa>();
    readonly List<Cosa> enCinta = new List<Cosa>();
    readonly Queue<Cosa> colaTrit = new Queue<Cosa>();
    readonly List<Volando> vuelos = new List<Volando>();
    readonly List<Robot> robots = new List<Robot>();
    readonly List<Texto> textos = new List<Texto>();
    readonly List<Trozo> trozos = new List<Trozo>();
    float golpe, animGolpe, tSoltar, tTrit, tCinta, tGuardar, temblor, tPad;
    float[] tSpawn = new float[4];

    int N(string id) => Mejora(id).nivel;
    double Dano => (1 + N("fuerza")) * Math.Pow(1.25, N("fuerza"));
    float Intervalo => 0.7f * Mathf.Pow(0.91f, N("golpe"));
    float Alcance => 1.7f + 0.22f * N("tamano");
    float Velocidad => 5.5f + 0.55f * N("correr");
    int Capacidad => 6 + 4 * N("mochila");
    float Iman => 1.3f + 0.45f * N("iman");
    float TiempoTrit => 0.7f * Mathf.Pow(0.82f, N("trit"));
    double MultValor => (1 + 0.2 * N("valor")) * (1 + prestigio);
    float ProbDoble => 0.08f * N("doble");
    int MaxBichos => 6 + 2 * N("poblacion");
    float Reaparicion => 2.2f * Mathf.Pow(0.85f, N("cria"));
    float ProbOro => 0.02f + 0.012f * N("oro");

    void Start()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Application.targetFrameRate = 60;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        baseMat = Resources.Load<Material>("Base");
        PrepararPrueba();
        CrearSonidos();
        CrearMundo();
        Cargar();
        ActualizarZonas();
    }

    // ---------- Construccion ----------
    Material Mat(Color c)
    {
        Material m;
        if (mats.TryGetValue(c, out m)) return m;
        m = new Material(baseMat) { color = c };
        m.SetFloat("_Glossiness", 0.15f);
        mats[c] = m;
        return m;
    }

    Transform Pieza(PrimitiveType tipo, Color c, Vector3 pos, Vector3 escala, Transform padre = null)
    {
        var g = GameObject.CreatePrimitive(tipo);
        DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        return g.transform;
    }

    Transform Caja(Color c, Vector3 pos, Vector3 escala, Transform padre = null) => Pieza(PrimitiveType.Cube, c, pos, escala, padre);
    Transform Bola(Color c, Vector3 pos, Vector3 escala, Transform padre = null) => Pieza(PrimitiveType.Sphere, c, pos, escala, padre);
    Transform Disco(Color c, Vector3 pos, float radio, float alto, Transform padre = null) => Pieza(PrimitiveType.Cylinder, c, pos, new Vector3(radio * 2, alto / 2, radio * 2), padre);
    Transform Grupo(string n, Vector3 pos, Transform padre = null)
    {
        var t = new GameObject(n).transform;
        t.SetParent(padre, false);
        t.localPosition = pos;
        return t;
    }

    void Suelo(Rect r, Color c, float y) => Caja(c, new Vector3(r.center.x, y - 0.5f, r.center.y), new Vector3(r.width, 1, r.height));

    void CrearMundo()
    {
        cam = new GameObject("Camara").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.8f, 0.95f);
        cam.fieldOfView = 50;
        var luz = new GameObject("Sol").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.05f;
        luz.shadows = LightShadows.Hard;
        luz.shadowStrength = 0.45f;
        luz.transform.rotation = Quaternion.Euler(52, -35, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.62f);
        QualitySettings.shadowDistance = 45;

        Caja(new Color(0.3f, 0.6f, 0.85f), new Vector3(0, -1.6f, 10), new Vector3(200, 1, 200));
        Suelo(BaseR, new Color(0.78f, 0.72f, 0.6f), 0);
        Color[] pisos = { new Color(0.55f, 0.75f, 0.4f), new Color(0.95f, 0.75f, 0.8f), new Color(0.8f, 0.9f, 0.97f), new Color(0.72f, 0.62f, 0.85f) };
        for (int i = 0; i < 4; i++) Suelo(ZonaR[i], pisos[i], -0.01f * (i + 1));

        // Adornos en los bordes
        var azar = new System.Random(7);
        for (int i = 0; i < 26; i++)
        {
            float x = i % 2 == 0 ? -16.3f : 16.3f, z = -12 + (i / 2) * 1.5f;
            if (z > 6) continue;
            Disco(new Color(0.45f, 0.3f, 0.2f), new Vector3(x, 0, z), 0.2f, 1.6f);
            Bola(new Color(0.25f, 0.55f + (float)azar.NextDouble() * 0.2f, 0.3f), new Vector3(x, 1.4f, z), Vector3.one * (1.3f + (float)azar.NextDouble() * 0.6f));
        }

        // Trituradora
        var gris = new Color(0.35f, 0.37f, 0.45f);
        var tri = Grupo("Trituradora", PosTrit);
        Caja(gris, new Vector3(0, 0.9f, 0), new Vector3(3.2f, 1.8f, 2.6f), tri);
        Caja(new Color(1f, 0.75f, 0.1f), new Vector3(0, 1.85f, 1.25f), new Vector3(3.4f, 0.3f, 0.3f), tri);
        Caja(new Color(1f, 0.75f, 0.1f), new Vector3(0, 1.85f, -1.25f), new Vector3(3.4f, 0.3f, 0.3f), tri);
        rodillo1 = Rodillo(tri, -0.55f);
        rodillo2 = Rodillo(tri, 0.55f);
        Disco(new Color(1f, 0.75f, 0.1f), EntradaTrit + Vector3.up * 0.02f, 1.2f, 0.04f);
        Disco(new Color(0.2f, 0.2f, 0.25f), SalidaTrit + Vector3.up * 0.02f, 1.3f, 0.06f);

        // Agujero
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            var p = Caja(i % 2 == 0 ? new Color(0.5f, 0.45f, 0.4f) : new Color(0.62f, 0.57f, 0.5f), PosAgujero + new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)) * 1.9f, new Vector3(0.7f, 0.4f, 0.5f));
            p.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0);
        }
        Disco(Color.black, PosAgujero + Vector3.up * 0.03f, 1.8f, 0.04f);

        cinta = Grupo("Cinta", Vector3.zero);
        float largo = PosAgujero.x - SalidaTrit.x - 1.6f;
        Caja(new Color(0.18f, 0.18f, 0.2f), new Vector3(SalidaTrit.x + largo / 2, 0.2f, -1), new Vector3(largo, 0.25f, 1), cinta);
        for (float x = SalidaTrit.x + 0.5f; x < SalidaTrit.x + largo; x += 1f)
            Caja(new Color(1f, 0.75f, 0.1f), new Vector3(x, 0.34f, -1), new Vector3(0.15f, 0.02f, 0.9f), cinta);

        // Tienda
        var tienda = Grupo("Tienda", PosTienda);
        Caja(new Color(0.6f, 0.4f, 0.25f), new Vector3(0, 0.6f, -0.9f), new Vector3(3.4f, 1.2f, 0.9f), tienda);
        foreach (float x in new[] { -1.8f, 1.8f }) Disco(new Color(0.45f, 0.3f, 0.2f), new Vector3(x, 1.4f, -1.2f), 0.12f, 2.8f, tienda);
        for (int i = 0; i < 6; i++) Caja(i % 2 == 0 ? new Color(0.9f, 0.2f, 0.25f) : Color.white, new Vector3(-1.65f + i * 0.66f, 2.85f, -1), new Vector3(0.66f, 0.2f, 1.7f), tienda);
        Disco(new Color(0.3f, 0.75f, 1f), new Vector3(0, 0.02f, 0.6f), 1.1f, 0.04f, tienda);

        // Don Chancho
        var rosa = new Color(1f, 0.6f, 0.68f);
        var ch = Grupo("Chancho", PosChancho + new Vector3(2.4f, 0, 0));
        Bola(rosa, new Vector3(0, 1.3f, 0), new Vector3(2.4f, 2.1f, 2.2f), ch);
        Disco(new Color(0.95f, 0.45f, 0.55f), new Vector3(-1.2f, 1.3f, 0), 0.4f, 0.35f, ch).localRotation = Quaternion.Euler(0, 0, 90);
        foreach (float z in new[] { -0.45f, 0.45f })
        {
            Bola(Color.black, new Vector3(-1.02f, 1.85f, z), Vector3.one * 0.22f, ch);
            Caja(rosa, new Vector3(-0.4f, 2.35f, z * 1.3f), new Vector3(0.45f, 0.55f, 0.3f), ch);
        }
        Disco(Color.black, new Vector3(0, 2.5f, 0), 0.65f, 0.12f, ch);
        Disco(Color.black, new Vector3(0, 2.95f, 0), 0.42f, 0.8f, ch);
        Disco(new Color(1f, 0.82f, 0.2f), PosChancho + Vector3.up * 0.02f, 1.3f, 0.04f);

        for (int i = 1; i < 4; i++)
        {
            vallas[i] = Grupo("Valla" + i, Vector3.zero);
            var r = ZonaR[i];
            for (float x = r.xMin; x <= r.xMax; x += 1.6f) { Poste(vallas[i], x, r.yMin); Poste(vallas[i], x, r.yMax); }
            for (float z = r.yMin + 1.6f; z < r.yMax; z += 1.6f) { Poste(vallas[i], r.xMin, z); Poste(vallas[i], r.xMax, z); }
            pads[i] = Disco(ColorBicho[i], PadZona[i] + Vector3.up * 0.03f, 1.4f, 0.05f);
        }

        // Jugador
        jugador = Grupo("Jugador", new Vector3(0, 0, -3));
        modelo = Grupo("Modelo", Vector3.zero, jugador);
        var overol = new Color(0.2f, 0.35f, 0.75f);
        var piel = new Color(1f, 0.8f, 0.62f);
        foreach (float x in new[] { -0.22f, 0.22f }) Caja(new Color(0.25f, 0.2f, 0.2f), new Vector3(x, 0.2f, 0), new Vector3(0.28f, 0.4f, 0.35f), modelo);
        Pieza(PrimitiveType.Capsule, overol, new Vector3(0, 0.85f, 0), new Vector3(0.8f, 0.5f, 0.65f), modelo);
        Bola(piel, new Vector3(0, 1.6f, 0), Vector3.one * 0.65f, modelo);
        Bola(new Color(1f, 0.55f, 0.1f), new Vector3(0, 1.85f, 0), new Vector3(0.72f, 0.4f, 0.72f), modelo);
        Caja(new Color(1f, 0.55f, 0.1f), new Vector3(0, 1.82f, 0.38f), new Vector3(0.45f, 0.07f, 0.3f), modelo);
        foreach (float x in new[] { -0.13f, 0.13f }) Bola(Color.black, new Vector3(x, 1.63f, 0.3f), Vector3.one * 0.09f, modelo);
        brazo = Grupo("Brazo", new Vector3(0.52f, 0.95f, 0), modelo);
        Caja(new Color(0.55f, 0.35f, 0.2f), new Vector3(0, 0.3f, 0.35f), new Vector3(0.12f, 0.12f, 1f), brazo).localRotation = Quaternion.Euler(-40, 0, 0);
        cabezaMartillo = Caja(new Color(0.55f, 0.58f, 0.65f), new Vector3(0, 0.68f, 0.8f), new Vector3(0.4f, 0.4f, 0.65f), brazo);
        mochila = Grupo("Mochila", new Vector3(0, 0.65f, -0.55f), modelo);
        Caja(new Color(0.45f, 0.28f, 0.15f), new Vector3(0, 0.3f, 0.08f), new Vector3(0.65f, 0.7f, 0.25f), mochila);
        anillo = Disco(new Color(1, 1, 1), new Vector3(0, 0.015f, 0), 0.6f, 0.01f, jugador);
    }

    Transform Rodillo(Transform padre, float z)
    {
        var r = Grupo("Rodillo", new Vector3(0, 1.85f, z), padre);
        var eje = Disco(new Color(0.75f, 0.77f, 0.82f), Vector3.zero, 0.3f, 2.8f, r);
        eje.localRotation = Quaternion.Euler(0, 0, 90);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3;
            Caja(new Color(0.9f, 0.3f, 0.25f), new Vector3(-1.1f + i * 0.44f, Mathf.Cos(a) * 0.33f, Mathf.Sin(a) * 0.33f), Vector3.one * 0.22f, r);
        }
        return r;
    }

    void Poste(Transform padre, float x, float z) => Caja(new Color(0.55f, 0.38f, 0.22f), new Vector3(x, 0.4f, z), new Vector3(0.25f, 0.8f, 0.25f), padre);

    void ActualizarZonas()
    {
        for (int i = 1; i < 4; i++)
        {
            vallas[i].gameObject.SetActive(!zonas[i]);
            pads[i].gameObject.SetActive(!zonas[i]);
        }
    }

    // ---------- Bucle ----------
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0) return;
        LeerControles();
        if (!ganado) tiempoJugado += dt;
        Mover(dt);
        Bichos(dt);
        Martillo(dt);
        Recoger();
        Soltar(dt);
        Fabrica(dt);
        Robots(dt);
        Vuelos(dt);
        Pads(dt);
        Efectos(dt);
        Camara(dt);
        tGuardar += dt;
        if (tGuardar > 5) { tGuardar = 0; Guardar(); }
    }

    bool Transitable(Vector3 p)
    {
        var q = new Vector2(p.x, p.z);
        bool dentro = Dentro(BaseR, q);
        for (int i = 0; i < 4 && !dentro; i++) if (zonas[i] && Dentro(ZonaR[i], q)) dentro = true;
        if (!dentro) return false;
        if (Mathf.Abs(p.x - PosTrit.x) < 1.95f && Mathf.Abs(p.z - PosTrit.z) < 1.65f) return false;
        if (Plano(p, PosAgujero) < 2f) return false;
        return true;
    }
    static bool Dentro(Rect r, Vector2 p) => p.x >= r.xMin && p.x <= r.xMax && p.y >= r.yMin && p.y <= r.yMax;
    static float Plano(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

    void Mover(float dt)
    {
        var d = new Vector3(direccion.x, 0, direccion.y);
        if (d.sqrMagnitude > 1) d.Normalize();
        var paso = d * Velocidad * dt;
        var p = jugador.position;
        if (Transitable(p + new Vector3(paso.x, 0, 0))) p.x += paso.x;
        if (Transitable(p + new Vector3(0, 0, paso.z))) p.z += paso.z;
        jugador.position = p;
        if (d.sqrMagnitude > 0.01f) modelo.rotation = Quaternion.Slerp(modelo.rotation, Quaternion.LookRotation(d), dt * 14);
        modelo.localPosition = new Vector3(0, d.sqrMagnitude > 0.01f ? Mathf.Abs(Mathf.Sin(Time.time * 12)) * 0.12f : 0, 0);
        anillo.localScale = new Vector3(Iman * 2, 0.005f, Iman * 2);
        anillo.gameObject.SetActive(N("iman") > 0);
    }

    void Camara(float dt)
    {
        var meta = jugador.position + new Vector3(0, 13.5f, -10.5f);
        cam.transform.position = Vector3.Lerp(cam.transform.position, meta, 1 - Mathf.Exp(-8 * dt));
        temblor = Mathf.Max(0, temblor - dt * 0.8f);
        cam.transform.rotation = Quaternion.Euler(51 + UnityEngine.Random.Range(-temblor, temblor) * 6, UnityEngine.Random.Range(-temblor, temblor) * 6, 0);
    }

    // ---------- Gelatinas ----------
    Vector3 PuntoEn(int z)
    {
        var r = ZonaR[z];
        return new Vector3(UnityEngine.Random.Range(r.xMin + 1, r.xMax - 1), 0, UnityEngine.Random.Range(r.yMin + 1.2f, r.yMax - 1));
    }

    void CrearBicho(int z)
    {
        var b = new Bicho { tipo = z, oro = UnityEngine.Random.value < ProbOro };
        b.max = b.hp = VidaBicho[z] * (b.oro ? 2 : 1);
        b.t = Grupo("Bicho", PuntoEn(z));
        b.meta = b.t.position;
        b.cuerpo = Grupo("Cuerpo", Vector3.zero, b.t);
        var color = b.oro ? new Color(1f, 0.82f, 0.1f) : ColorBicho[z];
        float s = 1 + z * 0.15f;
        Bola(color, new Vector3(0, 0.45f, 0) * s, new Vector3(1.15f, 0.95f, 1.15f) * s, b.cuerpo);
        foreach (float x in new[] { -0.22f, 0.22f })
        {
            Bola(Color.white, new Vector3(x, 0.62f, -0.45f) * s, Vector3.one * 0.28f * s, b.cuerpo);
            Bola(Color.black, new Vector3(x, 0.62f, -0.58f) * s, Vector3.one * 0.14f * s, b.cuerpo);
        }
        if (z >= 2) foreach (float x in new[] { -0.3f, 0.3f }) Caja(Color.white, new Vector3(x, 0.95f, 0) * s, new Vector3(0.14f, 0.35f, 0.14f) * s, b.cuerpo);
        if (b.oro) Disco(new Color(1f, 0.95f, 0.4f), new Vector3(0, 1.1f * s, 0), 0.25f, 0.2f, b.cuerpo);
        bichos.Add(b);
    }

    void Bichos(float dt)
    {
        for (int z = 0; z < 4; z++)
        {
            if (!zonas[z]) continue;
            int n = 0;
            foreach (var b in bichos) if (b.tipo == z) n++;
            tSpawn[z] += dt;
            if (n < MaxBichos && tSpawn[z] >= Reaparicion / (n < 3 ? 3 : 1) && suelo.Count < 90) { tSpawn[z] = 0; CrearBicho(z); }
        }
        foreach (var b in bichos)
        {
            b.salto += dt * 3.2f;
            if (b.salto > Mathf.PI * 2) { b.salto = 0; b.meta = PuntoEn(b.tipo); }
            float h = Mathf.Max(0, Mathf.Sin(b.salto));
            if (h > 0) b.t.position = Vector3.MoveTowards(b.t.position, b.meta, dt * 1.3f);
            b.dolor = Mathf.Max(0, b.dolor - dt * 4);
            b.cuerpo.localPosition = new Vector3(0, h * 0.45f, 0);
            float k = b.dolor * 0.45f;
            b.cuerpo.localScale = new Vector3(1 + k, 1 - k, 1 + k);
        }
    }

    void Martillo(float dt)
    {
        golpe -= dt;
        animGolpe = Mathf.Max(0, animGolpe - dt / Mathf.Min(0.25f, Intervalo));
        brazo.localRotation = Quaternion.Euler(animGolpe > 0 ? Mathf.Sin((1 - animGolpe) * Mathf.PI) * 95 : 0, 0, 0);
        float s = 1 + 0.14f * N("tamano");
        cabezaMartillo.localScale = new Vector3(0.4f, 0.4f, 0.65f) * s;
        if (golpe > 0) return;
        Bicho cerca = null;
        float mejor = Alcance;
        foreach (var b in bichos) { float d = Plano(b.t.position, jugador.position); if (d < mejor) { mejor = d; cerca = b; } }
        if (cerca == null) return;
        golpe = Intervalo;
        animGolpe = 1;
        var dir = cerca.t.position - jugador.position; dir.y = 0;
        if (dir.sqrMagnitude > 0.01f) modelo.rotation = Quaternion.LookRotation(dir);
        // Golpea todo lo que este cerca del objetivo
        var centro = cerca.t.position;
        float area = 0.35f * N("tamano");
        for (int i = bichos.Count - 1; i >= 0; i--)
        {
            var b = bichos[i];
            if (b != cerca && Plano(b.t.position, centro) > area) continue;
            b.hp -= Dano;
            b.dolor = 1;
            if (b.hp <= 0) Aplastar(b, i);
        }
        temblor = Mathf.Max(temblor, 0.08f);
        Sonar(sGolpe, 0.5f, UnityEngine.Random.Range(0.85f, 1.15f));
    }

    void Aplastar(Bicho b, int i)
    {
        bichos.RemoveAt(i);
        var color = b.oro ? new Color(1f, 0.82f, 0.1f) : ColorBicho[b.tipo];
        for (int k = 0; k < 6; k++)
            trozos.Add(new Trozo { t = Bola(color, b.t.position + Vector3.up * 0.5f, Vector3.one * 0.22f), v = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(2f, 6f), UnityEngine.Random.Range(-3f, 3f)), vida = 0.7f });
        var c = new Cosa { valor = ValorBicho[b.tipo] * (b.oro ? 10 : 1) };
        c.t = Grupo("Gelatina", b.t.position);
        Bola(color, new Vector3(0, 0.18f, 0), new Vector3(0.65f, 0.38f, 0.65f), c.t);
        foreach (float x in new[] { -0.12f, 0.12f }) Caja(Color.black, new Vector3(x, 0.38f, -0.05f), new Vector3(0.14f, 0.03f, 0.04f), c.t);
        suelo.Add(c);
        if (b.oro) textos.Add(new Texto { p = b.t.position, s = "¡DORADA!", c = Color.yellow, t = 1.2f });
        Destroy(b.t.gameObject);
        Sonar(sPlof, 0.6f, UnityEngine.Random.Range(0.9f, 1.2f));
    }

    // ---------- Carga y fabrica ----------
    void Recoger()
    {
        if (carga.Count >= Capacidad) return;
        for (int i = suelo.Count - 1; i >= 0 && carga.Count < Capacidad; i--)
        {
            var c = suelo[i];
            if (Plano(c.t.position, jugador.position) > Iman) continue;
            suelo.RemoveAt(i);
            AMochila(c);
        }
        if (Plano(jugador.position, SalidaTrit) < 1.9f && N("cinta") == 0)
            while (bandeja.Count > 0 && carga.Count < Capacidad)
            {
                var c = bandeja[bandeja.Count - 1];
                bandeja.RemoveAt(bandeja.Count - 1);
                AMochila(c);
            }
    }

    void AMochila(Cosa c)
    {
        carga.Add(c);
        c.t.SetParent(mochila, true);
        c.desde = c.t.localPosition;
        c.vuelo = 0;
        Sonar(sPop, 0.35f, 0.9f + carga.Count * 0.02f);
    }

    Vector3 Hueco(int i) => new Vector3((i % 2 - 0.5f) * 0.4f, 0.1f + (i / 2) * 0.24f, -0.28f);

    void Soltar(float dt)
    {
        for (int i = 0; i < carga.Count; i++)
        {
            var c = carga[i];
            c.vuelo = Mathf.Min(1, c.vuelo + dt * 5);
            c.t.localPosition = Vector3.Lerp(c.desde, Hueco(i), c.vuelo);
            c.t.localRotation = Quaternion.identity;
            c.t.localScale = Vector3.one * 0.62f;
        }
        tSoltar -= dt;
        if (tSoltar > 0) return;
        bool enTrit = Plano(jugador.position, EntradaTrit) < 1.8f;
        bool enAgujero = Plano(jugador.position, PosAgujero) < 3.1f;
        if (!enTrit && !enAgujero) return;
        for (int i = carga.Count - 1; i >= 0; i--)
        {
            var c = carga[i];
            if (c.cubo != enAgujero) continue;
            carga.RemoveAt(i);
            c.t.SetParent(null, true);
            c.t.localScale = Vector3.one;
            tSoltar = 0.07f;
            if (enAgujero) Lanzar(c, PosAgujero, () => Vender(c));
            else ATrituradora(c);
            break;
        }
    }

    void ATrituradora(Cosa c) => Lanzar(c, PosTrit + Vector3.up * 2.1f, () => { c.t.gameObject.SetActive(false); colaTrit.Enqueue(c); });

    void Lanzar(Cosa c, Vector3 hasta, Action fin) => vuelos.Add(new Volando { c = c, desde = c.t.position, hasta = hasta, fin = fin });

    void Vuelos(float dt)
    {
        for (int i = vuelos.Count - 1; i >= 0; i--)
        {
            var v = vuelos[i];
            v.t += dt * 2.6f;
            var p = Vector3.Lerp(v.desde, v.hasta, v.t);
            p.y += Mathf.Sin(Mathf.Clamp01(v.t) * Mathf.PI) * 2;
            v.c.t.position = p;
            v.c.t.Rotate(400 * dt, 250 * dt, 0);
            if (v.t >= 1) { vuelos.RemoveAt(i); v.fin(); }
        }
    }

    void Vender(Cosa c)
    {
        double v = Math.Round(c.valor * MultValor);
        dinero += v;
        textos.Add(new Texto { p = PosAgujero + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0.5f, 0), s = "+$" + Num(v), c = new Color(0.4f, 1f, 0.4f), t = 1 });
        Destroy(c.t.gameObject);
        Sonar(sMoneda, 0.4f, UnityEngine.Random.Range(0.95f, 1.1f));
    }

    void Fabrica(float dt)
    {
        bool girando = colaTrit.Count > 0;
        if (girando)
        {
            rodillo1.Rotate(300 * dt, 0, 0);
            rodillo2.Rotate(-300 * dt, 0, 0);
            tTrit += dt;
            while (tTrit >= TiempoTrit && colaTrit.Count > 0)
            {
                tTrit -= TiempoTrit;
                var g = colaTrit.Dequeue();
                int n = UnityEngine.Random.value < ProbDoble ? 2 : 1;
                for (int k = 0; k < n; k++) SacarCubo(g);
                Destroy(g.t.gameObject);
                Sonar(sTrit, 0.25f, UnityEngine.Random.Range(0.9f, 1.1f));
            }
        }
        else tTrit = 0;

        cinta.gameObject.SetActive(N("cinta") > 0);
        if (N("cinta") > 0)
        {
            tCinta += dt;
            float cada = 0.6f * Mathf.Pow(0.75f, N("cinta") - 1);
            if (tCinta >= cada && bandeja.Count > 0)
            {
                tCinta = 0;
                var c = bandeja[0];
                bandeja.RemoveAt(0);
                c.t.position = SalidaTrit + new Vector3(0, 0.55f, 0);
                enCinta.Add(c);
            }
            for (int i = enCinta.Count - 1; i >= 0; i--)
            {
                var c = enCinta[i];
                c.t.position += Vector3.right * dt * (2.5f + N("cinta"));
                if (c.t.position.x < PosAgujero.x - 1.6f) continue;
                enCinta.RemoveAt(i);
                Lanzar(c, PosAgujero, () => Vender(c));
            }
        }
    }

    void SacarCubo(Cosa origen)
    {
        // Con la bandeja llena, el valor se acumula en el ultimo cubo
        if (bandeja.Count >= 80) { bandeja[bandeja.Count - 1].valor += origen.valor; return; }
        var color = origen.t.GetChild(0).GetComponent<Renderer>().sharedMaterial.color;
        var c = new Cosa { cubo = true, valor = origen.valor };
        c.t = Grupo("Cubo", PosTrit + Vector3.up);
        Caja(color, new Vector3(0, 0.22f, 0), Vector3.one * 0.44f, c.t);
        int i = bandeja.Count;
        var destino = SalidaTrit + new Vector3((i % 4 - 1.5f) * 0.46f, 0.06f + (i / 16) * 0.45f, ((i / 4) % 4 - 1.5f) * 0.46f);
        bandeja.Add(c);
        Lanzar(c, destino, () => { c.t.rotation = Quaternion.identity; });
    }

    // ---------- Robots recolectores ----------
    void Robots(float dt)
    {
        while (robots.Count < N("robot"))
        {
            var r = new Robot { t = Grupo("Robot", new Vector3(-8 + robots.Count * 1.2f, 0, 4)) };
            Caja(new Color(0.8f, 0.82f, 0.88f), new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.6f, 0.7f), r.t);
            Bola(new Color(0.2f, 0.9f, 1f), new Vector3(0, 0.62f, 0.36f), Vector3.one * 0.25f, r.t);
            Disco(Color.black, new Vector3(0, 0.15f, 0), 0.4f, 0.25f, r.t);
            robots.Add(r);
        }
        int tope = 2 + N("robotcarga") * 2;
        float vel = 3.5f + N("robotcarga") * 0.6f;
        foreach (var r in robots)
        {
            if (r.meta != null && !suelo.Contains(r.meta)) r.meta = null;
            if (r.meta == null && r.carga.Count < tope)
            {
                float mejor = 999;
                foreach (var c in suelo)
                {
                    float d = Plano(c.t.position, r.t.position);
                    if (!c.reservada && d < mejor) { mejor = d; r.meta = c; }
                }
                if (r.meta != null) r.meta.reservada = true;
            }
            bool volver = r.carga.Count >= tope || r.meta == null && r.carga.Count > 0;
            var destino = volver ? EntradaTrit : r.meta != null ? r.meta.t.position : new Vector3(-10, 0, 4.5f);
            var dir = destino - r.t.position; dir.y = 0;
            if (dir.magnitude > 0.3f)
            {
                r.t.position += dir.normalized * Mathf.Min(vel * dt, dir.magnitude);
                r.t.rotation = Quaternion.LookRotation(dir);
            }
            else if (volver)
            {
                foreach (var c in r.carga) { c.t.SetParent(null, true); c.t.localScale = Vector3.one; ATrituradora(c); }
                r.carga.Clear();
            }
            else if (r.meta != null)
            {
                suelo.Remove(r.meta);
                r.meta.t.SetParent(r.t, false);
                r.meta.t.localPosition = new Vector3(0, 0.9f + r.carga.Count * 0.2f, 0);
                r.meta.t.localScale = Vector3.one * 0.7f;
                r.carga.Add(r.meta);
                r.meta = null;
            }
        }
    }

    // ---------- Zonas y deuda ----------
    void Pads(float dt)
    {
        int pad = -1;
        for (int i = 1; i < 4; i++) if (!zonas[i] && Plano(jugador.position, PadZona[i]) < 1.4f) pad = i;
        bool chancho = !ganado && Plano(jugador.position, PosChancho) < 1.4f;
        if (pad < 0 && !chancho) { tPad = 0; return; }
        tPad += dt;
        if (tPad < 0.6f || dinero < 1) return;
        double total = chancho ? Deuda : CosteZona[pad];
        double falta = total - (chancho ? pagado : abonado[pad]);
        double cuanto = Math.Floor(Math.Min(Math.Min(dinero, falta), Math.Max(1, total * dt / 2)));
        dinero -= cuanto;
        if (chancho) pagado += cuanto; else abonado[pad] += cuanto;
        if (Time.frameCount % 5 == 0) Sonar(sMoneda, 0.25f, 0.7f);
        if (chancho && pagado >= Deuda) { ganado = true; panel = Panel.Victoria; Sonar(sExito, 1, 1); Guardar(); }
        if (!chancho && abonado[pad] >= total)
        {
            zonas[pad] = true;
            ActualizarZonas();
            textos.Add(new Texto { p = PadZona[pad], s = "¡Zona " + NombreZona[pad] + " abierta!", c = Color.white, t = 2.5f });
            Sonar(sExito, 1, 1);
            temblor = 0.5f;
            Guardar();
        }
    }

    void Efectos(float dt)
    {
        for (int i = trozos.Count - 1; i >= 0; i--)
        {
            var t = trozos[i];
            t.v += Vector3.down * 15 * dt;
            t.t.position += t.v * dt;
            t.vida -= dt;
            if (t.vida <= 0) { Destroy(t.t.gameObject); trozos.RemoveAt(i); }
        }
        for (int i = textos.Count - 1; i >= 0; i--)
        {
            textos[i].t -= dt;
            textos[i].p += Vector3.up * dt * 1.2f;
            if (textos[i].t <= 0) textos.RemoveAt(i);
        }
    }

    static string Num(double v)
    {
        if (v >= 1e9) return (v / 1e9).ToString("0.##") + "B";
        if (v >= 1e6) return (v / 1e6).ToString("0.##") + "M";
        if (v >= 1e4) return (v / 1e3).ToString("0.#") + "K";
        return Math.Floor(v).ToString("0");
    }
}
