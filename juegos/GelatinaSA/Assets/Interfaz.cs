using System;
using System.Collections.Generic;
using UnityEngine;

// Controles, tienda, pantalla, guardado y sonidos
public partial class Juego
{
    class Up
    {
        public string id, nombre, desc, cat, pide; public int max, nivel, sala; public double baseC, crece; public double[] precios; public bool personal;
        public double CosteCon(int n) => precios != null ? precios[Math.Min(n, precios.Length - 1)] : Math.Floor(baseC * Math.Pow(crece, n));
    }

    readonly List<Up> mejoras = new List<Up>();
    readonly Dictionary<string, Up> porId = new Dictionary<string, Up>();
    // Una categoria solo aparece cuando ya tienes esa herramienta o maquina
    static readonly string[][] Categorias = {
        new[] { "comprar", "Comprar", "" }, new[] { "armas", "Armas", "" }, new[] { "tu", "Tú", "" }, new[] { "objetos", "Objetos", "" }, new[] { "trit", "Trituradora", "" },
        new[] { "cinta", "Cinta", "cinta" }, new[] { "robot", "Recolector", "robot" }, new[] { "cazador", "Cazador", "cazador" },
        new[] { "pulidora", "Pulidora", "pulidora" }, new[] { "agujero", "Agujero", "" }, new[] { "granja", "Gelatinas", "" } };

    Up Mejora(string id) => porId[id];

