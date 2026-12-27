using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Cantera Brava: rondas con tiempo, arbol de mejoras y una deuda que pagar.
public partial class CanteraBrava : MonoBehaviour
{
    // tipo: 0 piedra, 1 cobre, 2 hierro, 3 oro, 4 diamante, 5 alcancia
    class Roca { public Transform t; public int tipo; public float vida, vidaMax, reaparece, golpe; public bool viva, dorada; }
    // Lo que sale volando al romper algo y se recoge
    class Botin { public Transform t; public Vector3 v; public double valor; public bool moneda, alHoyo, vuela; public float edad; }
    class Trozo { public Transform t; public Vector3 v; public float muere; }
    class Flotante { public Vector3 p; public string s; public Color c; public float muere; }
    class Robot { public Transform t, brazo; public Roca meta; public float golpe; }

    enum Estado { Inicio, Jugando, Arbol }

    static readonly string[] HNombre = { "Pico oxidado", "Pico de hierro", "Mazo", "Taladro", "Pico de diamante" };
    static readonly float[] HDano = { 1.4f, 3, 8, 3, 25 };
    static readonly float[] HPausa = { 0.42f, 0.38f, 0.65f, 0.11f, 0.3f };
    static readonly int[] HNivel = { 0, 1, 2, 2, 3 };
    static readonly string[] VNombre = { "Piedra", "Cobre", "Hierro", "Oro", "Diamante", "Alcancía" };
    static readonly float[] VVida = { 4, 10, 28, 75, 200, 7 };
    static readonly int[] VValor = { 1, 3, 8, 22, 65, 4 };
    static readonly int[] VPide = { 0, 0, 1, 2, 3, 0 };
    static readonly Color[] VColor = { new Color(0.68f, 0.69f, 0.72f), new Color(0.95f, 0.48f, 0.22f), new Color(0.9f, 0.88f, 0.85f),
                                       new Color(1f, 0.76f, 0.12f), new Color(0.3f, 0.88f, 0.95f), new Color(0.97f, 0.55f, 0.66f) };
    static readonly double[] HoyoMeta = { 40, 120, 300, 700, 1500, 3000, 6000, 11000, 20000, 35000 };
    const double DeudaTotal = 20000;
    static readonly Vector3 PHoyo = new Vector3(0, 0, -3);

    double plata, deuda = DeudaTotal, comido, ganadoRonda;
    int ronda = 1, equipada, rotasRonda, alcanciasRonda, enBolsa;
    double valorBolsa;
    Estado estado = Estado.Inicio;
    float tiempo;
    bool gano;

    Camera cam;
    Transform mano, modeloMano, hoyo, giroHoyo, mundo;
    readonly List<Roca> rocas = new List<Roca>();
    readonly List<Botin> botines = new List<Botin>();
    readonly List<Trozo> trozos = new List<Trozo>();
    readonly List<Flotante> flotantes = new List<Flotante>();
    readonly List<Robot> robots = new List<Robot>();
    Roca apuntada;
    float yaw, pitch = 10, proximo, anim, temblor, avisoHasta, entrega;
    string aviso = "";
    Vector3 pos;
    bool tactil, probando, picaTactil, agarraTactil, autoActivo = true;
    int dedoMover = -1, dedoMirar = -1, dedoPicar = -1;
    Vector2 origen, joystick;
    AudioSource sonido;
    AudioClip sGolpe, sRompe, sPlata, sNo, sCoge;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { new GameObject("CanteraBrava").AddComponent<CanteraBrava>(); }

    // ---------- Valores segun las mejoras ----------
    float Duracion { get { return 20 + 3 * N("tiempo"); } }
    int CuantasRocas { get { return 12 + 3 * N("rocas"); } }
    int Capacidad { get { return 15 + 8 * N("bolsa"); } }
    float Velocidad { get { return 5.2f + 0.6f * N("botas"); } }
    float Iman { get { return 2.6f + 0.8f * N("iman"); } }
    int Mineral { get { return N("cobre") + N("hierro") + N("oro") + N("diamante"); } }
    int NivelHoyo { get { int n = 0; while (n < HoyoMeta.Length && comido >= HoyoMeta[n]) n++; return n; } }
    float Bono { get { return 1 + 0.1f * NivelHoyo + 0.2f * N("gloton"); } }
    float Dano { get { return HDano[equipada] * (1 + 0.35f * N("filo")); } }
    float Pausa { get { return HPausa[equipada] * Mathf.Pow(0.92f, N("rapidez")); } }

