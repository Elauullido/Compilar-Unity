using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Cantera Brava: pica, vende, mejora y rompe el Corazon de Oro.
public class CanteraBrava : MonoBehaviour
{
    class Roca { public Transform t; public int tipo; public float vida, vidaMax, reaparece, golpe; public bool viva; }
    class Trozo { public Transform t; public Vector3 v; public float muere; }
    class Flotante { public Vector3 p; public string s; public Color c; public float muere; }

    // Herramientas
    static readonly string[] HNombre = { "Pico oxidado", "Pico de hierro", "Mazo demoledor", "Taladro", "Pico de diamante" };
    static readonly string[] HInfo = { "Lo que hay.", "Rompe vetas de HIERRO.", "Rompe ORO y golpea varias rocas.", "Mantén apretado. Rompe ORO.", "Rompe DIAMANTE y el Corazón de Oro." };
    static readonly int[] HPrecio = { 0, 120, 500, 1600, 5000 };
    static readonly float[] HDano = { 1, 3, 8, 3, 25 };
    static readonly float[] HPausa = { 0.55f, 0.48f, 0.8f, 0.12f, 0.38f };
    static readonly int[] HNivel = { 0, 1, 2, 2, 3 };
    // Vetas: piedra, cobre, hierro, oro, diamante
    static readonly string[] VNombre = { "Piedra", "Cobre", "Hierro", "Oro", "Diamante" };
    static readonly float[] VVida = { 4, 10, 30, 90, 260 };
    static readonly int[] VValor = { 1, 3, 8, 22, 70 };
    static readonly int[] VPide = { 0, 0, 1, 2, 3 };
    // Extras de la tienda
    static readonly string[] ENombre = { "Mochila (+10 espacios)", "Botas (caminas más rápido)", "Comprador (+25% al vender)", "Ayudante (gana plata solo)" };
    static readonly int[] EPrecio = { 30, 40, 100, 200 };
    static readonly int[] EMax = { 15, 6, 12, 6 };

    // Mejora de mineral: nivel 0 solo piedra; cada compra suma el siguiente
    static readonly int[] MPrecio = { 60, 300, 1200, 4500 };
    int mineral;
    const float CorazonVida = 3000;
    static readonly Vector3 PMesa = new Vector3(0, 0, -12);
    static readonly Vector3 PVenta = new Vector3(10, 0, -5);
    static readonly Vector3 PCorazon = new Vector3(0, 0, 17);
    // Vistas desde la mesa: la izquierda del jugador es +X
    static readonly Vector3[] Cuadros = { new Vector3(3.4f, 0, -9.3f), new Vector3(0, 0, -9.3f), new Vector3(-3.4f, 0, -9.3f) };
    static readonly string[] CNombre = { "MEJORAS", "TIENDA", "HERRAMIENTAS" };
    static readonly Color[] CColor = { new Color(0.2f, 0.55f, 0.95f), new Color(0.65f, 0.3f, 0.85f), new Color(0.95f, 0.5f, 0.1f) };

    double plata, ganado;
    int enMochila, equipada, mision, rotas, ventas;
    double valorMochila;
    bool[] tengo = new bool[5];
    int[] filo = new int[5], ritmo = new int[5], extra = new int[4];
    float corazon = CorazonVida;
    bool gano;

    Camera cam;
    Transform mano, modeloMano, corazonT;
    readonly List<Roca> rocas = new List<Roca>();
    readonly List<Trozo> trozos = new List<Trozo>();
    readonly List<Flotante> flotantes = new List<Flotante>();
    readonly List<Transform> brazos = new List<Transform>();
    Roca apuntada;
    bool apuntaCorazon;
    int menu = -1, cuadroBloqueado = -1;
    float yaw = 180, pitch = 6, proximo, anim, temblor, avisoHasta, guardarEn;
    string aviso = "";
    Vector3 pos = new Vector3(0, 0, -3.5f);
    bool tactil, probando, picaTactil;
    int dedoMover = -1, dedoMirar = -1, dedoPicar = -1;
    Vector2 origen, joystick;
    Font fuente;
    Material matTexto;
    AudioSource sonido;
    AudioClip sGolpe, sRompe, sPlata, sNo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { new GameObject("CanteraBrava").AddComponent<CanteraBrava>(); }

    float Dano { get { return HDano[equipada] * (1 + 0.35f * filo[equipada]); } }
    float Pausa { get { return HPausa[equipada] * Mathf.Pow(0.92f, ritmo[equipada]); } }
    int Capacidad { get { return 12 + 10 * extra[0]; } }
    float Velocidad { get { return 5f + 0.6f * extra[1]; } }
    float Precio { get { return 1 + 0.25f * extra[2]; } }
    int CostoFilo(int h) { return Mathf.RoundToInt(Mathf.Max(25, HPrecio[h] / 4) * Mathf.Pow(1.6f, filo[h])); }
    int CostoRitmo(int h) { return Mathf.RoundToInt(Mathf.Max(35, HPrecio[h] / 3) * Mathf.Pow(1.7f, ritmo[h])); }
    int CostoExtra(int i) { return Mathf.RoundToInt(EPrecio[i] * Mathf.Pow(1.75f, extra[i])); }

    void Start()
    {
        Application.targetFrameRate = 60;
        string[] args = System.Environment.GetCommandLineArgs();
        int a = System.Array.IndexOf(args, "-prueba");
        probando = a >= 0 && a + 1 < args.Length;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        tengo[0] = true;
        if (!probando) Cargar();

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
        RenderSettings.fog = false;

        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        matTexto = new Material(Resources.Load<Shader>("Texto"));
        matTexto.mainTexture = fuente.material.mainTexture;
        Font.textureRebuilt += f => { if (f == fuente) matTexto.mainTexture = fuente.material.mainTexture; };

        sonido = gameObject.AddComponent<AudioSource>();
        sGolpe = Sonido(180, 0.09f, 0.6f);
        sRompe = Sonido(90, 0.25f, 0.8f);
        sPlata = Sonido(880, 0.2f, 0);
        sNo = Sonido(110, 0.15f, 0);

        CrearMundo();
        mano = Modelos.Grupo("Mano", cam.transform, new Vector3(0.42f, -0.4f, 0.75f));
        Equipar(equipada);
        for (int i = 0; i < extra[3]; i++) CrearAyudante(i);
        Cursor(true);
        if (probando) StartCoroutine(Prueba(args[a + 1]));
    }

