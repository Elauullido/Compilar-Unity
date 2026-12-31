using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// La partida: el anfitrion manda; los demas envian lo suyo y reciben el estado
public partial class Juego
{
    Estado E;
    bool anfitrion;
    Red red;
    readonly List<string> locales = new List<string>();
    readonly Dictionary<string, Recurso> recursos = new Dictionary<string, Recurso>();
    readonly Dictionary<string, Texture2D> fotos = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, MsgEntrega> entregas = new Dictionary<string, MsgEntrega>();
    readonly Dictionary<string, MsgVoto> votos = new Dictionary<string, MsgVoto>();
    readonly Dictionary<string, string> frases = new Dictionary<string, string>();
    readonly Dictionary<int, string> idDeConexion = new Dictionary<int, string>();
    readonly Queue<Action> cola = new Queue<Action>();
    readonly Dictionary<string, string[]> trozos = new Dictionary<string, string[]>();
    readonly Dictionary<string, MsgPos> remotos = new Dictionary<string, MsgPos>();
    float limite, saldo;
    System.Threading.Tasks.Task conectando;
    int numMsg;
    const int Trozo = 12000;

    bool EnLinea => red != null;

    // ---------- envio en trozos ----------
    void Mandar(string msg, Red.Conexion solo = null, Red.Conexion menos = null)
    {
        if (red == null) return;
        var r = red;
        if (msg.Length <= Trozo) { cola.Enqueue(() => { if (solo != null) r.Enviar(solo, msg); else r.Todos(msg, menos); }); return; }
        string id = r.miClave.Substring(0, 4) + numMsg++;
        int n = (msg.Length + Trozo - 1) / Trozo;
        for (int i = 0; i < n; i++)
        {
            var parte = "#|" + id + "|" + i + "|" + n + "|" + msg.Substring(i * Trozo, Mathf.Min(Trozo, msg.Length - i * Trozo));
            cola.Enqueue(() => { if (solo != null) r.Enviar(solo, parte); else r.Todos(parte, menos); });
        }
    }

