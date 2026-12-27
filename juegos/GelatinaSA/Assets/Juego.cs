using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Gelatina S.A.: aplasta, carga, tritura, tira al agujero, mejora y paga la deuda.
public partial class Juego : MonoBehaviour
{
    const double Deuda = 300000;

    class Bicho { public Transform t, cuerpo; public int tipo; public bool oro; public double hp, max; public Vector3 meta; public float salto, dolor; }
    class Cosa { public Transform t; public int tipo; public bool cubo, oro; public double valor; public bool reservada, volando; }
    class Volando { public Cosa c; public Transform destino; public Vector3 desde, hasta; public float t; public Action fin; public bool deMano; }
    class Robot { public Transform t; public Cosa meta; public readonly List<Cosa> carga = new List<Cosa>(); }
    class Cartel { public Vector3 p; public string s; public float t; public Color c; }
    class Trozo { public Transform t; public Vector3 v; public float vida; }

    static readonly string[] NombreBicho = { "Lima", "Chicle", "Glaciar", "Uva" };
    static readonly double[] VidaBicho = { 2, 14, 75, 380 };
    static readonly double[] ValorBicho = { 5, 22, 100, 440 };
    // Franja de la nave (z minimo, z maximo) donde vive cada tipo
    static readonly Vector2[] ZonaZ = { new Vector2(9, 16), new Vector2(16, 21), new Vector2(21, 26), new Vector2(26, 31) };

    static readonly Vector3 PosTrit = new Vector3(-4.6f, 0, 6.5f);
    static readonly Vector3 SalidaTrit = new Vector3(-2.2f, 0, 6.5f);
    static readonly Vector3 PosAgujero = new Vector3(4.8f, 0, 6.5f);
    static readonly Vector3 PosTienda = new Vector3(-3.6f, 0, 0.85f);
    static readonly Vector3 PosChancho = new Vector3(5.3f, 0, 1.9f);

    // Estado guardado
    double dinero, pagado;
    float tiempoJugado;
    bool ganado;
    int prestigio, herramienta;

    Camera cam;
    Transform[] armas = new Transform[3];
    Transform mano;
    LineRenderer[] rayos = new LineRenderer[6];
    Vector3 yo = new Vector3(0, 0, 1.8f);
    float giroX = 12, giroY, paso;
    readonly List<Bicho> bichos = new List<Bicho>();
    readonly List<Cosa> suelo = new List<Cosa>();
    readonly List<Cosa> carga = new List<Cosa>();
    readonly List<Cosa> bandeja = new List<Cosa>();
    readonly List<Cosa> enCinta = new List<Cosa>();
    readonly Queue<Cosa> colaTrit = new Queue<Cosa>();
    readonly List<Volando> vuelos = new List<Volando>();
    readonly List<Robot> robots = new List<Robot>();
    readonly List<Cartel> carteles = new List<Cartel>();
    readonly List<Trozo> trozos = new List<Trozo>();
    float golpe, animGolpe, tSoltar, tTrit, tCinta, tGuardar, temblor, tPad, tZap, tAire;
    readonly float[] tSpawn = new float[4];

    int N(string id) => Mejora(id).nivel;
    bool Tiene(string id) => N(id) > 0;
    int nivelSala => N("sala");
    float Ancho => 14 + 4 * nivelSala;
    float Fondo_ => 17 + 5 * nivelSala;
    double Dano => (1 + N("fuerza")) * Math.Pow(1.25, N("fuerza"));
    float Intervalo => 0.55f * Mathf.Pow(0.91f, N("golpe"));
    float Alcance => 2.5f + 0.15f * N("tamano");
    float Velocidad => 5.2f + 0.45f * N("correr");
    int Capacidad => 8 + 4 * N("mochila");
    float Iman => 1.4f + 0.4f * N("iman");
    float AspAlcance => 4.5f + 0.9f * N("aspalcance");
    float AspAngulo => 18 + 4 * N("aspboca");
    float AspCada => 0.22f * Mathf.Pow(0.82f, N("aspfuerza"));
    double RayoDps => 25 * Math.Pow(1.4, N("rayofuerza"));
    float RayoAlcance => 7 + 0.8f * N("rayoalcance");
    int RayoCadena => 1 + N("rayocadena");
    float TiempoTrit => 0.4f * Mathf.Pow(0.82f, N("trit"));
    double MultValor => (1 + 0.2 * N("valor")) * (1 + prestigio);
    float ProbDoble => 0.08f * N("doble");
    int MaxBichos => 8 + 2 * N("poblacion");
    float Reaparicion => 1.1f * Mathf.Pow(0.87f, N("cria"));
    float ProbOro => 0.02f + 0.012f * N("oro");