    void CargarMejoras()
    {
        if (mejoras.Count > 0) return;
        Objeto("reloj", "Más tiempo", "+15 s en cada ronda", 0, 200, 500, 1200, 3000, 8000, 20000, 50000, 120000);
        Objeto("cebo", "Imán de gelatinas", "Junta las cercanas durante 5 s", 0, 1200);
        Objeto("asp", "Aspiradora", "Herramienta: chupa de lejos", 0, 400);
        Objeto("espada", "Espada", "Arma: tajos rápidos en abanico", 0, 900);
        Objeto("escopeta", "Escopeta de sal", "Arma: disparo en cono", 1, 7000);
        Objeto("bomba", "Bombas", "Arma: explotan en grupo", 2, 35000);
        Objeto("sala", "Ampliar la nave", "Más espacio y una especie nueva", 0, 300, 900, 2500, 6000, 15000, 30000, 60000, 110000, 180000, 300000, 500000, 750000, 1100000, 1700000, 2500000);
        Objeto("cinta", "Cinta", "Lleva los cubos al agujero sola", 0, 2000);
        Objeto("trit2", "Trituradora 2", "Otra máquina, más al fondo", 1, 3000);
        Objeto("hueco2", "Agujero 2", "Vende también al fondo", 1, 4000);
        Objeto("robot", "Robot recolector", "Recoge y tritura solo", 1, 6000);
        Objeto("cazador", "Robot cazador", "Aplasta gelatinas solo", 2, 20000);
        Objeto("rayo", "Rayo Tesla", "Herramienta: electrocuta", 2, 30000);
        Objeto("trit3", "Trituradora 3", "Máquina para la zona lejana", 3, 80000);
        Objeto("pulidora", "Pulidora", "Máquina: cubos más caros", 3, 90000);

        A("mazo", "fuerza", "Fuerza", "Más daño por golpe", 45, 12, 1.5);
        A("mazo", "golpe", "Muñeca rápida", "Puedes golpear más seguido", 10, 30, 1.9);
        A("mazo", "tamano", "Mazo gigante", "Golpea a varias gelatinas", 8, 80, 2.4);
        A("tu", "auto", "Golpe continuo", "Mantén pulsado y se hace solo", 1, 2500, 1);
        A("tu", "salud", "Salud", "+25 de vida máxima", 8, 150, 2);
        A("objetos", "vendas", "Vendas", "Curan 50 de vida (tecla V o botón)", 5, 80, 1);
        CrearRarezas();
        A("asp", "aspalcance", "Alcance", "Aspira desde más lejos", 8, 250, 2.0);
        A("asp", "aspboca", "Boca ancha", "Cono más grande", 6, 350, 2.2);
        A("asp", "aspfuerza", "Motor", "Aspira más rápido", 10, 200, 1.9);
        A("rayo", "rayofuerza", "Voltaje", "+38% de daño", 20, 8000, 1.55);
        A("rayo", "rayoalcance", "Antena", "Más alcance", 6, 10000, 2.0);
        A("rayo", "rayocadena", "Arco en cadena", "Salta a otra gelatina", 5, 20000, 2.6);
        A("tu", "correr", "Zapatillas", "Corres más rápido", 10, 40, 2.0);
        A("tu", "mochila", "Mochila", "Cargas 4 más", 25, 20, 1.45);
        A("tu", "manos", "Manos rápidas", "Recoger y tirar más rápido (y aspirar)", 10, 35, 1.9);
        A("tu", "multi", "Agarre múltiple", "+1 cosa cada vez, también al aspirar", 4, 600, 6);
        A("tu", "brazos", "Brazos largos", "Agarras y aspiras desde más lejos", 6, 60, 2.3);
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
        A("agujero", "valor", "Agujero generoso", "+15% de dinero", 60, 90, 1.5);
        A("granja", "poblacion", "Más gelatinas", "+2 gelatinas a la vez", 8, 70, 2.2);
        A("granja", "cria", "Criadero", "Aparecen más rápido", 10, 60, 2.0);
        A("granja", "oro", "Suerte dorada", "Más gelatinas doradas (x10)", 10, 250, 2.1);
        A("cebo", "ceboradio", "Imán potente", "+0,7 m de alcance", 8, 700, 1.8);
        A("cebo", "cebocarga", "Imán veloz", "-5 s de recarga", 6, 900, 2);
        Arma("espada", "filo", "Espada afilada", "+15% de daño", 20, 600, 1.55);
        Arma("espada", "espvel", "Espada ligera", "Tajos más seguidos", 8, 500, 1.9);
        Arma("escopeta", "calibre", "Sal gruesa", "+20% de daño", 20, 4000, 1.55);
        Arma("escopeta", "recarga", "Recarga rápida", "Disparas más seguido", 8, 4000, 1.9);
        Arma("bomba", "polvora", "Pólvora", "+18% de daño", 20, 20000, 1.55);
        Arma("bomba", "onda", "Onda expansiva", "Explosión más grande", 6, 18000, 2.2);
        Arma("bomba", "mecha", "Mecha corta", "Lanzas más seguido", 6, 18000, 2.2);
        // Armas y cuerpo son de cada jugador; la fabrica es de todos
        foreach (var u in mejoras)
        {
            u.personal = u.cat == "mazo" || u.cat == "armas" || u.cat == "asp" || u.cat == "rayo" || u.cat == "tu" || u.cat == "cebo" || u.cat == "objetos" || u.id == "cebo" || Array.IndexOf(IdArma, u.id) > 0
                || u.id == "guante" || u.id == "botas" || u.id == "escudo" || u.id == "vendaje";
            if (u.cat == "asp" || u.cat == "rayo" || u.cat == "cebo") u.pide = u.cat;
        }
    }
    void Arma(string pide, string id, string n, string d, int max, double c, double g)
    {
        A("armas", id, n, d, max, c, g);
        porId[id].pide = pide;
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
        if (u.pide != null && !Tiene(u.pide)) return false;
        foreach (var c in Categorias) if (c[0] == u.cat && c[2] != "" && !Tiene(c[2])) return false;
        return true;
    }

