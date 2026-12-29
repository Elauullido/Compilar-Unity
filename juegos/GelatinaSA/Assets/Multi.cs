using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

// Cooperativo de hasta 4: la cuota es del equipo; cada uno tiene su dinero, sus armas y su mochila.
// El anfitrion simula; los invitados predicen lo suyo para no notar la demora.
public partial class Juego
{
    Red red;
    bool esInvitado;
    float tEnvio, tEstado, intervaloRed = 0.1f, ultimoEstado;
    string estadoRed = "";
    readonly StringBuilder eventos = new StringBuilder();
    readonly Dictionary<int, float> ocultas = new Dictionary<int, float>();

    static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    static float Lf(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static double Ld(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    static string Limpio(string s) => new string(s.Where(c => char.IsLetterOrDigit(c)).Take(12).ToArray());

    static string Apretar(string s)
    {
        var b = Encoding.UTF8.GetBytes(s);
        var m = new MemoryStream();
        using (var z = new DeflateStream(m, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(b, 0, b.Length);
        return "Z" + Convert.ToBase64String(m.ToArray());
    }

    static string Soltar(string s)
    {
        using (var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(s.Substring(1))), CompressionMode.Decompress))
        using (var l = new StreamReader(z, Encoding.UTF8)) return l.ReadToEnd();
    }

    bool Conectar(bool crear, string codigo)
    {
        try
        {
            red = new Red();
            if (crear) red.Crear(); else red.Unirse(codigo);
            esInvitado = !crear;
            if (esInvitado) { LimpiarMundo(); red.Todos("N " + Limpio(yo.nombre) + " " + MiUid + " " + yo.atuendo); PlayerPrefs.SetString("ultimaSala", red.Codigo); }
            estadoRed = "";
            return true;
        }
        catch (Exception e)
        {
            estadoRed = e is IOException ? (crear ? "El servidor no responde, intenta de nuevo" : "Sala no encontrada") : e is AggregateException || e is System.Net.Sockets.SocketException ? "Sin conexión a internet" : e.Message;
            red?.Cerrar();
            red = null;
            esInvitado = false;
            return false;
        }
    }

    void LimpiarMundo()
    {
        foreach (var b in bichos) Destroy(b.t.gameObject);
        bichos.Clear();
        foreach (var c in suelo) Destroy(c.t.gameObject);
        suelo.Clear();
        foreach (var u in mejoras) u.nivel = 0;
        dinero = 0;
    }

    // ---------- Acciones del jugador local ----------
    string Donde() => F(yo.pos.x) + " " + F(yo.pos.z) + " " + F(yo.giro) + " " + yo.herramienta;

    void PedirGolpe(Vector3 meta)
    {
        if (!esInvitado) { Golpear(yo, meta); return; }
        red.Todos("G " + Donde() + " " + F(meta.x) + " " + F(meta.z));
        PredecirGolpe(meta);
    }

    void PedirAgarrar(int id)
    {
        if (!esInvitado) { Agarrar(yo, id); return; }
        if (Time.time < yo.tAgarre) return;
        yo.tAgarre = Time.time + CadaAgarre * 0.9f;
        red.Todos("A " + Donde() + " " + id);
        // Se ve recogido al instante, sin esperar la respuesta
        var c = suelo.Find(o => o.id == id);
        if (c == null || Llevo(false) + Llevo(true) >= Capacidad) return;
        ocultas[id] = Time.time + 1.5f;
        c.t.gameObject.SetActive(false);
        FxVuelo(c.tipo, c.cubo, c.oro, c.t.position, cam.transform);
        Sonar(sPop, 0.45f, 1);
    }

    void PedirDepositar(int destino)
    {
        if (!esInvitado) { Depositar(yo, destino); return; }
        if (Time.time < yo.tAgarre) return;
        yo.tAgarre = Time.time + CadaAgarre * 0.9f;
        red.Todos("D " + Donde() + " " + destino);
        bool hueco = destino >= 10;
        for (int i = hueco ? 1 : 0; i < NumTipos * 2; i += 2)
        {
            if (yo.cuenta[i] == 0) continue;
            yo.cuenta[i]--;
            var fin = hueco ? huecos[destino - 10].pos : trits[destino].pos + Vector3.up * 1.7f;
            FxVuelo(i / 2, hueco, false, yo.pos + Vector3.up * 0.8f + Quaternion.Euler(0, yo.giro, 0) * Vector3.forward * 0.9f, fin);
            break;
        }
    }

    void PedirCompra(Up u) { if (esInvitado) red.Todos("B " + u.id); else Comprar(u); }
    void PedirObra(int i, int tipo) { if (esInvitado) red.Todos("C " + i + " " + tipo); else Construir(i, tipo, yo); }
    void PedirApuesta(int cuanto) { if (esInvitado) red.Todos("R " + Donde() + " " + cuanto); else Apostar(yo, cuanto); }

    void Anunciar(string s)
    {
        Avisar(s);
        if (red != null && !esInvitado) red.Todos("T " + s);
    }

    void Evento(string e) { if (red != null && !esInvitado && otros.Count > 0) eventos.Append(e).Append(';'); }

    // ---------- Recibir ----------
    void Recibir()
    {
        if (red == null) return;
        string ultimo = null;
        while (red != null && red.entrada.TryDequeue(out var m))
        {
            if (esInvitado)
            {
                if (m.msg == "-") { Salir("Se perdió la conexión con la sala"); return; }
                if (m.msg.StartsWith("Z")) ultimo = m.msg;
                else if (m.msg.StartsWith("T ")) Avisar(m.msg.Substring(2));
                else if (m.msg.StartsWith("V ")) Eventos(m.msg.Substring(2));
                continue;
            }
            if (m.c == null) { Salir("Se perdió la conexión"); return; }
            Jugador j;
            var a = m.msg.Split(' ');
            if (m.msg == "+")
            {
                var nuevo = otros[m.c.id] = new Jugador { id = m.c.id, con = m.c, nombre = "Amigo", atuendo = m.c.id % 4, avatar = ModeloAvatar(m.c.id % 4) };
                nuevo.meta = nuevo.desde = nuevo.pos;
                red.conexiones.Add(m.c);
                Avisar("¡Alguien se unió a la sala!");
                continue;
            }
            if (!otros.TryGetValue(m.c.id, out j)) continue;
            try
            {
                if (a[0] == "-") { Irse(j); continue; }
                if (a[0] == "N") { Presentarse(j, a[1], a[2], int.Parse(a[3])); continue; }
                if (a[0] == "U") { j.atuendo = int.Parse(a[1]); Revestir(j); continue; }
                actual = j;
                if (a[0] == "P" || a[0] == "G" || a[0] == "A" || a[0] == "D" || a[0] == "R" || a[0] == "Q")
                {
                    // Cada accion trae donde estaba quien la hizo
                    var p = new Vector3(Lf(a[1]), 0, Lf(a[2]));
                    j.desde = j.avatar.position; j.meta = j.pos = p; j.tMeta = Time.time;
                    j.giro = Lf(a[3]);
                    j.herramienta = Mathf.Clamp(int.Parse(a[4]), 0, 5);
                    if (!DisponibleH(j.herramienta)) j.herramienta = 0;
                }
                switch (a[0])
                {
                    case "P": j.usando = a[5] == "1"; j.enPausa = a[6] == "1"; j.listo = fase == Descanso_ && a[7] == "1"; break;
                    case "G": Golpear(j, new Vector3(Lf(a[5]), 0, Lf(a[6]))); break;
                    case "A": Agarrar(j, int.Parse(a[5])); break;
                    case "D": Depositar(j, int.Parse(a[5])); break;
                    case "R": Apostar(j, int.Parse(a[5])); break;
                    case "Q": PonerIman(j); break;
                    case "J": PagarTodo(j); break;
                    case "E": if (fase == Jugando_) Vendar(j); break;
                    case "K": Jugar21(j, int.Parse(a[1])); break;
                    case "H": JugarVasos(j, int.Parse(a[1]), int.Parse(a[2])); break;
                    case "M": CumplirPatio(int.Parse(a[1])); break;
                    case "W": PonerModo(a[1] == "1", int.Parse(a[2]), int.Parse(a[3])); break;
                    case "C": Construir(int.Parse(a[1]), int.Parse(a[2]), j); break;
                    case "B": if (porId.ContainsKey(a[1])) Comprar(porId[a[1]], j); break;
                }
            }
            catch (FormatException) { }
            catch (IndexOutOfRangeException) { }
            finally { actual = null; }
        }
        if (ultimo != null) Aplicar(Soltar(ultimo));
    }

    void Irse(Jugador j)
    {
        // Si vuelve antes de que termine la partida, recupera lo suyo
        if (j.uid != "") ausentes[j.uid] = (j.dinero, new Dictionary<string, int>(j.niveles));
        // Lo que llevaba cae al suelo
        foreach (var c in j.carga)
        {
            CancelarVuelo(c.t);
            c.t.gameObject.SetActive(true);
            c.t.localScale = Vector3.one;
            c.t.position = EnSuelo(j.pos + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f))) + Vector3.up * (c.cubo ? 0.05f : 0);
            c.t.rotation = Quaternion.identity;
            c.reservada = false;
            suelo.Add(c);
        }
        QuitarAvatar(j);
        red.conexiones.Remove(j.con);
        otros.Remove(j.id);
        Avisar(j.nombre + " salió de la sala");
    }