    void Start()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Application.targetFrameRate = 60;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        PrepararPrueba();
        CrearSonidos();
        CargarMejoras();
        Cargar();
        CrearMundo();
    }

    void CrearMundo()
    {
        var esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mallaBola = esfera.GetComponent<MeshFilter>().sharedMesh;
        Destroy(esfera);
        CrearTexturas();

        cam = new GameObject("Camara").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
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
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 35;
        QualitySettings.pixelLightCount = 6;
        QualitySettings.antiAliasing = 2;

        ConstruirSala();
        ModeloTrituradora();
        ModeloAgujero();
        ModeloCinta();
        ModeloTienda();
        ModeloChancho();

        mano = Grupo("Manos", Vector3.zero, cam.transform);
        armas[0] = ModeloMazo(mano);
        armas[1] = ModeloAspiradora(mano);
        armas[2] = ModeloRayo(mano);
        foreach (var a in armas)
            foreach (var r in a.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
        for (int i = 0; i < rayos.Length; i++)
        {
            var l = new GameObject("Arco").AddComponent<LineRenderer>();
            l.sharedMaterial = Brillante(Hex(0x8af6ff), 1.5f);
            l.widthMultiplier = 0.045f;
            l.positionCount = 7;
            l.enabled = false;
            rayos[i] = l;
        }
        Camara(0);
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
        Herramienta(dt);
        Recoger();
        Soltar(dt);
        Fabrica(dt);
        Robots(dt);
        Vuelos(dt);
        Deudas(dt);
        Efectos(dt);
        Camara(dt);
        tGuardar += dt;
        if (tGuardar > 5) { tGuardar = 0; Guardar(); }
    }

    bool Transitable(Vector3 p)
    {
        if (Mathf.Abs(p.x) > Ancho / 2 - 0.55f || p.z < 0.55f || p.z > Fondo_ - 0.55f) return false;
        if (Mathf.Abs(p.x - PosTrit.x) < 1.75f && Mathf.Abs(p.z - PosTrit.z) < 1.35f) return false;
        if (Plano(p, PosAgujero) < 1.8f) return false;
        if (Mathf.Abs(p.x - PosTienda.x) < 1.6f && Mathf.Abs(p.z - PosTienda.z) < 0.85f) return false;
        if (Plano(p, PosChancho) < 1.3f) return false;
        return true;
    }
    static float Plano(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    Vector3 Frente => Quaternion.Euler(0, giroY, 0) * Vector3.forward;

    void Mover(float dt)
    {
        var d = Quaternion.Euler(0, giroY, 0) * new Vector3(direccion.x, 0, direccion.y);
        if (d.sqrMagnitude > 1) d.Normalize();
        var avance = d * Velocidad * dt;
        if (Transitable(yo + new Vector3(avance.x, 0, 0))) yo.x += avance.x;
        if (Transitable(yo + new Vector3(0, 0, avance.z))) yo.z += avance.z;
        if (d.sqrMagnitude > 0.01f) paso += dt * Velocidad * 1.7f;
    }

    void Camara(float dt)
    {
        temblor = Mathf.Max(0, temblor - dt * 0.8f);
        cam.transform.position = yo + new Vector3(0, 1.7f + Mathf.Sin(paso) * 0.035f, 0);
        cam.transform.rotation = Quaternion.Euler(giroX + UnityEngine.Random.Range(-temblor, temblor) * 3, giroY + UnityEngine.Random.Range(-temblor, temblor) * 3, 0);
    }

    // ---------- Gelatinas ----------
    Vector3 PuntoEn(int z)
    {
        float x = Ancho / 2 - 1.2f;
        return new Vector3(UnityEngine.Random.Range(-x, x), 0, UnityEngine.Random.Range(ZonaZ[z].x + (z == 0 ? 0 : 0.6f), Mathf.Min(ZonaZ[z].y, Fondo_ - 1) - 0.2f));
    }

    void CrearBicho(int z)
    {
        var b = new Bicho { tipo = z, oro = UnityEngine.Random.value < ProbOro };
        b.max = b.hp = VidaBicho[z] * (b.oro ? 2 : 1);
        b.t = Grupo("Bicho", PuntoEn(z));
        b.t.localScale = Vector3.one * (0.95f + z * 0.13f);
        b.meta = b.t.position;
        b.salto = UnityEngine.Random.value * 6;
        b.cuerpo = ModeloBicho(z, b.oro, b.t);
        bichos.Add(b);
    }

    void Bichos(float dt)
    {
        for (int z = 0; z <= nivelSala; z++)
        {
            int n = 0;
            foreach (var b in bichos) if (b.tipo == z) n++;
            tSpawn[z] += dt;
            if (n < MaxBichos && tSpawn[z] >= Reaparicion / (n < 4 ? 3 : 1) && suelo.Count < 80) { tSpawn[z] = 0; CrearBicho(z); }
        }
        foreach (var b in bichos)
        {
            b.salto += dt * 3.2f;
            if (b.salto > Mathf.PI * 2) { b.salto -= Mathf.PI * 2; b.meta = PuntoEn(b.tipo); }
            float h = Mathf.Max(0, Mathf.Sin(b.salto));
            if (h > 0) b.t.position = Vector3.MoveTowards(b.t.position, b.meta, dt * 1.1f);
            // La cara (hacia -z) mira al jugador
            var mira = b.t.position - yo; mira.y = 0;
            if (mira.sqrMagnitude > 0.01f) b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.LookRotation(mira), dt * 3);
            b.dolor = Mathf.Max(0, b.dolor - dt * 4);
            b.cuerpo.localPosition = new Vector3(0, h * 0.4f, 0);
            float k = b.dolor * 0.4f + (h > 0 ? -h * 0.12f : Mathf.Sin(b.salto * 4) * 0.035f);
            b.cuerpo.localScale = new Vector3(1 + k, 1 - k, 1 + k);
        }
    }

    // ---------- Herramientas ----------
    bool Disponible(int h) => h == 0 || h == 1 && Tiene("asp") || h == 2 && Tiene("rayo");

    void CambiarHerramienta(int h)
    {
        if (!Disponible(h) || h == herramienta) return;
        herramienta = h;
        animGolpe = 0;
        Sonar(sPop, 0.4f, 0.7f);
    }

    // Angulo horizontal entre la mirada y un punto
    float Angulo(Vector3 p)
    {
        var d = p - yo; d.y = 0;
        return d.magnitude < 0.6f ? 0 : Vector3.Angle(Frente, d);
    }

    Bicho Apuntado(float alcance, float angulo)
    {
        Bicho mejor = null;
        float puntos = float.MaxValue;
        foreach (var b in bichos)
        {
            float d = Plano(b.t.position, yo);
            if (d > alcance) continue;
            float a = Angulo(b.t.position);
            if (a > angulo) continue;
            float p = d + a * 0.04f;
            if (p < puntos) { puntos = p; mejor = b; }
        }
        return mejor;
    }

    void Herramienta(float dt)
    {
        for (int i = 0; i < 3; i++) armas[i].gameObject.SetActive(i == herramienta);
        foreach (var l in rayos) l.enabled = false;
        golpe -= dt;
        animGolpe = Mathf.Max(0, animGolpe - dt / Mathf.Min(0.3f, Intervalo));
        var bamboleo = new Vector3(Mathf.Cos(paso * 0.5f) * 0.012f, Mathf.Abs(Mathf.Sin(paso * 0.5f)) * 0.012f, 0);
        float giro = Mathf.Sin((1 - animGolpe) * Mathf.PI) * (animGolpe > 0 ? 1 : 0);
        if (herramienta == 0)
        {
            mano.localPosition = new Vector3(0.36f, -0.4f, 0.62f) + bamboleo;
            armas[0].localRotation = Quaternion.Euler(18 + giro * 72, -12, 14 - giro * 22);
            armas[0].localScale = Vector3.one * (1 + 0.07f * N("tamano"));
            Mazazo();
        }
        else
        {
            mano.localPosition = new Vector3(0.3f, -0.26f, 0.62f) + bamboleo;
            var arma = armas[herramienta];
            arma.localRotation = Quaternion.Euler(-3, -7, 0);
            arma.localScale = Vector3.one * 0.8f;
            if (herramienta == 1) { arma.localPosition = UnityEngine.Random.insideUnitSphere * 0.003f; Aspirar(dt); }
            else Electrocutar(dt);
        }
    }

    void Mazazo()
    {
        if (golpe > 0) return;
        var objetivo = Apuntado(Alcance, 45);
        if (objetivo == null) return;
        golpe = Intervalo;
        animGolpe = 1;
        var centro = objetivo.t.position;
        float area = 0.45f * N("tamano");
        for (int i = bichos.Count - 1; i >= 0; i--)
        {
            var b = bichos[i];
            if (b != objetivo && Plano(b.t.position, centro) > area) continue;
            Danar(i, Dano);
        }
        temblor = Mathf.Max(temblor, 0.12f);
        Sonar(sGolpe, 0.6f, UnityEngine.Random.Range(0.85f, 1.15f));
    }

    void Danar(int i, double cuanto)
    {
        var b = bichos[i];
        b.hp -= cuanto;
        b.dolor = 1;
        if (b.hp <= 0) Aplastar(b, i);
    }

    void Aspirar(float dt)
    {
        var boca = armas[1].TransformPoint(new Vector3(0, 0, 0.45f));
        tAire -= dt;
        if (tAire <= 0)
        {
            tAire = 0.04f;
            var d = Quaternion.Euler(giroX + UnityEngine.Random.Range(-AspAngulo, AspAngulo) * 0.6f, giroY + UnityEngine.Random.Range(-AspAngulo, AspAngulo), 0) * Vector3.forward;
            var p = boca + d * UnityEngine.Random.Range(1.2f, 2.4f);
            var t = Bola(Brillante(Hex(0xcfefff), 0.9f), p, Vector3.one * 0.025f, null);
            trozos.Add(new Trozo { t = t, v = (boca - p) * 5, vida = 0.18f });
        }
        tZap -= dt;
        if (tZap > 0 || carga.Count >= Capacidad) return;
        for (int i = suelo.Count - 1; i >= 0; i--)
        {
            var c = suelo[i];
            if (Plano(c.t.position, yo) > AspAlcance || Angulo(c.t.position) > AspAngulo) continue;
            suelo.RemoveAt(i);
            AMochila(c);
            tZap = AspCada;
            return;
        }
        if (bandeja.Count > 0 && Plano(SalidaTrit, yo) < AspAlcance && Angulo(SalidaTrit) < AspAngulo)
        {
            var c = bandeja[bandeja.Count - 1];
            bandeja.RemoveAt(bandeja.Count - 1);
            AMochila(c);
            tZap = AspCada;
        }
    }

    void Electrocutar(float dt)
    {
        var b = Apuntado(RayoAlcance, 16);
        if (b == null) return;
        var desde = armas[2].TransformPoint(new Vector3(0, 0.01f, 0.43f));
        var usados = new List<Bicho>();
        for (int i = 0; i < Math.Min(RayoCadena, rayos.Length) && b != null; i++)
        {
            var hasta = b.t.position + Vector3.up * 0.5f;
            var l = rayos[i];
            l.enabled = true;
            for (int k = 0; k < 7; k++)
                l.SetPosition(k, Vector3.Lerp(desde, hasta, k / 6f) + (k == 0 || k == 6 ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 0.13f));
            usados.Add(b);
            desde = hasta;
            Bicho siguiente = null; float mejor = 3.5f;
            foreach (var o in bichos)
            {
                float d = Plano(o.t.position, b.t.position);
                if (d < mejor && !usados.Contains(o)) { mejor = d; siguiente = o; }
            }
            b = siguiente;
        }
        foreach (var u in usados) { int i = bichos.IndexOf(u); if (i >= 0) Danar(i, RayoDps * dt); }
        tZap -= dt;
        if (tZap <= 0) { tZap = 0.1f; Sonar(sZap, 0.18f, UnityEngine.Random.Range(0.8f, 1.3f)); temblor = Mathf.Max(temblor, 0.04f); }
    }

    void Aplastar(Bicho b, int i)
    {
        bichos.RemoveAt(i);
        var color = b.oro ? Hex(0xffc425) : ColorBicho[b.tipo];
        for (int k = 0; k < 9; k++)
            trozos.Add(new Trozo { t = Bola(Gel(color), b.t.position + Vector3.up * 0.5f, Vector3.one * UnityEngine.Random.Range(0.08f, 0.2f), null), v = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(2f, 6f), UnityEngine.Random.Range(-3f, 3f)), vida = 0.7f });
        var c = new Cosa { tipo = b.tipo, oro = b.oro, valor = ValorBicho[b.tipo] * (b.oro ? 10 : 1) };
        c.t = ModeloGelatina(color, b.t.position);
        c.t.rotation = b.t.rotation;
        suelo.Add(c);
        if (b.oro) carteles.Add(new Cartel { p = b.t.position + Vector3.up, s = "¡DORADA!", c = Color.yellow, t = 1.2f });
        Destroy(b.t.gameObject);
        Sonar(sPlof, 0.6f, UnityEngine.Random.Range(0.9f, 1.2f));
    }

    // ---------- Carga y fabrica ----------
    void Recoger()
    {
        for (int i = suelo.Count - 1; i >= 0 && carga.Count < Capacidad; i--)
        {
            var c = suelo[i];
            if (Plano(c.t.position, yo) > Iman) continue;
            suelo.RemoveAt(i);
            AMochila(c);
        }
        if (Plano(yo, SalidaTrit) < 1.9f && !Tiene("cinta"))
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
        CancelarVuelo(c);
        // Vuela hacia el jugador y desaparece en la mochila
        vuelos.Add(new Volando { c = c, desde = c.t.position, destino = cam.transform, fin = () => { c.t.localScale = Vector3.one; c.t.gameObject.SetActive(false); } });
        Sonar(sPop, 0.35f, 0.9f + carga.Count * 0.015f);
    }

    void Soltar(float dt)
    {
        tSoltar -= dt;
        if (tSoltar > 0) return;
        bool enTrit = Plano(yo, PosTrit) < 3.2f;
        bool enAgujero = Plano(yo, PosAgujero) < 3.2f;
        if (!enTrit && !enAgujero) return;
        for (int i = carga.Count - 1; i >= 0; i--)
        {
            var c = carga[i];
            if (c.cubo != enAgujero) continue;
            carga.RemoveAt(i);
            CancelarVuelo(c);
            c.t.gameObject.SetActive(true);
            c.t.position = yo + Vector3.up * 0.7f + Frente * 0.9f;
            tSoltar = 0.07f;
            if (enAgujero) Lanzar(c, PosAgujero, () => Vender(c));
            else ATrituradora(c);
            vuelos[vuelos.Count - 1].deMano = true;
            break;
        }
    }

    void ATrituradora(Cosa c) => Lanzar(c, PosTrit + Vector3.up * 1.7f, () => { c.t.gameObject.SetActive(false); colaTrit.Enqueue(c); });

    void CancelarVuelo(Cosa c) => vuelos.RemoveAll(v => v.c == c);
    void Lanzar(Cosa c, Vector3 hasta, Action fin) => vuelos.Add(new Volando { c = c, desde = c.t.position, hasta = hasta, fin = fin });

    void Vuelos(float dt)
    {
        for (int i = vuelos.Count - 1; i >= 0; i--)
        {
            var v = vuelos[i];
            v.t += dt * (v.destino != null ? 4.5f : 2.4f);
            var hasta = v.destino != null ? v.destino.position + Vector3.down * 0.8f : v.hasta;
            var p = Vector3.Lerp(v.desde, hasta, v.t);
            p.y += Mathf.Sin(Mathf.Clamp01(v.t) * Mathf.PI) * (v.destino != null ? 0.3f : 1.4f);
            v.c.t.position = p;
            // Cerca de la camara se ve pequeno para no tapar la vista
            v.c.t.localScale = Vector3.one * (v.destino != null ? Mathf.Lerp(1, 0.1f, v.t) : v.deMano ? Mathf.Clamp(0.25f + v.t * 1.5f, 0.25f, 1) : 1);
            v.c.t.Rotate(400 * dt, 250 * dt, 0);
            if (v.t >= 1) { vuelos.RemoveAt(i); v.fin(); }
        }
    }

    void Vender(Cosa c)
    {
        double v = Math.Round(c.valor * MultValor);
        dinero += v;
        carteles.Add(new Cartel { p = PosAgujero + new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), 0.9f, 0), s = "+$" + Num(v), c = new Color(0.4f, 1f, 0.4f), t = 1 });
        Destroy(c.t.gameObject);
        Sonar(sMoneda, 0.4f, UnityEngine.Random.Range(0.95f, 1.1f));
    }

    void Fabrica(float dt)
    {
        if (colaTrit.Count > 0)
        {
            rodillo1.Rotate(320 * dt, 0, 0);
            rodillo2.Rotate(-320 * dt, 0, 0);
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

        cintaRaiz.gameObject.SetActive(Tiene("cinta"));
        if (!Tiene("cinta")) return;
        float vel = 1.5f + N("cintavel") * 0.5f;
        float x0 = SalidaTrit.x + 1.1f, x1 = PosAgujero.x - 1.45f;
        foreach (var r in rayasCinta)
        {
            var p = r.localPosition;
            p.x += vel * dt;
            if (p.x > x1) p.x -= x1 - x0;
            r.localPosition = p;
        }
        tCinta += dt;
        if (tCinta >= 0.6f * Mathf.Pow(0.75f, N("cintavel")) && bandeja.Count > 0)
        {
            tCinta = 0;
            var c = bandeja[0];
            bandeja.RemoveAt(0);
            CancelarVuelo(c);
            c.t.position = new Vector3(x0, 0.44f, PosTrit.z);
            c.t.rotation = Quaternion.identity;
            enCinta.Add(c);
        }
        for (int i = enCinta.Count - 1; i >= 0; i--)
        {
            var c = enCinta[i];
            c.t.position += Vector3.right * dt * vel;
            if (c.t.position.x < x1) continue;
            enCinta.RemoveAt(i);
            Lanzar(c, PosAgujero, () => Vender(c));
        }
    }

    void SacarCubo(Cosa origen)
    {
        // Con la bandeja llena, el valor se acumula en el ultimo cubo
        if (bandeja.Count >= 64) { bandeja[bandeja.Count - 1].valor += origen.valor; return; }
        var color = origen.oro ? Hex(0xffc425) : ColorBicho[origen.tipo];
        var c = new Cosa { cubo = true, tipo = origen.tipo, oro = origen.oro, valor = origen.valor };
        c.t = ModeloCubo(color, PosTrit + new Vector3(1.2f, 0.7f, 0));
        int i = bandeja.Count;
        var destino = SalidaTrit + new Vector3((i % 4 - 1.5f) * 0.37f, 0.13f + (i / 16) * 0.35f, ((i / 4) % 4 - 1.5f) * 0.37f);
        bandeja.Add(c);
        Lanzar(c, destino, () => c.t.rotation = Quaternion.identity);
    }

    // ---------- Robots recolectores ----------
    void Robots(float dt)
    {
        while (robots.Count < NumRobots)
        {
            var r = new Robot { t = Grupo("Robot", new Vector3(-1.5f + robots.Count * 0.9f, 0, 8.5f)) };
            ModeloRobot(r.t);
            robots.Add(r);
        }
        int tope = 2 + N("robotcarga") * 2;
        float vel = 3f + N("robotvel") * 0.6f;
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
            var destino = volver ? PosTrit + new Vector3(0, 0, 1.8f) : r.meta != null ? r.meta.t.position : new Vector3(-1.5f, 0, 8.5f);
            var dir = destino - r.t.position; dir.y = 0;
            if (dir.magnitude > 0.25f)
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
                r.meta.t.localPosition = new Vector3(0, 0.82f + r.carga.Count * 0.16f, -0.05f);
                r.meta.t.localScale = Vector3.one * 0.6f;
                r.carga.Add(r.meta);
                r.meta = null;
            }
        }
    }

    // ---------- Deuda ----------
    void Deudas(float dt)
    {
        if (ganado || Plano(yo, PosChancho) > 2.3f) { tPad = 0; return; }
        tPad += dt;
        if (tPad < 0.6f || dinero < 1) return;
        double cuanto = Math.Floor(Math.Min(Math.Min(dinero, Deuda - pagado), Math.Max(1, Deuda * dt / 4)));
        dinero -= cuanto;
        pagado += cuanto;
        if (Time.frameCount % 5 == 0) Sonar(sMoneda, 0.25f, 0.7f);
        if (pagado >= Deuda) { ganado = true; panel = Panel.Victoria; Sonar(sExito, 1, 1); Guardar(); }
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

    static string Num(double v)
    {
        if (v >= 1e9) return (v / 1e9).ToString("0.##") + "B";
        if (v >= 1e6) return (v / 1e6).ToString("0.##") + "M";
        if (v >= 1e4) return (v / 1e3).ToString("0.#") + "K";
        return Math.Floor(v).ToString("0");
    }
}
