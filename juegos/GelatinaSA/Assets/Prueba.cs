using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Prueba automatica: -prueba carpeta (un bot juega todo) y -crear / -unirse CODIGO (prueba en linea)
public partial class Juego
{
    bool prueba, vista, pruebaRed;
    string carpeta, fotoNombre;
    int cuadro, enFoto;
    float proximaCompra, proximoLog, inicioReal;
    Vector3 camPos, camMira;
    readonly HashSet<string> hechas = new HashSet<string>();

    static string Argumento(string nombre)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, nombre);
        return i < 0 ? null : i + 1 < a.Length ? a[i + 1] : "";
    }

    void PrepararPrueba()
    {
        carpeta = Argumento("-prueba");
        if (carpeta == null) return;
        prueba = true;
        pruebaRed = Argumento("-crear") != null || Argumento("-unirse") != null;
        Directory.CreateDirectory(carpeta);
        if (!pruebaRed) Time.captureDeltaTime = 0.05f;
        UnityEngine.Random.InitState(5);
    }

    void EmpezarPrueba()
    {
        panel = Panel.Inicio;
        if (!pruebaRed) return;
        inicioReal = Time.realtimeSinceStartup;
        string codigoAmigo = Argumento("-unirse");
        yo.nombre = codigoAmigo == null ? "Ana" : "Beto";
        bool ok = Conectar(codigoAmigo == null, codigoAmigo);
        Debug.Log("PRUEBA conectado=" + ok + " " + estadoRed);
        if (!ok) { Application.Quit(); return; }
        if (codigoAmigo == null) File.WriteAllText(Path.Combine(carpeta, "codigo.txt"), red.Codigo);
        dinero = esInvitado ? 0 : 1000;
        Empezar();
    }

    bool Una(string nombre, bool condicion)
    {
        if (enFoto > 0 || !condicion || !hechas.Add(nombre)) return false;
        fotoNombre = nombre;
        enFoto = 1;
        return true;
    }

    void Vista(Vector3 desde, Vector3 hacia) { vista = true; camPos = desde; camMira = hacia; }

    void LateUpdate()
    {
        if (!prueba || muerto) return;
        if (!pruebaRed) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; }
        cuadro++;
        if (pruebaRed) FotosRed(); else FotosSolo();
        if (enFoto > 0)
        {
            if (vista) { cam.transform.position = camPos; cam.transform.LookAt(camMira); mano.gameObject.SetActive(false); }
            enFoto++;
            if (enFoto == 4) ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, fotoNombre + ".png"));
            if (enFoto == 8) { enFoto = 0; vista = false; tactil = false; mano.gameObject.SetActive(true); if (jugando) panel = ganado ? Panel.Victoria : Panel.Ninguno; }
        }
        cam.enabled = enFoto > 0 || cuadro < 3 || pruebaRed;
    }

    void FotosSolo()
    {
        if (!jugando)
        {
            Una("01-inicio", cuadro > 5);
            if (hechas.Contains("01-inicio") && enFoto == 0) Empezar();
            return;
        }
        Una("02-juego", tiempoJugado > 8 && animGolpe > 0.3f);
        Una("03-recoger", tiempoJugado > 20 && objTipo == 1);
        Una("03b-vender", tiempoJugado > 40 && objTipo == 2 && objId >= 10);
        if (Una("04-tienda", tiempoJugado > 300)) { panel = Panel.Tienda; categoria = "comprar"; }
        Una("05-mochila", tiempoJugado > 700 && Llevo(false) > 10 && suelo.Count > 3);
        if (Una("06-maquinas", nivelSala >= 3 && Tiene("cinta"))) Vista(new Vector3(8, 4.3f, 2), new Vector3(-5, 0, 20));
        if (Una("07-fondo", nivelSala >= 5 && bichos.Count > 30)) Vista(new Vector3(-20, 4.3f, 30), new Vector3(8, 0, 50));
        if (Una("08-bichos", nivelSala >= 5 && hechas.Contains("07-fondo"))) { Lineup(); Vista(new Vector3(0, 1.7f, 53.5f), new Vector3(0, 0.6f, 57)); }
        if (Una("10-movil", tiempoJugado > 1000 && objTipo > 0)) tactil = true;
        if (Una("09-victoria", ganado)) panel = Panel.Victoria;

        if (tiempoJugado >= proximoLog)
        {
            proximoLog += 120;
            int niveles = 0; foreach (var u in mejoras) niveles += u.nivel;
            Debug.Log("PRUEBA min=" + (int)(tiempoJugado / 60) + " dinero=" + Num(dinero) + " ganado=" + Num(totalGanado) + " pagado=" + Num(pagado) + " niveles=" + niveles +
                " sala=" + nivelSala + " asp=" + N("asp") + " cinta=" + N("cinta") + " robot=" + NumRobots + " cazador=" + NumCazadores + " rayo=" + N("rayo") + " fuerza=" + N("fuerza") + " suelo=" + suelo.Count);
        }
        if (ganado && hechas.Contains("09-victoria") && enFoto == 0) { Debug.Log("PRUEBA GANADA en " + tiempoJugado + " s"); Application.Quit(); }
        if (tiempoJugado > 6000) { Debug.Log("PRUEBA NO TERMINA"); Application.Quit(); }
    }

    void FotosRed()
    {
        float t = Time.realtimeSinceStartup - inicioReal;
        string quien = esInvitado ? "invitado" : "anfitrion";
        Jugador otro = null;
        foreach (var j in otros.Values) otro = j;
        if (Una("red-" + quien, t > 45))
        {
            if (otro != null) Vista(otro.avatar.position + new Vector3(2.2f, 2.3f, -3f), otro.avatar.position + Vector3.up);
        }
        if (Time.realtimeSinceStartup >= proximoLog)
        {
            proximoLog = Time.realtimeSinceStartup + 5;
            Debug.Log("PRUEBA " + quien + " t=" + (int)t + " jugadores=" + Jugadores + " bichos=" + bichos.Count + " suelo=" + suelo.Count + " mochila=" + (Llevo(false) + Llevo(true)) + " dinero=" + Num(dinero) + " ganado=" + Num(totalGanado));
        }
        if (t > (esInvitado ? 55 : 62)) Application.Quit();
    }

    // Pone un bicho de cada tipo delante de la camara para revisar los modelos
    void Lineup()
    {
        foreach (var b in bichos) Destroy(b.t.gameObject);
        bichos.Clear();
        for (int i = 0; i < 6; i++)
        {
            var b = CrearBicho(i, false, new Vector3((i - 2.5f) * 1.35f, 0, 57), siguienteId++);
            b.t.rotation = Quaternion.identity;
            b.salto = 3.5f;
        }
    }

    Vector2 Ir(Vector3 p, Vector3 mirar)
    {
        var d = p - yo.pos; d.y = 0;
        // Rodea las maquinas
        var estorbos = new List<Vector3> { PosChancho };
        foreach (var t in trits) if (Activa(t)) estorbos.Add(t.pos);
        foreach (var h in huecos) if (Activo(h)) estorbos.Add(h.pos);
        foreach (var o in estorbos)
        {
            var a = o - yo.pos; a.y = 0;
            if (d.magnitude > 1 && a.magnitude < 2.6f && Vector3.Angle(a, d) < 60 && Plano(p, o) > 2.4f)
                d = Quaternion.Euler(0, Vector3.SignedAngle(a, d, Vector3.up) >= 0 ? 70 : -70, 0) * a;
        }
        bool llegue = d.magnitude < 0.3f;
        var cara = llegue ? mirar - yo.pos : d;
        cara.y = 0;
        if (cara.sqrMagnitude > 0.01f) yo.giro = Quaternion.LookRotation(cara).eulerAngles.y;
        return llegue ? Vector2.zero : new Vector2(0, 1);
    }

    Vector2 Quieto(Vector3 mirar)
    {
        Ir(yo.pos, mirar);
        var d = mirar - (yo.pos + Vector3.up * 1.7f);
        giroX = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -30, 65);
        return Vector2.zero;
    }

    Vector2 IrADepositar(int destino, Vector3 pos)
    {
        if (Plano(yo.pos, pos) > 3.4f) { giroX = 20; return Ir(pos + (new Vector3(0, 0, 3) + pos).normalized * 0.01f + new Vector3(0, 0, 2.4f), pos); }
        Quieto(pos + Vector3.up * 0.8f);
        PedirDepositar(destino);
        return Vector2.zero;
    }

    Vector2 Bot()
    {
        if (ganado) return Vector2.zero;
        bool ahorrar = tiempoJugado > 2700 && nivelSala >= 5;
        if (!pruebaRed && tiempoJugado >= proximaCompra && !ahorrar)
        {
            proximaCompra = tiempoJugado + 1.5f;
            Up barata = null;
            // Ahorra para la siguiente ampliacion, como haria una persona
            var sala = Mejora("sala");
            double meta = sala.nivel < sala.max ? sala.Coste : double.MaxValue;
            if (dinero >= meta) Comprar(sala);
            foreach (var u in mejoras)
            {
                if (u.nivel >= u.max || !Abierta(u) || u == sala || u.Coste > meta * 0.3) continue;
                // Las compras nuevas pesan menos para que el bot ahorre por ellas
                if (barata == null || u.Coste * (u.cat == "comprar" ? 0.35 : 1) < barata.Coste * (barata.cat == "comprar" ? 0.35 : 1)) barata = u;
            }
            if (barata != null) Comprar(barata);
        }
        if (!pruebaRed && dinero > 1 && (ahorrar && dinero > Deuda / 20 || dinero >= Deuda - pagado)) {
            // Entra por el pasillo libre entre la tienda y el agujero
            var sitio = new Vector3(2.6f, 0, 2.2f);
            if (Plano(yo.pos, PosChancho) > 3.6f) return Ir(yo.pos.z > 4.5f && Mathf.Abs(yo.pos.x - 1) > 1.2f ? new Vector3(1, 0, 4.3f) : sitio, PosChancho);
            Quieto(PosChancho + Vector3.up * 1.3f);
            PedirDepositar(20);
            return Vector2.zero;
        }

        int gel = Llevo(false), cubos = Llevo(true);
        if (cubos > 0 && (gel == 0 || cubos + gel >= Capacidad))
        {
            int h = Activo(huecos[1]) && Plano(yo.pos, huecos[1].pos) < Plano(yo.pos, huecos[0].pos) ? 1 : 0;
            return IrADepositar(10 + h, huecos[h].pos);
        }
        int trit = 0;
        for (int i = 1; i < trits.Length; i++) if (Activa(trits[i]) && Plano(yo.pos, trits[i].pos) < Plano(yo.pos, trits[trit].pos)) trit = i;
        if (gel + cubos >= Capacidad) return IrADepositar(trit, trits[trit].pos);
        if (!Tiene("cinta"))
            foreach (var t in trits)
                if (t.bandeja.Count >= 8 || t.bandeja.Count > 0 && t.cola.Count == 0 && gel == 0)
                {
                    var c = t.bandeja[t.bandeja.Count - 1];
                    if (Plano(yo.pos, t.salida) > 2) return Ir(t.salida + new Vector3(0, 0, 1.4f), t.salida);
                    Quieto(c.t.position);
                    PedirAgarrar(c.id);
                    return Vector2.zero;
                }

        Cosa cosa = null; float dc = Tiene("asp") ? AspAlcance + 3 : 9;
        foreach (var c in suelo) { float d = Plano(c.t.position, yo.pos); if (d < dc) { dc = d; cosa = c; } }
        if (cosa != null)
        {
            if (Tiene("asp"))
            {
                CambiarHerramienta(1);
                if (dc > AspAlcance - 0.5f) return Ir(cosa.t.position, cosa.t.position);
                Quieto(cosa.t.position);
                yo.usando = true;
                return Vector2.zero;
            }
            if (dc > Brazos - 0.6f) return Ir(cosa.t.position, cosa.t.position);
            Quieto(cosa.t.position + Vector3.up * 0.2f);
            PedirAgarrar(cosa.id);
            return Vector2.zero;
        }

        int zona = nivelSala;
        double dps = Math.Max(Dano / Intervalo, Tiene("rayo") ? RayoDps : 0);
        while (zona > 0 && dps * 4 < VidaBicho[zona]) zona--;
        CambiarHerramienta(Tiene("rayo") ? 2 : 0);
        Bicho bicho = null; float db = 999;
        foreach (var b in bichos) { float d = Plano(b.t.position, yo.pos); if (b.tipo == zona && d < db) { db = d; bicho = b; } }
        giroX = 18;
        if (bicho != null)
        {
            float alcance = yo.herramienta == 2 ? RayoAlcance : Alcance;
            if (db > alcance * 0.85f) return Ir(bicho.t.position, bicho.t.position);
            Quieto(bicho.t.position + Vector3.up * 0.5f);
            if (yo.herramienta == 2) yo.usando = true; else Atacar();
            return Vector2.zero;
        }
        var centro = new Vector3(0, 0, ZonaZ[zona].x + 2);
        return gel > 0 ? IrADepositar(trit, trits[trit].pos) : Ir(centro, centro);
    }
}