    // Las mejoras se van desbloqueando al avanzar de ronda
    static readonly int[] RondaSala = { 2, 3, 5, 7, 9, 11, 14, 17, 20, 23, 26, 29, 32, 35, 38 };
    int Desbloqueo(Up u)
    {
        if (u.cat == "objetos") return 1;
        if (u.id == "sala") return RondaSala[Math.Min(N(u.id), RondaSala.Length - 1)];
        if (u.cat == "comprar" || u.max == 1) return 1;
        return 2 + N(u.id) * 40 / u.max;
    }

    double Coste(Up u)
    {
        if (u.cat == "mercader") return Math.Max(100, Math.Floor(CuotaDe(ronda) * factorRareza[u.id]));
        if (u.id == "vendas") return Math.Floor(Math.Max(80, CuotaDe(ronda) * 0.08));
        return u.CosteCon(N(u.id));
    }

    // Cada uno paga de su bolsillo
    bool Comprar(Up u, Jugador j = null)
    {
        if (j == null) j = yo;
        actual = j;
        try
        {
            int tope = u.id == "vendas" && Tiene("vendaje") ? 9 : u.max;
            if (fase != Descanso_ && fase != Victoria_ || N(u.id) >= tope || j.dinero < Coste(u) || !Abierta(u) || ronda < Desbloqueo(u)) return false;
            if (u.cat == "mercader" && !SeVende(u.id)) return false;
            j.dinero -= Coste(u);
            if (u.personal && j != yo) j.niveles[u.id] = j.Nivel(u.id) + 1;
            else u.nivel++;
            Sonar(sExito, 0.5f, 1.3f);
            if (u.id == "sala")
            {
                temblor = 0.5f;
                Anunciar(u.nivel == SalaPiso2 ? "¡Se abrió el SEGUNDO PISO! Allá arriba hay gelatinas gigantes" : u.nivel > SalaPiso2 ? "¡El segundo piso creció!" : "¡Nave ampliada! Especie nueva: " + NombreBicho[TiposCon(u.nivel) - 1]);
            }
            else if (u.cat == "comprar") Anunciar((u.personal && red != null ? j.nombre + " compró: " : "¡Nuevo: ") + u.nombre + "!");
        }
        finally { actual = null; }
        ActualizarFabrica();
        Guardar();
        return true;
    }

    // Con la cuota lista se puede cerrar el dia antes (lo decide el anfitrion)
    bool PuedeTerminar => !esInvitado && fase == Jugando_ && vendido >= Cuota && resta > 1 && !DiaDeHorda;
    void TerminarDia() { if (PuedeTerminar) TerminarRonda(); }

