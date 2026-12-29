using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Gelatina S.A.: golpea, recoge, tritura, vende, amplia la fabrica y paga la deuda.
// El anfitrion (o el jugador solo) simula el mundo; los invitados mandan acciones (Multi.cs).
public partial class Juego : MonoBehaviour
{
    class Bicho { public bool gigante; public int id, tipo; public Transform t, cuerpo; public bool oro, fusion, busca; public Bicho pareja; public int animo; public float yaw, tMuerde; public double hp, max; public Vector3 meta, desde; public float salto, dolor, tMeta; }
    class Cosa { public int puesto; public int id, tipo; public Transform t; public bool cubo, oro, reservada, volando; public double valor; public Vector3 destino; public int dueno = -1; }
    class Jugador
    {
        public int id, herramienta; public string nombre = ""; public Vector3 pos = new Vector3(0, 0, 1.8f), meta; public float giro;
        public readonly List<Cosa> carga = new List<Cosa>(); public readonly int[] cuenta = new int[NumTipos * 2]; public float tIman; public string uid = ""; public int atuendo; public bool listo, enPausa;
        public float tGolpe, tAgarre, tAspira, tApuesta; public bool usando; public Transform avatar; public Red.Conexion con;
        public double dinero; public float vida = 100, tDano;
        // Las mejoras propias de cada invitado (las del jugador local viven en la lista de mejoras)
        public readonly Dictionary<string, int> niveles = new Dictionary<string, int>();
        public int Nivel(string id) => niveles.TryGetValue(id, out var n) ? n : 0;
        public Vector3 desde; public float tMeta, andar, paso, anim, tChispa; public LineRenderer[] arcos;
    }
    class Volando { public Transform t; public Transform destino; public Vector3 desde, hasta; public float k; public Action fin; public bool deMano; }
    class Robot { public Transform t; public Cosa meta; public Bicho presa; public float golpe, tMeta; public Vector3 desde, destino; public readonly List<Cosa> carga = new List<Cosa>(); }
    class Cartel { public Vector3 p; public string s; public float t; public Color c; }
    class Trozo { public Transform t; public Vector3 v; public float vida; }
    class Trit
    {
        public Vector3 pos, salida; public int sala; public string mejora; public Transform raiz, bandejaT, rodillo1, rodillo2, cinta;
        public readonly Queue<Cosa> cola = new Queue<Cosa>(); public readonly List<Cosa> bandeja = new List<Cosa>(); public readonly List<Cosa> enCinta = new List<Cosa>();
        public readonly List<Transform> rayas = new List<Transform>(); public float t, tCinta; public int enCola; public Vector3 finCinta;
    }
    class Hueco { public Vector3 pos; public string mejora; public Transform raiz; }

    // Las franjas de los lados son para maquinas: ahi no salen gelatinas
    const float Franja = 6;
    static readonly float[] Anchos = { 30, 33, 36, 39, 42, 45, 48, 51, 54, 57, 60, 60, 60, 60, 60, 60 };
    static readonly float[] Fondos = { 19, 28, 36, 44, 47, 50, 53, 56, 58, 60, 86, 89, 92, 95, 98, 100 };

    static readonly Vector3 PosTienda = new Vector3(-3.6f, 0, 0.85f);
    static readonly Vector3 PosChancho = new Vector3(5.3f, 0, 1.9f);

    readonly Trit[] trits = {
        new Trit { pos = new Vector3(-5, 0, 7), salida = new Vector3(-2.6f, 0, 7), sala = 0 },
        new Trit { pos = new Vector3(-10, 0, 23.5f), salida = new Vector3(-7.6f, 0, 23.5f), sala = 1, mejora = "trit2" },
        new Trit { pos = new Vector3(14, 0, 39.5f), salida = new Vector3(11.6f, 0, 39.5f), sala = 3, mejora = "trit3" } };
    readonly Hueco[] huecos = {
        new Hueco { pos = new Vector3(5.2f, 0, 7) },
        new Hueco { pos = new Vector3(9, 0, 23.5f), mejora = "hueco2" } };

    // Estado guardado
    double totalGanado;
    double dinero { get => yo.dinero; set => yo.dinero = value; }
    float tiempoJugado;
    bool ganado, jugando;

    readonly Jugador yo = new Jugador();
    readonly Dictionary<int, Jugador> otros = new Dictionary<int, Jugador>();
    Camera cam;
    Transform[] armas = new Transform[6];
    Transform mano;
    LineRenderer[] rayos = new LineRenderer[6];
    float giroX = 12, paso;
    readonly List<Bicho> bichos = new List<Bicho>();
    readonly List<Cosa> suelo = new List<Cosa>();
    readonly List<Volando> vuelos = new List<Volando>();
    readonly List<Robot> robots = new List<Robot>();
    readonly List<Robot> cazadores = new List<Robot>();
    readonly List<Cartel> carteles = new List<Cartel>();
    readonly List<Trozo> trozos = new List<Trozo>();
    float animGolpe, tGuardar, temblor, tAire, tZap;
    int siguienteId = 1;