    // Lo de cada quien queda guardado mientras la sala siga viva
    readonly Dictionary<string, (double dinero, Dictionary<string, int> niveles)> ausentes = new Dictionary<string, (double, Dictionary<string, int>)>();

    string MiUid
    {
        get
        {
            if (prueba) return "prueba" + yo.nombre;
            var id = PlayerPrefs.GetString("uid", "");
            if (id == "") { id = Guid.NewGuid().ToString("N").Substring(0, 16); PlayerPrefs.SetString("uid", id); PlayerPrefs.Save(); }
            return id;
        }
    }

    void Presentarse(Jugador j, string nombre, string uid, int atuendo)
    {
        j.nombre = nombre;
        // Si todavia figuraba la conexion anterior, se cierra primero
        foreach (var viejo in otros.Values.Where(o => o != j && o.uid == uid).ToList()) Irse(viejo);
        j.uid = uid;
        j.atuendo = atuendo;
        Revestir(j);
        if (!ausentes.TryGetValue(uid, out var g)) return;
        j.dinero = g.dinero;
        foreach (var n in g.niveles) j.niveles[n.Key] = n.Value;
        ausentes.Remove(uid);
        Anunciar(nombre + " volvió y recuperó su progreso");
    }

    void Revestir(Jugador j)
    {
        var nuevo = ModeloAvatar(j.atuendo);
        nuevo.position = j.avatar.position;
        nuevo.rotation = j.avatar.rotation;
        Destroy(j.avatar.gameObject);
        j.avatar = nuevo;
    }