    void Letrero(string texto, Vector3 p, float tam, Color c)
    {
        Transform t = Modelos.Grupo("letrero", null, p);
        t.rotation = Quaternion.Euler(0, 180, 0);
        TextMesh tm = t.gameObject.AddComponent<TextMesh>();
        tm.font = fuente;
        tm.fontSize = 72;
        tm.characterSize = tam / 7.2f;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = c;
        tm.text = texto;
        t.GetComponent<MeshRenderer>().sharedMaterial = matTexto;
    }

    void CrearMundo()
    {
        Transform m = Modelos.Grupo("Mundo", null, Vector3.zero);
        Modelos.Caja(m, new Vector3(0, -0.5f, 3), new Vector3(36, 1, 44), new Color(0.66f, 0.50f, 0.32f));
        Modelos.Caja(m, new Vector3(0, -0.6f, 3), new Vector3(90, 1, 100), new Color(0.38f, 0.62f, 0.30f));
        Color[] suelo = { new Color(0.60f, 0.45f, 0.28f), new Color(0.71f, 0.56f, 0.37f) };
        var azar = new System.Random(7);
        System.Func<float, float, float> entre = (x, y) => x + (float)azar.NextDouble() * (y - x);
        for (int i = 0; i < 90; i++)
            Modelos.Piedra(m, new Vector3(entre(-17, 17), 0, entre(-17, 23)), new Vector3(entre(0.2f, 0.6f), 0.08f, entre(0.2f, 0.6f)), suelo[i % 2], i);

        // Paredes de roca y bosque alrededor
        for (int i = 0; i < 120; i++)
        {
            float u = i / 120f * 4;
            int lado = (int)u;
            float f = u - lado;
            Vector3 p = lado == 0 ? new Vector3(-18 + 36 * f, 0, 25) : lado == 1 ? new Vector3(18, 0, 25 - 44 * f)
                      : lado == 2 ? new Vector3(18 - 36 * f, 0, -19) : new Vector3(-18, 0, -19 + 44 * f);
            float alto = lado == 0 ? entre(4, 9) : lado == 2 ? entre(1, 2) : entre(2, 5);
            Modelos.Piedra(m, p + Vector3.up * alto * 0.25f, new Vector3(entre(2.4f, 3.8f), alto, entre(2.4f, 3.8f)),
                i % 3 == 0 ? new Color(0.50f, 0.40f, 0.32f) : new Color(0.44f, 0.35f, 0.29f), i);
        }
        for (int i = 0; i < 70; i++)
        {
            float x = entre(19.5f, 34) * (i % 2 == 0 ? 1 : -1);
            Vector3 p = i % 3 == 0 ? new Vector3(entre(-30, 30), 0, i % 2 == 0 ? entre(27, 40) : entre(-30, -21)) : new Vector3(x, 0, entre(-20, 30));
            Modelos.Pino(Modelos.Grupo("pino", m, p), entre(3.5f, 7));
        }
        for (int i = 0; i < 12; i++)
            for (int j = 0; j < 3; j++)
                Modelos.Piedra(m, new Vector3(-40 + i * 7.5f + j * 1.6f, 20 + (i % 3) * 2, 45 - (i % 4) * 4), new Vector3(3.2f, 1.6f, 2), Color.white, i + j, 0.45f);

        // Tienda y sus tres cuadros
        Modelos.Mesa(Modelos.Grupo("Mesa", m, PMesa));
        Modelos.Caja(m, PMesa + new Vector3(0, 4.15f, -0.5f), new Vector3(5.6f, 0.9f, 0.15f), Modelos.MaderaOscura);
        Letrero("LA TIENDA", PMesa + new Vector3(0, 4.15f, -0.4f), 0.65f, Modelos.Oro);
        for (int i = 0; i < 3; i++)
        {
            Vector3 q = Cuadros[i];
            Modelos.Caja(m, q + Vector3.up * 0.03f, new Vector3(2.5f, 0.06f, 2.5f), Color.white);
            Modelos.Caja(m, q + Vector3.up * 0.05f, new Vector3(2.2f, 0.07f, 2.2f), CColor[i], default(Vector3), 0.35f);
            Modelos.Caja(m, q + new Vector3(0, 2.25f, -1.15f), new Vector3(i == 2 ? 3.15f : 2.2f, 0.55f, 0.08f), CColor[i]);
            Letrero(CNombre[i], q + new Vector3(0, 2.25f, -1.08f), i == 2 ? 0.34f : 0.38f, Color.white);
        }

        // Puesto de venta
        Modelos.Carreta(Modelos.Grupo("Carreta", m, PVenta + new Vector3(2.4f, 0, 0)));
        Modelos.Caja(m, PVenta + Vector3.up * 0.04f, new Vector3(3, 0.08f, 3), new Color(0.2f, 0.8f, 0.35f), default(Vector3), 0.3f);
        Modelos.Cilindro(m, PVenta + new Vector3(0, 1.2f, -1.7f), 0.14f, 2.4f, Modelos.MaderaOscura);
        Modelos.Caja(m, PVenta + new Vector3(0, 2.5f, -1.7f), new Vector3(2.2f, 0.65f, 0.1f), new Color(0.12f, 0.5f, 0.22f));
        Letrero("VENDER $", PVenta + new Vector3(0, 2.5f, -1.63f), 0.45f, Color.white);

        foreach (float x in new[] { -6.5f, 6.5f })
            foreach (float z in new[] { -12f, -1f, 9f }) Modelos.Farol(Modelos.Grupo("farol", m, new Vector3(x * (z < -5 ? 1 : 2), 0, z)));
        Modelos.Barril(m, new Vector3(-13, 0, -10));
        Modelos.Barril(m, new Vector3(-12, 0, -10.8f));
        Modelos.Cajon(m, new Vector3(-12.8f, 0, -8.5f), 1.1f);
        Modelos.Cajon(m, new Vector3(13, 0, -12), 1.3f);

        // Vetas repartidas en filas; el tipo depende de la mejora de mineral
        int[] cuantas = { 9, 7, 6, 5, 4 };
        float[] fila = { 0.5f, 4, 7.5f, 11, 14 };
        for (int f = 0; f < 5; f++)
            for (int i = 0; i < cuantas[f]; i++)
            {
                float x = -14 + 28f * (i + 0.5f) / cuantas[f] + entre(-0.5f, 0.5f);
                if (f == 4) x = i < 2 ? -13 + i * 4 : 9 + (i - 2) * 4;
                Roca r = new Roca();
                r.t = Modelos.Grupo("veta", m, new Vector3(x, 0, fila[f] + entre(-0.9f, 0.9f)));
                rocas.Add(r);
            }
        Repartir();

        corazonT = Modelos.Grupo("Corazon de Oro", m, PCorazon);
        Modelos.Piedra(corazonT, new Vector3(0, 1.3f, 0), new Vector3(4, 3, 3.4f), new Color(0.24f, 0.17f, 0.2f), 3);
        for (int i = 0; i < 9; i++)
        {
            float g = i * Mathf.PI * 2 / 9;
            Modelos.Cilindro(corazonT, new Vector3(Mathf.Cos(g) * 1.3f, 2.5f, Mathf.Sin(g) * 1.1f), 0.6f, 1.8f, Modelos.Oro,
                new Vector3(Mathf.Sin(g) * 35, 0, -Mathf.Cos(g) * 35), 0, 0.4f);
        }
        Modelos.Cilindro(corazonT, new Vector3(0, 3.6f, 0), 1.1f, 2.6f, Modelos.Oro, default(Vector3), 0, 0.5f);
        corazonT.gameObject.SetActive(corazon > 0);
    }

