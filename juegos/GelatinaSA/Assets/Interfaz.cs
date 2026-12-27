using System;
using System.Collections.Generic;
using UnityEngine;

// Controles, tienda, pantalla, guardado y sonidos
public partial class Juego
{
    class Up
    {
        public string id, nombre, desc, cat; public int max, nivel, sala; public double baseC, crece; public double[] precios;
        public double Coste => precios != null ? precios[Math.Min(nivel, precios.Length - 1)] : Math.Floor(baseC * Math.Pow(crece, nivel));
    }

    readonly List<Up> mejoras = new List<Up>();
    readonly Dictionary<string, Up> porId = new Dictionary<string, Up>();
    // Una categoria solo aparece cuando ya tienes esa herramienta o maquina
    static readonly string[][] Categorias = {
        new[] { "comprar", "Comprar", "" }, new[] { "mazo", "Mazo", "" }, new[] { "asp", "Aspiradora", "asp" },
        new[] { "rayo", "Rayo Tesla", "rayo" }, new[] { "tu", "Tú", "" }, new[] { "trit", "Trituradora", "" },
        new[] { "cinta", "Cinta", "cinta" }, new[] { "robot", "Recolector", "robot" }, new[] { "cazador", "Cazador", "cazador" },
        new[] { "pulidora", "Pulidora", "pulidora" }, new[] { "agujero", "Agujero", "" }, new[] { "granja", "Gelatinas", "" } };

    Up Mejora(string id) => porId[id];

    void CargarMejoras()
    {
        if (mejoras.Count > 0) return;
        Objeto("asp", "Aspiradora", "Herramienta: chupa de lejos", 0, 400);
        Objeto("sala", "Ampliar la nave", "Más espacio y gelatinas nuevas", 0, 300, 2500, 15000, 70000, 250000);
        Objeto("cinta", "Cinta", "Lleva los cubos al agujero sola", 0, 2000);
        Objeto("trit2", "Trituradora 2", "Otra máquina, más al fondo", 1, 3000);
        Objeto("hueco2", "Agujero 2", "Vende también al fondo", 1, 4000);
        Objeto("robot", "Robot recolector", "Recoge y tritura solo", 1, 6000);
        Objeto("cazador", "Robot cazador", "Aplasta gelatinas solo", 2, 20000);
        Objeto("rayo", "Rayo Tesla", "Herramienta: electrocuta", 2, 30000);
        Objeto("trit3", "Trituradora 3", "Máquina para la zona lejana", 3, 80000);
        Objeto("pulidora", "Pulidora", "Máquina: cubos más caros", 3, 90000);

        A("mazo", "fuerza", "Fuerza", "Más daño por golpe", 30, 12, 1.5);
        A("mazo", "golpe", "Muñeca rápida", "Puedes golpear más seguido", 10, 30, 1.9);
        A("mazo", "tamano", "Mazo gigante", "Golpea a varias gelatinas", 8, 80, 2.4);
        A("mazo", "auto", "Mazo automático", "Mantén pulsado para golpear", 1, 2500, 1);
        A("asp", "aspalcance", "Alcance", "Aspira desde más lejos", 8, 250, 2.0);
        A("asp", "aspboca", "Boca ancha", "Cono más grande", 6, 350, 2.2);
        A("asp", "aspfuerza", "Motor", "Aspira más rápido", 10, 200, 1.9);
        A("rayo", "rayofuerza", "Voltaje", "+38% de daño", 20, 8000, 1.55);
        A("rayo", "rayoalcance", "Antena", "Más alcance", 6, 10000, 2.0);
        A("rayo", "rayocadena", "Arco en cadena", "Salta a otra gelatina", 5, 20000, 2.6);
        A("tu", "correr", "Zapatillas", "Corres más rápido", 10, 40, 2.0);
        A("tu", "mochila", "Mochila", "Cargas 4 más", 25, 20, 1.45);
        A("tu", "manos", "Manos rápidas", "Recoger y tirar más rápido (E)", 10, 35, 1.9);
        A("tu", "multi", "Agarre múltiple", "+1 cosa por cada vez", 4, 600, 6);
        A("tu", "brazos", "Brazos largos", "Agarras desde más lejos", 6, 60, 2.3);
        A("trit", "trit", "Cuchillas", "Trituran más rápido", 14, 50, 1.75);
        A("trit", "doble", "Doble cubo", "+6% de sacar 2 cubos", 12, 250, 1.9);
        A("cinta", "cintavel", "Motor de cinta", "Cinta más rápida", 8, 2000, 2.1);
        A("robot", "robotvel", "Orugas", "Recolectores más rápidos", 8, 3000, 2.0);
        A("robot", "robotcarga", "Brazos", "Cargan 2 más", 8, 4000, 2.0);
        A("robot", "masrobots", "Otro recolector", "Un ayudante más", 5, 12000, 2.8);
        A("cazador", "cazfuerza", "Martillo pesado", "+50% de daño", 20, 15000, 1.65);
        A("cazador", "cazvel", "Turbo", "Más rápidos", 8, 20000, 2.1);
        A("cazador", "mascaz", "Otro cazador", "Un cazador más", 4, 60000, 3);
        A("pulidora", "pulido", "Brillo extra", "Cubos +25% más caros", 10, 80000, 1.9);
        A("agujero", "valor", "Agujero generoso", "+15% de dinero", 40, 90, 1.5);
        A("granja", "poblacion", "Más gelatinas", "+1 de cada tipo", 8, 70, 2.2);
        A("granja", "cria", "Criadero", "Aparecen más rápido", 10, 60, 2.0);
        A("granja", "oro", "Suerte dorada", "Más gelatinas doradas (x10)", 10, 250, 2.1);
    }
    void Objeto(string id, string n, string d, int sala, params double[] precios)
    {
        var u = new Up { id = id, nombre = n, desc = d, cat = "comprar", max = precios.Length, precios = precios, sala = sala };
        mejoras.Add(u); porId[id] = u;
    }
    void A(string cat, string id, string n, string d, int max, double c, double g)
    {
        var u = new Up { id = id, nombre = n, desc = d, cat = cat, max = max, baseC = c, crece = g };
        mejoras.Add(u); porId[id] = u;
    }

