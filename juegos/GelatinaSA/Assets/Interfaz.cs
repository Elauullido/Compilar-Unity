using System;
using System.Collections.Generic;
using UnityEngine;

// Controles, tienda, interfaz, sonidos y guardado
public partial class Juego
{
    class Up
    {
        public string id, nombre, desc; public int pestana, max, nivel; public double baseC, crece;
        public double Coste => Math.Floor(baseC * Math.Pow(crece, nivel));
    }

    readonly List<Up> mejoras = new List<Up>();
    readonly Dictionary<string, Up> porId = new Dictionary<string, Up>();
    static readonly string[] Pestanas = { "Martillo", "Tú", "Fábrica", "Granja" };

    Up Mejora(string id)
    {
        if (mejoras.Count == 0)
        {
            A("fuerza", "Fuerza", "Más daño por golpe", 0, 25, 10, 1.55);
            A("golpe", "Velocidad de golpe", "Golpeas más seguido", 0, 12, 20, 1.75);
            A("tamano", "Martillo gigante", "Alcanza a varias gelatinas", 0, 8, 60, 2.2);
            A("correr", "Zapatillas", "Corres más rápido", 1, 10, 25, 1.8);
            A("mochila", "Mochila", "Cargas 4 más", 1, 20, 15, 1.5);
            A("iman", "Imán", "Recoges desde más lejos", 1, 8, 40, 2.0);
            A("trit", "Cuchillas", "Trituras más rápido", 2, 12, 30, 1.7);
            A("valor", "Agujero generoso", "+20% de dinero", 2, 40, 50, 1.5);
            A("doble", "Doble cubo", "8% de sacar 2 cubos", 2, 10, 120, 1.9);
            A("cinta", "Cinta transportadora", "Lleva los cubos al agujero", 2, 6, 600, 2.6);
            A("robot", "Robot recolector", "Lleva gelatinas solo", 2, 6, 900, 2.5);
            A("robotcarga", "Motor de robots", "Más rápidos y cargan más", 2, 8, 1200, 2.0);
            A("poblacion", "Más gelatinas", "+2 por zona", 3, 8, 40, 1.9);
            A("cria", "Criadero", "Aparecen más rápido", 3, 10, 35, 1.8);
            A("oro", "Suerte dorada", "Más gelatinas x10", 3, 10, 150, 1.9);
        }
        return porId[id];
    }
    void A(string id, string n, string d, int p, int max, double c, double g)
    {
        var u = new Up { id = id, nombre = n, desc = d, pestana = p, max = max, baseC = c, crece = g };
        mejoras.Add(u); porId[id] = u;
    }

    bool Comprar(Up u)
    {
        if (u.nivel >= u.max || dinero < u.Coste) return false;
        dinero -= u.Coste;
        u.nivel++;
        Sonar(sExito, 0.5f, 1.3f);
        Guardar();
        return true;
    }

    // ---------- Controles ----------
    enum Panel { Ninguno, Tienda, Menu, Victoria }
    Panel panel = Panel.Ninguno;
    int pestana;
    bool tactil, enTienda, borrarSeguro;
    Vector2 direccion, joyOrigen, joyActual, scroll;
    int dedo = -1;