    // Mezcla la piedra y todos los minerales desbloqueados entre las vetas.
    void Repartir()
    {
        for (int i = 0; i < rocas.Count; i++)
        {
            Roca r = rocas[i];
            r.tipo = (i * 7 + 3) % (mineral + 1);
            r.vida = r.vidaMax = VVida[r.tipo];
            r.viva = true;
            foreach (Transform hijo in r.t) Destroy(hijo.gameObject);
            r.t.gameObject.SetActive(true);
            Modelos.Veta(r.t, r.tipo, i);
        }
        apuntada = null;
    }

    // Herramienta que hace falta para sacarle provecho al siguiente mineral.
    string Falta()
    {
        int pide = VPide[mineral + 1];
        for (int h = 0; h < 5; h++) if (tengo[h] && HNivel[h] >= pide) return null;
        return HNombre[pide == 3 ? 4 : pide];
    }

    void MejorarMineral()
    {
        if (mineral >= MPrecio.Length || Falta() != null || !Pagar(MPrecio[mineral])) return;
        mineral++;
        Repartir();
        Avisar("¡Ahora aparece " + VNombre[mineral].ToUpper() + " en la cantera!");
        Guardar();
    }

    void CrearAyudante(int i)
    {
        Transform a = Modelos.Grupo("Ayudante", null, new Vector3(-15.2f, 0, -5 + i * 2.2f));
        a.rotation = Quaternion.Euler(0, -90, 0);
        Transform brazo;
        Modelos.Persona(a, Color.HSVToRGB(i * 0.16f % 1, 0.65f, 0.8f), out brazo);
        brazos.Add(brazo);
        Modelos.Veta(Modelos.Grupo("v", a, new Vector3(0.3f, 0, 1.3f)), Mathf.Min(i, 4), 40 + i);
    }

    void Equipar(int h)
    {
        equipada = h;
        if (modeloMano != null) Destroy(modeloMano.gameObject);
        modeloMano = Modelos.Grupo("modelo", mano, Vector3.zero);
        Modelos.Herramienta(modeloMano, h);
        foreach (Renderer r in modeloMano.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Cursor(bool bloquear)
    {
        if (tactil || probando) return;
        UnityEngine.Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        UnityEngine.Cursor.visible = !bloquear;
    }

    void AbrirMenu(int i) { menu = i; Cursor(i < 0); }

    void Update()
    {
        double pasivo = extra[3] * 2.0 * Precio * Time.deltaTime;
        plata += pasivo; ganado += pasivo;

        if (tactil) Tactil();
        else if (menu < 0)
        {
            yaw += Input.GetAxis("Mouse X") * 2.4f;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.4f, -75, 75);
        }
        if (menu >= 0 && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q))) AbrirMenu(-1);
        for (int i = 0; i < 5; i++) if (tengo[i] && Input.GetKeyDown(KeyCode.Alpha1 + i)) Equipar(i);