    void BombearRed()
    {
        if (red == null || (conectando != null && !conectando.IsCompleted)) return;
        saldo = Mathf.Min(3, saldo + Time.unscaledDeltaTime * 40);
        while (cola.Count > 0 && saldo >= 1 && red.Pendientes < 12) { cola.Dequeue()(); saldo--; }
        (Red.Conexion c, string msg) x;
        while (red != null && red.entrada.TryDequeue(out x))
        {
            try { Recibir(x.c, x.msg); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }

    void Recibir(Red.Conexion c, string msg)
    {
        if (msg == "+") { if (anfitrion) red.conexiones.Add(c); return; }
        if (msg == "-")
        {
            if (!anfitrion) { Salir(); Aviso("Se cerró la sala."); return; }
            if (c == null) { Salir(); Aviso("Se perdió la conexión."); return; }
            red.conexiones.RemoveAll(q => q.id == c.id);
            string quien;
            if (idDeConexion.TryGetValue(c.id, out quien)) Desconectado(quien);
            return;
        }
        if (msg.Length < 2) return;
        if (msg[0] == '#')
        {
            var p = msg.Split(new[] { '|' }, 5);
            var clave = (c == null ? 0 : c.id) + p[1];
            string[] partes;
            if (!trozos.TryGetValue(clave, out partes)) trozos[clave] = partes = new string[int.Parse(p[3])];
            partes[int.Parse(p[2])] = p[4];
            if (partes.Any(s => s == null)) return;
            trozos.Remove(clave);
            msg = string.Concat(partes);
        }
        char tipo = msg[0];
        var datos = msg.Substring(2);
        if (anfitrion)
        {
            string mio;
            idDeConexion.TryGetValue(c.id, out mio);
            if (tipo == 'J')
            {
                var m = JsonUtility.FromJson<MsgJugador>(datos);
                if (E.fase != "lobby" || E.jugadores.Count >= 8) { Mandar("X|La partida ya empezó o la sala está llena.", c); return; }
                idDeConexion[c.id] = m.j.id;
                foreach (var q in E.jugadores) if (fotos.ContainsKey(q.id)) Mandar("F|" + JsonUtility.ToJson(new MsgJugador { j = q, foto = Convert.ToBase64String(fotos[q.id].EncodeToPNG()) }), c);
                Alta(m.j, m.foto);
                if (m.foto != "") Mandar("F|" + datos);
                Sincronizar();
            }
            else if (tipo == 'P') { var m = JsonUtility.FromJson<MsgPos>(datos); if (m.id == mio) { remotos[m.id] = m; Mandar(msg, null, c); } }
            else if (tipo == 'S') { var m = JsonUtility.FromJson<MsgEntrega>(datos); if (m.id == mio) Entrega(m); }
            else if (tipo == 'V') { var m = JsonUtility.FromJson<MsgVoto>(datos); if (m.id == mio) Voto(m); }
        }
        else
        {
            if (tipo == 'E') { E = JsonUtility.FromJson<Estado>(datos); PonerFotos(); limite = Time.realtimeSinceStartup + E.resta; AlEstado(); }
            else if (tipo == 'R') { var r = JsonUtility.FromJson<Recurso>(datos); recursos[r.id] = r; }
            else if (tipo == 'F') { var m = JsonUtility.FromJson<MsgJugador>(datos); GuardarFoto(m.j.id, m.foto); PonerFotos(); }
            else if (tipo == 'P') { var m = JsonUtility.FromJson<MsgPos>(datos); remotos[m.id] = m; }
            else if (tipo == 'L') { recursos.Clear(); cacheCuadros.Clear(); voces.Clear(); }
            else if (tipo == 'X') { Salir(); Aviso(datos); }
        }
    }

    void GuardarFoto(string id, string b64)
    {
        if (string.IsNullOrEmpty(b64)) return;
        var t = new Texture2D(2, 2);
        if (t.LoadImage(Convert.FromBase64String(b64))) fotos[id] = t;
    }
    void PonerFotos() { foreach (var j in E.jugadores) { Texture2D t; j.foto = fotos.TryGetValue(j.id, out t) ? t : null; } }

    // ---------- anfitrion ----------
    void Alta(Jugador j, string foto)
    {
        for (int k = 0; k < 8 && E.jugadores.Any(q => q.color == j.color); k++) j.color = (j.color + 1) % Colores.Length;
        if (j.nombre.Length > 16) j.nombre = j.nombre.Substring(0, 16);
        GuardarFoto(j.id, foto);
        E.jugadores.Add(j); PonerFotos();
    }

    void CrearSala(bool online)
    {
        E = new Estado { partida = NuevoId(), cfg = new Cfg() };
        anfitrion = true;
        locales.Clear();
        if (online)
        {
            red = new Red();
            Alta(Yo(), FotoPropia());
            locales.Add(E.jugadores[0].id);
            var r = red;
            conectando = System.Threading.Tasks.Task.Run(() => r.Crear());
            pantalla = P.Conectando;
        }
        else
        {
            for (int i = 0; i < nombresLocales.Count; i++)
            {
                var j = Yo(); j.id = NuevoId(); j.nombre = nombresLocales[i];
                if (i > 0) { j.color = (j.color + i) % 8; j.figura = (j.figura + i) % Figuras.Length; j.gorro = (j.gorro + i) % Gorros.Length; }
                Alta(j, i == 0 ? FotoPropia() : "");
                locales.Add(E.jugadores[i].id);
            }
            AlEstado();
        }
    }

    void Unirse(string codigo)
    {
        red = new Red(); anfitrion = false; locales.Clear();
        var r = red;
        E = null;
        conectando = System.Threading.Tasks.Task.Run(() => r.Unirse(codigo));
        pantalla = P.Conectando;
    }

    void RevisarConexion()
    {
        if (conectando == null || !conectando.IsCompleted) return;
        var t = conectando; conectando = null;
        if (t.IsFaulted) { var m = t.Exception.GetBaseException().Message; Salir(); Aviso("No se pudo conectar: " + m); return; }
        if (anfitrion) { E.codigo = red.Codigo; AlEstado(); }
        else
        {
            var j = Yo(); locales.Add(j.id);
            var foto = FotoPropia();
            GuardarFoto(j.id, foto);
            Mandar("J|" + JsonUtility.ToJson(new MsgJugador { j = j, foto = foto }));
        }
    }

    void Salir()
    {
        if (red != null) { var r = red; red = null; if (conectando == null) r.Cerrar(); }
        conectando = null; cola.Clear(); trozos.Clear(); idDeConexion.Clear(); remotos.Clear(); recursos.Clear(); cacheCuadros.Clear(); voces.Clear();
        entregas.Clear(); votos.Clear(); locales.Clear(); anfitrion = false; E = null; clave = "";
        PararTodo(); pantalla = P.Menu;
    }

    void Sincronizar()
    {
        if (!anfitrion || E == null) return;
        E.resta = Mathf.Max(0, limite - Time.realtimeSinceStartup);
        E.hechos = (E.fase == "funcion" ? votos.Keys : (IEnumerable<string>)entregas.Keys).ToList();
        if (red != null) Mandar("E|" + JsonUtility.ToJson(E));
        AlEstado();
    }

    List<string> Activos() => E.jugadores.Where(j => !j.fuera).Select(j => j.id).ToList();

    void Desconectado(string id)
    {
        var j = E.jugadores.Find(q => q.id == id);
        if (j == null) return;
        Aviso(j.nombre + " se desconectó");
        if (E.fase == "lobby") { E.jugadores.Remove(j); Sincronizar(); }
        else { j.fuera = true; Avanzar(false); }
    }

    void Fase(string f, float segundos)
    {
        E.fase = f; E.etapa = 0; entregas.Clear(); votos.Clear();
        limite = Time.realtimeSinceStartup + segundos;
    }

    void EmpezarRonda()
    {
        E.ronda++; E.tareas.Clear(); E.entregas.Clear(); E.ganancias.Clear(); frases.Clear();
        recursos.Clear(); cacheCuadros.Clear(); voces.Clear();
        if (red != null) Mandar("L|");
        Fase("frase", 90); Sincronizar();
    }

    void Entrega(MsgEntrega m)
    {
        if (m.fase != E.fase || m.ronda != E.ronda) return;
        if (m.fase == "grabar") foreach (var r in m.recursos) { r.dueno = m.id; recursos[r.id] = r; }
        entregas[m.id] = m;
        Avanzar(false);
    }

    // misma cantidad de cada tipo para todos, y casi siempre cosas ajenas
    Dictionary<string, List<string>> Repartir(List<string> ids)
    {
        var sale = ids.ToDictionary(i => i, i => new List<string>());
        if (E.modo == 0)
        {
            foreach (var r in recursos.Values) if (sale.ContainsKey(r.dueno)) sale[r.dueno].Add(r.id);
            return sale;
        }
        for (int tipo = 0; tipo < 3; tipo++)
        {
            var lista = recursos.Values.Where(r => r.tipo == tipo).ToList();
            if (lista.Count == 0) continue;
            Dictionary<string, List<string>> mejor = null; int menos = int.MaxValue;
            for (int intento = 0; intento < 200 && menos > 0; intento++)
            {
                var bolsa = Mezclar(lista); var orden = Mezclar(ids);
                var reparto = ids.ToDictionary(i => i, i => new List<string>());
                int propios = 0, k = 0;
                while (bolsa.Count > 0)
                {
                    var id = orden[k++ % orden.Count];
                    int p = bolsa.FindIndex(r => r.dueno != id);
                    if (p < 0) { p = 0; propios++; }
                    reparto[id].Add(bolsa[p].id); bolsa.RemoveAt(p);
                }
                if (propios < menos) { menos = propios; mejor = reparto; }
            }
            foreach (var i in ids) sale[i].AddRange(mejor[i]);
        }
        return sale;
    }

    static List<T> Mezclar<T>(IEnumerable<T> a)
    {
        var l = a.ToList();
        for (int i = l.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        return l;
    }

    void Avanzar(bool forzar)
    {
        if (!anfitrion || E == null) return;
        var ids = Activos();
        if (E.fase == "funcion")
        {
            if (E.etapa == 0 && (forzar || ids.All(i => votos.ContainsKey(i) || (EnLinea && i == E.orden[E.idx])))) Revelar();
            else Sincronizar();
            return;
        }
        if (!forzar && !ids.All(i => entregas.ContainsKey(i))) { Sincronizar(); return; }
        if (E.fase == "frase")
        {
            string[] repuesto = { "Un escape imposible", "El cumpleaños que salió mal", "La peor cita del mundo", "Noticia de último minuto", "El robo del helado gigante", "Mi primer día de superhéroe", "Se busca: dona peligrosa", "El concierto más raro" };
            for (int n = 0; n < ids.Count; n++)
            {
                MsgEntrega m;
                frases[ids[n]] = entregas.TryGetValue(ids[n], out m) && !string.IsNullOrWhiteSpace(m.frase) ? m.frase : repuesto[n % 8];
            }
            Fase("grabar", E.cfg.tGrabar); Sincronizar();
        }
        else if (E.fase == "grabar")
        {
            var reparto = Repartir(ids);
            var orden = Mezclar(ids);
            for (int n = 0; n < orden.Count; n++)
                E.tareas.Add(new Tarea { jugador = orden[n], frase = frases[orden[(n + 1) % orden.Count]], recursos = reparto[orden[n]] });
            if (red != null) foreach (var r in recursos.Values) Mandar("R|" + JsonUtility.ToJson(r));
            Fase("editar", E.cfg.tEditar); Sincronizar();
        }
        else if (E.fase == "editar")
        {
            E.entregas = entregas.Values.Where(m => m.proyecto != null).Select(m => m.proyecto).ToList();
            E.orden = Mezclar(E.entregas.Select(p => p.autor));
            E.idx = 0;
            if (E.orden.Count == 0) { Fase("final", 0); Sincronizar(); return; }
            Fase("funcion", 0); E.autor = E.orden[0]; Sincronizar();
        }
    }

    void Voto(MsgVoto m)
    {
        if (E.fase != "funcion" || E.etapa != 0 || m.idx != E.idx) return;
        m.estrellas = Mathf.Clamp(m.estrellas, 1, 5);
        votos[m.id] = m;
        Avanzar(false);
    }

    void Revelar()
    {
        var autor = E.orden[E.idx];
        E.ganancias = E.jugadores.Select(j => new Ganancia { id = j.id }).ToList();
        int suma = 0, n = 0;
        foreach (var v in votos.Values)
        {
            if (v.id == autor) continue;
            suma += v.estrellas; n++;
            var g = E.ganancias.Find(q => q.id == v.id);
            if (v.quien == autor && g != null) g.adivinar += 100;
        }
        var ga = E.ganancias.Find(q => q.id == autor);
        if (ga != null) ga.estrellas = suma * 20;
        foreach (var g in E.ganancias) { var j = E.jugadores.Find(q => q.id == g.id); j.puntos += g.adivinar + g.estrellas; }
        E.promedio = n > 0 ? suma / (float)n : 0;
        E.etapa = 1; Sincronizar();
    }

    void Siguiente()
    {
        if (E.idx < E.orden.Count - 1) { E.idx++; E.etapa = 0; E.autor = E.orden[E.idx]; votos.Clear(); Sincronizar(); }
        else if (E.ronda < E.cfg.rondas) EmpezarRonda();
        else { Fase("final", 0); Sincronizar(); }
    }

    void OtraVez()
    {
        E.jugadores.RemoveAll(j => j.fuera);
        foreach (var j in E.jugadores) j.puntos = 0;
        E.ronda = 0; E.partida = NuevoId(); Fase("lobby", 0); Sincronizar();
    }

    // ---------- lo que envia cada jugador ----------
    void Entregar(string id, string frase = "", List<Recurso> lista = null, Proyecto proyecto = null)
    {
        var m = new MsgEntrega { id = id, fase = E.fase, ronda = E.ronda, frase = frase, proyecto = proyecto };
        if (lista != null) m.recursos = lista;
        TurnoTerminado();
        if (anfitrion) Entrega(m); else Mandar("S|" + JsonUtility.ToJson(m));
    }

    void Votar(string id, string quien, int estrellas)
    {
        var m = new MsgVoto { id = id, quien = quien, estrellas = estrellas, idx = E.idx };
        if (anfitrion) Voto(m); else Mandar("V|" + JsonUtility.ToJson(m));
    }
}