    void LeerControles()
    {
        bool cerca = Plano(jugador.position, PosTienda + new Vector3(0, 0, 0.6f)) < 1.2f;
        if (cerca && !enTienda && !prueba) panel = Panel.Tienda;
        if (!cerca && enTienda && panel == Panel.Tienda) panel = Panel.Ninguno;
        enTienda = cerca;

        direccion = Vector2.zero;
        if (prueba) { direccion = Bot(); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) panel = panel == Panel.Ninguno ? Panel.Menu : Panel.Ninguno;
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.E)) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        if (panel == Panel.Menu || panel == Panel.Victoria) { dedo = -1; return; }

        float x = 0, y = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1;
        direccion = new Vector2(x, y);

        if (!tactil) return;
        // Joystick flotante: aparece donde apoyas el dedo
        bool sigue = false;
        foreach (var t in Input.touches)
        {
            if (dedo < 0 && t.phase == TouchPhase.Began && !SobreInterfaz(t.position)) { dedo = t.fingerId; joyOrigen = joyActual = t.position; }
            if (t.fingerId == dedo && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) { joyActual = t.position; sigue = true; }
        }
        if (!sigue) dedo = -1;
        else direccion = Vector2.ClampMagnitude((joyActual - joyOrigen) / (Screen.height * 0.09f), 1);
    }

    float Escala => Screen.height / 720f;
    float W => Screen.width / Escala;
    Rect RPanel => new Rect(W / 2 - 370, 90, 740, 610);

    bool SobreInterfaz(Vector2 pantalla)
    {
        var p = new Vector2(pantalla.x / Escala, 720 - pantalla.y / Escala);
        return p.y < 100 && p.x > W - 330 || panel == Panel.Tienda && RPanel.Contains(p);
    }

    // ---------- Interfaz ----------
    GUIStyle sTexto, sBoton, sGrande, sCentro, sCaja;
    Texture2D blanco;

    void Estilos()
    {
        if (sTexto != null) return;
        blanco = Texture2D.whiteTexture;
        sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
        sTexto.normal.textColor = Color.white;
        sCentro = new GUIStyle(sTexto) { alignment = TextAnchor.MiddleCenter };
        sGrande = new GUIStyle(sCentro) { fontSize = 40 };
        sBoton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
        sCaja = new GUIStyle(GUI.skin.box);
    }

    void Fondo(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, blanco);
        GUI.color = Color.white;
    }

    void Sombra(Rect r, string s, GUIStyle e, Color c)
    {
        var antes = e.normal.textColor;
        e.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, e);
        e.normal.textColor = c;
        GUI.Label(r, s, e);
        e.normal.textColor = antes;
    }

    void Mundo(Vector3 p, string s, Color c)
    {
        var v = cam.WorldToScreenPoint(p);
        if (v.z <= 0) return;
        Sombra(new Rect(v.x / Escala - 200, 720 - v.y / Escala - 18, 400, 36), s, sCentro, c);
    }

    static readonly Color Oscuro = new Color(0.08f, 0.09f, 0.14f, 0.85f);

    void OnGUI()
    {
        if (cam == null) return;
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));

        // Carteles del mundo
        Mundo(PosTrit + Vector3.up * 3.2f, "TRITURADORA" + (colaTrit.Count > 0 ? " (" + colaTrit.Count + ")" : ""), Color.white);
        Mundo(PosAgujero + Vector3.up * 1.6f, "AGUJERO $", Color.white);
        Mundo(PosTienda + Vector3.up * 3.6f, "TIENDA", new Color(0.6f, 0.9f, 1f));
        if (!ganado) Mundo(PosChancho + new Vector3(1.2f, 4, 0), "DON CHANCHO: debes $" + Num(Deuda - pagado), new Color(1f, 0.85f, 0.4f));
        for (int i = 1; i < 4; i++)
            if (!zonas[i]) Mundo(PadZona[i] + Vector3.up * 1.3f, NombreZona[i] + "  $" + Num(CosteZona[i] - abonado[i]), Color.white);
        foreach (var b in bichos)
            if (b.hp < b.max)
            {
                var v = cam.WorldToScreenPoint(b.t.position + Vector3.up * 1.7f) / Escala;
                Fondo(new Rect(v.x - 30, 720 - v.y, 60, 8), Oscuro);
                Fondo(new Rect(v.x - 29, 721 - v.y, 58 * (float)(b.hp / b.max), 6), new Color(1f, 0.35f, 0.3f));
            }
        foreach (var t in textos) Mundo(t.p, t.s, t.c);

        // Barra superior
        Fondo(new Rect(12, 12, 330, 96), Oscuro);
        Sombra(new Rect(26, 16, 320, 50), "$ " + Num(dinero), new GUIStyle(sTexto) { fontSize = 38 }, new Color(0.5f, 1f, 0.5f));
        bool llena = carga.Count >= Capacidad;
        Sombra(new Rect(26, 68, 320, 32), "Mochila " + carga.Count + "/" + Capacidad + (llena ? "  ¡LLENA!" : ""), sTexto, llena ? new Color(1f, 0.5f, 0.3f) : Color.white);
        if (!ganado)
        {
            var r = new Rect(W / 2 - 160, 14, 320, 34);
            Fondo(r, Oscuro);
            Fondo(new Rect(r.x + 3, r.y + 3, 314 * (float)(pagado / Deuda), 28), new Color(0.85f, 0.6f, 0.1f));
            Sombra(r, "Deuda pagada " + (int)(pagado * 100 / Deuda) + "%", sCentro, Color.white);
        }
        if (GUI.Button(new Rect(W - 312, 14, 150, 66), tactil ? "TIENDA" : "TIENDA [T]", sBoton)) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        if (GUI.Button(new Rect(W - 150, 14, 138, 66), "MENÚ", sBoton)) { panel = panel == Panel.Menu ? Panel.Ninguno : Panel.Menu; borrarSeguro = false; }

        // Guia: que hacer ahora
        if (panel == Panel.Ninguno)
        {
            Sombra(new Rect(0, 672, W, 36), Pista(), sCentro, Color.white);
            if (tactil && dedo >= 0)
            {
                var a = new Vector2(joyOrigen.x / Escala, 720 - joyOrigen.y / Escala);
                var k = a + new Vector2(direccion.x, -direccion.y) * 60;
                Fondo(new Rect(a.x - 65, a.y - 65, 130, 130), new Color(1, 1, 1, 0.15f));
                Fondo(new Rect(k.x - 28, k.y - 28, 56, 56), new Color(1, 1, 1, 0.6f));
            }
        }
        if (panel == Panel.Tienda) Tienda();
        if (panel == Panel.Menu) MenuPausa();
        if (panel == Panel.Victoria) Victoria();
    }

    string Pista()
    {
        bool gel = carga.Exists(c => !c.cubo), cubos = carga.Exists(c => c.cubo);
        if (carga.Count >= Capacidad && gel) return "Mochila llena: lleva las gelatinas a la TRITURADORA (círculo amarillo)";
        if (cubos) return "Tira los cubos en el AGUJERO";
        if (bandeja.Count > 0 && N("cinta") == 0 && !gel) return "Recoge los cubos junto a la trituradora";
        if (gel) return "Aplasta más o lleva las gelatinas a la TRITURADORA";
        return "Acércate a las gelatinas: el martillo golpea solo";
    }

    void Tienda()
    {
        var r = RPanel;
        Fondo(r, Oscuro);
        for (int i = 0; i < 4; i++)
        {
            GUI.backgroundColor = i == pestana ? new Color(1f, 0.75f, 0.2f) : Color.white;
            if (GUI.Button(new Rect(r.x + 10 + i * 164, r.y + 10, 158, 52), Pestanas[i], sBoton)) { pestana = i; scroll = Vector2.zero; }
        }
        GUI.backgroundColor = Color.white;
        if (GUI.Button(new Rect(r.xMax - 70, r.y + 10, 60, 52), "X", sBoton)) panel = Panel.Ninguno;
        float y = r.y + 74;
        var lista = mejoras.FindAll(u => u.pestana == pestana);
        float alto = lista.Count > 5 ? 88 : 100;
        foreach (var u in lista)
        {
            var fila = new Rect(r.x + 10, y, r.width - 20, alto - 6);
            Fondo(fila, new Color(1, 1, 1, 0.08f));
            Sombra(new Rect(fila.x + 14, fila.y + alto / 2 - 40, 480, 30), u.nombre + "  Nv " + u.nivel + "/" + u.max, sTexto, Color.white);
            Sombra(new Rect(fila.x + 14, fila.y + alto / 2 - 10, 480, 30), u.desc, new GUIStyle(sTexto) { fontSize = 18, fontStyle = FontStyle.Normal }, new Color(0.8f, 0.85f, 0.95f));
            bool tope = u.nivel >= u.max;
            GUI.enabled = !tope && dinero >= u.Coste;
            GUI.backgroundColor = GUI.enabled ? new Color(0.4f, 1f, 0.4f) : Color.white;
            if (GUI.Button(new Rect(fila.xMax - 180, fila.y + 10, 168, fila.height - 20), tope ? "MÁXIMO" : "$" + Num(u.Coste), sBoton)) Comprar(u);
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
            y += u.pestana == 2 ? 88 : alto;
        }
    }

    void MenuPausa()
    {
        var r = new Rect(W / 2 - 260, 130, 520, 440);
        Fondo(r, Oscuro);
        Sombra(new Rect(r.x, r.y + 20, r.width, 56), "GELATINA S.A.", sGrande, new Color(0.5f, 1f, 0.5f));
        Sombra(new Rect(r.x, r.y + 90, r.width, 30), tactil ? "Arrastra el dedo para moverte" : "WASD o flechas: moverte   T: tienda", sCentro, Color.white);
        Sombra(new Rect(r.x, r.y + 124, r.width, 30), "Aplasta, tritura, tira y mejora", sCentro, Color.white);
        if (GUI.Button(new Rect(r.x + 100, r.y + 180, 320, 60), "Seguir jugando", sBoton)) panel = Panel.Ninguno;
        if (GUI.Button(new Rect(r.x + 100, r.y + 254, 320, 60), borrarSeguro ? "¿Seguro? Toca otra vez" : "Borrar partida", sBoton))
        {
            if (borrarSeguro) Reiniciar(0); else borrarSeguro = true;
        }
        if (!tactil && GUI.Button(new Rect(r.x + 100, r.y + 328, 320, 60), "Salir", sBoton)) { Guardar(); Application.Quit(); }
    }

    void Victoria()
    {
        var r = new Rect(W / 2 - 320, 150, 640, 400);
        Fondo(r, Oscuro);
        Sombra(new Rect(r.x, r.y + 30, r.width, 60), "¡DEUDA PAGADA!", sGrande, new Color(1f, 0.85f, 0.3f));
        var t = TimeSpan.FromSeconds(tiempoJugado);
        Sombra(new Rect(r.x, r.y + 110, r.width, 34), "Tiempo: " + (int)t.TotalMinutes + " min " + t.Seconds + " s", sCentro, Color.white);
        if (GUI.Button(new Rect(r.x + 90, r.y + 190, 460, 66), "Seguir en mi fábrica", sBoton)) panel = Panel.Ninguno;
        if (GUI.Button(new Rect(r.x + 90, r.y + 280, 460, 66), "Empezar de nuevo (dinero x" + (prestigio + 2) + ")", sBoton)) Reiniciar(prestigio + 1);
    }

    // ---------- Guardado ----------
    void Guardar()
    {
        if (prueba) return;
        PlayerPrefs.SetString("dinero", dinero.ToString("R"));
        PlayerPrefs.SetString("pagado", pagado.ToString("R"));
        PlayerPrefs.SetFloat("tiempo", tiempoJugado);
        PlayerPrefs.SetInt("ganado", ganado ? 1 : 0);
        PlayerPrefs.SetInt("prestigio", prestigio);
        for (int i = 1; i < 4; i++)
        {
            PlayerPrefs.SetInt("zona" + i, zonas[i] ? 1 : 0);
            PlayerPrefs.SetString("abono" + i, abonado[i].ToString("R"));
        }
        foreach (var u in mejoras) PlayerPrefs.SetInt("up_" + u.id, u.nivel);
        // Lo que queda en la fabrica se guarda como dinero pendiente
        double pendiente = 0;
        foreach (var lista in new[] { carga, bandeja, enCinta }) foreach (var c in lista) pendiente += c.valor * MultValor;
        foreach (var c in colaTrit) pendiente += c.valor * MultValor;
        PlayerPrefs.SetString("pendiente", pendiente.ToString("R"));
        PlayerPrefs.Save();
    }

    static double Leer(string k) { double v; return double.TryParse(PlayerPrefs.GetString(k, "0"), out v) ? v : 0; }

    void Cargar()
    {
        Mejora("fuerza");
        if (prueba) return;
        dinero = Leer("dinero") + Math.Floor(Leer("pendiente"));
        pagado = Leer("pagado");
        tiempoJugado = PlayerPrefs.GetFloat("tiempo", 0);
        ganado = PlayerPrefs.GetInt("ganado", 0) == 1;
        prestigio = PlayerPrefs.GetInt("prestigio", 0);
        for (int i = 1; i < 4; i++)
        {
            zonas[i] = PlayerPrefs.GetInt("zona" + i, 0) == 1;
            abonado[i] = Leer("abono" + i);
        }
        foreach (var u in mejoras) u.nivel = PlayerPrefs.GetInt("up_" + u.id, 0);
    }

    void Reiniciar(int nuevoPrestigio)
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetInt("prestigio", nuevoPrestigio);
        PlayerPrefs.Save();
        var nuevo = new GameObject("Juego");
        foreach (var g in gameObject.scene.GetRootGameObjects()) if (g != nuevo) Destroy(g);
        nuevo.AddComponent<Juego>();
    }

    void OnApplicationQuit() => Guardar();
    void OnApplicationPause(bool p) { if (p && cam != null) Guardar(); }

    // ---------- Sonidos generados ----------
    AudioSource audioS;
    AudioClip sGolpe, sPlof, sPop, sMoneda, sTrit, sExito;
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
