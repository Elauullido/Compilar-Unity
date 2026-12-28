using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

// Cooperativo de hasta 4: dinero y mejoras compartidos, cada uno con su mochila
public partial class Juego
{
    Red red;
    bool esInvitado;
    float tEnvio;
    string estadoRed = "";

    static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    static float Lf(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static string Limpio(string s) => new string(s.Where(c => char.IsLetterOrDigit(c)).Take(12).ToArray());

    bool Conectar(bool crear, string codigo)
    {
        try
        {
            red = new Red();
            if (crear) red.Crear(); else red.Unirse(codigo);
            esInvitado = !crear;
            if (esInvitado) { LimpiarMundo(); red.Todos("N " + Limpio(yo.nombre)); }
            estadoRed = "";
            return true;
        }
        catch (Exception e)
        {
            estadoRed = e is AggregateException ? "Sin conexión a internet" : e.Message;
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
    }

    // Acciones del jugador local: si es invitado se mandan al anfitrion
    void PedirGolpe() { if (esInvitado) red.Todos("G"); else Golpear(yo); }
    void PedirAgarrar(int id) { if (esInvitado) red.Todos("A " + id); else Agarrar(yo, id); }
    void PedirDepositar(int destino) { if (esInvitado) red.Todos("D " + destino); else Depositar(yo, destino); }
    void PedirCompra(Up u) { if (esInvitado) red.Todos("B " + u.id); else Comprar(u); }
    void PedirObra(int i, int tipo) { if (esInvitado) red.Todos("C " + i + " " + tipo); else Construir(i, tipo); }

    void Anunciar(string s)
    {
        Avisar(s);
        if (red != null && !esInvitado) red.Todos("T " + s);
    }

    void Recibir()
    {
        if (red == null) return;
        string ultimo = null;
        while (red != null && red.entrada.TryDequeue(out var m))
        {
            if (esInvitado)
            {
                if (m.msg == "-") { Salir("Se perdió la conexión con la sala"); return; }
                if (m.msg.StartsWith("S~")) ultimo = m.msg;
                else if (m.msg.StartsWith("T ")) Avisar(m.msg.Substring(2));
                continue;
            }
            if (m.c == null) { Salir("Se perdió la conexión"); return; }
            Jugador j;
            var a = m.msg.Split(' ');
            if (m.msg == "+")
            {
                otros[m.c.id] = new Jugador { id = m.c.id, con = m.c, nombre = "Amigo", avatar = ModeloAvatar(m.c.id) };
                red.conexiones.Add(m.c);
                Avisar("¡Alguien se unió a la sala!");
                continue;
            }
            if (!otros.TryGetValue(m.c.id, out j)) continue;
            try
            {
                switch (a[0])
                {
                    case "-": Irse(j); break;
                    case "N": j.nombre = a[1]; break;
                    case "P":
                        j.meta = new Vector3(Lf(a[1]), 0, Lf(a[2])); j.giro = Lf(a[3]);
                        j.herramienta = Mathf.Clamp(int.Parse(a[4]), 0, 2); j.usando = a[5] == "1"; j.pos = j.meta;
                        break;
                    case "G": Golpear(j); break;
                    case "A": Agarrar(j, int.Parse(a[1])); break;
                    case "D": Depositar(j, int.Parse(a[1])); break;
                    case "C": Construir(int.Parse(a[1]), int.Parse(a[2])); break;
                    case "B": if (porId.ContainsKey(a[1])) Comprar(porId[a[1]]); break;
                }
            }
            catch (FormatException) { }
            catch (IndexOutOfRangeException) { }
        }
        if (ultimo != null) Aplicar(ultimo);
    }

    void Irse(Jugador j)
    {
        // Lo que llevaba cae al suelo
        foreach (var c in j.carga)
        {
            CancelarVuelo(c.t);
            c.t.gameObject.SetActive(true);
            c.t.localScale = Vector3.one;
            c.t.position = j.pos + new Vector3(UnityEngine.Random.Range(-1f, 1f), c.cubo ? 0.05f : 0, UnityEngine.Random.Range(-1f, 1f));
            c.t.rotation = Quaternion.identity;
            c.reservada = false;
            suelo.Add(c);
        }
        Destroy(j.avatar.gameObject);
        red.conexiones.Remove(j.con);
        otros.Remove(j.id);
        Avisar(j.nombre + " salió de la sala");
    }

    void Salir(string motivo)
    {
        red?.Cerrar();
        red = null;
        estadoRed = motivo;
        Reiniciar();
    }

    void Enviar()
    {
        if (red == null || Time.unscaledTime < tEnvio) return;
        tEnvio = Time.unscaledTime + (esInvitado ? 0.1f : 0.15f);
        if (esInvitado) { red.Todos("P " + F(yo.pos.x) + " " + F(yo.pos.z) + " " + F(yo.giro) + " " + yo.herramienta + " " + (yo.usando ? 1 : 0)); return; }
        if (otros.Count == 0) return;

        var s = new StringBuilder("S~");
        s.Append(dinero.ToString("R")).Append('~').Append(vendido.ToString("R")).Append('~').Append(F(resta)).Append('~').Append(fase).Append('~');
        s.Append(string.Join(",", mejoras.Select(u => u.nivel.ToString()).ToArray())).Append('~');
        foreach (var b in bichos)
            s.Append(b.id).Append(',').Append(b.tipo).Append(',').Append(b.oro ? 1 : 0).Append(',').Append(F(b.t.position.x)).Append(',').Append(F(b.t.position.z)).Append(',').Append(F((float)(b.hp / b.max))).Append(';');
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
            var n = new int[12];
            foreach (var c in j.carga) n[Clase(c)]++;
            s.Append(j.con == null ? "" : j.con.clave).Append(',').Append(j.id).Append(',').Append(F(j.pos.x)).Append(',').Append(F(j.pos.z)).Append(',').Append(F(j.giro)).Append(',')
             .Append(j.herramienta).Append(',').Append(Limpio(j.nombre)).Append(',').Append(string.Join(".", n.Select(x => x.ToString()).ToArray())).Append(';');
        }
        s.Append('~').Append(string.Join(",", trits.Select(t => t.cola.Count.ToString()).ToArray())).Append('~');
        foreach (var r in robots.Concat(cazadores))
            s.Append(cazadores.Contains(r) ? 1 : 0).Append(',').Append(F(r.t.position.x)).Append(',').Append(F(r.t.position.z)).Append(',').Append(F(r.t.eulerAngles.y)).Append(';');
        s.Append('~').Append(ronda).Append('~').Append(ciudad).Append('~').Append(F(tiempoJugado));
        red.Todos(s.ToString());
    }

    readonly Dictionary<int, Cosa> cosasRed = new Dictionary<int, Cosa>();

    void Aplicar(string msg)
    {
        var p = msg.Split('~');
        var nuevo = double.Parse(p[1], CultureInfo.InvariantCulture);
        if (nuevo > dinero) Sonar(sMoneda, 0.3f, 1);
        dinero = nuevo;
        vendido = double.Parse(p[2], CultureInfo.InvariantCulture);
        resta = Lf(p[3]);
        ronda = int.Parse(p[11]);
        p[12].CopyTo(0, ciudad, 0, 25);
        tiempoJugado = Lf(p[13]);
        int nueva = int.Parse(p[4]);
        if (nueva != fase)
        {
            if (nueva == Jugando_ && (fase == Derrota_ || ronda == 1)) VaciarFabrica();
            EntrarFase(nueva);
        }
        var niveles = p[5].Split(',');
        for (int i = 0; i < mejoras.Count && i < niveles.Length; i++) mejoras[i].nivel = int.Parse(niveles[i]);
        ActualizarFabrica();

        var vistos = new HashSet<int>();
        foreach (var e in p[6].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            int id = int.Parse(a[0]);
            vistos.Add(id);
            var pos = new Vector3(Lf(a[3]), 0, Lf(a[4]));
            var b = bichos.Find(o => o.id == id) ?? CrearBicho(int.Parse(a[1]), a[2] == "1", pos, id);
            b.meta = pos;
            double hp = Lf(a[5]) * b.max;
            if (hp < b.hp) b.dolor = 1;
            b.hp = hp;
        }
        for (int i = bichos.Count - 1; i >= 0; i--)
            if (!vistos.Contains(bichos[i].id)) { Salpicar(bichos[i]); bichos.RemoveAt(i); }

        vistos.Clear();
        suelo.Clear();
        foreach (var t in trits) t.bandeja.Clear();
        foreach (var e in p[7].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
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
            c.t.position = pos;
            suelo.Add(c);
        }
        foreach (var id in cosasRed.Keys.Where(k => !vistos.Contains(k)).ToList())
        {
            Destroy(cosasRed[id].t.gameObject);
            cosasRed.Remove(id);
        }

        var ids = new HashSet<int>();
        foreach (var e in p[8].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            var n = a[7].Split('.').Select(int.Parse).ToArray();
            if (a[0] != "" && a[0] == red.miClave)
            {
                int antes = yo.cuenta.Sum();
                Array.Copy(n, yo.cuenta, 12);
                if (yo.cuenta.Sum() > antes) Sonar(sPop, 0.45f, 1);
                continue;
            }
            int id = int.Parse(a[1]);
            ids.Add(id);
            var pos = new Vector3(Lf(a[2]), 0, Lf(a[3]));
            if (!otros.TryGetValue(id, out var j)) otros[id] = j = new Jugador { id = id, avatar = ModeloAvatar(id), pos = pos };
            j.meta = pos; j.giro = Lf(a[4]); j.herramienta = int.Parse(a[5]); j.nombre = a[6];
        }
        foreach (var id in otros.Keys.Where(k => !ids.Contains(k)).ToList()) { Destroy(otros[id].avatar.gameObject); otros.Remove(id); }

        var colas = p[9].Split(',');
        for (int i = 0; i < trits.Length; i++) trits[i].enCola = int.Parse(colas[i]);

        int nr = 0, nc = 0;
        foreach (var e in p[10].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(',');
            bool caz = a[0] == "1";
            var lista = caz ? cazadores : robots;
            int i = caz ? nc++ : nr++;
            var r = i < lista.Count ? lista[i] : NuevoRobot(lista, caz);
            r.t.position = new Vector3(Lf(a[1]), 0, Lf(a[2]));
            r.t.rotation = Quaternion.Euler(0, Lf(a[3]), 0);
        }
    }

    void AnimarJugadores(float dt)
    {
        foreach (var j in otros.Values)
        {
            var t = j.avatar;
            t.position = Vector3.Lerp(t.position, j.meta, dt * 10);
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, j.giro, 0), dt * 10);
            if (esInvitado) j.pos = j.meta;
        }
    }
}