    void Start()
    {
        Application.targetFrameRate = 60;
        string[] args = System.Environment.GetCommandLineArgs();
        int a = System.Array.IndexOf(args, "-prueba");
        probando = a >= 0 && a + 1 < args.Length;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (!probando) { Cargar(); autoActivo = PlayerPrefs.GetInt("auto", 1) == 1; }

        cam = Camera.main;
        if (cam == null) { cam = new GameObject("Camara").AddComponent<Camera>(); cam.tag = "MainCamera"; }
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.58f, 0.78f, 0.96f);
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 68;

        Light sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.color = new Color(1f, 0.95f, 0.84f);
        sol.intensity = 1.05f;
        sol.shadows = LightShadows.Soft;
        sol.shadowStrength = 0.65f;
        sol.transform.rotation = Quaternion.Euler(48, 145, 0);
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 45;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.54f, 0.62f);

        sonido = gameObject.AddComponent<AudioSource>();
        sGolpe = Sonido(180, 0.09f, 0.6f);
        sRompe = Sonido(90, 0.25f, 0.8f);
        sPlata = Sonido(880, 0.2f, 0);
        sCoge = Sonido(620, 0.07f, 0);
        sNo = Sonido(110, 0.15f, 0);

        CrearMundo();
        mano = Modelos.Grupo("Mano", cam.transform, new Vector3(0.42f, -0.4f, 0.75f));
        mano.localScale = Vector3.one * 0.9f;
        Equipar(MejorHerramienta());
        PrepararRonda();
        if (probando) StartCoroutine(Prueba(args[a + 1]));
    }

    void CrearMundo()
    {
        mundo = Modelos.Grupo("Mundo", null, Vector3.zero);
        Transform m = mundo;
        Modelos.Caja(m, new Vector3(0, -0.5f, 2), new Vector3(34, 1, 36), new Color(0.66f, 0.50f, 0.32f));
        Modelos.Caja(m, new Vector3(0, -0.6f, 2), new Vector3(90, 1, 90), new Color(0.38f, 0.62f, 0.30f));
        Color[] suelo = { new Color(0.60f, 0.45f, 0.28f), new Color(0.71f, 0.56f, 0.37f) };
        var azar = new System.Random(7);
        System.Func<float, float, float> entre = (x, y) => x + (float)azar.NextDouble() * (y - x);
        for (int i = 0; i < 80; i++)
            Modelos.Piedra(m, new Vector3(entre(-16, 16), 0, entre(-14, 19)), new Vector3(entre(0.2f, 0.6f), 0.08f, entre(0.2f, 0.6f)), suelo[i % 2], i);
        for (int i = 0; i < 110; i++)
        {
            float u = i / 110f * 4;
            int lado = (int)u;
            float f = u - lado;
            Vector3 p = lado == 0 ? new Vector3(-17 + 34 * f, 0, 20) : lado == 1 ? new Vector3(17, 0, 20 - 36 * f)
                      : lado == 2 ? new Vector3(17 - 34 * f, 0, -16) : new Vector3(-17, 0, -16 + 36 * f);
            float alto = lado == 0 ? entre(4, 9) : lado == 2 ? entre(2, 4) : entre(2, 5);
            Modelos.Piedra(m, p + Vector3.up * alto * 0.25f, new Vector3(entre(2.4f, 3.8f), alto, entre(2.4f, 3.8f)),
                i % 3 == 0 ? new Color(0.50f, 0.40f, 0.32f) : new Color(0.44f, 0.35f, 0.29f), i);
        }
        for (int i = 0; i < 70; i++)
        {
            float x = entre(18.5f, 33) * (i % 2 == 0 ? 1 : -1);
            Vector3 p = i % 3 == 0 ? new Vector3(entre(-30, 30), 0, i % 2 == 0 ? entre(23, 38) : entre(-28, -18)) : new Vector3(x, 0, entre(-18, 26));
            Modelos.Pino(Modelos.Grupo("pino", m, p), entre(3.5f, 7));
        }
        foreach (float x in new[] { -12f, 12f })
            foreach (float z in new[] { -10f, 1f, 12f }) Modelos.Farol(Modelos.Grupo("farol", m, new Vector3(x * 1.2f, 0, z)));
        Modelos.Carreta(Modelos.Grupo("Carreta", m, new Vector3(-15, 0, -8)));
        Modelos.Barril(m, new Vector3(13, 0, -12));
        Modelos.Barril(m, new Vector3(12, 0, -12.8f));
        Modelos.Cajon(m, new Vector3(14.5f, 0, -10.5f), 1.2f);

        hoyo = Modelos.Grupo("Hoyo", m, PHoyo);
        giroHoyo = Modelos.Hoyo(hoyo);
    }

    float RadioHoyo { get { return 1.25f * (1 + 0.06f * NivelHoyo); } }

    // ---------- Rondas ----------
    void PrepararRonda()
    {
        foreach (Botin b in botines) Destroy(b.t.gameObject);
        botines.Clear();
        foreach (Roca r in rocas) Destroy(r.t.gameObject);
        rocas.Clear();
        flotantes.Clear();
        foreach (Robot r in robots) Destroy(r.t.gameObject);
        robots.Clear();

        pos = new Vector3(0, 0, -7.5f);
        yaw = 0; pitch = 12;
        enBolsa = 0; valorBolsa = 0; ganadoRonda = 0; rotasRonda = 0; alcanciasRonda = 0;
        tiempo = Duracion;
        ColocarCamara(0);
        for (int i = 0; i < CuantasRocas; i++)
        {
            Roca r = new Roca();
            r.t = Modelos.Grupo("veta", null, Vector3.zero);
            rocas.Add(r);
            Regenerar(r);
        }
        for (int i = 0; i < N("robot"); i++)
        {
            Robot o = new Robot();
            o.t = Modelos.Grupo("robot", null, new Vector3(-6 + i * 3, 0, -6));
            Modelos.Robot(o.t, out o.brazo);
            robots.Add(o);
        }
        hoyo.localScale = new Vector3(RadioHoyo / 1.25f, 1, RadioHoyo / 1.25f);
    }

    void Regenerar(Roca r)
    {
        float cerdo = 0.08f + 0.05f * N("cerdos");
        r.tipo = Random.value < cerdo ? 5 : Random.Range(0, Mineral + 1);
        r.dorada = r.tipo == 5 && N("cerdooro") > 0 && Random.value < 0.15f * N("cerdooro");
        r.vida = r.vidaMax = VVida[r.tipo] * (r.dorada ? 2 : 1);
        Vector3 p = Vector3.zero;
        for (int intento = 0; intento < 40; intento++)
        {
            p = new Vector3(Random.Range(-12.5f, 12.5f), 0, Random.Range(-10f, 15f));
            if (Libre(p, r)) break;
        }
        r.t.position = p;
        r.t.localScale = Vector3.one;
        foreach (Transform hijo in r.t) Destroy(hijo.gameObject);
        r.t.gameObject.SetActive(true);
        Transform g = Modelos.Grupo("modelo", r.t, Vector3.zero);
        if (r.tipo == 5) { Modelos.Alcancia(g, r.dorada); g.localRotation = Quaternion.Euler(0, Random.Range(-60, 60), 0); }
        else { Modelos.Veta(g, r.tipo, Random.Range(0, 60)); g.localScale = Vector3.one * 0.9f; }
        r.viva = true;
    }

    bool Libre(Vector3 p, Roca yo)
    {
        if (Vector3.Distance(p, PHoyo) < 3.4f || Vector3.Distance(p, pos) < 3f) return false;
        foreach (Roca o in rocas) if (o != yo && o.viva && Vector3.Distance(p, o.t.position) < 2.2f) return false;
        return true;
    }

    void Empezar()
    {
        estado = Estado.Jugando;
        tiempo = Duracion;
        dedoMover = dedoMirar = dedoPicar = -1;
        joystick = Vector2.zero;
        Cursor(true);
        proximo = Time.time + 0.25f;
    }

    void Terminar()
    {
        // Las monedas sueltas y lo que va camino al hoyo se cobran; lo que quedo en la bolsa se pierde
        foreach (Botin b in botines) { if (b.alHoyo) Alimentar(b.valor); Destroy(b.t.gameObject); }
        botines.Clear();
        estado = Estado.Arbol;
        dedoMover = dedoMirar = dedoPicar = -1;
        joystick = Vector2.zero;
        Cursor(false);
        sonido.PlayOneShot(sPlata);
        ronda++;
        Guardar();
    }

    void SiguienteRonda()
    {
        Equipar(MejorHerramienta());
        PrepararRonda();
        Empezar();
    }

    // ---------- Juego ----------
    void Cursor(bool bloquear)
    {
        if (tactil || probando) return;
        UnityEngine.Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        UnityEngine.Cursor.visible = !bloquear;
    }

    void ColocarCamara(float paso)
    {
        cam.transform.position = pos + Vector3.up * (1.8f + paso) + Random.insideUnitSphere * temblor;
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
    }

    void Update()
    {
        giroHoyo.Rotate(0, 120 * Time.deltaTime, 0);
        Efectos();
        if (estado != Estado.Jugando) return;

        if (!probando)
        {
            tiempo -= Time.deltaTime;
            if (tiempo <= 0) { tiempo = 0; Terminar(); return; }
        }

        if (tactil) Tactil();
        else
        {
            yaw += Input.GetAxis("Mouse X") * 2.4f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -60, 75);
        }
        for (int i = 0; i < 5; i++) if (Tengo(i) && Input.GetKeyDown(KeyCode.Alpha1 + i)) Equipar(i);

        Vector3 mov = tactil ? new Vector3(joystick.x, 0, joystick.y)
                             : new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        pos += Quaternion.Euler(0, yaw, 0) * mov * Velocidad * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -14, 14);
        pos.z = Mathf.Clamp(pos.z, -12, 17);
        foreach (Roca r in rocas) if (r.viva) Empujar(r.t.position, 0.95f);
        temblor = Mathf.MoveTowards(temblor, 0, Time.deltaTime * 0.5f);
        ColocarCamara(mov.sqrMagnitude > 0.1f ? Mathf.Sin(Time.time * 10) * 0.035f : 0);

        Apuntar();
        // Un golpe por cada vez que se aprieta: nada pega solo
        bool quiere = tactil ? picaTactil : Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
        if (quiere && Time.time >= proximo) Golpear();
        picaTactil = false;
        if (tactil ? agarraTactil : Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(1)) Agarrar();
        agarraTactil = false;
        if (N("auto") > 0 && Input.GetKeyDown(KeyCode.R)) CambiarAuto();

        foreach (Roca r in rocas)
        {
            if (!r.viva) { if (Time.time >= r.reaparece) Regenerar(r); continue; }
            r.golpe = Mathf.MoveTowards(r.golpe, 0, Time.deltaTime * 6);
            r.t.localScale = Vector3.one * (1 - r.golpe * 0.14f);
        }
        Alimentando();
        Robots();
    }

    void Efectos()
    {
        anim = Mathf.MoveTowards(anim, 0, Time.deltaTime * 5);
        if (equipada == 3)
        {
            mano.localPosition = new Vector3(0.36f, -0.42f, 0.7f) + Random.insideUnitSphere * anim * 0.015f;
            mano.localRotation = Quaternion.Euler(0, -6, 0);
        }
        else
        {
            float g = Mathf.Sin(anim * Mathf.PI);
            mano.localPosition = new Vector3(0.42f, -0.4f, 0.75f) + new Vector3(-0.12f, -0.05f, 0.1f) * g;
            mano.localRotation = Quaternion.Euler(8 + g * 75, -12, -10);
        }
        for (int i = trozos.Count - 1; i >= 0; i--)
        {
            Trozo t = trozos[i];
            t.v += Vector3.down * 12 * Time.deltaTime;
            t.t.position += t.v * Time.deltaTime;
            if (Time.time > t.muere) { Destroy(t.t.gameObject); trozos.RemoveAt(i); }
        }
        flotantes.RemoveAll(f => Time.time > f.muere);
    }

    void Empujar(Vector3 centro, float radio)
    {
        Vector3 d = pos - centro; d.y = 0;
        float m = d.magnitude;
        if (m < radio && m > 0.001f) pos += d / m * (radio - m);
    }

    void Apuntar()
    {
        apuntada = null;
        Ray rayo = new Ray(cam.transform.position, cam.transform.forward);
        float mejor = 4.2f;
        foreach (Roca r in rocas)
        {
            float d;
            if (r.viva && new Bounds(r.t.position + Vector3.up * 0.65f, new Vector3(1.6f, 1.5f, 1.6f)).IntersectRay(rayo, out d) && d < mejor) { mejor = d; apuntada = r; }
        }
    }

    void Golpear()
    {
        proximo = Time.time + Pausa;
        anim = 1;
        Roca r = apuntada;
        if (r == null) return;
        if (HNivel[equipada] < VPide[r.tipo]) { Avisar("Tu herramienta no puede con " + VNombre[r.tipo]); sonido.PlayOneShot(sNo); return; }
        sonido.PlayOneShot(sGolpe);
        temblor = equipada == 2 ? 0.09f : 0.02f;
        float dano = Dano;
        if (Random.value < 0.1f * N("critico"))
        {
            dano *= 3;
            flotantes.Add(new Flotante { p = r.t.position + Vector3.up * 1.6f, s = "¡CRÍTICO!", c = new Color(1f, 0.4f, 0.3f), muere = Time.time + 0.7f });
        }
        float area = equipada == 2 ? 3.6f : N("onda") > 0 ? 1.8f + 0.7f * N("onda") : 0;
        Vector3 centro = r.t.position;
        Danar(r, dano, false);
        if (area > 0)
            foreach (Roca o in rocas)
                if (o != r && o.viva && HNivel[equipada] >= VPide[o.tipo] && Vector3.Distance(o.t.position, centro) < area) Danar(o, dano * 0.5f, false);
        if (!r.viva && Random.value < 0.12f * N("dinamita")) Explotar(centro);
    }

    void Explotar(Vector3 p)
    {
        Efecto(p + Vector3.up, new Color(1f, 0.55f, 0.1f), 40);
        sonido.PlayOneShot(sRompe);
        temblor = 0.15f;
        foreach (Roca o in rocas)
            if (o.viva && Vector3.Distance(o.t.position, p) < 5) Danar(o, o.vidaMax, false);
    }

    void Danar(Roca r, float dano, bool robot)
    {
        r.vida -= dano;
        r.golpe = 1;
        Efecto(r.t.position + Vector3.up * 0.9f, VColor[r.tipo], 3);
        if (r.vida > 0) return;
        r.viva = false;
        r.reaparece = Time.time + 1.6f;
        r.t.gameObject.SetActive(false);
        Efecto(r.t.position + Vector3.up * 0.6f, VColor[r.tipo], 14);
        sonido.PlayOneShot(sRompe);
        rotasRonda++;
        Vector3 origen3 = r.t.position + Vector3.up * 0.8f;
        if (r.tipo == 5)
        {
            // Alcancia: lluvia de monedas, plata directa
            alcanciasRonda++;
            double cada = VValor[5] * (1 + Mineral) * (r.dorada ? 5 : 1);
            for (int i = 0; i < (r.dorada ? 12 : 7); i++) Soltar(origen3, cada, true, Modelos.Oro);
        }
        else
            for (int i = 0; i < 3; i++)
            {
                // Lo que rompe un robot lo cobra el solo
                if (robot) Cobrar(VValor[r.tipo]);
                else Soltar(origen3, VValor[r.tipo], false, VColor[r.tipo]);
            }
    }

    void Soltar(Vector3 p, double valor, bool moneda, Color c)
    {
        Transform t = moneda ? Modelos.Cilindro(null, p, 0.3f, 0.06f, c, new Vector3(90, 0, 0), 1, 0.45f)
                             : Modelos.Piedra(null, p, Vector3.one * 0.3f, c, botines.Count, 0.3f);
        Vector2 h = Random.insideUnitCircle * 2.2f;
        botines.Add(new Botin { t = t, v = new Vector3(h.x, Random.Range(3f, 5f), h.y), valor = valor, moneda = moneda });
    }

    void Cobrar(double v)
    {
        double total = v * Bono;
        plata += total; ganadoRonda += total;
    }

    void Alimentar(double valor)
    {
        int antes = NivelHoyo;
        comido += valor;
        Cobrar(valor);
        if (NivelHoyo > antes)
        {
            Avisar("¡El hoyo subió a nivel " + NivelHoyo + "! +10% de ganancia");
            sonido.PlayOneShot(sPlata);
            hoyo.localScale = new Vector3(RadioHoyo / 1.25f, 1, RadioHoyo / 1.25f);
        }
    }

    // Recoger el botin y entregar la bolsa al hoyo
    void Alimentando()
    {
        for (int i = botines.Count - 1; i >= 0; i--)
        {
            Botin b = botines[i];
            b.edad += Time.deltaTime;
            Vector3 p = b.t.position;
            if (b.alHoyo)
            {
                p = Vector3.MoveTowards(p, PHoyo, 9 * Time.deltaTime);
                p.y += Mathf.Sin(Mathf.Clamp01(1 - b.edad * 2) * Mathf.PI) * 3 * Time.deltaTime;
                b.t.position = p;
                if (Vector3.Distance(p, PHoyo) < 0.25f) { Alimentar(b.valor); Destroy(b.t.gameObject); botines.RemoveAt(i); sonido.PlayOneShot(sCoge, 0.5f); }
                continue;
            }
            Vector3 pecho = pos + Vector3.up * 0.8f;
            Vector3 plano = p - pos; plano.y = 0;
            bool cabe = b.moneda || enBolsa < Capacidad;
            bool solo = N("auto") > 0 && autoActivo && plano.magnitude < Iman;
            if (b.edad > 0.35f && cabe && (b.vuela || solo))
            {
                p = Vector3.MoveTowards(p, pecho, (6 + b.edad * 8) * Time.deltaTime);
                if (Vector3.Distance(p, pecho) < 0.35f)
                {
                    if (b.moneda) Cobrar(b.valor);
                    else { enBolsa++; valorBolsa += b.valor; }
                    sonido.PlayOneShot(sCoge, 0.6f);
                    Destroy(b.t.gameObject); botines.RemoveAt(i);
                    continue;
                }
            }
            else
            {
                b.v += Vector3.down * 14 * Time.deltaTime;
                p += b.v * Time.deltaTime;
                if (p.y < 0.18f) { p.y = 0.18f; b.v = Vector3.zero; }
                p.x = Mathf.Clamp(p.x, -14, 14); p.z = Mathf.Clamp(p.z, -12, 17);
            }
            b.t.position = p;
            b.t.Rotate(0, 200 * Time.deltaTime, 0, Space.World);
        }

        Vector3 d = pos - PHoyo; d.y = 0;
        if (d.magnitude < RadioHoyo + 0.9f && enBolsa > 0 && Time.time >= entrega)
        {
            entrega = Time.time + 0.05f;
            double v = valorBolsa / enBolsa;
            enBolsa--; valorBolsa -= v;
            Transform t = Modelos.Piedra(null, pos + Vector3.up * 0.9f + Random.insideUnitSphere * 0.3f, Vector3.one * 0.24f, VColor[Random.Range(0, Mineral + 1)], enBolsa, 0.3f);
            botines.Add(new Botin { t = t, valor = v, alHoyo = true });
        }
    }

    bool AlAlcance(Botin b)
    {
        Vector3 d = b.t.position - pos; d.y = 0;
        return !b.alHoyo && !b.vuela && d.magnitude < Iman && (b.moneda || enBolsa < Capacidad);
    }

    // Recoge todo lo que esta cerca, hasta llenar la bolsa
    void Agarrar()
    {
        int libres = Capacidad - enBolsa;
        foreach (Botin b in botines) if (b.vuela && !b.moneda) libres--;
        foreach (Botin b in botines)
        {
            if (!AlAlcance(b) || (!b.moneda && libres <= 0)) continue;
            b.vuela = true;
            if (!b.moneda) libres--;
        }
        if (enBolsa >= Capacidad) Avisar("¡Bolsa llena! Échala al hoyo");
    }

    void CambiarAuto()
    {
        autoActivo = !autoActivo;
        sonido.PlayOneShot(sCoge);
        if (!probando) PlayerPrefs.SetInt("auto", autoActivo ? 1 : 0);
    }

    void Robots()
    {
        for (int i = 0; i < robots.Count; i++)
        {
            Robot o = robots[i];
            if (o.meta == null || !o.meta.viva)
            {
                float mejor = 999;
                o.meta = null;
                foreach (Roca r in rocas)
                {
                    float d = Vector3.Distance(r.t.position, o.t.position) + i * Random.value * 4;
                    if (r.viva && r.tipo != 5 && VPide[r.tipo] <= HNivel[MejorHerramienta()] && d < mejor) { mejor = d; o.meta = r; }
                }
                continue;
            }
            Vector3 hacia = o.meta.t.position - o.t.position;
            if (hacia.sqrMagnitude > 0.01f) o.t.rotation = Quaternion.LookRotation(hacia);
            if (hacia.magnitude > 1.3f)
            {
                o.t.position += hacia.normalized * (2.5f + 0.7f * N("motor")) * Time.deltaTime;
                o.brazo.localRotation = Quaternion.identity;
            }
            else
            {
                o.golpe += Time.deltaTime;
                o.brazo.localRotation = Quaternion.Euler(-120 + o.golpe * 130, 0, 0);
                if (o.golpe >= Mathf.Max(0.3f, 0.8f - 0.1f * N("motor"))) { o.golpe = 0; Danar(o.meta, 1.5f + N("motor") + Dano * 0.25f, true); }
            }
        }
    }

    void Efecto(Vector3 p, Color c, int n)
    {
        for (int i = 0; i < n && trozos.Count < 220; i++)
        {
            Transform t = Modelos.Piedra(null, p, Vector3.one * Random.Range(0.07f, 0.17f), c, i);
            trozos.Add(new Trozo { t = t, v = Random.insideUnitSphere * 3 + Vector3.up * 3, muere = Time.time + Random.Range(0.35f, 0.8f) });
        }
    }

    int MejorHerramienta() { return Tengo(4) ? 4 : Tengo(3) ? 3 : Tengo(2) ? 2 : Tengo(1) ? 1 : 0; }

    void Equipar(int h)
    {
        equipada = h;
        if (modeloMano != null) Destroy(modeloMano.gameObject);
        modeloMano = Modelos.Grupo("modelo", mano, Vector3.zero);
        Modelos.Herramienta(modeloMano, h);
        foreach (Renderer r in modeloMano.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 2; }

    AudioClip Sonido(float hz, float dur, float ruido)
    {
        int n = (int)(44100 * dur);
        float[] d = new float[n];
        var azar = new System.Random((int)hz);
        for (int i = 0; i < n; i++)
        {
            float cae = 1f - (float)i / n;
            float onda = Mathf.Sin(2 * Mathf.PI * hz * i / 44100f);
            d[i] = Mathf.Lerp(onda, (float)azar.NextDouble() * 2 - 1, ruido) * cae * cae * 0.4f;
        }
        AudioClip c = AudioClip.Create("s", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    // ---------- Guardado ----------
    void Guardar()
    {
        if (probando) return;
        var inv = CultureInfo.InvariantCulture;
        PlayerPrefs.SetString("v3", string.Join(";", new[] { plata.ToString(inv), deuda.ToString(inv), comido.ToString(inv), ronda.ToString(), Niveles() }));
        PlayerPrefs.Save();
    }

    void Cargar()
    {
        string[] p = PlayerPrefs.GetString("v3", "").Split(';');
        if (p.Length < 5) return;
        var inv = CultureInfo.InvariantCulture;
        double.TryParse(p[0], NumberStyles.Float, inv, out plata);
        double.TryParse(p[1], NumberStyles.Float, inv, out deuda);
        double.TryParse(p[2], NumberStyles.Float, inv, out comido);
        int.TryParse(p[3], out ronda);
        LeerNiveles(p[4]);
    }

    void OnApplicationPause(bool pausa) { if (pausa && cam != null) Guardar(); }
    void OnApplicationQuit() { Guardar(); }
}