    string aviso = "";
    float avisoHasta;
    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 4; }

    // ---------- Controles ----------
    enum Panel { Ninguno, Inicio, Multi, Ajustes, Sala, Descanso, Tienda, Menu, Derrota, Victoria, Construir, Apuesta, Vestuario, Cartas, Vasos, Robots, Mercader }
    Panel panel = Panel.Ninguno;
    string categoria = "comprar";
    bool tactil;
    float sens = 2, tRepetirE, tRepetirGolpe, golpePendiente;
    Vector2 direccion, joyOrigen, joyActual, mirarAntes, toqueInicio;
    float toqueCuando;
    int dedo = -1, dedoMirar = -1, dedoGolpe = -1, dedoE = -1;
    string codigo = "";
    bool verCodigo;
    string CodigoVisible => verCodigo ? red.Codigo : new string('*', red.Codigo.Length);

    static readonly Vector2 BotonGolpe = new Vector2(-135, 570), BotonE = new Vector2(-300, 618), BotonIman = new Vector2(-135, 420), BotonVenda = new Vector2(-135, 300), BotonTerminar = new Vector2(-135, 190);

    void CambiarHerramienta(int h)
    {
        if (!DisponibleH(h) || h == yo.herramienta) return;
        yo.herramienta = h;
        animGolpe = 0;
        Sonar(sPop, 0.4f, 0.7f);
    }

    void SiguienteHerramienta()
    {
        for (int k = 1; k < IdArma.Length; k++)
            if (DisponibleH((yo.herramienta + k) % IdArma.Length)) { CambiarHerramienta((yo.herramienta + k) % IdArma.Length); return; }
    }

    void LeerControles(float dt)
    {
        if (!esInvitado) { Array.Clear(yo.cuenta, 0, yo.cuenta.Length); foreach (var c in yo.carga) yo.cuenta[Clase(c)]++; }
        direccion = Vector2.zero;
        yo.usando = false;
        if (!prueba && !EnCortina && Input.GetKeyDown(KeyCode.Escape)) Escape();
        if (!prueba) Atajos();
        if (!jugando) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; }

        // En la fabrica solo te mueves durante la ronda; en la ciudad, cuando no hay un menu abierto
        ActualizarObjetivo();
        if (prueba) { direccion = Bot(); return; }

        // Las teclas 1 a 6 siguen el orden de las ranuras que tienes
        for (int i = 0, fila = 0; i < IdArma.Length; i++)
            if (DisponibleH(i)) { if (Input.GetKeyDown(KeyCode.Alpha1 + fila)) CambiarHerramienta(i); fila++; }
        if (!tactil && Input.mouseScrollDelta.y != 0 && panel == Panel.Ninguno) SiguienteHerramienta();

        bool libre = panel == Panel.Ninguno && !EnCortina;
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
                yo.usando = mantiene && (yo.herramienta == 1 || yo.herramienta == 2);
                if (mantiene && (yo.herramienta >= 3 || Tiene("auto"))) golpePendiente = 0.05f;
                if (Input.GetKey(KeyCode.E)) TeclaE(Input.GetKeyDown(KeyCode.E));
            }
        }
        if (!libre) { dedo = dedoMirar = dedoGolpe = dedoE = -1; return; }

        float x = 0, y = 0;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1;
        direccion = new Vector2(x, y);
        if (Input.GetKeyDown(KeyCode.Q)) UsarIman();
        if (Input.GetKeyDown(KeyCode.V)) UsarVendas();
        if (Input.GetKeyDown(KeyCode.C)) verCodigo = !verCodigo;
        if (Input.GetKeyDown(KeyCode.T)) TerminarDia();
        if (tactil) Tocar();
        if (golpePendiente > 0) { golpePendiente -= dt; Atacar(); }
    }

    void Escape()
    {
        if (enCiudad) { if (panel == Panel.Construir) panel = Panel.Ninguno; else Transicion("De vuelta a la fábrica", SalirCiudad); }
        else if (panel == Panel.Cartas) Pararse();
        else if (panel == Panel.Apuesta || panel == Panel.Vestuario || panel == Panel.Vasos || panel == Panel.Robots) panel = Panel.Ninguno;
        else if (panel == Panel.Mercader) panel = Panel.Descanso;
        else if (panel == Panel.Tienda) panel = fase == Victoria_ ? Panel.Victoria : Panel.Descanso;
        else if (panel == Panel.Ajustes) panel = volverAjustes;
        else if (panel == Panel.Multi) panel = Panel.Inicio;
        else if (panel == Panel.Menu) panel = Panel.Ninguno;
        else if (panel == Panel.Ninguno && fase == Jugando_) panel = Panel.Menu;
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
                if (!enCiudad && Vector2.Distance(p, new Vector2(W + BotonGolpe.x, BotonGolpe.y)) < 82) { dedoGolpe = t.fingerId; mirarAntes = t.position; golpePendiente = 0.25f; }
                else if (Tiene("cebo") && !enCiudad && Vector2.Distance(p, new Vector2(W + BotonIman.x, BotonIman.y)) < 56) UsarIman();
                else if (porId["vendas"].nivel > 0 && !enCiudad && Vector2.Distance(p, new Vector2(W + BotonVenda.x, BotonVenda.y)) < 50) UsarVendas();
                else if (PuedeTerminar && Vector2.Distance(p, new Vector2(W + BotonTerminar.x, BotonTerminar.y)) < 56) TerminarDia();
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
        yo.usando = sigueGolpe && (yo.herramienta == 1 || yo.herramienta == 2);
        if (sigueGolpe && (yo.herramienta >= 3 || Tiene("auto"))) golpePendiente = 0.05f;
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
        giroX = Mathf.Clamp(giroX - (invertirY ? -dy : dy), -55, 75);
    }

    // ---------- Que hara la E ----------
    int objTipo, objId; // 0 nada, 1 recoger, 2 depositar o pagar
    string objTexto = "", objBoton = "E";

    IEnumerable<Cosa> Recogibles()
    {
        foreach (var c in suelo) yield return c;
        if (!esInvitado) foreach (var t in trits) foreach (var c in t.bandeja) yield return c;
    }

    int Llevo(bool cubos) { int n = 0; for (int i = cubos ? 1 : 0; i < NumTipos * 2; i += 2) n += yo.cuenta[i]; return n; }

    void ActualizarObjetivo()
    {
        objTipo = 0; objTexto = ""; objBoton = "E";
        if (enCiudad) { if (parcela >= 0) { objTipo = 3; objBoton = "CONSTRUIR"; } return; }
        if (fase != Jugando_) return;
        if (enPatio) { ObjetivoPatio(); return; }
        if (enCasino)
        {
            int asiento = AsientoLibre();
            if (asiento >= 0 && Angulo(yo, PosMesaCartas) < 70) { objTipo = 7; objId = asiento; objBoton = "SENTARSE"; objTexto = "Sentarse a jugar blackjack"; return; }
            if (Plano(PosMesaVasos, yo.pos) < 2.4f && Angulo(yo, PosMesaVasos) < 50) { objTipo = 8; objBoton = "JUGAR"; objTexto = "Jugar a los 3 vasos"; return; }
            foreach (var m in tragamonedas)
                if (m.gameObject.activeSelf && Plano(m.position, yo.pos) < 2.3f && Angulo(yo, m.position) < 45) { objTipo = 5; objBoton = "APOSTAR"; objTexto = "Jugar en la tragamonedas"; return; }
            if (Plano(CasinoCentro, yo.pos) < 2.4f && Angulo(yo, CasinoCentro) < 60) { objTipo = 4; objBoton = "SALIR"; objTexto = "Volver a la fábrica"; }
            return;
        }
        if (Plano(PosPuerta, yo.pos) < 2.6f && Angulo(yo, PosPuerta) < 45) { objTipo = 4; objBoton = "ENTRAR"; objTexto = "Entrar al casino"; return; }
        if (Plano(PosVestuario, yo.pos) < 2.8f && Angulo(yo, PosVestuario + Vector3.right * 2) < 55) { objTipo = 6; objBoton = "ROPA"; objTexto = "Cambiarte de ropa"; return; }
        if (NumRobots + NumCazadores > 0 && Plano(PosConsola, yo.pos) < 2.6f && Angulo(yo, PosConsola) < 50) { objTipo = 9; objBoton = "ROBOTS"; objTexto = "Dar tareas a los robots"; return; }
        int puerta = PuertaActiva;
        if (puerta >= 0 && Plano(PosPuertaPatio(puerta), yo.pos) < 2.6f && Angulo(yo, PosPuertaPatio(puerta)) < 50) { objTipo = 10; objBoton = "ENTRAR"; objTexto = NombrePatio[puerta] + " (hasta el día " + PlazoPatio(puerta) + ")"; return; }
        Cosa cosa = null;
        float mejorCosa = 30;
        foreach (var c in Recogibles())
        {
            if (Plano(c.t.position, yo.pos) > Brazos) continue;
            float a = Vector3.Angle(cam.transform.forward, c.t.position + Vector3.up * 0.2f - cam.transform.position);
            if (a < mejorCosa) { mejorCosa = a; cosa = c; }
        }
        if (cosa != null)
        {
            // De una pila siempre sale el de mas arriba
            var base_ = cosa.t.position;
            foreach (var c in Recogibles()) if (Plano(c.t.position, base_) < 0.25f && c.t.position.y > cosa.t.position.y + 0.05f) cosa = c;
        }
        else
        {
            // Sin apuntar a ninguna: la mas alta que tengas delante
            foreach (var c in Recogibles())
                if (Plano(c.t.position, yo.pos) < Brazos && Angulo(yo, c.t.position) < 70 && (cosa == null || c.t.position.y > cosa.t.position.y + 0.05f)) cosa = c;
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
        if (objTipo == 3) { if (nueva) panel = Panel.Construir; }
        else if (objTipo == 4) { if (nueva) Transicion(enCasino ? "De vuelta a la fábrica" : "Casino", () => { if (enCasino) SalirCasino(); else if (fase == Jugando_) EntrarCasino(); }); }
        else if (objTipo == 6) { if (nueva) panel = Panel.Vestuario; }
        else if (objTipo == 5) { if (nueva) { panel = Panel.Apuesta; girando = -10; } }
        else if (objTipo == 7) { if (nueva) Sentarse(objId); }
        else if (objTipo == 8) { if (nueva) { panel = Panel.Vasos; vasosDesde = -1000; } }
        else if (objTipo == 9) { if (nueva) panel = Panel.Robots; }
        else if (objTipo == 10) { if (nueva) Transicion(NombrePatio[PuertaActiva], () => { if (fase == Jugando_) EntrarPatio(); }); }
        else if (objTipo == 11) { if (nueva) UsarPatio(); }
        else if (objTipo == 1) PedirAgarrar(objId);
        else PedirDepositar(objId);
    }

    float Escala => Screen.height / 720f;
    float W => Screen.width / Escala;
    int NumHerramientas { get { int n = 0; for (int i = 0; i < IdArma.Length; i++) if (DisponibleH(i)) n++; return n; } }
    Rect Ranura(int fila) => new Rect(W / 2 - NumHerramientas * 47 + fila * 94, 624, 86, 86);

    bool SobreInterfaz(Vector2 p)
    {
        if (p.y < 90 && p.x > W - 100) return true;
        for (int i = 0; i < NumHerramientas; i++) if (Ranura(i).Contains(p)) return true;
        return false;
    }

    // ---------- Pantalla ----------
    readonly Dictionary<int, Texture2D> iconos = new Dictionary<int, Texture2D>();

    void CrearIconos()
    {
        for (int i = 0; i < NumTipos; i++)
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
        for (int h = 3; h < 6; h++)
        {
            raiz = Grupo("Icono", Vector3.zero);
            ModeloArma(h, raiz);
            iconos[109 + h] = Icono(raiz, Color.white, new Vector3(1, -0.2f, 0.5f), h == 3 ? 38 : 0);
        }
        iconos[111] = Icono(ModeloGelatina(Hex(0xffc425), Vector3.zero), Hex(0xffc425), new Vector3(0.2f, -0.8f, 0.6f));
        foreach (bool caz in new[] { false, true })
        {
            raiz = Grupo("Icono", Vector3.zero);
            ModeloRobot(raiz, caz);
            iconos[caz ? 104 : 103] = Icono(raiz, Color.white, new Vector3(-0.4f, -0.35f, -1));
        }
        CrearCiudad();
        iconos[105] = Icono(ModeloEdificio(1, 1), Color.cyan, new Vector3(0.5f, -0.4f, 1));
        for (int i = 1; i <= 5; i++) iconos[105 + i] = Icono(ModeloEdificio(i, 1), Color.cyan, new Vector3(0.5f, -0.4f, 1));
        ciudadRaiz.gameObject.SetActive(false);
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
        var rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        camara.targetTexture = rt;
        camara.Render();
        var antes = RenderTexture.active;
        RenderTexture.active = rt;
        var foto = new Texture2D(256, 256, TextureFormat.RGBA32, true);
        foto.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
        foto.Apply();
        RenderTexture.active = antes;
        camara.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        DestroyImmediate(camara.gameObject);
        DestroyImmediate(modelo.gameObject);
        return foto;
    }

    // ---------- Guardado ----------
    // Se guarda entre rondas: salir a media ronda la empieza de nuevo
    void Guardar()
    {
        if (prueba || esInvitado || fase == Jugando_) return;
        PlayerPrefs.SetString("v4_dinero", yo.dinero.ToString("R"));
        PlayerPrefs.SetFloat("v4_tiempo", tiempoJugado);
        PlayerPrefs.SetInt("v4_ganado", ganado ? 1 : 0);
        // Tras una derrota lo guardado es empezar otra vez
        PlayerPrefs.SetInt("v4_ronda", fase == Derrota_ ? 1 : ronda);
        PlayerPrefs.SetInt("v4_mejor", mejorRonda);
        PlayerPrefs.SetString("v4_ciudad", new string(ciudad));
        PlayerPrefs.SetInt("v4_patios", fase == Derrota_ ? 0 : patiosHechos + patiosFallados * 16);
        PlayerPrefs.SetString("v4_modos", string.Join("", Array.ConvertAll(modosRobot, x => x.ToString())) + string.Join("", Array.ConvertAll(modosCaz, x => x.ToString())));
        PlayerPrefs.SetString("v4_deuda", (fase == Derrota_ ? 0 : deuda).ToString("R"));
        PlayerPrefs.SetInt("v4_prestado", fase != Derrota_ && prestado ? 1 : 0);
        foreach (var u in mejoras) PlayerPrefs.SetInt("v4_up_" + u.id, fase == Derrota_ ? 0 : u.nivel);
        if (fase == Derrota_) PlayerPrefs.SetString("v4_dinero", "0");
        PlayerPrefs.Save();
    }

    static double Leer(string k) { double v; return double.TryParse(PlayerPrefs.GetString(k, "0"), out v) ? v : 0; }

    void Cargar()
    {
        if (prueba) return;
        dinero = Leer("v4_dinero");
        tiempoJugado = PlayerPrefs.GetFloat("v4_tiempo", 0);
        ganado = PlayerPrefs.GetInt("v4_ganado", 0) == 1;
        deuda = Leer("v4_deuda");
        prestado = PlayerPrefs.GetInt("v4_prestado", 0) == 1;
        ronda = PlayerPrefs.GetInt("v4_ronda", 1);
        mejorRonda = PlayerPrefs.GetInt("v4_mejor", 1);
        var guardada = PlayerPrefs.GetString("v4_ciudad", "");
        if (guardada.Length == 25) guardada.CopyTo(0, ciudad, 0, 25);
        foreach (var u in mejoras) u.nivel = PlayerPrefs.GetInt("v4_up_" + u.id, 0);
        int patios = PlayerPrefs.GetInt("v4_patios", 0);
        patiosHechos = patios % 16;
        patiosFallados = patios / 16;
        var modos = PlayerPrefs.GetString("v4_modos", "");
        for (int i = 0; i < modos.Length && i < 11; i++) { if (i < 6) modosRobot[i] = modos[i] - '0'; else modosCaz[i - 6] = modos[i] - '0'; }
    }

    bool muerto;
    void Reiniciar()
    {
        red?.Cerrar();
        red = null;
        muerto = true;
        var nuevo = new GameObject("Juego");
        foreach (var g in gameObject.scene.GetRootGameObjects()) if (g != nuevo) Destroy(g);
        nuevo.AddComponent<Juego>().estadoRed = estadoRed;
    }

    void OnApplicationQuit() { if (jugando) Guardar(); red?.Cerrar(); }
    void OnApplicationPause(bool p) { if (p && cam != null && !muerto && jugando) Guardar(); }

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
