using System;
using System.Collections.Generic;
using UnityEngine;

// Controles, tienda, interfaz, sonidos y guardado
public partial class Juego
{
    class Up
    {
        public string id, nombre, desc, cat, requiere; public int max, nivel; public double baseC, crece; public double[] precios;
        public double Coste => precios != null ? precios[Math.Min(nivel, precios.Length - 1)] : Math.Floor(baseC * Math.Pow(crece, nivel));
    }

    readonly List<Up> mejoras = new List<Up>();
    readonly Dictionary<string, Up> porId = new Dictionary<string, Up>();
    // Una categoria solo aparece cuando ya tienes esa herramienta o maquina
    static readonly string[][] Categorias = {
        new[] { "comprar", "Comprar", "" }, new[] { "mazo", "Mazo", "" }, new[] { "asp", "Aspiradora", "asp" },
        new[] { "rayo", "Rayo Tesla", "rayo" }, new[] { "tu", "Tú", "" }, new[] { "trit", "Trituradora", "" },
        new[] { "cinta", "Cinta", "cinta" }, new[] { "robot", "Robots", "robot" }, new[] { "agujero", "Agujero", "" },
        new[] { "granja", "Gelatinas", "" } };

    Up Mejora(string id) => porId[id];

    void CargarMejoras()
    {
        if (mejoras.Count > 0) return;
        Objeto("asp", "Aspiradora", "Herramienta: chupa gelatinas y cubos de lejos", 1, 300);
        Objeto("cinta", "Cinta transportadora", "Máquina: lleva los cubos al agujero sola", 1, 800);
        Objeto("robot", "Robot recolector", "Máquina: recoge gelatinas y las tritura", 1, 1500);
        Objeto("rayo", "Rayo Tesla", "Herramienta: electrocuta a distancia", 1, 6000);
        Objeto("sala", "Ampliar la nave", "Más espacio y un tipo nuevo de gelatina", 3, 250, 3000, 22000);

        A("mazo", "fuerza", "Fuerza", "Más daño por golpe", 25, 10, 1.55);
        A("mazo", "golpe", "Velocidad de golpe", "Golpeas más seguido", 12, 20, 1.75);
        A("mazo", "tamano", "Mazo gigante", "Golpea a varias gelatinas", 8, 60, 2.2);
        A("asp", "aspalcance", "Alcance", "Aspira desde más lejos", 8, 120, 1.8);
        A("asp", "aspboca", "Boca ancha", "Aspira en un cono más grande", 6, 180, 2.0);
        A("asp", "aspfuerza", "Motor", "Aspira más rápido", 8, 100, 1.8);
        A("rayo", "rayofuerza", "Voltaje", "+40% de daño", 20, 1500, 1.55);
        A("rayo", "rayoalcance", "Antena", "Más alcance", 6, 2000, 1.9);
        A("rayo", "rayocadena", "Arco en cadena", "Salta a otra gelatina", 5, 4000, 2.4);
        A("tu", "correr", "Zapatillas", "Corres más rápido", 10, 25, 1.8);
        A("tu", "mochila", "Mochila", "Cargas 4 más", 20, 15, 1.5);
        A("tu", "iman", "Imán", "Recoges desde más lejos al pasar", 8, 40, 2.0);
        A("trit", "trit", "Cuchillas", "Trituras más rápido", 12, 30, 1.7);
        A("trit", "doble", "Doble cubo", "+8% de sacar 2 cubos", 10, 120, 1.9);
        A("cinta", "cintavel", "Motor de cinta", "Cinta más rápida", 6, 900, 2.2);
        A("robot", "robotvel", "Orugas", "Robots más rápidos", 8, 700, 1.9);
        A("robot", "robotcarga", "Brazos", "Cada robot carga 2 más", 8, 900, 2.0);
        A("robot", "masrobots", "Otro robot", "Un ayudante más", 5, 2500, 2.6);
        A("agujero", "valor", "Agujero generoso", "+20% de dinero", 40, 50, 1.5);
        A("granja", "poblacion", "Más gelatinas", "+2 de cada tipo", 8, 40, 1.9);
        A("granja", "cria", "Criadero", "Aparecen más rápido", 10, 35, 1.8);
        A("granja", "oro", "Suerte dorada", "Más gelatinas doradas (x10)", 10, 150, 1.9);
    }
    void Objeto(string id, string n, string d, int max, params double[] precios)
    {
        var u = new Up { id = id, nombre = n, desc = d, cat = "comprar", max = max, precios = precios };
        mejoras.Add(u); porId[id] = u;
    }
    void A(string cat, string id, string n, string d, int max, double c, double g)
    {
        var u = new Up { id = id, nombre = n, desc = d, cat = cat, max = max, baseC = c, crece = g };
        mejoras.Add(u); porId[id] = u;
    }