    // De quien son las mejoras propias que se estan usando (null: las mias)
    Jugador actual;
    int N(string id)
    {
        var u = porId[id];
        return u.personal && actual != null && actual != yo ? actual.Nivel(id) : u.nivel;
    }
    bool Tiene(string id) => N(id) > 0;
    int nivelSala => N("sala");
    float Ancho => Anchos[nivelSala];
    float Largo => Fondos[nivelSala];
    int Jugadores => esInvitado ? Math.Max(1, otros.Count + 1) : 1 + otros.Count;
    double Dano => (1 + N("fuerza")) * Math.Pow(1.25, N("fuerza"));
    float Intervalo => 0.5f * Mathf.Pow(0.93f, N("golpe"));
    float Alcance => 2.6f + 0.15f * N("tamano");
    float Velocidad => (5.2f + 0.5f * N("correr")) * (Tiene("botas") ? 1.2f : 1);
    int Capacidad => 10 + 4 * N("mochila") + Edificios(1);
    float Brazos => 2.6f + 0.45f * N("brazos");
    float CadaAgarre => 0.42f * Mathf.Pow(0.85f, N("manos"));
    int Multi => 1 + N("multi");
    float AspAlcance => 4.5f + 0.9f * N("aspalcance");
    float AspAngulo => 18 + 4 * N("aspboca");
    float AspCada => 0.25f * Mathf.Pow(0.82f, N("aspfuerza"));
    double RayoDps => 40 * Math.Pow(1.38, N("rayofuerza"));
    float RayoAlcance => 7 + 0.8f * N("rayoalcance");
    int RayoCadena => 1 + N("rayocadena");
    float TiempoTrit => 0.5f * Mathf.Pow(0.82f, N("trit")) * Mathf.Pow(0.97f, Edificios(3));
    double MultValor => (1 + 0.15 * N("valor")) * (1 + 0.02 * Edificios(2) + 0.06 * Edificios(4));
    float ProbDoble => 0.06f * N("doble");
    float Reaparicion => 1.0f * Mathf.Pow(0.88f, N("cria"));
    float ProbOro => 0.015f + 0.008f * N("oro") + (Tiene("trebol") ? 0.06f : 0);

    bool Activa(Trit t) => nivelSala >= t.sala && (t.mejora == null || Tiene(t.mejora));
    bool Activo(Hueco h) => h.mejora == null || Tiene(h.mejora);

