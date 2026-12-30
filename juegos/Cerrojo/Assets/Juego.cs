using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using UnityEngine;

// Cerrojo: cada jugador en su celda, pasando cosas por las trampillas para salir todos juntos.
// El anfitrion manda sobre el estado; los invitados piden acciones.
public partial class Juego : MonoBehaviour
{
    enum Pantalla { Carga, Inicio, Practica, Unirse, Opciones, Lobby, Juego, Final }

    class Otro
    {
        public Red.Conexion con; public string nombre = "Jugador"; public int celda = -1, verCelda = -1;
        public Vector3 pos; public float giro; public Transform avatar; public Muneco muneco; public TextMesh cartel;
    }

    Pantalla pantalla = Pantalla.Carga, volverDeOpciones = Pantalla.Inicio;
    Red red;
    bool invitado, enLinea;
    readonly Dictionary<int, Otro> otros = new Dictionary<int, Otro>();
    Sala sala;
    string nombre = "", codigo = "", aviso = "";
    int miCelda, celda, celdasPractica = 2;
    Vector3[] sitios = new Vector3[4];
    float verde = 0.35f, tLatido;
    float giroX = 6, giroY, sens = 2, gamma = 1.25f, saturacion = 1.15f, gris = 0.22f, volumen = 0.8f;
    bool verCodigo, pausa, teclado, chat;
    int sel, tecladoDe = -1;
    float tAviso, tEstado, tPosicion, tLobby, tPuerta = -1, tTitulo, tRojo, girando, tPaso, total;
    int valvula = -1;
    readonly List<(string s, float t)> mensajes = new List<(string, float)>();
    string textoChat = "";

    Camera cam;
    Filtro filtro;
    Transform mano;
    int enMano = -1;

    bool tactil;
    int dedoMover = -1, dedoMirar = -1, dedoUsar = -1;
    Vector2 origenMover, movimiento, inicioMirar;
    float tInicioMirar, recorridoMirar;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string F(float f) => f.ToString("0.00", Inv);
    static float N(string s) => float.Parse(s, Inv);

    void Start()
    {
        CultureInfo.DefaultThreadCurrentCulture = Inv;
        Thread.CurrentThread.CurrentCulture = Inv;
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        nombre = PlayerPrefs.GetString("nombre", "Preso" + UnityEngine.Random.Range(100, 1000));
        sens = PlayerPrefs.GetFloat("sens", 2);
        gamma = PlayerPrefs.GetFloat("gamma", 1.25f);
        saturacion = PlayerPrefs.GetFloat("sat", 1.15f);
        gris = PlayerPrefs.GetFloat("gris", 0.22f);
        volumen = PlayerPrefs.GetFloat("vol", 0.8f);
        verde = PlayerPrefs.GetFloat("verde", 0.35f);

        cam = new GameObject("Camara").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 68;
        filtro = cam.gameObject.AddComponent<Filtro>();
        PrepararPrueba();
        StartCoroutine(Arrancar());
    }