        Vector3 mov = tactil ? new Vector3(joystick.x, 0, joystick.y)
                             : new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
        pos += Quaternion.Euler(0, yaw, 0) * mov * Velocidad * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -14.5f, 14.5f);
        pos.z = Mathf.Clamp(pos.z, -10.9f, 21);
        foreach (Roca r in rocas) if (r.viva) Empujar(r.t.position, 1f);
        if (corazon > 0) Empujar(PCorazon, 2.5f);
        Empujar(PVenta + new Vector3(2.4f, 0, 0), 1.3f);

        temblor = Mathf.MoveTowards(temblor, 0, Time.deltaTime * 0.5f);
        float paso = mov.sqrMagnitude > 0.1f ? Mathf.Sin(Time.time * 10) * 0.035f : 0;
        cam.transform.position = pos + Vector3.up * (1.7f + paso) + Random.insideUnitSphere * temblor;
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);

        // El cuadro donde estas parado abre su menu
        int encima = -1;
        for (int i = 0; i < 3; i++)
            if (Mathf.Abs(pos.x - Cuadros[i].x) < 1.25f && Mathf.Abs(pos.z - Cuadros[i].z) < 1.25f) encima = i;
        if (encima < 0) { cuadroBloqueado = -1; if (menu >= 0) AbrirMenu(-1); }
        else if (encima != menu && encima != cuadroBloqueado) { cuadroBloqueado = encima; AbrirMenu(encima); sonido.PlayOneShot(sPlata, 0.4f); }

        if (Mathf.Abs(pos.x - PVenta.x) < 1.6f && Mathf.Abs(pos.z - PVenta.z) < 1.6f && enMochila > 0) Vender();

        Apuntar();
        bool quiere = tactil ? picaTactil || (equipada == 3 && dedoPicar >= 0)
                             : equipada == 3 ? Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)
                                             : Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
        if (quiere && menu < 0 && Time.time >= proximo) Golpear();
        picaTactil = false;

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

        foreach (Roca r in rocas)
        {
            if (!r.viva)
            {
                if (Time.time >= r.reaparece && Vector3.Distance(pos, r.t.position) > 2.5f)
                { r.viva = true; r.vida = r.vidaMax; r.t.gameObject.SetActive(true); }
                continue;
            }
            r.golpe = Mathf.MoveTowards(r.golpe, 0, Time.deltaTime * 6);
            r.t.localScale = Vector3.one * (1 - r.golpe * 0.12f);
        }
        for (int i = 0; i < brazos.Count; i++)
            brazos[i].localRotation = Quaternion.Euler(-100 + Mathf.Abs(Mathf.Sin(Time.time * 3 + i)) * 75, 0, 0);
        for (int i = trozos.Count - 1; i >= 0; i--)
        {
            Trozo t = trozos[i];
            t.v += Vector3.down * 12 * Time.deltaTime;
            t.t.position += t.v * Time.deltaTime;
            t.t.Rotate(t.v * 90 * Time.deltaTime);
            if (Time.time > t.muere) { Destroy(t.t.gameObject); trozos.RemoveAt(i); }
        }
        flotantes.RemoveAll(f => Time.time > f.muere);
        Misiones();
        if (Time.time > guardarEn) { Guardar(); guardarEn = Time.time + 4; }
    }

    void Empujar(Vector3 centro, float radio)
    {
        Vector3 d = pos - centro; d.y = 0;
        float m = d.magnitude;
        if (m < radio && m > 0.001f) pos += d / m * (radio - m);
    }

    // Busca la roca que esta delante de la mira, sin usar fisicas.
    void Apuntar()
    {
        apuntada = null;
        apuntaCorazon = false;
        Ray rayo = new Ray(cam.transform.position, cam.transform.forward);
        float mejor = 4f;
        foreach (Roca r in rocas)
        {
            float d;
            if (r.viva && new Bounds(r.t.position + Vector3.up * 0.6f, new Vector3(1.6f, 1.4f, 1.6f)).IntersectRay(rayo, out d) && d < mejor) { mejor = d; apuntada = r; }
        }
        float dc;
        if (corazon > 0 && new Bounds(PCorazon + Vector3.up * 2, new Vector3(4, 4.5f, 3.6f)).IntersectRay(rayo, out dc) && dc < mejor) { apuntada = null; apuntaCorazon = true; }
    }

    void Golpear()
    {
        proximo = Time.time + Pausa;
        anim = 1;
        if (apuntaCorazon)
        {
            if (HNivel[equipada] < 3) { Avisar("El Corazón de Oro solo se rompe con el Pico de diamante"); sonido.PlayOneShot(sNo); return; }
            corazon -= Dano;
            Efecto(PCorazon + new Vector3(0, 2, -1.7f), Modelos.Oro, 8);
            sonido.PlayOneShot(sGolpe);
            temblor = 0.05f;
            if (corazon <= 0)
            {
                corazon = 0; gano = true;
                corazonT.gameObject.SetActive(false);
                Efecto(PCorazon + Vector3.up * 2, Modelos.Oro, 120);
                plata += 25000; ganado += 25000;
                sonido.PlayOneShot(sRompe);
                Guardar();
            }
            return;
        }
        Roca r = apuntada;
        if (r == null) return;
        if (HNivel[equipada] < VPide[r.tipo])
        {
            Avisar("Para " + VNombre[r.tipo] + " necesitas: " + HNombre[VPide[r.tipo] == 1 ? 1 : VPide[r.tipo] == 2 ? 2 : 4]);
            sonido.PlayOneShot(sNo);
            return;
        }
        if (enMochila >= Capacidad) { Avisar("¡Mochila llena! Ve al cuadro verde a vender"); sonido.PlayOneShot(sNo); return; }
        sonido.PlayOneShot(sGolpe);
        temblor = equipada == 2 ? 0.09f : 0.02f;
        Danar(r, Dano);
        if (equipada == 2)
            foreach (Roca o in rocas)
                if (o != r && o.viva && VPide[o.tipo] <= 2 && Vector3.Distance(o.t.position, r.t.position) < 4f) Danar(o, Dano * 0.6f);
    }

    void Danar(Roca r, float dano)
    {
        Color[] c = { Color.gray, new Color(0.95f, 0.48f, 0.22f), new Color(0.86f, 0.83f, 0.8f), Modelos.Oro, Modelos.Diamante };
        r.vida -= dano;
        r.golpe = 1;
        Efecto(r.t.position + Vector3.up * 0.9f + (pos - r.t.position).normalized * 0.6f, c[r.tipo], 4);
        if (r.vida > 0) return;
        r.viva = false;
        r.reaparece = Time.time + 5 + r.tipo * 2;
        r.t.gameObject.SetActive(false);
        Efecto(r.t.position + Vector3.up * 0.6f, c[r.tipo], 16);
        sonido.PlayOneShot(sRompe);
        rotas++;
        int n = Mathf.Min(3, Capacidad - enMochila);
        if (n <= 0) return;
        enMochila += n;
        valorMochila += n * VValor[r.tipo];
        flotantes.Add(new Flotante { p = r.t.position + Vector3.up * 1.4f, s = "+" + n + " " + VNombre[r.tipo], c = c[r.tipo], muere = Time.time + 1.2f });
    }

    void Efecto(Vector3 p, Color c, int n)
    {
        for (int i = 0; i < n && trozos.Count < 250; i++)
        {
            Transform t = Modelos.Piedra(null, p, Vector3.one * Random.Range(0.07f, 0.18f), c, i, c == Modelos.Oro ? 0.4f : 0);
            trozos.Add(new Trozo { t = t, v = Random.insideUnitSphere * 3 + Vector3.up * 3, muere = Time.time + Random.Range(0.4f, 0.9f) });
        }
    }

    void Vender()
    {
        double total = System.Math.Round(valorMochila * Precio);
        plata += total; ganado += total; ventas++;
        enMochila = 0; valorMochila = 0;
        sonido.PlayOneShot(sPlata);
        flotantes.Add(new Flotante { p = PVenta + Vector3.up * 1.8f, s = "+$" + total, c = new Color(0.4f, 1f, 0.4f), muere = Time.time + 1.5f });
        Avisar("Vendiste por $" + total);
        Guardar();
    }

    // ---------- Misiones ----------
    static readonly string[] MTexto = {
        "Rompe 3 rocas", "Vende en el cuadro verde", "Compra una mejora (cuadro MEJORAS)", "Desbloquea el Cobre (cuadro MEJORAS)",
        "Compra el Pico de hierro (cuadro HERRAMIENTAS)", "Compra un extra (cuadro TIENDA)", "Gana $1500 en total",
        "Compra el Mazo o el Taladro", "Compra el Pico de diamante", "Rompe el CORAZÓN DE ORO, al fondo" };
    static readonly int[] MPremio = { 10, 15, 30, 40, 60, 80, 250, 400, 1500, 0 };

    bool Cumplida(int m)
    {
        switch (m)
        {
            case 3: return mineral >= 1;
            case 0: return rotas >= 3;
            case 1: return ventas >= 1;
            case 2: for (int i = 0; i < 5; i++) if (filo[i] + ritmo[i] > 0) return true; return false;
            case 4: return tengo[1];
            case 5: return extra[0] + extra[1] + extra[2] + extra[3] > 0;
            case 6: return ganado >= 1500;
            case 7: return tengo[2] || tengo[3];
            case 8: return tengo[4];
            default: return corazon <= 0;
        }
    }

    void Misiones()
    {
        if (mision >= MTexto.Length || !Cumplida(mision)) return;
        if (MPremio[mision] > 0) { plata += MPremio[mision]; Avisar("¡Misión cumplida! +$" + MPremio[mision]); sonido.PlayOneShot(sPlata); }
        mision++;
    }

    // ---------- Compras ----------
    bool Pagar(int costo)
    {
        if (plata < costo) { Avisar("No te alcanza"); sonido.PlayOneShot(sNo); return false; }
        plata -= costo;
        sonido.PlayOneShot(sPlata);
        return true;
    }

    void ComprarExtra(int i)
    {
        if (extra[i] >= EMax[i] || !Pagar(CostoExtra(i))) return;
        extra[i]++;
        if (i == 3) CrearAyudante(extra[3] - 1);
        Guardar();
    }

    void ComprarHerramienta(int h)
    {
        if (tengo[h]) { Equipar(h); return; }
        if (!Pagar(HPrecio[h])) return;
        tengo[h] = true;
        Equipar(h);
        Guardar();
    }

    void Mejorar(int h, bool esFilo)
    {
        if (!tengo[h]) return;
        if (esFilo) { if (filo[h] < 15 && Pagar(CostoFilo(h))) filo[h]++; }
        else if (ritmo[h] < 8 && Pagar(CostoRitmo(h))) ritmo[h]++;
        Guardar();
    }

    // ---------- Celular ----------
    float Esc { get { return Screen.height / 720f; } }

    void Tactil()
    {
        float alto = Screen.height;
        foreach (Touch t in Input.touches)
        {
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (t.phase == TouchPhase.Began)
            {
                Vector2 g = new Vector2(t.position.x / Esc, (alto - t.position.y) / Esc);
                float w = Screen.width / Esc;
                if (menu < 0 && g.x > w - 210 && g.y > 510) { dedoPicar = t.fingerId; picaTactil = true; }
                else if (t.position.x < Screen.width * 0.4f && t.position.y < alto * 0.65f && dedoMover < 0) { dedoMover = t.fingerId; origen = t.position; }
                else if (menu < 0 && dedoMirar < 0 && t.position.y < alto * 0.8f) dedoMirar = t.fingerId;
            }
            if (t.fingerId == dedoMover) joystick = fin ? Vector2.zero : Vector2.ClampMagnitude((t.position - origen) / (alto * 0.12f), 1);
            if (t.fingerId == dedoMirar)
            {
                yaw += t.deltaPosition.x / alto * 170;
                pitch = Mathf.Clamp(pitch - t.deltaPosition.y / alto * 170, -75, 75);
            }
            if (fin && t.fingerId == dedoMover) dedoMover = -1;
            if (fin && t.fingerId == dedoMirar) dedoMirar = -1;
            if (fin && t.fingerId == dedoPicar) dedoPicar = -1;
        }
    }

    // ---------- Pantalla ----------
    void Fondo(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }

    void Texto(Rect r, string s, int tam, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        GUIStyle e = new GUIStyle(GUI.skin.label) { fontSize = tam, alignment = a, fontStyle = FontStyle.Bold, wordWrap = true };
        e.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, e);
        e.normal.textColor = c;
        GUI.Label(r, s, e);
    }

    Texture2D texBolsa, texBorde, texAmarre;

    // Silueta de la bolsa: cuerpo redondo abajo, cuello angosto y boca arriba. y va de 0 (base) a 1.
    static bool DentroBolsa(float x, float y)
    {
        float dx = Mathf.Abs(x - 0.5f);
        if (y < 0.04f || y > 0.97f) return false;
        if (y <= 0.72f)
        {
            float cuerpo = Mathf.Pow(dx / 0.46f, 2.4f) + Mathf.Pow(Mathf.Abs(y - 0.36f) / 0.33f, 2.4f);
            return cuerpo <= 1 || (y > 0.5f && dx < Mathf.Lerp(0.36f, 0.13f, (y - 0.5f) / 0.22f));
        }
        return dx < 0.13f + (y - 0.72f) * 0.75f + (y > 0.9f ? Mathf.Sin(x * 40) * 0.015f : 0);
    }

    Texture2D Dibujar(System.Func<float, float, bool> forma)
    {
        const int an = 128, al = 150;
        Texture2D t = new Texture2D(an, al, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
            {
                int dentro = 0;
                for (int k = 0; k < 4; k++)
                    if (forma((x + 0.25f + 0.5f * (k % 2)) / an, (y + 0.25f + 0.5f * (k / 2)) / al)) dentro++;
                t.SetPixel(x, y, new Color(1, 1, 1, dentro / 4f));
            }
        t.Apply();
        return t;
    }

    // Bolsita abajo a la izquierda que se llena de abajo hacia arriba.
    void Bolsa()
    {
        if (texBolsa == null)
        {
            texBolsa = Dibujar(DentroBolsa);
            texBorde = Dibujar((x, y) => DentroBolsa(x, y) && !(DentroBolsa(x - 0.04f, y) && DentroBolsa(x + 0.04f, y)
                && DentroBolsa(x, y - 0.035f) && DentroBolsa(x, y + 0.035f)));
            texAmarre = Dibujar((x, y) => Mathf.Abs(y - 0.735f) < 0.03f && Mathf.Abs(x - 0.5f) < 0.18f);
        }
        Rect r = new Rect(20, 558, 128, 150);
        float lleno = Mathf.Clamp01((float)enMochila / Capacidad);
        bool llena = enMochila >= Capacidad;

        GUI.color = new Color(0.25f, 0.18f, 0.1f, 0.45f);
        GUI.DrawTexture(r, texBolsa);
        // El contenido ocupa desde la base (4%) hasta la boca (97%)
        float corte = enMochila == 0 ? 0 : 0.04f + 0.93f * lleno;
        GUI.color = llena ? new Color(0.95f, 0.35f, 0.2f, 0.95f) : new Color(0.93f, 0.66f, 0.2f, 0.95f);
        GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * corte, r.width, r.height * corte), texBolsa, new Rect(0, 0, 1, corte));
        GUI.color = new Color(0.2f, 0.11f, 0.04f, 0.9f);
        GUI.DrawTexture(r, texBorde);
        GUI.color = new Color(0.85f, 0.2f, 0.15f, 1);
        GUI.DrawTexture(r, texAmarre);
        GUI.color = Color.white;

        Texto(new Rect(r.x, r.y - 34, r.width, 30), enMochila + "/" + Capacidad, 26, llena ? new Color(1f, 0.45f, 0.35f) : Color.white);
    }

    bool Boton(Rect r, string s, Color c, bool activo = true)
    {
        Fondo(r, activo ? c : new Color(0.32f, 0.32f, 0.36f));
        Texto(r, s, 20, Color.white);
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && activo;
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Esc, Esc, 1));
        float w = Screen.width / Esc;
        Color verde = new Color(0.18f, 0.62f, 0.28f), oscuro = new Color(0.06f, 0.07f, 0.1f, 0.75f);

        foreach (Flotante f in flotantes)
        {
            Vector3 p = cam.WorldToScreenPoint(f.p + Vector3.up * (1.2f - (f.muere - Time.time)));
            if (p.z > 0) Texto(new Rect(p.x / Esc - 120, (Screen.height - p.y) / Esc - 20, 240, 40), f.s, 26, f.c);
        }

        Fondo(new Rect(12, 12, 220, 58), oscuro);
        Texto(new Rect(24, 16, 200, 48), "$ " + System.Math.Floor(plata), 34, Modelos.Oro, TextAnchor.MiddleLeft);
        Bolsa();

        if (mision < MTexto.Length)
        {
            Fondo(new Rect(w - 372, 12, 360, 92), oscuro);
            Texto(new Rect(w - 362, 16, 340, 26), "OBJETIVO " + (mision + 1) + "/" + MTexto.Length, 18, Modelos.Oro);
            Texto(new Rect(w - 362, 42, 340, 58), MTexto[mision], 19, Color.white);
        }

        if (menu < 0)
        {
            Texto(new Rect(w / 2 - 20, 340, 40, 40), "+", 28, Color.white);
            string nombre = null; float fraccion = 0;
            if (apuntada != null) { nombre = VNombre[apuntada.tipo]; fraccion = apuntada.vida / apuntada.vidaMax; }
            if (apuntaCorazon) { nombre = "CORAZÓN DE ORO"; fraccion = corazon / CorazonVida; }
            if (nombre != null)
            {
                Texto(new Rect(w / 2 - 150, 392, 300, 28), nombre, 20, Color.white);
                Fondo(new Rect(w / 2 - 100, 424, 200, 12), oscuro);
                Fondo(new Rect(w / 2 - 100, 424, 200 * Mathf.Clamp01(fraccion), 12), new Color(0.95f, 0.3f, 0.25f));
            }
        }

        // Barra de herramientas compradas
        int n = 0;
        for (int i = 0; i < 5; i++) if (tengo[i]) n++;
        float x = w / 2 - n * 82;
        for (int i = 0; i < 5; i++)
        {
            if (!tengo[i]) continue;
            if (Boton(new Rect(x + 3, 646, 158, 62), (tactil ? "" : (i + 1) + ". ") + HNombre[i], i == equipada ? CColor[2] : new Color(0.1f, 0.11f, 0.15f, 0.8f))) Equipar(i);
            x += 164;
        }

        if (tactil && menu < 0)
        {
            Fondo(new Rect(w - 190, 530, 150, 100), new Color(1, 1, 1, 0.25f));
            Texto(new Rect(w - 190, 530, 150, 100), "PICAR", 30, Color.white);
        }
        if (Time.time < avisoHasta) Texto(new Rect(w / 2 - 350, 112, 700, 40), aviso, 24, Color.white);

        if (menu >= 0) Menu(w, verde, oscuro);

        if (gano)
        {
            Fondo(new Rect(w / 2 - 300, 220, 600, 260), new Color(0.1f, 0.08f, 0.02f, 0.93f));
            Texto(new Rect(w / 2 - 290, 240, 580, 60), "¡ROMPISTE EL CORAZÓN DE ORO!", 32, Modelos.Oro);
            Texto(new Rect(w / 2 - 290, 320, 580, 40), "Ganaste $25000. La cantera es tuya.", 22, Color.white);
            if (Boton(new Rect(w / 2 - 120, 390, 240, 60), "Seguir jugando", verde)) gano = false;
        }
    }

    void Menu(float w, Color verde, Color oscuro)
    {
        float x = w / 2 - 370;
        Fondo(new Rect(x, 150, 740, 480), new Color(0.07f, 0.08f, 0.12f, 0.93f));
        Fondo(new Rect(x, 150, 740, 58), CColor[menu]);
        Texto(new Rect(x, 150, 740, 58), CNombre[menu], 32, Color.white);
        if (Boton(new Rect(x + 680, 154, 56, 50), "X", new Color(0.8f, 0.2f, 0.2f))) AbrirMenu(-1);
        float y = 222;

        if (menu == 0)
        {
            Texto(new Rect(x, y - 6, 740, 30), "Mejora las herramientas que ya tienes", 18, Color.gray);
            y += 30;
            for (int h = 0; h < 5; h++, y += 60)
            {
                Fondo(new Rect(x + 16, y, 708, 54), oscuro);
                Texto(new Rect(x + 30, y, 260, 54), tengo[h] ? HNombre[h] : HNombre[h] + " (sin comprar)", 20, tengo[h] ? Color.white : Color.gray, TextAnchor.MiddleLeft);
                if (!tengo[h]) continue;
                if (Boton(new Rect(x + 296, y + 4, 208, 46), filo[h] >= 15 ? "Fuerza MÁX" : "Fuerza " + filo[h] + "  $" + CostoFilo(h), verde, filo[h] < 15 && plata >= CostoFilo(h))) Mejorar(h, true);
                if (Boton(new Rect(x + 510, y + 4, 208, 46), ritmo[h] >= 8 ? "Rapidez MÁX" : "Rapidez " + ritmo[h] + "  $" + CostoRitmo(h), verde, ritmo[h] < 8 && plata >= CostoRitmo(h))) Mejorar(h, false);
            }
            Fondo(new Rect(x + 16, y + 4, 708, 64), new Color(0.35f, 0.24f, 0.08f, 0.9f));
            bool max = mineral >= MPrecio.Length;
            Texto(new Rect(x + 30, y + 4, 450, 64), max ? "Mineral: ya aparecen todos" : "Mineral nuevo: " + VNombre[mineral + 1] + "\nVale $" + VValor[mineral + 1] + " cada uno", 20, Modelos.Oro, TextAnchor.MiddleLeft);
            if (!max)
            {
                string falta = Falta();
                if (Boton(new Rect(x + 450, y + 10, 268, 52), falta != null ? "Pide " + falta : "Desbloquear $" + MPrecio[mineral], verde, falta == null && plata >= MPrecio[mineral])) MejorarMineral();
            }
        }
        else if (menu == 1)
        {
            for (int i = 0; i < 4; i++, y += 98)
            {
                Fondo(new Rect(x + 16, y, 708, 88), oscuro);
                Texto(new Rect(x + 34, y, 440, 88), ENombre[i] + "\nNivel " + extra[i] + " de " + EMax[i], 21, Color.white, TextAnchor.MiddleLeft);
                bool max = extra[i] >= EMax[i];
                if (Boton(new Rect(x + 500, y + 16, 208, 56), max ? "MÁXIMO" : "Comprar $" + CostoExtra(i), verde, !max && plata >= CostoExtra(i))) ComprarExtra(i);
            }
        }
        else
        {
            for (int h = 0; h < 5; h++, y += 80)
            {
                Fondo(new Rect(x + 16, y, 708, 72), oscuro);
                Texto(new Rect(x + 34, y + 4, 450, 36), HNombre[h], 22, Color.white, TextAnchor.MiddleLeft);
                Texto(new Rect(x + 34, y + 38, 460, 28), HInfo[h], 17, Color.gray, TextAnchor.MiddleLeft);
                string s = !tengo[h] ? "Comprar $" + HPrecio[h] : h == equipada ? "Equipada" : "Equipar";
                if (Boton(new Rect(x + 500, y + 10, 208, 52), s, tengo[h] ? CColor[2] : verde, tengo[h] ? h != equipada : plata >= HPrecio[h])) ComprarHerramienta(h);
            }
        }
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
        PlayerPrefs.SetString("v2", string.Join(";", new[] { plata.ToString(CultureInfo.InvariantCulture), ganado.ToString(CultureInfo.InvariantCulture),
            equipada.ToString(), mision.ToString(), rotas.ToString(), ventas.ToString(), Mathf.CeilToInt(corazon).ToString(),
            Lista(System.Array.ConvertAll(tengo, b => b ? 1 : 0)), Lista(filo), Lista(ritmo), Lista(extra), mineral.ToString() }));
        PlayerPrefs.Save();
    }

    static string Lista(int[] a) { return string.Join(",", System.Array.ConvertAll(a, v => v.ToString())); }
    static void Leer(string s, int[] a) { string[] p = s.Split(','); for (int i = 0; i < a.Length && i < p.Length; i++) int.TryParse(p[i], out a[i]); }

    void Cargar()
    {
        string[] p = PlayerPrefs.GetString("v2", "").Split(';');
        if (p.Length < 11) return;
        double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out plata);
        double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ganado);
        int.TryParse(p[2], out equipada); int.TryParse(p[3], out mision); int.TryParse(p[4], out rotas); int.TryParse(p[5], out ventas);
        float.TryParse(p[6], out corazon);
        int[] t = new int[5];
        Leer(p[7], t);
        for (int i = 0; i < 5; i++) tengo[i] = i == 0 || t[i] == 1;
        Leer(p[8], filo); Leer(p[9], ritmo); Leer(p[10], extra);
        if (p.Length > 11) int.TryParse(p[11], out mineral);
        mineral = Mathf.Clamp(mineral, 0, MPrecio.Length);
    }

    void OnApplicationPause(bool pausa) { if (pausa && cam != null) Guardar(); }
    void OnApplicationQuit() { Guardar(); }

    // ---------- Prueba automatica con capturas ----------
    IEnumerator Foto(string carpeta, string nombre)
    {
        yield return new WaitForSeconds(0.7f);
        ScreenCapture.CaptureScreenshot(carpeta + "/" + nombre + ".png");
        yield return new WaitForSeconds(0.7f);
    }

    void Mirar(Vector3 donde, float giro, float inclinacion) { pos = donde; yaw = giro; pitch = inclinacion; }

    IEnumerator Prueba(string carpeta)
    {
        yield return new WaitForSeconds(3);
        yield return Foto(carpeta, "1-tienda-de-frente");
        Mirar(new Vector3(0, 0, -5), 0, 8);
        yield return Foto(carpeta, "2-cantera");
        Roca r = rocas[4];
        Mirar(r.t.position + new Vector3(0, 0, -2.3f), 0, 24);
        yield return new WaitForSeconds(0.3f);
        for (int i = 0; i < 12 && r.viva; i++) { Golpear(); yield return new WaitForSeconds(0.6f); }
        Debug.Log("PRUEBA mochila: " + enMochila + " rotas: " + rotas);
        yield return Foto(carpeta, "3-picando");
        enMochila = 7;
        yield return Foto(carpeta, "3b-bolsa-media");
        enMochila = Capacidad;
        yield return Foto(carpeta, "3c-bolsa-llena");
        enMochila = 3;
        Mirar(PVenta, 90, 10);
        yield return new WaitForSeconds(0.5f);
        Debug.Log("PRUEBA plata tras vender: " + plata);
        plata += 20000;
        for (int i = 0; i < 3; i++)
        {
            Mirar(new Vector3(0, 0, -5), 180, 8);
            yield return new WaitForSeconds(0.3f);
            Mirar(Cuadros[i], 180, 8);
            yield return new WaitForSeconds(0.3f);
            if (i == 0) { Mejorar(0, true); MejorarMineral(); }
            if (i == 1) { ComprarExtra(0); ComprarExtra(3); ComprarExtra(3); }
            if (i == 2) { ComprarHerramienta(1); ComprarHerramienta(2); ComprarHerramienta(3); ComprarHerramienta(4); }
            Debug.Log("PRUEBA menu abierto: " + menu);
            yield return Foto(carpeta, "4-menu-" + CNombre[i]);
        }
        for (int i = 0; i < 4; i++) MejorarMineral();
        Debug.Log("PRUEBA mineral: " + mineral);
        Mirar(new Vector3(0, 0, -5), 180, 8);
        yield return new WaitForSeconds(0.3f);
        Mirar(Cuadros[0], 180, 8);
        yield return Foto(carpeta, "4b-menu-minerales");
        Mirar(new Vector3(0, 0, -5), 0, 14);
        yield return Foto(carpeta, "4c-todos-los-minerales");
        Mirar(new Vector3(-9, 0, -3), -100, 8);
        yield return Foto(carpeta, "5-ayudantes");
        for (int i = 1; i < 5; i++)
        {
            Equipar(i);
            Mirar(new Vector3(0, 0, 9), 0, 6);
            yield return Foto(carpeta, "6-herramienta-" + i);
        }
        Mirar(PCorazon + new Vector3(0, 0, -4.5f), 0, -8);
        yield return new WaitForSeconds(0.3f);
        for (int i = 0; i < 400 && corazon > 0; i++) { corazon = Mathf.Min(corazon, 60); Golpear(); yield return new WaitForSeconds(0.4f); }
        Debug.Log("PRUEBA corazon: " + corazon + " mision: " + mision);
        yield return Foto(carpeta, "7-victoria");
        gano = false; tactil = true;
        Mirar(new Vector3(0, 0, -3), 180, 8);
        yield return Foto(carpeta, "8-celular");
        Application.Quit();
    }
}