    int NumRobots => Tiene("robot") ? 1 + N("masrobots") : 0;

    bool Comprar(Up u)
    {
        if (u.nivel >= u.max || dinero < u.Coste) return false;
        dinero -= u.Coste;
        u.nivel++;
        Sonar(sExito, 0.5f, 1.3f);
        if (u.id == "sala")
        {
            ConstruirSala();
            temblor = 0.5f;
            Avisar("¡Nave ampliada! Llegaron las gelatinas " + NombreBicho[u.nivel]);
        }
        if (u.id == "asp") { Avisar("¡Aspiradora! Cambia de herramienta con " + (tactil ? "el botón" : "2")); CambiarHerramienta(1); }
        if (u.id == "rayo") { Avisar("¡Rayo Tesla!"); CambiarHerramienta(2); }
        if (u.id == "cinta") Avisar("Cinta instalada: los cubos van solos al agujero");
        if (u.id == "robot") Avisar("¡Tu primer robot está trabajando!");
        Guardar();
        return true;
    }

    string aviso = "";
    float avisoHasta;
    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 4; }

    // ---------- Controles ----------
    enum Panel { Ninguno, Tienda, Menu, Victoria }
    Panel panel = Panel.Ninguno;
    string categoria = "comprar";
    bool tactil, enTienda, borrarSeguro;
    float sens = 2;
    Vector2 direccion, joyOrigen, joyActual, mirarAntes, scroll;
    int dedo = -1, dedoMirar = -1;

    void LeerControles()
    {
        bool cerca = Plano(yo, PosTienda + new Vector3(0, 0, 1.2f)) < 1.1f;
        if (cerca && !enTienda && !prueba) panel = Panel.Tienda;
        if (!cerca && enTienda && panel == Panel.Tienda) panel = Panel.Ninguno;
        enTienda = cerca;

        direccion = Vector2.zero;
        if (prueba) { direccion = Bot(); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) panel = panel == Panel.Ninguno ? Panel.Menu : Panel.Ninguno;
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) CambiarHerramienta(i);
        if (!tactil && Input.mouseScrollDelta.y != 0 && panel == Panel.Ninguno) SiguienteHerramienta();

        bool libre = panel == Panel.Ninguno;
        if (!tactil)
        {
            Cursor.lockState = libre ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !libre;
        }
        if (panel == Panel.Menu || panel == Panel.Victoria) { dedo = dedoMirar = -1; return; }

        float x = 0, y = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1;
        direccion = new Vector2(x, y);
        if (!tactil)
        {
            if (libre && Cursor.lockState == CursorLockMode.Locked) Mirar(Input.GetAxisRaw("Mouse X") * sens, Input.GetAxisRaw("Mouse Y") * sens);
            return;
        }

        // Izquierda: joystick flotante. Derecha: mirar.
        bool sigueMover = false, sigueMirar = false;
        foreach (var t in Input.touches)
        {
            if (t.phase == TouchPhase.Began && !SobreInterfaz(t.position))
            {
                if (dedo < 0 && t.position.x < Screen.width * 0.4f) { dedo = t.fingerId; joyOrigen = joyActual = t.position; }
                else if (dedoMirar < 0) { dedoMirar = t.fingerId; mirarAntes = t.position; }
            }
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
            if (t.fingerId == dedo) { joyActual = t.position; sigueMover = true; }
            if (t.fingerId == dedoMirar)
            {
                var d = (t.position - mirarAntes) / Screen.height * 90 * sens;
                Mirar(d.x, d.y);
                mirarAntes = t.position;
                sigueMirar = true;
            }
        }
        if (!sigueMirar) dedoMirar = -1;
        if (!sigueMover) dedo = -1;
        else direccion = Vector2.ClampMagnitude((joyActual - joyOrigen) / (Screen.height * 0.1f), 1);
    }

    void Mirar(float dx, float dy)
    {
        giroY += dx;
        giroX = Mathf.Clamp(giroX - dy, -55, 70);
    }

    void SiguienteHerramienta()
    {
        for (int k = 1; k < 3; k++)
            if (Disponible((herramienta + k) % 3)) { CambiarHerramienta((herramienta + k) % 3); return; }
    }

    float Escala => Screen.height / 720f;
    float W => Screen.width / Escala;
    Rect RPanel => new Rect(W / 2 - 440, 112, 880, 596);
    Rect RCambiar => new Rect(W - 250, 590, 230, 84);

    bool SobreInterfaz(Vector2 pantalla)
    {
        var p = new Vector2(pantalla.x / Escala, 720 - pantalla.y / Escala);
        return p.y < 110 && p.x > W - 330 || panel == Panel.Tienda && RPanel.Contains(p) || RCambiar.Contains(p) && (Tiene("asp") || Tiene("rayo"));
    }

    // ---------- Interfaz ----------
    GUIStyle sTexto, sBoton, sGrande, sCentro, sChico, sDinero;
    static readonly Color Panel_ = new Color(0.08f, 0.09f, 0.14f, 0.85f);
    static readonly string[] NombreArma = { "Mazo", "Aspiradora", "Rayo Tesla" };

    void Estilos()
    {
        if (sTexto != null) return;
        sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
        sTexto.normal.textColor = Color.white;
        sChico = new GUIStyle(sTexto) { fontSize = 18, fontStyle = FontStyle.Normal };
        sDinero = new GUIStyle(sTexto) { fontSize = 38 };
        sCentro = new GUIStyle(sTexto) { alignment = TextAnchor.MiddleCenter };
        sGrande = new GUIStyle(sCentro) { fontSize = 40 };
        sBoton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
    }

    void Fondo(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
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
        if (v.z <= 0.3f) return;
        Sombra(new Rect(v.x / Escala - 250, 720 - v.y / Escala - 18, 500, 36), s, sCentro, c);
    }

    // Marca hacia donde ir; si esta fuera de la vista se pega al borde
    void Guia(Vector3 p, string s)
    {
        var v = cam.transform.InverseTransformPoint(p);
        float x, y = 150;
        var w = cam.WorldToScreenPoint(p);
        if (v.z > 0 && w.x > 0 && w.x < Screen.width) { x = w.x / Escala; y = Mathf.Clamp(720 - w.y / Escala - 50, 130, 560); }
        else { x = v.x < 0 ? 150 : W - 150; y = 360; s = v.x < 0 ? "<<  " + s : s + "  >>"; }
        Fondo(new Rect(x - 125, y - 20, 250, 40), new Color(0.85f, 0.6f, 0.05f, 0.9f));
        Sombra(new Rect(x - 125, y - 20, 250, 40), s, sCentro, Color.white);
    }

    void OnGUI()
    {
        if (cam == null) return;
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));

        if (panel == Panel.Ninguno)
        {
            Mundo(PosTrit + Vector3.up * 2.8f, "TRITURADORA" + (colaTrit.Count > 0 ? " (" + colaTrit.Count + ")" : ""), Color.white);
            Mundo(PosAgujero + Vector3.up * 2.85f, "AGUJERO $", Color.white);
            Mundo(PosTienda + Vector3.up * 3.25f, "TIENDA", new Color(0.6f, 0.95f, 1f));
            if (!ganado) Mundo(PosChancho + Vector3.up * 3.1f, "DON CHANCHO: debes $" + Num(Deuda - pagado), new Color(1f, 0.85f, 0.4f));
            foreach (var b in bichos)
                if (b.hp < b.max)
                {
                    var v = cam.WorldToScreenPoint(b.t.position + Vector3.up * 1.55f);
                    if (v.z <= 0.3f) continue;
                    v /= Escala;
                    Fondo(new Rect(v.x - 35, 720 - v.y, 70, 9), Panel_);
                    Fondo(new Rect(v.x - 34, 721 - v.y, 68 * (float)(b.hp / b.max), 7), new Color(1f, 0.35f, 0.3f));
                }
            foreach (var t in carteles) Mundo(t.p, t.s, t.c);
            // Mira
            Fondo(new Rect(W / 2 - 3, 357, 6, 6), new Color(1, 1, 1, 0.8f));
        }

        Fondo(new Rect(12, 12, 330, 100), Panel_);
        Sombra(new Rect(26, 16, 320, 50), "$ " + Num(dinero), sDinero, new Color(0.5f, 1f, 0.5f));
        bool llena = carga.Count >= Capacidad;
        Sombra(new Rect(26, 66, 320, 30), "Mochila " + carga.Count + "/" + Capacidad + (llena ? "  ¡LLENA!" : ""), sTexto, llena ? new Color(1f, 0.5f, 0.3f) : Color.white);
        Fondo(new Rect(26, 98, 300 * Mathf.Min(1, carga.Count / (float)Capacidad), 7), llena ? new Color(1f, 0.5f, 0.3f) : new Color(0.3f, 0.8f, 1f));
        if (!ganado)
        {
            var r = new Rect(W / 2 - 150, 14, 300, 34);
            Fondo(r, Panel_);
            Fondo(new Rect(r.x + 3, r.y + 3, 294 * (float)(pagado / Deuda), 28), new Color(0.85f, 0.6f, 0.1f));
            Sombra(r, "Deuda pagada " + (int)(pagado * 100 / Deuda) + "%", sCentro, Color.white);
        }
        if (GUI.Button(new Rect(W - 312, 14, 150, 66), tactil ? "TIENDA" : "TIENDA [T]", sBoton)) panel = panel == Panel.Tienda ? Panel.Ninguno : Panel.Tienda;
        if (GUI.Button(new Rect(W - 150, 14, 138, 66), tactil ? "MENÚ" : "MENÚ [Esc]", sBoton)) { panel = panel == Panel.Menu ? Panel.Ninguno : Panel.Menu; borrarSeguro = false; }

        if (panel == Panel.Ninguno)
        {
            if (Tiene("asp") || Tiene("rayo"))
            {
                if (tactil) { if (GUI.Button(RCambiar, NombreArma[herramienta] + "\n(cambiar)", sBoton)) SiguienteHerramienta(); }
                else
                {
                    Fondo(RCambiar, Panel_);
                    int fila = 0;
                    for (int i = 0; i < 3; i++)
                        if (Disponible(i)) Sombra(new Rect(RCambiar.x + 14, RCambiar.y + 2 + 27 * fila++, 220, 28), "[" + (i + 1) + "] " + NombreArma[i], sTexto, i == herramienta ? new Color(1f, 0.8f, 0.2f) : Color.white);
                }
            }
            bool gel = carga.Exists(c => !c.cubo), cubos = carga.Exists(c => c.cubo);
            if (llena && gel) Guia(PosTrit + Vector3.up * 2.2f, "A LA TRITURADORA");
            else if (cubos) Guia(PosAgujero + Vector3.up * 2.2f, "AL AGUJERO");
            else if (bandeja.Count >= 4 && !Tiene("cinta") && !gel) Guia(SalidaTrit + Vector3.up * 1.2f, "RECOGE CUBOS");
            Sombra(new Rect(0, 678, W, 36), Pista(), sCentro, Color.white);
            if (Time.time < avisoHasta) Sombra(new Rect(0, 130, W, 50), aviso, sCentro, new Color(1f, 0.9f, 0.4f));
            if (tactil && dedo >= 0)
            {
                var a = new Vector2(joyOrigen.x / Escala, 720 - joyOrigen.y / Escala);
                var k = a + new Vector2(direccion.x, -direccion.y) * 70;
                Fondo(new Rect(a.x - 72, a.y - 72, 144, 144), new Color(1, 1, 1, 0.15f));
                Fondo(new Rect(k.x - 30, k.y - 30, 60, 60), new Color(1, 1, 1, 0.6f));
            }
        }
        if (panel == Panel.Tienda) Tienda();
        if (panel == Panel.Menu) MenuPausa();
        if (panel == Panel.Victoria) Victoria();
    }

    string Pista()
    {
        bool gel = carga.Exists(c => !c.cubo), cubos = carga.Exists(c => c.cubo);
        if (carga.Count >= Capacidad && gel) return "Mochila llena: acércate a la TRITURADORA";
        if (cubos) return "Acércate al AGUJERO para tirar los cubos";
        if (bandeja.Count > 0 && !Tiene("cinta") && !gel) return "Recoge los cubos en la bandeja de la trituradora";
        if (gel) return "Aplasta más o lleva las gelatinas a la TRITURADORA";
        return "Mira una gelatina de cerca: la herramienta actúa sola";
    }

    void Tienda()
    {
        var r = RPanel;
        Fondo(r, new Color(0.08f, 0.09f, 0.14f, 0.97f));
        float y = r.y + 10;
        bool visible = false;
        foreach (var c in Categorias)
        {
            if (c[2] != "" && !Tiene(c[2])) continue;
            visible |= c[0] == categoria;
            GUI.backgroundColor = c[0] == categoria ? new Color(1f, 0.75f, 0.2f) : Color.white;
            if (GUI.Button(new Rect(r.x + 10, y, 190, 52), c[1], sBoton)) { categoria = c[0]; scroll = Vector2.zero; }
            y += 58;
        }
        if (!visible) categoria = "comprar";
        GUI.backgroundColor = Color.white;
        if (GUI.Button(new Rect(r.xMax - 70, r.y + 10, 60, 52), "X", sBoton)) panel = Panel.Ninguno;
        Sombra(new Rect(r.x + 220, r.y + 20, 500, 34), categoria == "comprar" ? "Herramientas, máquinas y ampliaciones" : "Mejoras", sTexto, new Color(1f, 0.8f, 0.3f));

        var lista = mejoras.FindAll(u => u.cat == categoria && !(u.cat == "comprar" && u.nivel >= u.max));
        if (lista.Count == 0) Sombra(new Rect(r.x + 220, r.y + 120, 640, 40), "¡Ya compraste todo!", sCentro, Color.white);
        y = r.y + 74;
        foreach (var u in lista)
        {
            var fila = new Rect(r.x + 214, y, r.width - 224, 96);
            Fondo(fila, new Color(1, 1, 1, 0.08f));
            string nivel = u.cat != "comprar" ? "  Nv " + u.nivel + "/" + u.max : u.max > 1 ? "  " + (u.nivel + 1) + "/" + u.max : "";
            Sombra(new Rect(fila.x + 14, fila.y + 16, 450, 30), u.nombre + nivel, sTexto, Color.white);
            Sombra(new Rect(fila.x + 14, fila.y + 52, 450, 30), u.desc, sChico, new Color(0.8f, 0.85f, 0.95f));
            bool tope = u.nivel >= u.max;
            GUI.enabled = !tope && dinero >= u.Coste;
            GUI.backgroundColor = GUI.enabled ? new Color(0.4f, 1f, 0.4f) : Color.white;
            if (GUI.Button(new Rect(fila.xMax - 170, fila.y + 14, 158, 68), tope ? "MÁXIMO" : "$" + Num(u.Coste), sBoton)) Comprar(u);
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
            y += 102;
        }
    }

    void MenuPausa()
    {
        var r = new Rect(W / 2 - 260, 110, 520, 500);
        Fondo(r, Panel_);
        Sombra(new Rect(r.x, r.y + 20, r.width, 56), "GELATINA S.A.", sGrande, new Color(0.5f, 1f, 0.5f));
        Sombra(new Rect(r.x, r.y + 90, r.width, 30), tactil ? "Izquierda: moverte   Derecha: mirar" : "WASD: moverte   Ratón: mirar   T: tienda", sCentro, Color.white);
        Sombra(new Rect(r.x, r.y + 136, r.width, 30), "Sensibilidad", sCentro, Color.white);
        float antes = sens;
        sens = GUI.HorizontalSlider(new Rect(r.x + 100, r.y + 180, 320, 30), sens, 0.5f, 5);
        if (sens != antes) PlayerPrefs.SetFloat("sens", sens);
        if (GUI.Button(new Rect(r.x + 100, r.y + 228, 320, 60), "Seguir jugando", sBoton)) panel = Panel.Ninguno;
        if (GUI.Button(new Rect(r.x + 100, r.y + 306, 320, 60), borrarSeguro ? "¿Seguro? Toca otra vez" : "Borrar partida", sBoton))
        {
            if (borrarSeguro) Reiniciar(0); else borrarSeguro = true;
        }
        if (!tactil && GUI.Button(new Rect(r.x + 100, r.y + 384, 320, 60), "Salir", sBoton)) { Guardar(); Application.Quit(); }
    }

    void Victoria()
    {
        var r = new Rect(W / 2 - 320, 150, 640, 400);
        Fondo(r, Panel_);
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
        if (prueba) return;
        sens = PlayerPrefs.GetFloat("sens", 2);
        dinero = Leer("dinero") + Math.Floor(Leer("pendiente"));
        pagado = Leer("pagado");
        tiempoJugado = PlayerPrefs.GetFloat("tiempo", 0);
        ganado = PlayerPrefs.GetInt("ganado", 0) == 1;
        prestigio = PlayerPrefs.GetInt("prestigio", 0);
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