    bool Abierta(Up u)
    {
        if (u.sala > nivelSala) return false;
        foreach (var c in Categorias) if (c[0] == u.cat && c[2] != "" && !Tiene(c[2])) return false;
        return true;
    }

    bool Comprar(Up u)
    {
        if (u.nivel >= u.max || dinero < u.Coste || !Abierta(u)) return false;
        dinero -= u.Coste;
        u.nivel++;
        Sonar(sExito, 0.5f, 1.3f);
        if (u.id == "sala")
        {
            temblor = 0.5f;
            Anunciar("¡Nave ampliada! Llegaron las gelatinas " + NombreBicho[u.nivel]);
        }
        else if (u.cat == "comprar") Anunciar("¡Nuevo: " + u.nombre + "!");
        ActualizarFabrica();
        Guardar();
        return true;
    }

    string aviso = "";
    float avisoHasta;
    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 4; }

    // ---------- Controles ----------
    enum Panel { Ninguno, Inicio, Tienda, Menu, Victoria }
    Panel panel = Panel.Ninguno;
    string categoria = "comprar";
    bool tactil, enTienda, borrarSeguro, escribiendoCodigo;
    float sens = 2, tRepetirE, tRepetirGolpe, golpePendiente;
    Vector2 direccion, joyOrigen, joyActual, mirarAntes, toqueInicio;
    float toqueCuando;
    int dedo = -1, dedoMirar = -1, dedoGolpe = -1, dedoE = -1;
    string codigo = "";

    static readonly Vector2 BotonGolpe = new Vector2(-135, 570), BotonE = new Vector2(-300, 618);

    bool DisponibleH(int h) => h == 0 || h == 1 && Tiene("asp") || h == 2 && Tiene("rayo");

    void CambiarHerramienta(int h)
    {
        if (!DisponibleH(h) || h == yo.herramienta) return;
        yo.herramienta = h;
        animGolpe = 0;
        Sonar(sPop, 0.4f, 0.7f);
    }

    void SiguienteHerramienta()
    {
        for (int k = 1; k < 3; k++)
            if (DisponibleH((yo.herramienta + k) % 3)) { CambiarHerramienta((yo.herramienta + k) % 3); return; }
    }

    // Un golpe de mazo pedido por el jugador
    void Atacar()
    {
        if (yo.herramienta != 0 || Time.time < tRepetirGolpe) return;
        tRepetirGolpe = Time.time + Intervalo;
        golpePendiente = 0;
        animGolpe = 1;
        temblor = Mathf.Max(temblor, 0.1f);
        Sonar(sGolpe, 0.6f, UnityEngine.Random.Range(0.85f, 1.15f));
        PedirGolpe();
    }

    void LeerControles(float dt)
    {
        if (!esInvitado) { Array.Clear(yo.cuenta, 0, 12); foreach (var c in yo.carga) yo.cuenta[Clase(c)]++; }
        direccion = Vector2.zero;
        yo.usando = false;
        if (!jugando) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; }

        bool cerca = Plano(yo.pos, PosTienda + new Vector3(0, 0, 1.2f)) < 1.1f;
        if (cerca && !enTienda && !prueba) panel = Panel.Tienda;
        if (!cerca && enTienda && panel == Panel.Tienda) panel = Panel.Ninguno;
        enTienda = cerca;
        ActualizarObjetivo();
        if (prueba) { direccion = Bot(); return; }

        if (Input.GetKeyDown(KeyCode.Escape)) panel = panel == Panel.Ninguno ? Panel.Menu : Panel.Ninguno;
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Tab)) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) CambiarHerramienta(i);
        if (!tactil && Input.mouseScrollDelta.y != 0 && panel == Panel.Ninguno) SiguienteHerramienta();

        bool libre = panel == Panel.Ninguno;
        if (!tactil)
        {
            bool estaba = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = libre ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !libre;
            if (libre && estaba)
            {
                Mirar(Input.GetAxisRaw("Mouse X") * sens, Input.GetAxisRaw("Mouse Y") * sens);
                if (Input.GetMouseButtonDown(0)) golpePendiente = 0.25f;
                bool mantiene = Input.GetMouseButton(0);
                yo.usando = mantiene && yo.herramienta != 0;
                if (mantiene && Tiene("auto")) golpePendiente = 0.05f;
                if (Input.GetKey(KeyCode.E)) TeclaE(Input.GetKeyDown(KeyCode.E));
            }
        }
        if (panel == Panel.Menu || panel == Panel.Victoria) { dedo = dedoMirar = dedoGolpe = dedoE = -1; return; }

        float x = 0, y = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1;
        direccion = new Vector2(x, y);
        if (tactil) Tocar();
        if (golpePendiente > 0) { golpePendiente -= dt; Atacar(); }
    }

    // Izquierda: joystick. Derecha: mirar. Botones de golpear y E (se puede mirar mientras se pulsan).
    void Tocar()
    {
        bool sigueMover = false, sigueMirar = false, sigueGolpe = false, sigueE = false;
        foreach (var t in Input.touches)
        {
            var p = new Vector2(t.position.x / Escala, 720 - t.position.y / Escala);
            if (t.phase == TouchPhase.Began && panel == Panel.Ninguno)
            {
                if (Vector2.Distance(p, new Vector2(W + BotonGolpe.x, BotonGolpe.y)) < 82) { dedoGolpe = t.fingerId; mirarAntes = t.position; golpePendiente = 0.25f; }
                else if (Vector2.Distance(p, new Vector2(W + BotonE.x, BotonE.y)) < 68) { dedoE = t.fingerId; TeclaE(true); }
                else if (!SobreInterfaz(p))
                {
                    if (dedo < 0 && t.position.x < Screen.width * 0.38f) { dedo = t.fingerId; joyOrigen = joyActual = t.position; }
                    else if (dedoMirar < 0) { dedoMirar = t.fingerId; mirarAntes = toqueInicio = t.position; toqueCuando = Time.unscaledTime; }
                }
            }
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            // Un toque corto sobre algo tambien lo recoge
            if (fin && t.fingerId == dedoMirar && Time.unscaledTime - toqueCuando < 0.25f && (t.position - toqueInicio).magnitude < Screen.height * 0.03f) TocarCosa(t.position);
            if (fin) continue;
            if (t.fingerId == dedo) { joyActual = t.position; sigueMover = true; }
            if (t.fingerId == dedoMirar || t.fingerId == dedoGolpe)
            {
                var d = (t.position - mirarAntes) / Screen.height * 90 * sens;
                Mirar(d.x, d.y);
                mirarAntes = t.position;
            }
            if (t.fingerId == dedoMirar) sigueMirar = true;
            if (t.fingerId == dedoGolpe) sigueGolpe = true;
            if (t.fingerId == dedoE) sigueE = true;
        }
        if (!sigueMirar) dedoMirar = -1;
        if (!sigueGolpe) dedoGolpe = -1;
        if (!sigueE) dedoE = -1;
        if (!sigueMover) dedo = -1;
        else direccion = Vector2.ClampMagnitude((joyActual - joyOrigen) / (Screen.height * 0.1f), 1);
        yo.usando = sigueGolpe && yo.herramienta != 0;
        if (sigueGolpe && Tiene("auto")) golpePendiente = 0.05f;
        if (sigueE) TeclaE(false);
    }

    void TocarCosa(Vector2 pantalla)
    {
        Cosa mejor = null;
        float cerca = Screen.height * 0.12f;
        foreach (var c in Recogibles())
        {
            var v = cam.WorldToScreenPoint(c.t.position + Vector3.up * 0.15f);
            float d = Vector2.Distance(new Vector2(v.x, v.y), pantalla);
            if (v.z > 0 && d < cerca && Plano(c.t.position, yo.pos) < Brazos) { cerca = d; mejor = c; }
        }
        if (mejor != null) PedirAgarrar(mejor.id);
    }

    void Mirar(float dx, float dy)
    {
        yo.giro += dx;
        giroX = Mathf.Clamp(giroX - dy, -55, 75);
    }

    // ---------- Que hara la E ----------
    int objTipo, objId; // 0 nada, 1 recoger, 2 depositar o pagar
    string objTexto = "", objBoton = "E";

    IEnumerable<Cosa> Recogibles()
    {
        foreach (var c in suelo) yield return c;
        if (!esInvitado) foreach (var t in trits) foreach (var c in t.bandeja) yield return c;
    }

    int Llevo(bool cubos) { int n = 0; for (int i = cubos ? 1 : 0; i < 12; i += 2) n += yo.cuenta[i]; return n; }

    void ActualizarObjetivo()
    {
        objTipo = 0; objTexto = ""; objBoton = "E";
        Cosa cosa = null;
        float mejorCosa = 30;
        foreach (var c in Recogibles())
        {
            if (Plano(c.t.position, yo.pos) > Brazos) continue;
            float a = Vector3.Angle(cam.transform.forward, c.t.position + Vector3.up * 0.2f - cam.transform.position);
            if (a < mejorCosa) { mejorCosa = a; cosa = c; }
        }
        int destino = -1;
        float mejor = 45;
        string texto = "", boton = "";
        if (Llevo(false) > 0)
            for (int i = 0; i < trits.Length; i++)
                if (Activa(trits[i]) && Plano(trits[i].pos, yo.pos) < 4.4f && Angulo(yo, trits[i].pos) < mejor) { mejor = Angulo(yo, trits[i].pos); destino = i; texto = "Echar a la trituradora"; boton = "TRITURAR"; }
        if (Llevo(true) > 0)
            for (int i = 0; i < huecos.Length; i++)
                if (Activo(huecos[i]) && Plano(huecos[i].pos, yo.pos) < 4.4f && Angulo(yo, huecos[i].pos) < mejor) { mejor = Angulo(yo, huecos[i].pos); destino = 10 + i; texto = "Vender en el agujero"; boton = "VENDER"; }
        if (!ganado && dinero >= 1 && Plano(PosChancho, yo.pos) < 3.8f && Angulo(yo, PosChancho) < Mathf.Min(mejor, 40)) { destino = 20; texto = "Pagar a Don Chancho"; boton = "PAGAR"; }

        if (cosa != null && (destino < 0 || mejorCosa < 9))
        {
            bool llena = Llevo(false) + Llevo(true) >= Capacidad;
            objTipo = llena ? 0 : 1; objId = cosa.id;
            objTexto = llena ? "Mochila llena" : "Recoger " + (cosa.cubo ? "cubo " : "gelatina ") + NombreBicho[cosa.tipo] + (cosa.oro ? " dorada" : "");
            objBoton = "AGARRAR";
        }
        else if (destino >= 0) { objTipo = 2; objId = destino; objTexto = texto; objBoton = boton; }
    }

    // Manteniendo E se repite de uno en uno, segun la mejora de manos
    void TeclaE(bool nueva)
    {
        if (!nueva && Time.time < tRepetirE) return;
        if (objTipo == 0) return;
        tRepetirE = Time.time + CadaAgarre;
        if (objTipo == 1) PedirAgarrar(objId);
        else PedirDepositar(objId);
    }

    float Escala => Screen.height / 720f;
    float W => Screen.width / Escala;
    Rect RPanel => new Rect(W / 2 - 480, 108, 960, 596);

    int NumHerramientas => 1 + (Tiene("asp") ? 1 : 0) + (Tiene("rayo") ? 1 : 0);
    Rect Ranura(int fila) => new Rect(W / 2 - NumHerramientas * 47 + fila * 94, 624, 86, 86);

    bool SobreInterfaz(Vector2 p)
    {
        if (p.y < 100 && p.x > W - 300) return true;
        for (int i = 0; i < NumHerramientas; i++) if (Ranura(i).Contains(p)) return true;
        return false;
    }

    // ---------- Pantalla ----------
    GUIStyle sTexto, sBoton, sGrande, sCentro, sChico, sDinero, sCaja, sPrecio, sCampo;
    Texture2D texRedonda, texCirculo;
    readonly Dictionary<int, Texture2D> iconos = new Dictionary<int, Texture2D>();
    static readonly Color Tarjeta = new Color(0.09f, 0.1f, 0.17f, 0.86f), Dorado = new Color(1f, 0.76f, 0.18f), Verde = new Color(0.27f, 0.78f, 0.36f);

    static Texture2D Forma(int n, float radio)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(radio - x - 0.5f, x + 0.5f - (n - radio), 0), dy = Mathf.Max(radio - y - 0.5f, y + 0.5f - (n - radio), 0);
                float d = radio - Mathf.Sqrt(dx * dx + dy * dy);
                float g = d < 3.5f ? 1.25f : 0.92f + 0.08f * y / n; // borde mas claro y leve degradado
                px[y * n + x] = new Color(g, g, g, Mathf.Clamp01(d));
            }
        t.SetPixels(px); t.Apply();
        return t;
    }

    // Iconos: una foto de cada modelo 3D
    void CrearIconos()
    {
        texRedonda = Forma(48, 16);
        texCirculo = Forma(128, 64);
        for (int i = 0; i < 6; i++)
        {
            iconos[i * 2] = Icono(ModeloGelatina(ColorBicho[i], Vector3.zero), ColorBicho[i], new Vector3(0.2f, -0.8f, 0.6f));
            iconos[i * 2 + 1] = Icono(ModeloCubo(ColorBicho[i], Vector3.zero), ColorBicho[i], new Vector3(0.6f, -0.6f, 0.6f));
        }
        var raiz = Grupo("Icono", Vector3.zero);
        ModeloMazo(raiz);
        iconos[100] = Icono(raiz, Color.white, new Vector3(1, -0.2f, 0.5f), 38);
        raiz = Grupo("Icono", Vector3.zero);
        ModeloAspiradora(raiz);
        iconos[101] = Icono(raiz, Color.cyan, new Vector3(1, -0.3f, 0.4f));
        raiz = Grupo("Icono", Vector3.zero);
        ModeloRayo(raiz);
        iconos[102] = Icono(raiz, Color.cyan, new Vector3(1, -0.3f, 0.4f));
        foreach (bool caz in new[] { false, true })
        {
            raiz = Grupo("Icono", Vector3.zero);
            ModeloRobot(raiz, caz);
            iconos[caz ? 104 : 103] = Icono(raiz, Color.white, new Vector3(-0.4f, -0.35f, -1));
        }
    }

    Texture2D Icono(Transform modelo, Color color, Vector3 mirada, float inclinar = 0)
    {
        foreach (var t in modelo.GetComponentsInChildren<Transform>()) if (t != null && t.name == "Mano") DestroyImmediate(t.gameObject);
        modelo.position = new Vector3(0, -300, 0);
        modelo.rotation = Quaternion.Euler(0, 0, inclinar);
        var rs = modelo.GetComponentsInChildren<Renderer>();
        var limites = rs[0].bounds;
        foreach (var r in rs)
        {
            limites.Encapsulate(r.bounds);
            if (r.sharedMaterial.renderQueue >= 3000) r.sharedMaterial = Mat(color, Tex.Liso, 0.75f);
        }
        var camara = new GameObject("Foto").AddComponent<Camera>();
        camara.orthographic = true;
        camara.orthographicSize = limites.extents.magnitude * 0.82f;
        camara.transform.rotation = Quaternion.LookRotation(mirada);
        camara.transform.position = limites.center - camara.transform.forward * 4;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color(0, 0, 0, 0);
        var rt = RenderTexture.GetTemporary(128, 128, 24, RenderTextureFormat.ARGB32);
        camara.targetTexture = rt;
        camara.Render();
        var antes = RenderTexture.active;
        RenderTexture.active = rt;
        var foto = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        foto.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
        foto.Apply();
        RenderTexture.active = antes;
        camara.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        DestroyImmediate(camara.gameObject);
        DestroyImmediate(modelo.gameObject);
        return foto;
    }

    void Estilos()
    {
        if (sTexto != null) return;
        sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset() };
        sTexto.normal.textColor = Color.white;
        sChico = new GUIStyle(sTexto) { fontSize = 16, fontStyle = FontStyle.Normal, wordWrap = true };
        sDinero = new GUIStyle(sTexto) { fontSize = 36 };
        sCentro = new GUIStyle(sTexto) { alignment = TextAnchor.MiddleCenter };
        sGrande = new GUIStyle(sCentro) { fontSize = 44 };
        sPrecio = new GUIStyle(sCentro) { fontSize = 19 };
        sCaja = new GUIStyle { border = new RectOffset(18, 18, 18, 18) };
        sCaja.normal.background = texRedonda;
        sBoton = new GUIStyle(sCaja) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sBoton.normal.textColor = Color.white;
        sBoton.hover.background = sBoton.active.background = texRedonda;
        sBoton.hover.textColor = new Color(1f, 0.95f, 0.7f);
        sBoton.active.textColor = Dorado;
        sCampo = new GUIStyle(GUI.skin.textField) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
    }

    void Caja2D(Rect r, Color c)
    {
        GUI.color = c;
        GUI.Box(r, GUIContent.none, sCaja);
        GUI.color = Color.white;
    }

    bool Boton(Rect r, string texto, Color c)
    {
        var antes = GUI.backgroundColor;
        GUI.backgroundColor = c;
        bool b = GUI.Button(r, texto, sBoton);
        GUI.backgroundColor = antes;
        return b;
    }

    void Barra(Rect r, float k, Color c)
    {
        Caja2D(r, new Color(0, 0, 0, 0.6f));
        if (k > 0.01f) Caja2D(new Rect(r.x + 2, r.y + 2, Mathf.Max(r.height, (r.width - 4) * Mathf.Clamp01(k)), r.height - 4), c);
    }

    void Circulo(Vector2 centro, float radio, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(centro.x - radio, centro.y - radio, radio * 2, radio * 2), texCirculo);
        GUI.color = Color.white;
    }

    void Sombra(Rect r, string s, GUIStyle e, Color c)
    {
        var antes = e.normal.textColor;
        e.normal.textColor = new Color(0, 0, 0, 0.85f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, e);
        e.normal.textColor = c;
        GUI.Label(r, s, e);
        e.normal.textColor = antes;
    }

    void Mundo(Vector3 p, string s, Color c)
    {
        var v = cam.WorldToScreenPoint(p);
        if (v.z <= 0.3f || v.z > 30) return;
        // No tapar el dinero, la mochila ni los botones
        float x = v.x / Escala, y = 720 - v.y / Escala;
        if (x < 340 && y < 250 || x > W - 340 && y < 100 || y < 90) return;
        Sombra(new Rect(v.x / Escala - 250, 720 - v.y / Escala - 18, 500, 36), s, sCentro, c);
    }

    void OnGUI()
    {
        if (cam == null || muerto || texRedonda == null) return;
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        if (panel == Panel.Inicio) { Inicio(); return; }

        if (panel == Panel.Ninguno) Carteles();
        Marcador();
        if (panel == Panel.Ninguno) Juego2D();
        if (panel == Panel.Tienda) Tienda();
        if (panel == Panel.Menu) MenuPausa();
        if (panel == Panel.Victoria) Victoria();
    }

    void Carteles()
    {
        foreach (var t in trits) if (Activa(t)) Mundo(t.pos + Vector3.up * 2.8f, "TRITURADORA" + (t.enCola > 0 ? " (" + t.enCola + ")" : ""), Color.white);
        foreach (var h in huecos) if (Activo(h)) Mundo(h.pos + Vector3.up * 2.85f, "AGUJERO $", Color.white);
        Mundo(PosTienda + Vector3.up * 3.25f, "TIENDA", new Color(0.6f, 0.95f, 1f));
        if (!ganado) Mundo(PosChancho + Vector3.up * 3.1f, "DON CHANCHO: debes $" + Num(Deuda - pagado), new Color(1f, 0.85f, 0.4f));
        foreach (var j in otros.Values) Mundo(j.avatar.position + Vector3.up * 2.15f, j.nombre, new Color(0.6f, 0.9f, 1f));
        foreach (var b in bichos)
        {
            if (b.hp >= b.max) continue;
            var v = cam.WorldToScreenPoint(b.t.position + Vector3.up * 1.6f);
            if (v.z <= 0.3f || v.z > 14) continue;
            v /= Escala;
            Barra(new Rect(v.x - 38, 720 - v.y, 76, 12), (float)(b.hp / b.max), new Color(1f, 0.35f, 0.3f));
        }
        foreach (var t in carteles) Mundo(t.p, t.s, t.c);
    }

    void Marcador()
    {
        Caja2D(new Rect(12, 12, 290, 68), Tarjeta);
        Circulo(new Vector2(48, 46), 24, Dorado);
        Circulo(new Vector2(48, 46), 17, new Color(1f, 0.88f, 0.4f));
        Sombra(new Rect(30, 30, 36, 32), "$", sCentro, new Color(0.55f, 0.35f, 0f));
        Sombra(new Rect(84, 24, 210, 46), Num(dinero), sDinero, new Color(0.6f, 1f, 0.55f));
        if (!ganado)
        {
            var r = new Rect(W / 2 - 170, 12, 340, 34);
            Barra(r, (float)(pagado / Deuda), Dorado);
            Sombra(r, "Deuda: $" + Num(pagado) + " / $" + Num(Deuda), sPrecio, Color.white);
        }
        if (red != null) Sombra(new Rect(W / 2 - 200, 50, 400, 28), "Sala " + red.Codigo + "  ·  " + Jugadores + " jugador" + (Jugadores > 1 ? "es" : ""), sPrecio, new Color(0.6f, 0.9f, 1f));
        if (Boton(new Rect(W - 290, 12, 134, 62), tactil ? "TIENDA" : "TIENDA [T]", new Color(0.12f, 0.45f, 0.75f))) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        if (Boton(new Rect(W - 146, 12, 134, 62), tactil ? "MENÚ" : "MENÚ [Esc]", new Color(0.3f, 0.32f, 0.42f))) { panel = panel == Panel.Menu ? Panel.Ninguno : Panel.Menu; borrarSeguro = false; }

        // Mochila: que llevas y cuanto
        int total = Llevo(false) + Llevo(true);
        int tipos = 0; for (int i = 0; i < 12; i++) if (yo.cuenta[i] > 0) tipos++;
        bool llena = total >= Capacidad;
        Caja2D(new Rect(12, 88, 290, 58 + 68 * ((tipos + 3) / 4)), Tarjeta);
        Sombra(new Rect(28, 98, 260, 26), (llena ? "¡LLENA!  " : "Mochila  ") + total + "/" + Capacidad, sTexto, llena ? new Color(1f, 0.5f, 0.3f) : Color.white);
        Barra(new Rect(28, 128, 258, 12), total / (float)Capacidad, llena ? new Color(1f, 0.45f, 0.25f) : new Color(0.3f, 0.75f, 1f));
        int n = 0;
        for (int i = 0; i < 12; i++)
        {
            if (yo.cuenta[i] == 0) continue;
            var r = new Rect(24 + (n % 4) * 67, 148 + (n / 4) * 68, 62, 62);
            Caja2D(r, new Color(0.25f, 0.28f, 0.42f, 0.95f));
            GUI.DrawTexture(new Rect(r.x + 5, r.y + 2, 52, 52), iconos[i]);
            Sombra(new Rect(r.x, r.y + 38, r.width - 5, 22), yo.cuenta[i].ToString(), new GUIStyle(sPrecio) { alignment = TextAnchor.MiddleRight }, Color.white);
            n++;
        }
    }

    static readonly string[] NombreArma = { "Mazo", "Aspiradora", "Rayo" };

    void Juego2D()
    {
        // Barra de herramientas
        int fila = 0;
        for (int i = 0; i < 3; i++)
        {
            if (!DisponibleH(i)) continue;
            var r = Ranura(fila++);
            bool sel = i == yo.herramienta;
            if (sel) Caja2D(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Dorado);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) CambiarHerramienta(i);
            Caja2D(r, sel ? new Color(0.22f, 0.25f, 0.4f, 0.98f) : Tarjeta);
            GUI.DrawTexture(new Rect(r.x + 9, r.y + 4, 68, 68), iconos[100 + i]);
            Sombra(new Rect(r.x, r.y + 64, r.width, 20), NombreArma[i], new GUIStyle(sPrecio) { fontSize = 14 }, Color.white);
            if (!tactil) Sombra(new Rect(r.x + 8, r.y + 4, 20, 22), (i + 1).ToString(), sPrecio, Dorado);
        }

        // Mira y accion de la E
        Circulo(new Vector2(W / 2, 360), 5, new Color(0, 0, 0, 0.5f));
        Circulo(new Vector2(W / 2, 360), 3, objTipo > 0 ? Dorado : Color.white);
        if (objTexto != "")
        {
            var r = new Rect(W / 2 - 200, 390, 400, 46);
            Caja2D(r, Tarjeta);
            if (!tactil && objTipo > 0)
            {
                Caja2D(new Rect(r.x + 8, r.y + 7, 32, 32), Color.white);
                Sombra(new Rect(r.x + 8, r.y + 7, 32, 32), "E", sCentro, Dorado);
            }
            Sombra(r, objTexto, sCentro, objTipo > 0 ? Color.white : new Color(1f, 0.55f, 0.35f));
        }
        Sombra(new Rect(0, tactil ? 82 : 588, W, 30), Pista(), sPrecio, new Color(1, 1, 1, 0.9f));
        if (Time.time < avisoHasta) Sombra(new Rect(0, 130, W, 50), aviso, sCentro, Dorado);

        if (!tactil) return;
        var g = new Vector2(W + BotonGolpe.x, BotonGolpe.y);
        Circulo(g, 80, new Color(1, 1, 1, 0.35f));
        Circulo(g, 72, dedoGolpe >= 0 ? Dorado : new Color(0.85f, 0.28f, 0.25f, 0.9f));
        Sombra(new Rect(g.x - 80, g.y - 16, 160, 32), yo.herramienta == 0 ? "GOLPEAR" : yo.herramienta == 1 ? "ASPIRAR" : "DISPARAR", sCentro, Color.white);
        var e = new Vector2(W + BotonE.x, BotonE.y);
        Circulo(e, 66, new Color(1, 1, 1, 0.35f));
        Circulo(e, 59, objTipo > 0 ? new Color(0.2f, 0.65f, 0.35f, 0.95f) : new Color(0.3f, 0.32f, 0.42f, 0.8f));
        Sombra(new Rect(e.x - 66, e.y - 16, 132, 32), objBoton, sPrecio, Color.white);
        if (dedo >= 0)
        {
            var a = new Vector2(joyOrigen.x / Escala, 720 - joyOrigen.y / Escala);
            Circulo(a, 74, new Color(1, 1, 1, 0.18f));
            Circulo(a + new Vector2(direccion.x, -direccion.y) * 70, 32, new Color(1, 1, 1, 0.65f));
        }
    }

    string Pista()
    {
        bool llena = Llevo(false) + Llevo(true) >= Capacidad;
        if (llena && Llevo(false) > 0) return "Mochila llena: lleva las gelatinas a una TRITURADORA";
        if (Llevo(true) > 0) return "Vende los cubos en el AGUJERO " + (tactil ? "(botón VENDER)" : "(mantén E)");
        if (Llevo(false) > 0) return "Lleva las gelatinas a la TRITURADORA " + (tactil ? "" : "(mantén E)");
        foreach (var t in trits) if (t.bandeja.Count > 0 && !Tiene("cinta")) return "Recoge los cubos de la bandeja";
        if (suelo.Count > 0) return tactil ? "Mira una gelatina del suelo y pulsa AGARRAR" : "Mira una gelatina del suelo y pulsa E";
        return tactil ? "Acércate a una gelatina y pulsa GOLPEAR" : "Acércate a una gelatina y haz clic";
    }

    void Tienda()
    {
        var r = RPanel;
        Caja2D(r, new Color(0.08f, 0.09f, 0.15f, 0.98f));
        var visibles = new List<string[]>();
        foreach (var c in Categorias) if (c[2] == "" || Tiene(c[2])) visibles.Add(c);
        if (visibles.FindIndex(c => c[0] == categoria) < 0) categoria = "comprar";
        float paso_ = Mathf.Min(56, (r.height - 16) / visibles.Count), y = r.y + 10;
        foreach (var c in visibles)
        {
            if (Boton(new Rect(r.x + 10, y, 186, paso_ - 5), c[1], c[0] == categoria ? new Color(0.85f, 0.55f, 0.08f) : new Color(0.24f, 0.27f, 0.4f))) categoria = c[0];
            y += paso_;
        }
        if (Boton(new Rect(r.xMax - 64, r.y + 10, 52, 44), "X", new Color(0.75f, 0.22f, 0.22f))) panel = Panel.Ninguno;
        Sombra(new Rect(r.x + 214, r.y + 18, 620, 32), categoria == "comprar" ? "Herramientas, máquinas y ampliaciones" : "Mejoras: " + visibles.Find(c => c[0] == categoria)[1], sTexto, Dorado);

        var lista = mejoras.FindAll(u => u.cat == categoria && !(u.cat == "comprar" && u.nivel >= u.max));
        if (lista.Count == 0) Sombra(new Rect(r.x + 214, r.y + 130, 730, 40), "¡Ya compraste todo!", sCentro, Color.white);
        for (int i = 0; i < lista.Count; i++)
        {
            var u = lista[i];
            var f = new Rect(r.x + 208 + (i % 2) * 372, r.y + 62 + (i / 2) * 106, 366, 100);
            Caja2D(f, new Color(0.19f, 0.21f, 0.33f, 0.95f));
            int icono = u.id == "asp" ? 101 : u.id == "rayo" ? 102 : u.id == "robot" ? 103 : u.id == "cazador" ? 104 : -1;
            float x = f.x + 14;
            if (icono >= 0) { GUI.DrawTexture(new Rect(f.x + 6, f.y + 40, 54, 54), iconos[icono]); x += 48; }
            string nivel = u.cat != "comprar" ? "  " + u.nivel + "/" + u.max : u.max > 1 ? "  " + (u.nivel + 1) + "/" + u.max : "";
            Sombra(new Rect(f.x + 14, f.y + 10, 340, 28), u.nombre + nivel, new GUIStyle(sTexto) { fontSize = 20 }, Color.white);
            GUI.Label(new Rect(x, f.y + 42, f.xMax - 126 - x, 54), u.desc, sChico);
            bool tope = u.nivel >= u.max, cerrada = u.sala > nivelSala, alcanza = !tope && !cerrada && dinero >= u.Coste;
            var boton = new Rect(f.xMax - 118, f.y + 40, 108, 50);
            string etiqueta = tope ? "MÁXIMO" : cerrada ? "Amplía " + u.sala : "$" + Num(u.Coste);
            if (Boton(boton, etiqueta, alcanza ? Verde : new Color(0.34f, 0.35f, 0.44f)) && alcanza) PedirCompra(u);
        }
    }

    void Inicio()
    {
        var r = new Rect(W / 2 - 300, 60, 600, 610);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 20, r.width, 60), "GELATINA S.A.", sGrande, new Color(0.55f, 1f, 0.5f));
        GUI.DrawTexture(new Rect(r.x + 36, r.y + 18, 68, 68), iconos[0]);
        GUI.DrawTexture(new Rect(r.xMax - 104, r.y + 18, 68, 68), iconos[2]);
        Sombra(new Rect(r.x, r.y + 92, r.width, 28), "Tu nombre", sPrecio, Color.white);
        yo.nombre = Limpio(GUI.TextField(new Rect(r.x + 150, r.y + 124, 300, 46), yo.nombre, 12, sCampo));
        if (Boton(new Rect(r.x + 90, r.y + 188, 420, 68), "JUGAR SOLO", Verde)) Empezar();
        if (Boton(new Rect(r.x + 90, r.y + 268, 420, 68), "CREAR SALA (con amigos)", new Color(0.12f, 0.45f, 0.75f)) && Conectar(true, "")) Empezar();
        Sombra(new Rect(r.x, r.y + 354, r.width, 28), "Código de la sala de un amigo", sPrecio, Color.white);
        codigo = GUI.TextField(new Rect(r.x + 150, r.y + 388, 300, 48), codigo, 6, sCampo).ToUpperInvariant();
        if (Boton(new Rect(r.x + 90, r.y + 452, 420, 68), "UNIRSE", new Color(0.55f, 0.3f, 0.75f)) && codigo.Length == 6 && Conectar(false, codigo)) Empezar();
        Sombra(new Rect(r.x, r.y + 540, r.width, 40), estadoRed, sPrecio, new Color(1f, 0.55f, 0.4f));
    }

    void Empezar()
    {
        PlayerPrefs.SetString("nombre", yo.nombre);
        jugando = true;
        panel = Panel.Ninguno;
    }

    void MenuPausa()
    {
        var r = new Rect(W / 2 - 270, 100, 540, 540);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 16, r.width, 56), "PAUSA", sGrande, new Color(0.55f, 1f, 0.5f));
        Sombra(new Rect(r.x, r.y + 80, r.width, 30), tactil ? "Izquierda: moverte   Derecha: mirar" : "WASD: moverte   Clic: golpear   E: agarrar y vender", sPrecio, Color.white);
        if (red != null && Boton(new Rect(r.x + 110, r.y + 120, 320, 56), "Copiar código " + red.Codigo, new Color(0.12f, 0.45f, 0.75f))) GUIUtility.systemCopyBuffer = red.Codigo;
        Sombra(new Rect(r.x, r.y + 196, r.width, 30), "Sensibilidad", sPrecio, Color.white);
        float antes = sens;
        sens = GUI.HorizontalSlider(new Rect(r.x + 110, r.y + 236, 320, 30), sens, 0.5f, 5);
        if (sens != antes) PlayerPrefs.SetFloat("sens", sens);
        if (Boton(new Rect(r.x + 110, r.y + 280, 320, 60), "Seguir jugando", Verde)) panel = Panel.Ninguno;
        if (Boton(new Rect(r.x + 110, r.y + 354, 320, 60), "Volver al inicio", new Color(0.3f, 0.32f, 0.42f))) { Guardar(); Salir(""); }
        if (red == null && Boton(new Rect(r.x + 110, r.y + 428, 320, 60), borrarSeguro ? "¿Seguro? Toca otra vez" : "Borrar partida", new Color(0.75f, 0.22f, 0.22f)))
        {
            if (borrarSeguro) Reiniciar(0, true); else borrarSeguro = true;
        }
    }

    void Victoria()
    {
        var r = new Rect(W / 2 - 320, 150, 640, 400);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 30, r.width, 60), "¡DEUDA PAGADA!", sGrande, Dorado);
        var t = TimeSpan.FromSeconds(tiempoJugado);
        Sombra(new Rect(r.x, r.y + 110, r.width, 34), "Tiempo: " + (int)t.TotalMinutes + " min " + t.Seconds + " s", sCentro, Color.white);
        if (Boton(new Rect(r.x + 90, r.y + 190, 460, 66), "Seguir en mi fábrica", Verde)) panel = Panel.Ninguno;
        if (red == null && Boton(new Rect(r.x + 90, r.y + 280, 460, 66), "Empezar de nuevo (dinero x" + (prestigio + 2) + ")", new Color(0.12f, 0.45f, 0.75f))) Reiniciar(prestigio + 1, true);
    }

    // ---------- Guardado ----------
    void Guardar()
    {
        if (prueba || esInvitado || !jugando) return;
        PlayerPrefs.SetString("v3_dinero", dinero.ToString("R"));
        PlayerPrefs.SetString("v3_pagado", pagado.ToString("R"));
        PlayerPrefs.SetFloat("v3_tiempo", tiempoJugado);
        PlayerPrefs.SetInt("v3_ganado", ganado ? 1 : 0);
        PlayerPrefs.SetInt("v3_prestigio", prestigio);
        foreach (var u in mejoras) PlayerPrefs.SetInt("v3_up_" + u.id, u.nivel);
        // Lo que queda en la fabrica se guarda como dinero pendiente
        double pendiente = 0;
        foreach (var c in yo.carga) pendiente += c.valor * MultValor;
        foreach (var t in trits) foreach (var lista in new IEnumerable<Cosa>[] { t.bandeja, t.enCinta, t.cola }) foreach (var c in lista) pendiente += c.valor * MultValor;
        PlayerPrefs.SetString("v3_pendiente", pendiente.ToString("R"));
        PlayerPrefs.Save();
    }

    static double Leer(string k) { double v; return double.TryParse(PlayerPrefs.GetString(k, "0"), out v) ? v : 0; }

    void Cargar()
    {
        if (prueba) return;
        dinero = Leer("v3_dinero") + Math.Floor(Leer("v3_pendiente"));
        pagado = Leer("v3_pagado");
        tiempoJugado = PlayerPrefs.GetFloat("v3_tiempo", 0);
        ganado = PlayerPrefs.GetInt("v3_ganado", 0) == 1;
        prestigio = PlayerPrefs.GetInt("v3_prestigio", 0);
        foreach (var u in mejoras) u.nivel = PlayerPrefs.GetInt("v3_up_" + u.id, 0);
    }

    bool muerto;
    void Reiniciar(int nuevoPrestigio, bool borrar)
    {
        if (borrar)
        {
            foreach (var u in mejoras) PlayerPrefs.DeleteKey("v3_up_" + u.id);
            foreach (var k in new[] { "dinero", "pagado", "tiempo", "ganado", "pendiente" }) PlayerPrefs.DeleteKey("v3_" + k);
            PlayerPrefs.SetInt("v3_prestigio", nuevoPrestigio);
            PlayerPrefs.Save();
        }
        red?.Cerrar();
        red = null;
        muerto = true;
        var nuevo = new GameObject("Juego");
        foreach (var g in gameObject.scene.GetRootGameObjects()) if (g != nuevo) Destroy(g);
        nuevo.AddComponent<Juego>().estadoRed = estadoRed;
    }

    void OnApplicationQuit() { Guardar(); red?.Cerrar(); }
    void OnApplicationPause(bool p) { if (p && cam != null && !muerto) Guardar(); }

    // ---------- Sonidos generados ----------
    AudioSource audioS;
    AudioClip sGolpe, sPlof, sPop, sMoneda, sTrit, sExito, sZap;
    readonly AudioSource[] canales = new AudioSource[8];
    int canal;

    void CrearSonidos()
    {
        for (int i = 0; i < canales.Length; i++) canales[i] = gameObject.AddComponent<AudioSource>();
        var azar = new System.Random(3);
        sGolpe = Clip(0.09f, t => Mathf.Sin(t * 2 * Mathf.PI * (160 - 700 * t)) * 0.7f);
        sPlof = Clip(0.18f, t => Mathf.Sin(t * 2 * Mathf.PI * (420 - 1400 * t)) * 0.6f);
        sPop = Clip(0.07f, t => Mathf.Sin(t * 2 * Mathf.PI * (500 + 4000 * t)) * 0.5f);
        sMoneda = Clip(0.16f, t => Mathf.Sin(t * 2 * Mathf.PI * (t < 0.05f ? 988 : 1319)) * 0.35f);
        sTrit = Clip(0.12f, t => (float)(azar.NextDouble() * 2 - 1) * 0.4f);
        sZap = Clip(0.1f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 180)) * (float)azar.NextDouble() * 0.5f);
        sExito = Clip(0.5f, t => Mathf.Sin(t * 2 * Mathf.PI * (t < 0.14f ? 523 : t < 0.28f ? 659 : 784)) * 0.4f);
    }

    AudioClip Clip(float dur, Func<float, float> f)
    {
        const int hz = 22050;
        var d = new float[(int)(dur * hz)];
        for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)hz) * (1 - i / (float)d.Length);
        var c = AudioClip.Create("s", d.Length, 1, hz, false);
        c.SetData(d, 0);
        return c;
    }

    void Sonar(AudioClip c, float vol, float tono)
    {
        if (prueba) return;
        var a = canales[canal = (canal + 1) % canales.Length];
        a.pitch = tono;
        a.PlayOneShot(c, vol);
    }
}