    void Salir(string motivo)
    {
        red?.Cerrar();
        red = null;
        estadoRed = motivo;
        Reiniciar();
    }

    // ---------- Enviar ----------
    void Enviar()
    {
        if (red == null) return;
        if (!esInvitado && eventos.Length > 0) { red.Todos("V " + eventos); eventos.Length = 0; }
        if (Time.unscaledTime < tEnvio) return;
        if (esInvitado) { tEnvio = Time.unscaledTime + 0.07f; red.Todos("P " + Donde() + " " + (yo.usando ? 1 : 0) + " " + (EnMenuPausa ? 1 : 0) + " " + (yo.listo ? 1 : 0)); return; }
        tEnvio = Time.unscaledTime + 0.085f;
        // Si la conexion va atrasada, mejor saltarse un estado que acumular demora
        if (otros.Count == 0 || red.Pendientes > 2) return;

        var s = new StringBuilder("S~");
        s.Append(vendido.ToString("R")).Append('~').Append(F(resta)).Append('~').Append(fase).Append('~');
        s.Append(string.Join(",", mejoras.Select(u => u.nivel.ToString()).ToArray())).Append('~');
        foreach (var b in bichos)
            s.Append(b.id).Append(',').Append(b.tipo).Append(',').Append((b.oro ? 1 : 0) + (b.gigante ? 2 : 0) + (b.fusion ? 4 : 0)).Append(',').Append(F(b.t.position.x)).Append(',').Append(F(b.t.position.z)).Append(',').Append(F((float)(b.hp / b.max))).Append(',').Append(F(b.yaw)).Append(';');
        s.Append('~');
        var cosas = new List<Cosa>(suelo);
        foreach (var t in trits) { cosas.AddRange(t.bandeja); cosas.AddRange(t.enCinta); }
        foreach (var c in cosas)
        {
            // Las que estan en el aire se envian ya en su destino
            var v = vuelos.Find(o => o.t == c.t);
            var p = v != null && v.destino == null ? v.hasta : c.t.position;
            s.Append(c.id).Append(',').Append(c.tipo).Append(',').Append(c.cubo ? 1 : 0).Append(',').Append(c.oro ? 1 : 0).Append(',').Append(F(p.x)).Append(',').Append(F(p.y)).Append(',').Append(F(p.z)).Append(';');
        }
        s.Append('~');
        foreach (var j in otros.Values.Concat(new[] { yo }))
        {
            var n = new int[NumTipos * 2];
            foreach (var c in j.carga) n[Clase(c)]++;
            s.Append(j.con == null ? "" : j.con.clave).Append(',').Append(j.id).Append(',').Append(F(j.pos.x)).Append(',').Append(F(j.pos.z)).Append(',').Append(F(j.giro)).Append(',')
             .Append(j.herramienta).Append(',').Append(Limpio(j.nombre)).Append(',').Append(string.Join(".", n.Select(x => x.ToString()).ToArray())).Append(',')
             .Append(j.dinero.ToString("R")).Append(',').Append(j.usando ? 1 : 0).Append(',')
             .Append(string.Join(".", mejoras.Where(u => u.personal).Select(u => (j == yo ? u.nivel : j.Nivel(u.id)).ToString()).ToArray())).Append(',').Append(j.atuendo).Append(',').Append(F(j.vida)).Append(',').Append((j == yo ? yo.listo : j.listo) ? 1 : 0).Append(';');
        }
        s.Append('~').Append(string.Join(",", trits.Select(t => t.cola.Count.ToString()).ToArray())).Append('~');
        foreach (var r in robots.Concat(cazadores))
            s.Append(cazadores.Contains(r) ? 1 : 0).Append(',').Append(F(r.t.position.x)).Append(',').Append(F(r.t.position.z)).Append(',').Append(F(r.t.eulerAngles.y)).Append(';');
        s.Append('~').Append(ronda).Append('~').Append(ciudad).Append('~').Append(F(tiempoJugado)).Append('~').Append(deuda.ToString("R")).Append('~').Append(prestado ? 1 : 0).Append('~').Append(quiebra ? 1 : 0).Append('~').Append(final_).Append('~').Append(patiosHechos + patiosFallados * 16).Append('~')
         .Append(string.Join("", modosRobot.Select(x => x.ToString()).ToArray())).Append(string.Join("", modosCaz.Select(x => x.ToString()).ToArray()));
        s.Append('~').Append(F(hordaDesde)).Append('~').Append(pausas);
        red.Todos(Apretar(s.ToString()));
    }