    void Start()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Application.targetFrameRate = 60;
        Application.runInBackground = true;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        CargarMejoras();
        yo.nombre = PlayerPrefs.GetString("nombre", "Jugador" + UnityEngine.Random.Range(100, 1000));
        PrepararPrueba();
        CrearEstilo();
        yo.atuendo = PlayerPrefs.GetInt("atuendo", Atuendo(UnityEngine.Random.Range(0, 6), 0, 0));
        // La ropa queda guardada desde la primera vez, sea jugando solo o con amigos
        if (!prueba) { PlayerPrefs.SetInt("atuendo", yo.atuendo); PlayerPrefs.Save(); }
        finales = PlayerPrefs.GetInt("v4_finales", 0);
        // La camara primero, para que la pantalla de carga tenga donde dibujarse
        cam = new GameObject("Camara").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        StartCoroutine(Arrancar());
    }

    void CrearMundo()
    {
        var esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mallaBola = esfera.GetComponent<MeshFilter>().sharedMesh;
        Destroy(esfera);

        cam.fieldOfView = 68;
        cam.nearClipPlane = 0.05f;
        var luz = new GameObject("Sol").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 0.55f;
        luz.color = Hex(0xfff1dc);
        luz.shadows = LightShadows.Soft;
        luz.shadowStrength = 0.55f;
        luz.transform.rotation = Quaternion.Euler(58, -32, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.56f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.46f, 0.43f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.24f);

        ModeloTienda();
        ModeloChancho();
        ActualizarFabrica(true);

        mano = Grupo("Manos", Vector3.zero, cam.transform);
        for (int i = 0; i < armas.Length; i++) armas[i] = ModeloArma(i, mano);
        foreach (var a in armas)
            foreach (var r in a.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
        for (int i = 0; i < rayos.Length; i++) rayos[i] = NuevoArco();
        Camara(0);
    }

    // Crea o muestra la sala y las maquinas segun lo comprado
    int salaHecha = -1;
    string fabricaHecha = "";
    void ActualizarFabrica(bool forzar = false)
    {
        string firma = nivelSala + "," + N("trit2") + N("trit3") + N("hueco2") + N("cinta") + N("pulidora");
        if (!forzar && firma == fabricaHecha) return;
        fabricaHecha = firma;
        if (salaHecha != nivelSala) { salaHecha = nivelSala; ConstruirSala(); Acomodar(); }
        foreach (var h in huecos)
        {
            if (h.raiz == null) h.raiz = ModeloAgujero(h.pos);
            h.raiz.gameObject.SetActive(Activo(h));
        }
        foreach (var t in trits)
        {
            if (t.raiz == null) ModeloTrituradora(t);
            t.raiz.gameObject.SetActive(Activa(t));
            t.bandejaT.gameObject.SetActive(Activa(t));
            if (t.cinta != null) Destroy(t.cinta.gameObject);
            t.cinta = null;
            t.rayas.Clear();
            if (!Activa(t) || !Tiene("cinta")) continue;
            // La de delante va al agujero; las de los lados venden en su propia caja, sin cruzar la zona
            ModeloCinta(t, t.sala == 0 ? huecos[0].pos : t.salida + new Vector3(0, 0, 4.6f));
            if (t.sala > 0) CajaVenta(t);
        }
        MostrarPulidora(Tiene("pulidora"));
    }

    // Las maquinas de los lados se pegan a la pared, que se aleja al ampliar
    void Acomodar()
    {
        float x = Ancho / 2;
        Mover(trits[1], new Vector3(-x + 1.9f, 0, 23.5f), 1);
        Mover(trits[2], new Vector3(x - 1.9f, 0, 39.5f), -1);
        huecos[1].pos = new Vector3(x - 3, 0, 23.5f);
        if (huecos[1].raiz != null) huecos[1].raiz.position = huecos[1].pos;
    }

    void Mover(Trit t, Vector3 pos, int haciaDentro)
    {
        var salida = pos + new Vector3(2.4f * haciaDentro, 0, 0);
        var delta = salida - t.salida;
        t.pos = pos;
        t.salida = salida;
        if (t.raiz != null) t.raiz.position = pos;
        if (t.bandejaT != null) t.bandejaT.position = salida;
        foreach (var c in t.bandeja) { CancelarVuelo(c.t); c.t.position += delta; }
    }

    // ---------- Bucle ----------
    void Update()
    {
        if (!listo) return;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0) return;
        AvanzarCortina();
        if (muerto) return;
        Recibir();
        if (muerto) return;
        LeerControles(dt);
        if (jugando)
        {
            Mover(dt);
            // Jugando solo, la pausa detiene la ronda
            if (!esInvitado) ContarPausas();
            if (!esInvitado && fase == Jugando_ && !Pausado)
            {
                tiempoJugado += dt;
                resta -= dt;
                Aparecer(dt);
                UsarHerramientas(dt);
                Fabrica(dt);
                Robots(dt);
                VigilarHorda();
                Salud(dt);
                Guantes(dt);
                if (resta <= 0) TerminarRonda();
            }
            RevisarListos();
            Enviar();
        }
        // En pausa todo se queda quieto, incluidas las gelatinas
        bool quieto = jugando && Pausado;
        if (quieto) { imanListo += dt; foreach (var m in imanes) m.fin += dt; }
        AnimarCiudad();
        AnimarCasino();
        if (!quieto) AnimarImanes(dt);
        Suavizar(dt);
        foreach (var r in robots) Nivelar(r.t);
        foreach (var r in cazadores) Nivelar(r.t);
        AnimarVestuario();
        AnimarEscaparate();
        if (!quieto) AnimarBichos(dt);
        AnimarPuertas(dt);
        AnimarConsola();
        AnimarMano(dt);
        if (!quieto) AnimarFabrica(dt);
        AnimarJugadores(dt);
        if (!quieto) { Vuelos(dt); Efectos(dt); }
        Camara(dt);
    }

    bool Transitable(Vector3 p)
    {
        if (enCiudad) return TransitableCiudad(p);
        if (enCasino) return TransitableCasino(p);
        if (enPatio) return TransitablePatio(p);
        if (Mathf.Abs(p.x) > Ancho / 2 - 0.55f || p.z < 0.55f || p.z > Largo - 0.55f) return false;
        foreach (var t in trits) if (Activa(t) && Mathf.Abs(p.x - t.pos.x) < 1.75f && Mathf.Abs(p.z - t.pos.z) < 1.35f) return false;
        foreach (var h in huecos) if (Activo(h) && Plano(p, h.pos) < 1.8f) return false;
        if (Mathf.Abs(p.x - PosTienda.x) < 1.6f && Mathf.Abs(p.z - PosTienda.z) < 0.85f) return false;
        if (Plano(p, PosChancho) < 1.3f) return false;
        if (NumRobots + NumCazadores > 0 && Mathf.Abs(p.x - PosConsola.x) < 1.2f && p.z < 1.5f) return false;
        // Casilleros y banca de los vestuarios
        if (p.x > Ancho / 2 - 1.85f && p.z > 1.8f && p.z < 7.2f) return false;
        return true;
    }
    static float Plano(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    static float Angulo(Jugador j, Vector3 p)
    {
        var d = p - j.pos; d.y = 0;
        return d.magnitude < 0.6f ? 0 : Vector3.Angle(Quaternion.Euler(0, j.giro, 0) * Vector3.forward, d);
    }

    void Mover(float dt)
    {
        var d = Quaternion.Euler(0, yo.giro, 0) * new Vector3(direccion.x, 0, direccion.y);
        if (d.sqrMagnitude > 1) d.Normalize();
        var avance = d * Velocidad * dt;
        if (Transitable(yo.pos + new Vector3(avance.x, 0, 0))) yo.pos.x += avance.x;
        if (Transitable(yo.pos + new Vector3(0, 0, avance.z))) yo.pos.z += avance.z;
        if (d.sqrMagnitude > 0.01f) paso += dt * Velocidad * 1.7f;
        if (!enCiudad && !enCasino && !enPatio) yo.pos.y = Altura(yo.pos.z);
    }

    void Camara(float dt)
    {
        mano.gameObject.SetActive(jugando && !enCiudad && !enCasino && !enPatio && fase == Jugando_);
        if (!jugando)
        {
            // En el menu la camara mira el escaparate, que queda a la derecha
            float a = Time.unscaledTime * 0.25f;
            cam.transform.position = new Vector3(-0.3f + Mathf.Sin(a) * 0.35f, 2.05f + Mathf.Sin(a * 0.7f) * 0.1f, 7.4f);
            cam.transform.LookAt(new Vector3(-1.25f, 0.85f, 11.6f));
            return;
        }
        temblor = Mathf.Max(0, temblor - dt * 0.8f);
        cam.transform.position = yo.pos + new Vector3(0, 1.7f + Mathf.Sin(paso) * 0.035f, 0);
        cam.transform.rotation = Quaternion.Euler(giroX + UnityEngine.Random.Range(-temblor, temblor) * 3, yo.giro + UnityEngine.Random.Range(-temblor, temblor) * 3, 0);
        if (panel == Panel.Cartas && enCasino)
        {
            cam.transform.position = PosAsiento(miAsiento) + new Vector3(0.35f, 2.3f, 0);
            float z = Mathf.Lerp(PosAsiento(miAsiento).z, PosMesaCartas.z, 0.25f);
            cam.transform.LookAt(new Vector3(PosMesaCartas.x + 0.05f, 1f, z));
        }
        if (panel == Panel.Vestuario)
        {
            mano.gameObject.SetActive(false);
            cam.transform.position = PosVestuario + new Vector3(-3.4f, 1.7f, 1.1f);
            cam.transform.LookAt(PosVestuario + new Vector3(0, 1.05f, 1.1f));
        }
    }

    // ---------- Gelatinas ----------
    Bicho CrearBicho(int z, bool oro, Vector3 pos, int id, bool gigante = false)
    {
        var b = new Bicho { id = id, tipo = z, oro = oro, gigante = gigante };
        pos = EnSuelo(pos);
        b.max = b.hp = VidaBicho[z] * (oro ? 2 : 1) * (gigante ? 6 : 1) * DurezaRonda;
        b.animo = 0;
        b.t = Grupo("Bicho", pos);
        b.t.localScale = Vector3.one * (0.95f + z * 0.045f) * (gigante ? 1.6f : 1);
        b.meta = pos;
        b.salto = UnityEngine.Random.value * 6;
        b.cuerpo = ModeloBicho(z, oro, b.t);
        bichos.Add(b);
        return b;
    }

    // ---------- Golpes y herramientas (anfitrion) ----------
    Bicho Apuntado(Jugador j, float alcance, float angulo)
    {
        Bicho mejor = null;
        float puntos = float.MaxValue;
        foreach (var b in bichos)
        {
            float d = Plano(b.t.position, j.pos);
            if (d > alcance) continue;
            float a = Angulo(j, b.t.position);
            if (a > angulo) continue;
            float p = d + a * 0.04f;
            if (p < puntos) { puntos = p; mejor = b; }
        }
        return mejor;
    }

    void Danar(Bicho b, double cuanto)
    {
        b.hp -= cuanto;
        b.dolor = 1;
        if (b.hp > 0 || !bichos.Remove(b)) return;
        var c = new Cosa { id = siguienteId++, tipo = b.tipo, oro = b.oro, valor = ValorBicho[b.tipo] * (b.oro ? 10 : 1) * (b.gigante ? 6 : 1) * (b.fusion ? 3 : 1) };
        c.t = ModeloGelatina(ColorDe(b.tipo, b.oro), b.t.position);
        c.t.rotation = b.t.rotation;
        suelo.Add(c);
        if (b.oro) carteles.Add(new Cartel { p = b.t.position + Vector3.up, s = "¡DORADA!", c = Color.yellow, t = 1.2f });
        Salpicar(b);
    }

    Color ColorDe(int tipo, bool oro) => oro ? Hex(0xffc425) : ColorBicho[tipo];

    void Salpicar(Bicho b)
    {
        for (int k = 0; k < 9; k++)
            trozos.Add(new Trozo { t = Bola(Gel(ColorDe(b.tipo, b.oro)), b.t.position + Vector3.up * 0.5f, Vector3.one * UnityEngine.Random.Range(0.08f, 0.2f), null), v = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(2f, 6f), UnityEngine.Random.Range(-3f, 3f)), vida = 0.7f });
        Destroy(b.t.gameObject);
        Sonar(sPlof, 0.6f, UnityEngine.Random.Range(0.9f, 1.2f));
    }

    // Aspiradora y rayo actuan mientras el jugador mantiene pulsado
    void UsarHerramientas(float dt)
    {
        Usar(yo, dt);
        foreach (var j in otros.Values) { actual = j; Usar(j, dt); }
        actual = null;
    }

    void Usar(Jugador j, float dt)
    {
        if (!j.usando) return;
        if (j.herramienta == 1 && Tiene("asp"))
        {
            if (Time.time < j.tAspira || j.carga.Count >= Capacidad) return;
            // Las mejoras de las manos tambien sirven: mas rapido, de mas lejos y de a varias
            float alcance = AspAlcance + 0.45f * N("brazos");
            for (int n = 0; n < Multi && j.carga.Count < Capacidad; n++)
            {
                var c = Delante(j, suelo, alcance);
                foreach (var t in trits) if (c == null && Activa(t)) c = Delante(j, t.bandeja, alcance);
                if (c == null) return;
                j.tAspira = Time.time + AspCada * CadaAgarre / 0.42f;
                AMochila(j, c);
            }
        }
        else if (j.herramienta == 2 && Tiene("rayo"))
            foreach (var b in Cadena(j)) Danar(b, RayoDps * dt);
    }

    Cosa Delante(Jugador j, List<Cosa> lista, float alcance)
    {
        Cosa mejor = null;
        foreach (var c in lista)
            if ((mejor == null || c.t.position.y > mejor.t.position.y) && Plano(c.t.position, j.pos) < alcance && Angulo(j, c.t.position) < AspAngulo) mejor = c;
        return mejor;
    }

    List<Bicho> Cadena(Jugador j)
    {
        var lista = new List<Bicho>();
        var b = Apuntado(j, RayoAlcance, 16);
        while (b != null && lista.Count < Math.Min(RayoCadena, rayos.Length))
        {
            lista.Add(b);
            Bicho siguiente = null; float mejor = 3.5f;
            foreach (var o in bichos)
            {
                float d = Plano(o.t.position, b.t.position);
                if (d < mejor && !lista.Contains(o)) { mejor = d; siguiente = o; }
            }
            b = siguiente;
        }
        return lista;
    }

    // ---------- Recoger, tirar y pagar (con E) ----------
    static int Clase(Cosa c) => c.tipo * 2 + (c.cubo ? 1 : 0);

    Cosa BuscarCosa(int id)
    {
        foreach (var c in suelo) if (c.id == id) return c;
        foreach (var t in trits) foreach (var c in t.bandeja) if (c.id == id) return c;
        return null;
    }

    bool SacarDelMundo(Cosa c)
    {
        if (suelo.Remove(c)) return true;
        foreach (var t in trits) if (t.bandeja.Remove(c)) return true;
        return false;
    }

    void AMochila(Jugador j, Cosa c)
    {
        if (!SacarDelMundo(c)) return;
        j.carga.Add(c);
        Evento("a " + j.id + " " + c.tipo + " " + (c.cubo ? 1 : 0) + " " + (c.oro ? 1 : 0) + " " + F(c.t.position.x) + " " + F(c.t.position.y) + " " + F(c.t.position.z));
        CancelarVuelo(c.t);
        var destino = j == yo ? cam.transform : j.avatar;
        vuelos.Add(new Volando { t = c.t, desde = c.t.position, destino = destino, fin = () => { c.t.localScale = Vector3.one; c.t.gameObject.SetActive(false); } });
        if (j == yo) Sonar(sPop, 0.45f, 0.9f + yo.carga.Count * 0.012f);
    }

    void Agarrar(Jugador j, int id)
    {
        if (fase != Jugando_ || Time.time < j.tAgarre - CadaAgarre * 0.8f) return;
        var primero = BuscarCosa(id);
        if (primero == null || Plano(primero.t.position, j.pos) > Brazos + 1) return;
        j.tAgarre = Mathf.Max(j.tAgarre, Time.time) + CadaAgarre * 0.9f;
        var centro = primero.t.position;
        var clase = Clase(primero);
        for (int n = 0; n < Multi && j.carga.Count < Capacidad; n++)
        {
            var c = n == 0 ? primero : null;
            if (c == null)
            {
                // Las demas salen de arriba hacia abajo
                foreach (var o in suelo) if (Clase(o) == clase && Plano(o.t.position, centro) < 2 && (c == null || o.t.position.y > c.t.position.y)) c = o;
                foreach (var t in trits) foreach (var o in t.bandeja) if (Clase(o) == clase && Plano(o.t.position, centro) < 2 && (c == null || o.t.position.y > c.t.position.y)) c = o;
            }
            if (c == null) break;
            AMochila(j, c);
        }
    }

    // destino: 0-2 trituradoras, 10-11 agujeros
    void Depositar(Jugador j, int destino)
    {
        if (fase != Jugando_ || !Turno(ref j.tAgarre, CadaAgarre)) return;
        bool hueco = destino >= 10;
        if (hueco ? destino - 10 >= huecos.Length || !Activo(huecos[destino - 10]) : destino < 0 || destino >= trits.Length || !Activa(trits[destino])) return;
        var pos = hueco ? huecos[destino - 10].pos : trits[destino].pos;
        if (Plano(j.pos, pos) > 4.6f) return;
        int hechos = 0;
        for (int i = j.carga.Count - 1; i >= 0 && hechos < Multi; i--)
        {
            var c = j.carga[i];
            if (c.cubo != hueco) continue;
            j.carga.RemoveAt(i);
            hechos++;
            CancelarVuelo(c.t);
            c.t.gameObject.SetActive(true);
            c.t.position = j.pos + Vector3.up * 0.8f + Quaternion.Euler(0, j.giro, 0) * Vector3.forward * 0.9f;
            var fin = hueco ? pos : pos + Vector3.up * 1.7f;
            Evento("d " + j.id + " " + c.tipo + " " + (c.cubo ? 1 : 0) + " " + (c.oro ? 1 : 0) + " " + F(fin.x) + " " + F(fin.y) + " " + F(fin.z));
            if (hueco) Vender(c, pos, j);
            else { c.dueno = j.id; ATrituradora(c, trits[destino]); }
            vuelos[vuelos.Count - 1].deMano = true;
        }
    }

    void ATrituradora(Cosa c, Trit t)
    {
        t.cola.Enqueue(c);
        Lanzar(c.t, t.pos + Vector3.up * 1.7f, () => c.t.gameObject.SetActive(false));
    }

    Jugador PorId(int id)
    {
        if (id == yo.id) return yo;
        return otros.TryGetValue(id, out var j) ? j : null;
    }

    // La venta cuenta para la cuota de todos, pero la plata es de quien la hizo
    void Vender(Cosa c, Vector3 hueco, Jugador vendedor = null)
    {
        double v = Math.Max(1, Math.Round(c.valor * MultValor * (Tiene("pocion") ? 1.5 : 1)));
        // Lo que entra es para todos por igual: cada uno recibe el monto completo
        double neto = CobrarJuanito(v);
        yo.dinero += neto;
        foreach (var o in otros.Values) o.dinero += neto;
        totalGanado += v;
        vendido += v;
        Evento("v " + F(hueco.x) + " " + F(hueco.z) + " " + v.ToString("R"));
        carteles.Add(new Cartel { p = hueco + new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), 0.9f, 0), s = "+$" + Num(v), c = new Color(0.4f, 1f, 0.4f), t = 1 });
        var t = c.t;
        Lanzar(t, hueco, () => Destroy(t.gameObject));
        Sonar(sMoneda, 0.4f, UnityEngine.Random.Range(0.95f, 1.1f));
    }

    void CancelarVuelo(Transform t) => vuelos.RemoveAll(v => v.t == t);
    void Lanzar(Transform t, Vector3 hasta, Action fin) => vuelos.Add(new Volando { t = t, desde = t.position, hasta = hasta, fin = fin });

    void Vuelos(float dt)
    {
        for (int i = vuelos.Count - 1; i >= 0; i--)
        {
            var v = vuelos[i];
            if (v.t == null) { vuelos.RemoveAt(i); continue; }
            v.k += dt * (v.destino != null ? 4.5f : 2.4f);
            var hasta = v.destino != null ? v.destino.position + Vector3.down * 0.8f : v.hasta;
            var p = Vector3.Lerp(v.desde, hasta, v.k);
            p.y += Mathf.Sin(Mathf.Clamp01(v.k) * Mathf.PI) * (v.destino != null ? 0.3f : 1.4f);
            v.t.position = p;
            v.t.Rotate(400 * dt, 250 * dt, 0);
            // Cerca de la camara se ve pequeno para no tapar la vista
            v.t.localScale = Vector3.one * (v.destino != null ? Mathf.Lerp(1, 0.1f, v.k) : v.deMano ? Mathf.Clamp(0.25f + v.k * 1.5f, 0.25f, 1) : 1);
            if (v.k >= 1) { vuelos.RemoveAt(i); v.fin(); }
        }
    }

    // ---------- Fabrica (anfitrion) ----------
    void Fabrica(float dt)
    {
        foreach (var t in trits)
        {
            if (!Activa(t)) continue;
            if (t.cola.Count > 0)
            {
                t.t += dt;
                while (t.t >= TiempoTrit && t.cola.Count > 0)
                {
                    t.t -= TiempoTrit;
                    var g = t.cola.Dequeue();
                    int n = UnityEngine.Random.value < ProbDoble ? 2 : 1;
                    for (int k = 0; k < n; k++) SacarCubo(t, g);
                    CancelarVuelo(g.t);
                    Destroy(g.t.gameObject);
                    Sonar(sTrit, 0.2f, UnityEngine.Random.Range(0.9f, 1.1f));
                }
            }
            else t.t = 0;
            t.enCola = t.cola.Count;

            if (t.cinta == null) continue;
            float vel = 1.5f + N("cintavel") * 0.5f;
            t.tCinta += dt;
            if (t.tCinta >= 0.6f * Mathf.Pow(0.75f, N("cintavel")) && t.bandeja.Count > 0)
            {
                t.tCinta = 0;
                // La cinta se lleva primero los de arriba
                int arriba = 0;
                for (int i = 1; i < t.bandeja.Count; i++) if (t.bandeja[i].puesto > t.bandeja[arriba].puesto) arriba = i;
                var c = t.bandeja[arriba];
                t.bandeja.RemoveAt(arriba);
                CancelarVuelo(c.t);
                c.t.position = t.salida + (t.finCinta - t.salida).normalized * 1.1f + Vector3.up * 0.44f;
                c.t.rotation = Quaternion.identity;
                c.t.localScale = Vector3.one;
                t.enCinta.Add(c);
            }
            for (int i = t.enCinta.Count - 1; i >= 0; i--)
            {
                var c = t.enCinta[i];
                var fin = t.finCinta + Vector3.up * 0.44f;
                c.t.position = Vector3.MoveTowards(c.t.position, fin, dt * vel);
                if ((c.t.position - fin).sqrMagnitude > 0.01f) continue;
                t.enCinta.RemoveAt(i);
                var hueco = t.finCinta;
                foreach (var h in huecos) if (Plano(h.pos, t.finCinta) < 2) hueco = h.pos;
                Vender(c, hueco);
            }
        }
    }

    void SacarCubo(Trit t, Cosa origen)
    {
        double valor = origen.valor * (1 + 0.25 * N("pulidora") + (Tiene("pulidora") ? 0.25 : 0));
        // Cada cubo ocupa su propio puesto libre
        int puesto = 0;
        while (t.bandeja.Exists(o => o.puesto == puesto)) puesto++;
        // Con la bandeja llena, el valor se acumula en el ultimo cubo
        if (puesto >= 48) { t.bandeja[t.bandeja.Count - 1].valor += valor; return; }
        var c = new Cosa { id = siguienteId++, cubo = true, tipo = origen.tipo, oro = origen.oro, valor = valor, dueno = origen.dueno };
        float lado = t.salida.x > t.pos.x ? 1 : -1;
        c.t = ModeloCubo(ColorDe(c.tipo, c.oro), t.pos + new Vector3(1.2f * lado, 0.7f, 0));
        c.puesto = puesto;
        var destino = t.salida + HuecoBandeja(puesto);
        t.bandeja.Add(c);
        Lanzar(c.t, destino, () => c.t.rotation = Quaternion.identity);
    }

    static Vector3 HuecoBandeja(int i) => new Vector3((i % 4 - 1.5f) * 0.4f, 0.13f + (i / 24) * 0.36f, ((i / 4) % 6 - 2.5f) * 0.4f);

    void AnimarFabrica(float dt)
    {
        float vel = 1.5f + N("cintavel") * 0.5f;
        foreach (var t in trits)
        {
            if (!Activa(t)) continue;
            if (t.enCola > 0)
            {
                t.rodillo1.Rotate(320 * dt, 0, 0);
                t.rodillo2.Rotate(-320 * dt, 0, 0);
            }
            if (t.cinta == null) continue;
            float largo = Plano(t.salida, t.finCinta) - 1.1f;
            foreach (var r in t.rayas)
            {
                var p = r.localPosition;
                p.z += vel * dt;
                if (p.z > 1.1f + largo) p.z -= largo;
                r.localPosition = p;
            }
        }
    }

    // ---------- Robots ----------
    Robot NuevoRobot(List<Robot> lista, bool cazador)
    {
        var r = new Robot { t = Grupo("Robot", new Vector3((cazador ? 1.5f : -1.5f) + lista.Count * 0.9f, 0, 10)) };
        ModeloRobot(r.t, cazador);
        lista.Add(r);
        return r;
    }

    int NumRobots => Tiene("robot") ? 1 + N("masrobots") : 0;
    int NumCazadores => Tiene("cazador") ? 1 + N("mascaz") : 0;

    static bool Andar(Transform t, Vector3 destino, float vel, float dt, float cerca)
    {
        var dir = destino - t.position; dir.y = 0;
        if (dir.magnitude <= cerca) return true;
        t.position += dir.normalized * Mathf.Min(vel * dt, dir.magnitude);
        t.rotation = Quaternion.LookRotation(dir);
        return false;
    }

    void Robots(float dt)
    {
        while (robots.Count < NumRobots) NuevoRobot(robots, false);
        while (cazadores.Count < NumCazadores) NuevoRobot(cazadores, true);
        int tope = 2 + N("robotcarga") * 2;
        float vel = 3f + N("robotvel") * 0.6f;
        foreach (var r in robots)
        {
            if (r.meta != null && !suelo.Contains(r.meta)) r.meta = null;
            if (r.meta == null && r.carga.Count < tope)
            {
                r.meta = Elegir(r, modosRobot[Mathf.Min(robots.IndexOf(r), modosRobot.Length - 1)]);
                if (r.meta != null) r.meta.reservada = true;
            }
            bool volver = r.carga.Count >= tope || r.meta == null && r.carga.Count > 0;
            var trit = trits[0];
            foreach (var t in trits) if (Activa(t) && Plano(t.pos, r.t.position) < Plano(trit.pos, r.t.position)) trit = t;
            var destino = volver ? trit.pos + new Vector3(0, 0, 1.8f) : r.meta != null ? r.meta.t.position : new Vector3(-1.5f, 0, 10);
            if (!Andar(r.t, destino, vel, dt, 0.25f)) continue;
            if (volver)
            {
                foreach (var c in r.carga) { c.dueno = -1; c.t.SetParent(null, true); c.t.localScale = Vector3.one; ATrituradora(c, trit); }
                r.carga.Clear();
            }
            else if (r.meta != null)
            {
                suelo.Remove(r.meta);
                CancelarVuelo(r.meta.t);
                r.meta.t.SetParent(r.t, false);
                r.meta.t.localPosition = new Vector3(0, 0.82f + r.carga.Count * 0.16f, -0.05f);
                r.meta.t.localScale = Vector3.one * 0.6f;
                r.carga.Add(r.meta);
                r.meta = null;
            }
        }
        double fuerza = 3 * Math.Pow(1.5, N("cazfuerza"));
        foreach (var r in cazadores)
        {
            r.golpe -= dt;
            if (r.presa != null && !bichos.Contains(r.presa)) r.presa = null;
            if (r.presa == null)
            {
                r.presa = Elegir(r, modosCaz[Mathf.Min(cazadores.IndexOf(r), modosCaz.Length - 1)], fuerza);
            }
            if (r.presa == null || !Andar(r.t, r.presa.t.position, 2.5f + N("cazvel") * 0.6f, dt, 1.1f)) continue;
            if (r.golpe <= 0) { r.golpe = 0.8f * Mathf.Pow(0.92f, N("cazvel")); Danar(r.presa, fuerza); }
        }
    }

    void Efectos(float dt)
    {
        for (int i = trozos.Count - 1; i >= 0; i--)
        {
            var t = trozos[i];
            if (t.vida > 0.2f) t.v += Vector3.down * 15 * dt;
            t.t.position += t.v * dt;
            t.vida -= dt;
            if (t.vida <= 0) { Destroy(t.t.gameObject); trozos.RemoveAt(i); }
        }
        for (int i = carteles.Count - 1; i >= 0; i--)
        {
            carteles[i].t -= dt;
            carteles[i].p += Vector3.up * dt * 0.8f;
            if (carteles[i].t <= 0) carteles.RemoveAt(i);
        }
    }

    // ---------- Mano y rayos (lo que ves) ----------
    void AnimarMano(float dt)
    {
        for (int i = 0; i < armas.Length; i++) armas[i].gameObject.SetActive(i == yo.herramienta);
        foreach (var l in rayos) l.enabled = false;
        animGolpe = Mathf.Max(0, animGolpe - dt / Mathf.Min(0.3f, Cadencia(yo.herramienta)));
        var bamboleo = new Vector3(Mathf.Cos(paso * 0.5f) * 0.012f, Mathf.Abs(Mathf.Sin(paso * 0.5f)) * 0.012f, 0);
        float giro = animGolpe > 0 ? Mathf.Sin((1 - animGolpe) * Mathf.PI) : 0;
        foreach (var a in armas) { a.localPosition = Vector3.zero; a.localScale = Vector3.one; }
        if (yo.herramienta == 0)
        {
            mano.localPosition = new Vector3(0.36f, -0.4f, 0.62f) + bamboleo;
            armas[0].localRotation = Quaternion.Euler(18 + giro * 72, -12, 14 - giro * 22);
            armas[0].localScale = Vector3.one * (1 + 0.06f * N("tamano"));
            return;
        }
        if (yo.herramienta == 3)
        {
            // Tajo de lado a lado
            mano.localPosition = new Vector3(0.34f, -0.36f, 0.62f) + bamboleo;
            armas[3].localRotation = Quaternion.Euler(20 + giro * 55, -10 - giro * 40, -15 + giro * 85);
            return;
        }
        if (yo.herramienta == 4)
        {
            mano.localPosition = new Vector3(0.26f, -0.24f, 0.56f) + bamboleo + Vector3.back * giro * 0.09f;
            armas[4].localRotation = Quaternion.Euler(-3 - giro * 16, -6, 0);
            return;
        }
        if (yo.herramienta == 5)
        {
            mano.localPosition = new Vector3(0.3f, -0.3f, 0.6f) + bamboleo;
            armas[5].localRotation = Quaternion.Euler(giro * 60, 0, 0);
            armas[5].localPosition = new Vector3(0, giro * 0.1f, giro * 0.3f);
            return;
        }
        mano.localPosition = new Vector3(0.3f, -0.26f, 0.62f) + bamboleo;
        var arma = armas[yo.herramienta];
        arma.localRotation = Quaternion.Euler(-3, -7, 0);
        arma.localScale = Vector3.one * 0.8f;
        if (!yo.usando) return;
        if (yo.herramienta == 1)
        {
            arma.localPosition = UnityEngine.Random.insideUnitSphere * 0.004f;
            var boca = arma.TransformPoint(new Vector3(0, 0, 0.45f));
            tAire -= dt;
            if (tAire <= 0)
            {
                tAire = 0.04f;
                var d = Quaternion.Euler(giroX + UnityEngine.Random.Range(-AspAngulo, AspAngulo) * 0.6f, yo.giro + UnityEngine.Random.Range(-AspAngulo, AspAngulo), 0) * Vector3.forward;
                var p = boca + d * UnityEngine.Random.Range(1.2f, 2.4f);
                trozos.Add(new Trozo { t = Bola(Brillante(Hex(0xcfefff), 0.9f), p, Vector3.one * 0.025f, null), v = (boca - p) * 5, vida = 0.18f });
            }
        }
        else
        {
            var desde = arma.TransformPoint(new Vector3(0, 0.01f, 0.43f));
            var cadena = Cadena(yo);
            for (int i = 0; i < cadena.Count; i++)
            {
                desde = Arco(rayos[i], desde, cadena[i].t.position + Vector3.up * 0.5f);
                if (esInvitado) cadena[i].dolor = 1;
            }
            tZap -= dt;
            if (tZap <= 0 && cadena.Count > 0) { tZap = 0.1f; Sonar(sZap, 0.18f, UnityEngine.Random.Range(0.8f, 1.3f)); temblor = Mathf.Max(temblor, 0.04f); }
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