    IEnumerator Arrancar()
    {
        fuenteTexto = Resources.Load<Font>("Fuentes/Texto");
        fuenteTitulo = Resources.Load<Font>("Fuentes/Titulo");
        float desde = Time.realtimeSinceStartup;
        Paso(0.1f, "Cerrando las celdas");
        yield return null;
        yield return null;
        matBase = Resources.Load<Material>("Base");
        matLuz = Resources.Load<Material>("Luz");
        shaderTexto = Resources.Load<Shader>("Texto3D");
        Font.textureRebuilt += TexturaLetras;
        filtro.material = new Material(Resources.Load<Shader>("Filtro"));
        AplicarImagen();
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.18f, 0.21f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.035f, 0.04f, 0.05f);
        RenderSettings.fogDensity = 0.055f;
        QualitySettings.pixelLightCount = tactil ? 6 : 10;
        QualitySettings.shadowDistance = 25;
        Paso(0.3f, "Oxidando las rejas");
        yield return null;
        CrearTexturas();
        Paso(0.65f, "Afilando las trampas");
        yield return null;
        CrearSonidos();
        Paso(0.85f, "Escondiendo las llaves");
        yield return null;
        CrearTitere();
        Escenario();
        Paso(1, "No mires atrás");
        // La barra llega al final antes de entrar
        while (avanceVisto < 0.99f || Time.realtimeSinceStartup - desde < 2.6f) yield return null;
        pantalla = Pantalla.Inicio;
        EmpezarPrueba();
    }

    void Paso(float k, string s) { avance = k; etapa = s; }

    void AplicarImagen()
    {
        filtro.material.SetFloat("_Gamma", gamma);
        filtro.material.SetFloat("_Sat", saturacion);
        filtro.material.SetFloat("_Gris", gris);
        filtro.material.SetFloat("_Verde", verde);
        AudioListener.volume = volumen;
    }

    // Celdas de adorno detras del menu
    void Escenario()
    {
        sala = Sala.Crear(5, 3, 7);
        Construir();
    }

    // ---------- Partidas ----------
    void Practicar(int celdas)
    {
        Desconectar();
        enLinea = false; invitado = false; miCelda = celda = 0;
        Empezar(celdas);
    }

    bool CrearSala()
    {
        Desconectar();
        LimpiarNombre();
        try { red = new Red(); red.Crear(); }
        catch (Exception e) { aviso = "No se pudo crear la sala: " + e.Message; red = null; return false; }
        enLinea = true; invitado = false; miCelda = celda = 0; verCodigo = false;
        pantalla = Pantalla.Lobby; aviso = "";
        return true;
    }

    bool Entrar(string cod)
    {
        Desconectar();
        LimpiarNombre();
        try { red = new Red(); red.Unirse(cod); }
        catch (Exception e) { aviso = "No se pudo entrar: " + e.Message; red?.Cerrar(); red = null; return false; }
        enLinea = true; invitado = true; miCelda = celda = -1; verCodigo = false;
        pantalla = Pantalla.Lobby; aviso = ""; sala = null;
        red.Todos("N " + nombre);
        return true;
    }

    void LimpiarNombre()
    {
        nombre = new string(nombre.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
        if (nombre == "") nombre = "Preso";
        PlayerPrefs.SetString("nombre", nombre);
    }

    void Desconectar()
    {
        red?.Cerrar();
        red = null;
        foreach (var o in otros.Values) if (o.avatar != null) Destroy(o.avatar.gameObject);
        otros.Clear();
    }

    void Salir(string motivo)
    {
        Desconectar();
        TerminarIntro();
        Callar();
        pausa = teclado = chat = false; tPuerta = -1; valvula = -1;
        aviso = motivo;
        pantalla = Pantalla.Inicio;
        mensajes.Clear();
        if (mano != null) Destroy(mano.gameObject);
        enMano = -1;
        Cursor.lockState = CursorLockMode.None;
        Escenario();
    }

    // Anfitrion o practica: arranca el primer nivel
    void Empezar(int celdas)
    {
        total = 0;
        foreach (var o in otros.Values) if (o.celda >= celdas) o.celda = -1;
        Nivel(0, celdas);
        EntrarAlJuego();
    }

    void EntrarAlJuego()
    {
        pantalla = Pantalla.Juego;
        pausa = teclado = chat = false;
        Capturar(true);
        if (sala.nivel == 0) IniciarIntro();
    }

    void Nivel(int n, int celdas)
    {
        sala = Sala.Crear(n, celdas, UnityEngine.Random.Range(1, 1000000));
        NuevoMundo();
        if (enLinea) MandarEstado();
    }

    void NuevoMundo()
    {
        Construir();
        for (int i = 0; i < 4; i++) sitios[i] = new Vector3(CentroX(i), 0, -0.9f);
        giroX = 6; giroY = 0; sel = 0; tPuerta = -1; girando = 0; valvula = -1;
        teclado = false;
        tTitulo = 4.5f;
        pendiente = "sala" + (sala.nivel + 1);
    }

    void Capturar(bool si)
    {
        if (!tactil && !prueba) Cursor.lockState = si ? CursorLockMode.Locked : CursorLockMode.None;
    }

    // ---------- Red ----------
    void MandarEstado() { tEstado = 0; red?.Todos("E " + sala.Guardar()); }

    void MandarLobby()
    {
        tLobby = 0;
        var s = "L 0:" + nombre;
        foreach (var o in otros.Values) s += ";" + o.celda + ":" + o.nombre;
        red.Todos(s);
        lista = s.Substring(2);
    }
    string lista = "";

    int CeldaLibre()
    {
        for (int i = 1; i < 4; i++)
        {
            if (pantalla == Pantalla.Juego && i >= sala.celdas) break;
            if (otros.Values.All(o => o.celda != i)) return i;
        }
        return -1;
    }

    bool Ocupada(int c, int menos = -100) => (!invitado && c == miCelda) || otros.Any(o => o.Key != menos && o.Value.celda == c);

    void Recibir()
    {
        while (red != null && red.entrada.TryDequeue(out var m))
        {
            var c = m.c;
            if (m.msg == "+") { red.conexiones.Add(c); continue; }
            if (m.msg == "-")
            {
                if (c == null || invitado) { Salir(c == null ? "Se perdió la conexión" : "El anfitrión cerró la sala"); return; }
                red.conexiones.Remove(c);
                if (otros.TryGetValue(c.id, out var q))
                {
                    Decir(q.nombre + " se fue. Su celda se controla con " + (tactil ? "CELDA" : "Tab"));
                    if (q.avatar != null) Destroy(q.avatar.gameObject);
                    otros.Remove(c.id);
                    red.Todos("Q " + c.id);
                    MandarLobby();
                }
                continue;
            }
            try { if (invitado) DelAnfitrion(m.msg); else DelInvitado(c, m.msg); }
            catch (FormatException) { }
            catch (IndexOutOfRangeException) { }
            catch (ArgumentOutOfRangeException) { }
        }
    }

    void DelInvitado(Red.Conexion c, string msg)
    {
        var p = msg.Split(new[] { ' ' }, 2);
        if (p.Length < 2) return;
        if (p[0] == "N")
        {
            if (!otros.TryGetValue(c.id, out var o)) otros[c.id] = o = new Otro { con = c, celda = CeldaLibre() };
            o.nombre = Recortar(p[1], 14);
            red.Enviar(c, "I " + o.celda + " " + c.id);
            MandarLobby();
            if (pantalla == Pantalla.Juego) MandarEstado();
            Decir(o.nombre + " entró a la sala");
            return;
        }
        if (!otros.TryGetValue(c.id, out var j)) return;
        if (p[0] == "X") { var t = j.nombre + ": " + Recortar(p[1], 60); Decir(t); red.Todos("X " + t); return; }
        var a = p[1].Split(' ');
        if (p[0] == "P")
        {
            Mover(j, int.Parse(a[0]), new Vector3(N(a[1]), 0, N(a[2])), N(a[3]));
            red.Todos("P " + c.id + " " + p[1] + " " + j.nombre, c);
        }
        else if (p[0] == "A" && pantalla == Pantalla.Juego)
        {
            int como = int.Parse(a[0]);
            // Solo su celda o una que nadie ocupe
            if (como != j.celda && Ocupada(como, c.id)) return;
            Aplicar(como, a.Skip(1).ToArray(), c);
        }
    }

    void DelAnfitrion(string msg)
    {
        var p = msg.Split(new[] { ' ' }, 2);
        if (p.Length < 2) return;
        var a = p[1].Split(' ');
        switch (p[0])
        {
            case "I":
                miCelda = int.Parse(a[0]);
                if (miCelda < 0) { Salir("La partida ya está completa"); return; }
                celda = miCelda;
                break;
            case "L": lista = p[1]; break;
            case "E":
                if (miCelda < 0) break;
                var nueva = Sala.Leer(p[1]);
                bool otra = sala == null || pantalla != Pantalla.Juego || nueva.nivel != sala.nivel || nueva.semilla != sala.semilla || nueva.celdas != sala.celdas;
                bool abre = !otra && nueva.abierta && !sala.abierta;
                bool expiro = sala != null && pantalla == Pantalla.Juego && nueva.nivel == sala.nivel && nueva.semilla != sala.semilla && sala.tiempo < 2;
                sala = nueva;
                if (abre) Sonar("puerta");
                if (otra) { celda = Mathf.Clamp(celda, 0, sala.celdas - 1); NuevoMundo(); if (expiro) pendiente = "tiempo"; if (pantalla != Pantalla.Juego) EntrarAlJuego(); }
                else Sincronizar();
                break;
            case "V": Resultado(int.Parse(a[0]), a[1]); break;
            case "X": Decir(p[1]); break;
            case "F": total = N(a[0]); Terminar(); break;
            case "P":
                int id = int.Parse(a[0]);
                if (!otros.TryGetValue(id, out var o)) otros[id] = o = new Otro();
                o.celda = int.Parse(a[1]);
                o.nombre = a[5];
                Mover(o, o.celda, new Vector3(N(a[2]), 0, N(a[3])), N(a[4]));
                break;
            case "Q":
                if (otros.TryGetValue(int.Parse(a[0]), out var q)) { if (q.avatar != null) Destroy(q.avatar.gameObject); otros.Remove(int.Parse(a[0])); }
                break;
        }
    }

    static string Recortar(string s, int n) => s.Length > n ? s.Substring(0, n) : s;

    void Mover(Otro o, int c, Vector3 pos, float giro)
    {
        o.verCelda = c; o.pos = pos; o.giro = giro;
    }

    void DibujarOtros()
    {
        foreach (var par in otros)
        {
            var o = par.Value;
            if (pantalla != Pantalla.Juego || intro || o.verCelda < 0) { if (o.avatar != null) o.avatar.gameObject.SetActive(false); continue; }
            if (o.avatar == null)
            {
                o.muneco = CrearMuneco(par.Key % 4);
                o.avatar = o.muneco.raiz;
                o.cartel = Letrero(o.avatar, new Vector3(0, 1.95f, 0), 0, o.nombre, 0.13f, Color.white);
                o.avatar.position = o.pos;
            }
            o.avatar.gameObject.SetActive(true);
            o.avatar.position = Vector3.Distance(o.avatar.position, o.pos) > 3 ? o.pos : Vector3.Lerp(o.avatar.position, o.pos, 12 * Time.deltaTime);
            o.avatar.rotation = Quaternion.Slerp(o.avatar.rotation, Quaternion.Euler(0, o.giro, 0), 12 * Time.deltaTime);
            Caminar(o.muneco);
            o.cartel.text = o.nombre;
            var mira = o.cartel.transform.position - cam.transform.position;
            mira.y = 0;
            if (mira.sqrMagnitude > 0.01f) o.cartel.transform.rotation = Quaternion.LookRotation(mira);
        }
    }

    // ---------- Acciones ----------
    void Accion(string s)
    {
        if (invitado) red.Todos("A " + celda + " " + s);
        else Aplicar(celda, s.Split(' '), null);
    }

    void Aplicar(int como, string[] a, Red.Conexion quien)
    {
        if (como < 0 || como >= sala.celdas) return;
        bool antes = sala.abierta;
        int x = a.Length > 1 ? int.Parse(a[1]) : 0, y = a.Length > 2 ? int.Parse(a[2]) : 0;
        string r = null;
        switch (a[0])
        {
            case "C": r = sala.Coger(como, x); break;
            case "S": r = sala.Soltar(como, x); break;
            case "T": r = sala.Pasar(como, x, y); break;
            case "U": r = sala.Usar(como, x, y); break;
            case "K": r = sala.Tecla(como, x, y); break;
            case "P": r = sala.Palanca(como, x, y); break;
            case "B": r = sala.Pulsar(como, x); break;
            case "G": r = sala.Girar(como, x); break;
        }
        if (r == null) return;
        if (quien == null) Resultado(como, r);
        else
        {
            // El anfitrion oye lo que pasa cerca
            if (Mathf.Abs(como - celda) <= 1) Sonar(r, 0.5f);
        }
        if (!antes && sala.abierta) { Sonar("puerta"); }
        Sincronizar();
        if (enLinea) { red.Todos("V " + como + " " + r); MandarEstado(); }
    }

    void Resultado(int como, string r)
    {
        if (invitado) Sonar(r, como == celda ? 1 : Mathf.Abs(como - celda) == 1 ? 0.5f : 0);
        else if (como == celda) Sonar(r);
        if (como != celda) return;
        if (r == "error") { tRojo = 0.8f; Avisar("Así no"); }
        if (r == "crear") Avisar("Hiciste un fusible");
    }

    void Avisar(string s) { aviso = s; tAviso = 2.2f; }
    void Decir(string s) { mensajes.Add((s, Time.time)); if (mensajes.Count > 5) mensajes.RemoveAt(0); }

    void Hablar(string s)
    {
        s = Recortar(s.Trim(), 60);
        if (s == "") return;
        chat = false; textoChat = ""; Capturar(true);
        if (invitado) red.Todos("X " + s);
        else { var t = nombre + ": " + s; Decir(t); if (enLinea) red.Todos("X " + t); }
    }

    List<Objeto> Manos => sala.En(Lugar.Mano, celda);
    Objeto Sostenido { get { var m = Manos; return m.Count == 0 ? null : m[Mathf.Clamp(sel, 0, m.Count - 1)]; } }

    static string Nombre(Objeto o)
    {
        switch (o.tipo)
        {
            case Tipo.Llave: return "llave " + Sala.Colores[o.dato];
            case Tipo.Trapo: return "trapo";
            case Tipo.Vidrio: return "tubo de vidrio";
            case Tipo.Alambre: return "alambre";
            case Tipo.Fusible: return "fusible";
            case Tipo.Volante: return "volante";
            case Tipo.Manija: return "manija";
            default: return "pesa de " + o.dato + " kg";
        }
    }

    Toque Apuntado(Vector2 punto)
    {
        return Physics.Raycast(cam.ScreenPointToRay(punto), out var h, 3.4f) ? h.collider.GetComponent<Toque>() : null;
    }

    bool Ajena(Toque q)
    {
        if (q.clase == "tv") return false;
        if (q.clase == "obj")
        {
            var o = sala.Obj(q.a);
            if (o.lugar == Lugar.Trampilla) return o.arg != celda && o.arg != celda - 1;
            return (o.lugar == Lugar.Puesto ? sala.aparatos[o.arg].celda : o.arg) != celda;
        }
        if (q.clase == "trampilla") return q.a != celda && q.a != celda - 1;
        return sala.aparatos[q.a].celda != celda;
    }

    // Texto de ayuda para lo que se esta mirando
    string Describir(Toque q)
    {
        if (q == null) return "";
        if (q.clase == "tv") return "Escuchar de nuevo";
        if (Ajena(q)) return "Está en otra celda";
        var s = Sostenido;
        switch (q.clase)
        {
            case "obj":
                var o = sala.Obj(q.a);
                if (o.lugar == Lugar.Puesto && sala.aparatos[o.arg].clase == Clase.Valvula)
                    return sala.aparatos[o.arg].listo || sala.aparatos[o.arg].reloj <= 0 ? "Sacar el volante" : "Mantén para girar";
                if (o.lugar == Lugar.Puesto && s != null && s.tipo == Tipo.Pesa) return "Poner " + Nombre(s) + " en la balanza";
                return "Coger " + Nombre(o);
            case "trampilla":
                if (s != null) return "Dejar " + Nombre(s) + " en la trampilla";
                return sala.En(Lugar.Trampilla, q.a).Count > 0 ? "Sacar de la trampilla" : "Trampilla vacía";
            case "teclado": return sala.aparatos[q.a].listo ? "Abierto" : "Escribir código";
            case "boton": return "Pulsar: da presión a la celda " + (sala.aparatos[q.a].dato + 1);
            case "palanca":
                var p = sala.aparatos[q.a];
                if (p.listo) return "Listo";
                if (p.dato == q.b) return s != null && s.tipo == Tipo.Manija ? "Poner la manija" : "Le falta la manija";
                return "Bajar palanca";
        }
        var a = sala.aparatos[q.a];
        if (a.listo && a.clase != Clase.Balanza) return "Listo";
        switch (a.clase)
        {
            case Clase.Cerradura: return s != null && s.tipo == Tipo.Llave ? "Probar la llave" : "Necesitas la llave " + Sala.Colores[a.dato];
            case Clase.Mugre: return s != null && s.tipo == Tipo.Trapo ? "Limpiar la mugre" : "Está cubierto de mugre. Falta un trapo";
            case Clase.Caja: return s != null && s.tipo == Tipo.Fusible ? "Poner el fusible" : "Falta un fusible";
            case Clase.Banco: return s != null && (s.tipo == Tipo.Vidrio || s.tipo == Tipo.Alambre) ? "Poner " + Nombre(s) : "Banco de trabajo";
            case Clase.Valvula: return s != null && s.tipo == Tipo.Volante ? "Poner el volante" : "A la válvula le falta el volante";
            case Clase.Balanza: return s != null && s.tipo == Tipo.Pesa ? "Poner " + Nombre(s) : "Pon pesas hasta llegar a " + a.dato + " kg";
        }
        return "";
    }

    void Interactuar(Toque q)
    {
        if (q != null && q.clase == "tv") { DecirVoz("sala" + (sala.nivel + 1)); return; }
        if (q == null || sala.abierta && q.clase != "obj") return;
        if (Ajena(q)) { Avisar("Está en otra celda"); return; }
        var s = Sostenido;
        int id = s == null ? -1 : s.id;
        switch (q.clase)
        {
            case "obj":
                var o = sala.Obj(q.a);
                if (o.lugar == Lugar.Puesto)
                {
                    var v = sala.aparatos[o.arg];
                    if (v.clase == Clase.Valvula && !v.listo && v.reloj > 0) { valvula = v.id; girando = 0; return; }
                    if (v.clase == Clase.Balanza && s != null && s.tipo == Tipo.Pesa) { Accion("U " + v.id + " " + id); return; }
                }
                if (Manos.Count >= Sala.MaxMano) { Avisar("No puedes llevar más"); return; }
                Accion("C " + q.a);
                break;
            case "trampilla":
                var dentro = sala.En(Lugar.Trampilla, q.a);
                if (s != null) { if (dentro.Count >= Sala.MaxTrampilla) Avisar("La trampilla está llena"); else Accion("T " + q.a + " " + id); }
                else if (dentro.Count > 0) Accion("C " + dentro[0].id);
                break;
            case "teclado":
                if (!sala.aparatos[q.a].listo) { teclado = true; tecladoDe = q.a; Capturar(false); }
                break;
            case "boton": Accion("B " + q.a); break;
            case "palanca":
                var p = sala.aparatos[q.a];
                if (p.dato == q.b) { if (s != null && s.tipo == Tipo.Manija) Accion("U " + q.a + " " + id); else Avisar("Le falta la manija"); }
                else Accion("P " + q.a + " " + q.b);
                break;
            default:
                var a = sala.aparatos[q.a];
                if (a.clase == Clase.Valvula && sala.En(Lugar.Puesto, a.id).Count > 0)
                {
                    var w = sala.En(Lugar.Puesto, a.id)[0];
                    if (!a.listo && a.reloj > 0) { valvula = a.id; girando = 0; } else Accion("C " + w.id);
                    return;
                }
                if (s == null) Avisar(Describir(q));
                else Accion("U " + q.a + " " + id);
                break;
        }
    }

    void Soltar() { var s = Sostenido; if (s != null) Accion("S " + s.id); }

    void CambiarCelda()
    {
        for (int k = 1; k < sala.celdas; k++)
        {
            int c = (celda + k) % sala.celdas;
            if (c != miCelda && (invitado ? otros.Values.Any(o => o.celda == c) || c == 0 : Ocupada(c))) continue;
            celda = c; sel = 0; valvula = -1; teclado = false;
            Avisar("Controlas la celda " + (c + 1));
            return;
        }
        Avisar("Las otras celdas tienen jugador");
    }

    // ---------- Cada cuadro ----------
    void Update()
    {
        if (red != null) Recibir();
        if (pantalla == Pantalla.Carga) return;
        AnimarMundo(Time.deltaTime);
        AnimarTitere();
        if (prueba && vista) { cam.transform.position = camPos; cam.transform.LookAt(camMira); DibujarOtros(); ActualizarMano(); if (pantalla == Pantalla.Juego) Reglas(); return; }
        if (pantalla != Pantalla.Juego)
        {
            // Paseo lento de la camara detras de los menus
            float k = Time.time * 0.12f;
            cam.transform.position = new Vector3(3.4f + Mathf.Sin(k) * 2.4f, 1.7f, -1.7f + Mathf.Cos(k * 0.7f) * 0.4f);
            cam.transform.LookAt(new Vector3(6.5f + Mathf.Sin(k * 0.8f) * 2, 1.25f, 1.6f));
            if (mano != null) mano.gameObject.SetActive(false);
            if (enLinea && !invitado && red != null && (tLobby += Time.deltaTime) > 1.5f) MandarLobby();
            return;
        }
        if (intro)
        {
            Cinematica();
            DibujarOtros();
            if (mano != null) mano.gameObject.SetActive(false);
            Reglas();
            return;
        }
        if (pendiente != null) { DecirVoz(pendiente); pendiente = null; }
        Controles();
        Reglas();
        DibujarOtros();
        ActualizarMano();
        cam.transform.position = sitios[celda] + Vector3.up * 1.6f;
        cam.transform.rotation = Quaternion.Euler(giroX, giroY, 0);
    }

    void Reglas()
    {
        float dt = Time.deltaTime;
        tAviso -= dt; tTitulo -= dt; tRojo = Mathf.Max(0, tRojo - dt);
        float alarma = sala.tiempo < 30 && !sala.abierta ? 0.25f + 0.2f * Mathf.Sin(Time.time * 6) : 0;
        filtro.material.SetFloat("_Rojo", Mathf.Max(tRojo, alarma));
        if (alarma > 0 && !intro && (tLatido += dt) > 0.9f) { tLatido = 0; Sonar("latido"); }
        // El reloj no corre mientras dura la animacion
        if (intro && !invitado) dt = 0;
        if (!invitado)
        {
            sala.Avanzar(dt);
            total += dt;
            if (!intro && !sala.abierta && sala.tiempo <= 0)
            {
                Sonar("error");
                Decir("Se acabó el tiempo. La sala vuelve a empezar.");
                if (enLinea) red.Todos("X Se acabó el tiempo. La sala vuelve a empezar.");
                Nivel(sala.nivel, sala.celdas);
                pendiente = "tiempo";
                return;
            }
            // Para avanzar, todos los jugadores deben estar en su puerta
            bool todos = sala.abierta && sitios[celda].z > Fondo + 0.2f;
            if (todos) foreach (var o in otros.Values) if (o.celda >= 0 && !(o.verCelda >= 0 && o.pos.z > Fondo + 0.2f)) todos = false;
            if (todos && tPuerta < 0) tPuerta = 1.2f;
            if (tPuerta >= 0 && (tPuerta -= dt) < 0)
            {
                if (sala.nivel + 1 < Sala.Niveles) Nivel(sala.nivel + 1, sala.celdas);
                else { if (enLinea) red.Todos("F " + F(total)); Terminar(); return; }
            }
            if (enLinea && (tEstado += dt) > 1) MandarEstado();
        }
        else
        {
            sala.Avanzar(dt);
            total += dt;
        }
        if (enLinea && (tPosicion += dt) > 0.1f)
        {
            tPosicion = 0;
            var p = sitios[celda];
            string datos = celda + " " + F(p.x) + " " + F(p.z) + " " + F(giroY);
            red.Todos(invitado ? "P " + datos : "P 1 " + datos + " " + nombre);
        }
    }

    void Terminar()
    {
        pantalla = Pantalla.Final;
        TerminarIntro();
        DecirVoz("final");
        pausa = teclado = chat = false;
        Cursor.lockState = CursorLockMode.None;
        Sonar("listo");
    }

    void ActualizarMano()
    {
        var s = pantalla == Pantalla.Juego ? Sostenido : null;
        int id = s == null ? -1 : s.id;
        if (id != enMano || (mano == null && id >= 0))
        {
            if (mano != null) Destroy(mano.gameObject);
            mano = null;
            enMano = id;
            if (s != null)
            {
                mano = Grupo(cam.transform, new Vector3(0.3f, -0.27f, 0.55f), "mano");
                Modelo(mano, s.tipo, s.dato);
                mano.localScale = Vector3.one * 0.65f;
                mano.localRotation = Quaternion.Euler(s.tipo == Tipo.Volante ? -50 : -18, -30, 0);
                foreach (var r in mano.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        if (mano != null) mano.gameObject.SetActive(true);
    }

    void Controles()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (teclado || chat) teclado = chat = false; else pausa = !pausa;
            Capturar(!pausa);
        }
        bool libre = !pausa && !teclado && !chat;
        if (!libre)
        {
            dedoMover = dedoMirar = dedoUsar = -1; movimiento = Vector2.zero; valvula = -1;
            if (teclado)
            {
                var a = sala.aparatos[tecladoDe];
                if (a.listo || a.celda != celda) { teclado = false; Capturar(true); }
                for (int k = 0; k < 10; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha0 + k) || Input.GetKeyDown(KeyCode.Keypad0 + k)) Accion("K " + tecladoDe + " " + k);
            }
            return;
        }

        bool usando = false;
        if (tactil) { Tocar(); usando = dedoUsar >= 0; }
        else
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                giroY += Input.GetAxisRaw("Mouse X") * sens;
                giroX = Mathf.Clamp(giroX - Input.GetAxisRaw("Mouse Y") * sens, -80, 80);
                var centro = new Vector2(Screen.width / 2f, Screen.height / 2f);
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) Interactuar(Apuntado(centro));
                usando = Input.GetMouseButton(0) || Input.GetKey(KeyCode.E);
            }
            else if (Input.GetMouseButtonDown(0)) Capturar(true);
            if (Input.GetKeyDown(KeyCode.Q)) Soltar();
            if (Input.GetKeyDown(KeyCode.Tab)) CambiarCelda();
            if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Return)) { chat = true; Capturar(false); }
            for (int k = 0; k < Sala.MaxMano; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) sel = k;
            int n = Manos.Count;
            float rueda = Input.GetAxisRaw("Mouse ScrollWheel");
            if (rueda != 0 && n > 0) sel = (Mathf.Clamp(sel, 0, n - 1) + (rueda < 0 ? 1 : n - 1)) % n;
            movimiento = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        }
        sel = Mathf.Clamp(sel, 0, Mathf.Max(0, Manos.Count - 1));

        // Girar la valvula manteniendo apretado
        if (valvula >= 0)
        {
            var v = sala.aparatos[valvula];
            if (!usando || v.listo || v.reloj <= 0 || v.celda != celda) { valvula = -1; girando = 0; }
            else
            {
                girando += Time.deltaTime / 2.2f;
                foreach (var o in sala.En(Lugar.Puesto, valvula)) if (cosas.TryGetValue(o.id, out var t)) t.Rotate(0, 0, 200 * Time.deltaTime);
                if (girando >= 1) { Accion("G " + valvula); valvula = -1; girando = 0; }
            }
        }

        var d = Quaternion.Euler(0, giroY, 0) * new Vector3(movimiento.x, 0, movimiento.y);
        if (d.sqrMagnitude > 1) d.Normalize();
        var p = sitios[celda] + d * 2.8f * Time.deltaTime;
        float cx = CentroX(celda);
        bool enPuerta = sala.abierta && Mathf.Abs(p.x - cx) < 0.5f;
        p.x = Mathf.Clamp(p.x, cx - 2.2f, cx + 2.2f);
        if (p.z > Fondo - 0.35f)
        {
            if (enPuerta) { p.x = Mathf.Clamp(p.x, cx - 0.45f, cx + 0.45f); p.z = Mathf.Min(p.z, Fondo + 1.7f); }
            else if (sitios[celda].z > Fondo - 0.35f && sala.abierta) p.x = Mathf.Clamp(p.x, cx - 0.45f, cx + 0.45f);
            else p.z = Fondo - 0.35f;
        }
        p.z = Mathf.Max(p.z, -1.95f);
        if ((p - sitios[celda]).sqrMagnitude > 0.00001f && (tPaso += Time.deltaTime) > 0.42f) { tPaso = 0; Sonar("paso", 0.35f); }
        sitios[celda] = p;
    }

    // Pantalla tactil: izquierda para moverse, derecha para mirar, toque corto para usar
    void Tocar()
    {
        float e = Escala;
        foreach (var t in Input.touches)
        {
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            var g = new Vector2(t.position.x / e, (Screen.height - t.position.y) / e);
            if (t.phase == TouchPhase.Began)
            {
                if (BotonUsar.Contains(g)) { dedoUsar = t.fingerId; Interactuar(Apuntado(new Vector2(Screen.width / 2f, Screen.height / 2f))); }
                else if (BotonSoltar.Contains(g)) Soltar();
                else if (BotonCelda.Contains(g)) CambiarCelda();
                else if (BotonChat.Contains(g)) chat = true;
                else if (BotonMenu.Contains(g)) pausa = true;
                else if (Casilla(g) >= 0) sel = Casilla(g);
                else if (t.position.x < Screen.width * 0.42f) { dedoMover = t.fingerId; origenMover = t.position; }
                else { dedoMirar = t.fingerId; inicioMirar = t.position; tInicioMirar = Time.time; recorridoMirar = 0; }
            }
            if (t.fingerId == dedoUsar && fin) dedoUsar = -1;
            if (t.fingerId == dedoMover)
            {
                movimiento = Vector2.ClampMagnitude((t.position - origenMover) / (Screen.height * 0.14f), 1);
                if (fin) { dedoMover = -1; movimiento = Vector2.zero; }
            }
            else if (t.fingerId == dedoMirar)
            {
                giroY += t.deltaPosition.x / Screen.height * 80 * sens;
                giroX = Mathf.Clamp(giroX - t.deltaPosition.y / Screen.height * 80 * sens, -80, 80);
                recorridoMirar = Mathf.Max(recorridoMirar, (t.position - inicioMirar).magnitude);
                if (fin)
                {
                    dedoMirar = -1;
                    if (Time.time - tInicioMirar < 0.3f && recorridoMirar < Screen.height * 0.025f) Interactuar(Apuntado(t.position));
                }
            }
        }
    }

    void OnApplicationQuit() { red?.Cerrar(); }
}