    // ---------- Aplicar el estado (invitado) ----------
    readonly Dictionary<int, Cosa> cosasRed = new Dictionary<int, Cosa>();

    void Aplicar(string msg)
    {
        var p = msg.Split('~');
        float ahora = Time.time;
        if (ultimoEstado > 0) intervaloRed = Mathf.Lerp(intervaloRed, Mathf.Clamp(ahora - ultimoEstado, 0.05f, 0.4f), 0.1f);
        ultimoEstado = ahora;

        vendido = Ld(p[1]);
        resta = Lf(p[2]);
        ronda = int.Parse(p[10]);
        p[11].CopyTo(0, ciudad, 0, 25);
        tiempoJugado = Lf(p[12]);
        deuda = Ld(p[13]);
        prestado = p[14] == "1";
        quiebra = p[15] == "1";
        int finalNuevo = int.Parse(p[16]);
        if (finalNuevo >= 0 && finalNuevo != final_) Conseguir(finalNuevo);
        final_ = finalNuevo;
        hordaDesde = Lf(p[19]);
        pausas = int.Parse(p[20]);
        int patios = int.Parse(p[17]);
        patiosHechos = patios % 16;
        patiosFallados = patios / 16;
        for (int i = 0; i < p[18].Length && i < 11; i++) { if (i < 6) modosRobot[i] = p[18][i] - '0'; else modosCaz[i - 6] = p[18][i] - '0'; }
        int nueva = int.Parse(p[3]);
        if (nueva != fase)
        {
            if (nueva == Jugando_ && (fase == Derrota_ || ronda == 1) || nueva == Descanso_ && fase == Derrota_) VaciarFabrica();
            EntrarFase(nueva);
        }
        var niveles = p[4].Split(',');
        for (int i = 0; i < mejoras.Count && i < niveles.Length; i++) if (!mejoras[i].personal) mejoras[i].nivel = int.Parse(niveles[i]);
        ActualizarFabrica();

        var vistos = new HashSet<int>();
        foreach (var e in p[5].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            int id = int.Parse(a[0]);
            vistos.Add(id);
            var pos = new Vector3(Lf(a[3]), 0, Lf(a[4]));
            var b = bichos.Find(o => o.id == id) ?? CrearBicho(int.Parse(a[1]), (int.Parse(a[2]) & 1) == 1, pos, id, (int.Parse(a[2]) & 2) != 0);
            b.desde = b.t.position; b.meta = pos; b.tMeta = ahora;
            double hp = Lf(a[5]) * b.max;
            b.yaw = Lf(a[6]);
            if ((int.Parse(a[2]) & 4) != 0 && !b.fusion) { Fusionar(b); hp = Lf(a[5]) * b.max; }
            if (hp < b.hp - 0.001) b.dolor = 1;
            b.hp = hp;
        }
        for (int i = bichos.Count - 1; i >= 0; i--)
            if (!vistos.Contains(bichos[i].id)) { Salpicar(bichos[i]); bichos.RemoveAt(i); }

        vistos.Clear();
        suelo.Clear();
        foreach (var t in trits) t.bandeja.Clear();
        foreach (var e in p[6].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            int id = int.Parse(a[0]);
            vistos.Add(id);
            var pos = new Vector3(Lf(a[4]), Lf(a[5]), Lf(a[6]));
            if (!cosasRed.TryGetValue(id, out var c))
            {
                c = new Cosa { id = id, tipo = int.Parse(a[1]), cubo = a[2] == "1", oro = a[3] == "1" };
                c.t = c.cubo ? ModeloCubo(ColorDe(c.tipo, c.oro), pos) : ModeloGelatina(ColorDe(c.tipo, c.oro), pos);
                cosasRed[id] = c;
            }
            c.destino = pos;
            c.t.gameObject.SetActive(!(ocultas.TryGetValue(id, out var hasta) && hasta > ahora));
            suelo.Add(c);
        }
        foreach (var id in cosasRed.Keys.Where(k => !vistos.Contains(k)).ToList())
        {
            Destroy(cosasRed[id].t.gameObject);
            cosasRed.Remove(id);
        }

        var ids = new HashSet<int>();
        foreach (var e in p[7].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            var n = a[7].Split('.').Select(int.Parse).ToArray();
            double plata = Ld(a[8]);
            if (a[0] != "" && a[0] == red.miClave)
            {
                yo.id = int.Parse(a[1]);
                yo.vida = Lf(a[12]);
                Array.Copy(n, yo.cuenta, yo.cuenta.Length);
                if (plata > dinero) Sonar(sMoneda, 0.3f, 1);
                dinero = plata;
                var mios = a[10].Split('.');
                int k = 0;
                foreach (var u in mejoras) if (u.personal && k < mios.Length) u.nivel = int.Parse(mios[k++]);
                continue;
            }
            int id = int.Parse(a[1]);
            ids.Add(id);
            var pos = new Vector3(Lf(a[2]), 0, Lf(a[3]));
            int ropa = int.Parse(a[11]);
            if (!otros.TryGetValue(id, out var j)) { otros[id] = j = new Jugador { id = id, atuendo = ropa, avatar = ModeloAvatar(ropa), pos = pos }; j.avatar.position = pos; }
            if (j.atuendo != ropa) { j.atuendo = ropa; Revestir(j); }
            j.desde = j.avatar.position; j.meta = pos; j.tMeta = ahora;
            j.listo = a[13] == "1";
            j.giro = Lf(a[4]); j.herramienta = int.Parse(a[5]); j.nombre = a[6]; j.dinero = plata; j.usando = a[9] == "1";
        }
        foreach (var id in otros.Keys.Where(k => !ids.Contains(k)).ToList()) { QuitarAvatar(otros[id]); otros.Remove(id); }

        var colas = p[8].Split(',');
        for (int i = 0; i < trits.Length; i++) trits[i].enCola = int.Parse(colas[i]);

        int nr = 0, nc = 0;
        foreach (var e in p[9].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            bool caz = a[0] == "1";
            var lista = caz ? cazadores : robots;
            int i = caz ? nc++ : nr++;
            var r = i < lista.Count ? lista[i] : NuevoRobot(lista, caz);
            r.desde = r.t.position; r.destino = new Vector3(Lf(a[1]), 0, Lf(a[2])); r.tMeta = ahora;
            r.t.rotation = Quaternion.Euler(0, Lf(a[3]), 0);
        }
    }

    float Tramo(float desde) => Mathf.Clamp01((Time.time - desde) / (intervaloRed * 1.15f));

    // Entre un estado y el siguiente, todo se mueve de forma continua
    void Suavizar(float dt)
    {
        if (!esInvitado) return;
        foreach (var c in suelo) if (!vuelos.Exists(v => v.t == c.t)) c.t.position = Vector3.Lerp(c.t.position, c.destino, dt * 14);
        foreach (var r in robots) r.t.position = Vector3.Lerp(r.desde, r.destino, Tramo(r.tMeta));
        foreach (var r in cazadores) r.t.position = Vector3.Lerp(r.desde, r.destino, Tramo(r.tMeta));
    }

    // ---------- Cosas que pasan, para verlas en la otra pantalla ----------
    void Eventos(string lista)
    {
        foreach (var e in lista.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(' ');
            int id;
            Jugador j = null;
            if (a[0] == "q") { CrearIman(new Vector3(Lf(a[1]), 0, Lf(a[2])), Lf(a[3])); continue; }
            if (a[0] == "k") { if (int.Parse(a[1]) == yo.id) { if (enCasino) SalirCasino(); if (enPatio) SalirPatio(); Desmayo(); } continue; }
            if (a[0] == "j") { Ver21(int.Parse(a[1]), int.Parse(a[2]), a[3], a[4], Ld(a[5])); continue; }
            if (a[0] == "h") { if (int.Parse(a[1]) == yo.id) VerVasos(int.Parse(a[2]), int.Parse(a[3]), Ld(a[4]), Ld(a[5])); continue; }
            if (a[0] != "v")
            {
                id = int.Parse(a[1]);
                if (a[0] == "r") { if (id == yo.id) GirarRodillos(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), Ld(a[5]), Ld(a[6])); else SonarRodillos(id); continue; }
                if (id == yo.id || !otros.TryGetValue(id, out j)) continue;
            }
            switch (a[0])
            {
                case "g": FxGolpe(j, int.Parse(a[2]), new Vector3(Lf(a[3]), 0, Lf(a[4])), null); break;
                case "a": FxVuelo(int.Parse(a[2]), a[3] == "1", a[4] == "1", new Vector3(Lf(a[5]), Lf(a[6]), Lf(a[7])), j.avatar); break;
                case "d": FxVuelo(int.Parse(a[2]), a[3] == "1", a[4] == "1", j.avatar.position + Vector3.up * 1.1f, new Vector3(Lf(a[5]), Lf(a[6]), Lf(a[7]))); break;
                case "v":
                    var donde = new Vector3(Lf(a[1]), 0.9f, Lf(a[2]));
                    carteles.Add(new Cartel { p = donde, s = "+$" + Num(Ld(a[3])), c = new Color(0.4f, 1f, 0.4f), t = 1 });
                    if (Plano(donde, yo.pos) < 12) Sonar(sMoneda, 0.3f, UnityEngine.Random.Range(0.95f, 1.1f));
                    break;
            }
        }
    }
}
