using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Prueba automatica: -prueba carpeta (un bot juega todo) y -crear / -unirse CODIGO (prueba en linea)
public partial class Juego
{
    bool prueba, vista, pruebaRed, pruebaDerrota;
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
        // Si el anfitrion se va, el juego vuelve al menu: se comprueba y se cierra
        if (codigoAmigo != null && yaConectado && !reconectar) { StartCoroutine(VolvioAlMenu()); return; }
        reconectar = false;
        yaConectado = true;
        yo.nombre = codigoAmigo == null ? "Ana" : "Beto";
        bool ok = Conectar(codigoAmigo == null, codigoAmigo);
        Debug.Log("PRUEBA conectado=" + ok + " " + estadoRed);
        if (!ok) { Application.Quit(); return; }
        if (codigoAmigo == null) File.WriteAllText(Path.Combine(carpeta, "codigo.txt"), red.Codigo);
        dinero = esInvitado ? 0 : 1000;
        EmpezarSala();
    }

    static bool yaConectado, reconectar, yaReconecto;

    System.Collections.IEnumerator VolvioAlMenu()
    {
        while (!listo) yield return null;
        yield return new WaitForSecondsRealtime(3);
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, "red-invitado-menu.png"));
        yield return new WaitForSecondsRealtime(1.5f);
        Debug.Log("PRUEBA invitado volvio al menu: " + estadoRed + " panel=" + panel);
        Application.Quit();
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
        if (!listo)
        {
            if (!pruebaRed && avance > 0.6f && hechas.Add("00-carga")) ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, "00-carga.png"));
            return;
        }
        if (!pruebaRed) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; }
        cuadro++;
        if (pruebaRed) FotosRed(); else FotosSolo();
        if (enFoto > 0)
        {
            if (vista) { cam.transform.position = camPos; cam.transform.LookAt(camMira); mano.gameObject.SetActive(false); }
            enFoto++;
            if (enFoto == 4) ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, fotoNombre + ".png"));
            if (enFoto == 8) { enFoto = 0; vista = false; tactil = false; if (despues != null) { despues(); despues = null; } }
        }
        cam.enabled = enFoto > 0 || cuadro < 3 || pruebaRed;
    }

    Action despues;
    double deudaAntes;
    bool pruebaPrestamo, prestamoJugado;
    int despuesCasino;
    float esperaDescanso;
    int ultimaFase = -1;

    void FotosSolo()
    {
        if (!jugando)
        {
            if (Una("01-menu", cuadro > 40 && cortina < 0)) despues = () => panel = Panel.Multi;
            else if (Una("01b-multi", panel == Panel.Multi)) despues = () => panel = Panel.Inicio;
            else if (hechas.Contains("01b-multi") && enFoto == 0) EmpezarSolo();
            return;
        }
        if (fase != ultimaFase)
        {
            ultimaFase = fase;
            if (fase != Jugando_)
                Debug.Log("PRUEBA fin ronda=" + (fase == Derrota_ ? ronda : ronda - 1) + " fase=" + fase + " vendido=" + (int)vendido + " cuota=" + (long)Cuotas[Mathf.Clamp(ronda - 2, 0, RondaFinal - 1)] + " vendidoExacto=" + (long)vendido + " tipos=" + TiposCon(nivelSala) +
                    " dinero=" + Num(dinero) + " patios=" + patiosHechos + "/" + patiosFallados + " sala=" + nivelSala + " suelo=" + suelo.Count + " mochila=" + Llevo(false) + "+" + Llevo(true) + " pos=" + yo.pos + " min=" + (int)(tiempoJugado / 60) + " fuerza=" + N("fuerza"));
        }
        if (pruebaPrestamo && fase == Jugando_ && resta < 1)
        {
            pruebaPrestamo = false;
            Debug.Log("PRUEBA juanito cobro " + (long)(deudaAntes - deuda) + " de " + (long)(vendido * Cuotita) + " vendido=" + (long)vendido);
            // Sin ventas suficientes y con deuda: quiebra
            vendido = 0;
            TerminarRonda();
            return;
        }
        if (fase == Jugando_)
        {
            if (ronda == 16 && resta < 110 && !hechas.Contains("14-gelatinas")) { Lineup(); Una("14-gelatinas", true); Vista(new Vector3(0, 6.5f, 8), new Vector3(0, 0, 16)); return; }
            if (ronda == 14 && resta < 100 && imanes.Count > 0 && Time.time > imanes[0].fin - 6 && Una("15-iman", true)) { Vista(imanes[0].pos + new Vector3(0, 7, -9), imanes[0].pos); return; }
            // La ultima ronda se da por cumplida para revisar los finales
            if (ronda == RondaFinal && resta < 1) vendido = Math.Max(vendido, Cuota);
            if (!hechas.Contains("20-historia")) { historia = 0; if (Una("20-historia", true)) despues = () => historia = -1; return; }
            if (ronda == 5 && resta < 100 && !hechas.Contains("19-vestuario")) { yo.pos = PosVestuario + new Vector3(-2, 0, 0); panel = Panel.Vestuario; if (Una("19-vestuario", true)) despues = () => panel = Panel.Ninguno; return; }
            if (ronda == 34 && resta < 120 && HayPiso2 && Una("18-piso2", true)) { Vista(new Vector3(-9, 7, 48), new Vector3(0, 3, 72)); return; }
            if (ronda == 34 && resta < 90 && Una("21-decoracion", true)) { Vista(new Vector3(6, 3.6f, 1.5f), new Vector3(-6, 1.5f, 24)); return; }
            Una("02-juego", resta < 80 && animGolpe > 0.3f);
            if (ronda == 5 && resta < 40 && Una("23-horda", true)) { Debug.Log("PRUEBA horda vida=" + (int)yo.vida); Vista(new Vector3(0, 2.6f, 9), new Vector3(0, 0.6f, 14)); return; }
            if (ronda == 10 && resta < 85 && Una("26-puerta-lateral", true)) { var p = PosPuertaPatio(0); Vista(p + new Vector3(-6, 1.5f, -3), p + Vector3.up); return; }
            // La primera mision se visita y se cumple; las demas solo se cumplen
            if (ronda == 12 && resta < 60 && PuertaActiva == 0)
            {
                if (!enPatio) { EntrarPatio(); despuesCasino = cuadro + 10; }
                else if (cuadro > despuesCasino && Una("24-patio", true)) { Vista(PatioCentro + new Vector3(0, 24, -6), PatioCentro + new Vector3(0, 0, 11)); despues = () => { CumplirPatio(0); SalirPatio(); }; }
                return;
            }
            if (PuertaActiva > 0 && resta < 30) CumplirPatio(PuertaActiva);
            if (ronda == 22 && resta < 80 && Una("25-robots", true)) { Mejora("robot").nivel = 1; Mejora("cazador").nivel = 1; panel = Panel.Robots; despues = () => panel = Panel.Ninguno; return; }
            if (ronda == 10 && resta < 75 && !hechas.Contains("11d-vasos"))
            {
                if (!enCasino) { EntrarCasino(); despuesCasino = cuadro + 10; }
                else if (cuadro > despuesCasino && Una("11-casino", true)) despues = () => { panel = Panel.Apuesta; double antes = dinero; dinero += 1000; Apostar(yo, 0); despuesCasino = cuadro + 50; };
                else if (cuadro > despuesCasino && panel == Panel.Apuesta && Una("11b-tragamonedas", true)) despues = () => { Sentarse(1); dinero += 1000; Jugar21(yo, 0); despuesCasino = cuadro + 50; };
                else if (cuadro > despuesCasino && panel == Panel.Cartas && Una("11c-blackjack", true)) despues = () => { Jugar21(yo, 4); Pararse(); panel = Panel.Vasos; yo.tApuesta = 0; dinero += 1000; JugarVasos(yo, 0, 1); despuesCasino = cuadro + 50; };
                else if (cuadro > despuesCasino && panel == Panel.Vasos && Una("11d-vasos", true)) despues = SalirCasino;
                return;
            }
            if (ronda == 11 && resta < 100 && !hechas.Contains("12-escopeta"))
            {
                Mejora("escopeta").nivel = 1;
                CambiarHerramienta(4);
                yo.pos = new Vector3(0, 0, 9);
                yo.giro = 0;
                giroX = 14;
                Atacar();
                if (Una("12-escopeta", animGolpe > 0.4f)) despues = () => CambiarHerramienta(0);
                return;
            }
            if (ronda == 7 && resta < 100 && Una("13-puerta", true)) { Vista(new Vector3(-Ancho / 2 + 6, 2, ZPuerta - 3), new Vector3(-Ancho / 2, 1.5f, ZPuerta)); return; }
            if (Una("06-pausa", ronda == 2 && resta < 100)) { panel = Panel.Menu; despues = () => { volverAjustes = Panel.Menu; panel = Panel.Ajustes; }; }
            else if (Una("07-ajustes", panel == Panel.Ajustes)) despues = () => panel = Panel.Ninguno;
            if (Una("10-movil", ronda == 6 && resta < 80 && objTipo > 0)) tactil = true;
            return;
        }
        if (enFoto > 0) return;
        if (fase == Descanso_)
        {
            if (prestado && !prestamoJugado)
            {
                if (cuadro < esperaDescanso || Una("16-prestamo", true)) return;
                // Se juega un rato para ver que Juanito va cobrando
                deudaAntes = deuda;
                pruebaPrestamo = prestamoJugado = true;
                EmpezarRonda();
                resta = 45;
                return;
            }
            // Compra, construye y sigue
            if (Una("03-descanso", ronda == 4)) return;
            if (ronda == 8 && !hechas.Contains("05b-construir"))
            {
                if (!enCiudad) { IrCiudad(); double antes = dinero; dinero = 1e9; int[] plano = { 1, 2, 0, 4, 3, 1, 5, 1, 2, 0 }; for (int i = 0; i < plano.Length; i++) Construir(i, plano[i], yo); dinero = antes; esperaDescanso = cuadro + 10; }
                else if (cuadro > esperaDescanso && Una("05-ciudad", true)) despues = () => { parcela = 12; panel = Panel.Construir; };
                else if (cuadro > esperaDescanso + 12 && Una("05b-construir", panel == Panel.Construir)) despues = SalirCiudad;
                return;
            }
            if (ronda == 7 && HayMercader && Una("27-mercader", true)) { panel = Panel.Mercader; despues = () => panel = Panel.Descanso; return; }
            if (ronda == 13 && Una("28-armas", true)) { panel = Panel.Tienda; categoria = "armas"; armaVista = 3; despues = () => panel = Panel.Descanso; return; }
            ComprarBot();
            if (Una("04-tienda", ronda == 9)) { panel = Panel.Tienda; categoria = "comprar"; despues = () => panel = Panel.Descanso; return; }
            if (ronda > RondaFinal + 1) { Application.Quit(); return; }
            EmpezarRonda();
        }
        else if (fase == Victoria_)
        {
            if (Una("09-victoria", true)) { despues = () => { ElegirFinal(0); esperaDescanso = cuadro + 10; }; return; }
            if (cuadro < esperaDescanso || Una("22-final", true)) return;
            if (!pruebaDerrota)
            {
                // Al final se prueba perder una ronda
                Debug.Log("PRUEBA GANADA en " + tiempoJugado + " s");
                pruebaDerrota = true;
                EntrarFase(Descanso_);
                ronda = 40;
                EmpezarRonda();
                resta = 0.5f;
            }
        }
        else if (fase == Derrota_)
        {
            // Primero se pide el prestamo; perdiendo otra vez hay quiebra
            if (!prestado)
            {
                if (!Una("08-derrota", true)) { PedirPrestamo(); Debug.Log("PRUEBA prestamo deuda=" + (long)deuda + " dinero=" + (long)dinero); esperaDescanso = cuadro + 10; }
            }
            else if (!Una("17-quiebra", true)) { ReiniciarRondas(); Debug.Log("PRUEBA tras perder ronda=" + ronda + " dinero=" + dinero + " sala=" + nivelSala); Application.Quit(); }
        }
    }

    void ComprarBot()
    {
        for (int vez = 0; vez < 60; vez++)
        {
            var sala = Mejora("sala");
            double meta = sala.nivel < sala.max && ronda >= Desbloqueo(sala) ? Coste(sala) : double.MaxValue;
            if (Comprar(sala)) continue;
            Up barata = null;
            foreach (var u in mejoras)
            {
                if (u.cat == "mercader" || u.cat == "objetos" || u.nivel >= u.max || !Abierta(u) || ronda < Desbloqueo(u) || u == sala || Coste(u) > meta * 0.45 || Coste(u) > dinero) continue;
                if (barata == null || Coste(u) * (u.cat == "comprar" ? 0.35 : 1) < Coste(barata) * (barata.cat == "comprar" ? 0.35 : 1)) barata = u;
            }
            if (barata == null || !Comprar(barata)) return;
        }
    }

    void FotosRed()
    {
        if (red == null) return;
        float t = Time.realtimeSinceStartup - inicioReal;
        string quien = esInvitado ? "invitado" : "anfitrion";
        Jugador otro = null;
        foreach (var j in otros.Values) otro = j;
        if (!esInvitado)
        {
            if (fase == Sala_ && t > 14 && enFoto == 0 && !Una("red-sala", true)) EmpezarRonda();
            if (fase == Jugando_ && t > 45 && !hechas.Contains("fin")) { hechas.Add("fin"); vendido = Cuota + 1; resta = 1; foreach (var j in otros.Values) j.dinero = 500; }
        }
        if (Una("red-" + quien, t > 26 && fase == Jugando_))
        {
            if (otro != null) Vista(otro.avatar.position + otro.avatar.forward * 2.3f + Vector3.up * 1.6f, otro.avatar.position + Vector3.up * 1.05f);
        }
        // Cada uno con su plata: el invitado se compra fuerza y solo baja la suya
        if (esInvitado && fase == Descanso_ && !hechas.Contains("compra")) { hechas.Add("compra"); PedirCompra(Mejora("fuerza")); }
        // El invitado se marca listo: el anfitrion no, asi que la ronda no debe empezar
        if (esInvitado && fase == Descanso_ && t > 37 && !hechas.Contains("listo")) { hechas.Add("listo"); Continuar(); }
        if (!esInvitado && fase == Descanso_ && t > 39 && !hechas.Contains("cuenta-listos")) { hechas.Add("cuenta-listos"); Debug.Log("PRUEBA listos=" + Listos + " de " + Jugadores + " fase=" + fase); }
        Una("red-" + quien + "-descanso", fase == Descanso_ && t > 40);
        // El invitado se sale y vuelve a entrar: debe recuperar su fuerza y su plata
        if (esInvitado && !yaReconecto && hechas.Contains("red-invitado-descanso") && enFoto == 0)
        {
            yaReconecto = reconectar = true;
            Debug.Log("PRUEBA invitado sale con dinero=" + Num(dinero) + " fuerza=" + N("fuerza"));
            Salir("");
            return;
        }
        if (Time.realtimeSinceStartup >= proximoLog)
        {
            proximoLog = Time.realtimeSinceStartup + 5;
            Debug.Log("PRUEBA " + quien + " t=" + (int)t + " jugadores=" + Jugadores + " fase=" + fase + " ronda=" + ronda + " bichos=" + bichos.Count + " mochila=" + (Llevo(false) + Llevo(true)) + " vendido=" + Num(vendido) + " dinero=" + Num(dinero) + " fuerza=" + N("fuerza") + (otro != null ? " otro=" + Num(otro.dinero) + "/" + otro.Nivel("fuerza") : "") + " servidor=" + red.Servidor);
        }
        if (t > (esInvitado ? 90 : 75)) Application.Quit();
    }

    // Pone un bicho de cada tipo delante de la camara para revisar los modelos
    void Lineup()
    {
        foreach (var b in bichos) Destroy(b.t.gameObject);
        bichos.Clear();
        for (int i = 0; i < NumTipos; i++)
        {
            var b = CrearBicho(i, false, new Vector3((i % 8 - 3.5f) * 2.1f, 0, 14 + i / 8 * 3.5f), siguienteId++);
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

    bool entregando;

    Vector2 Bot()
    {
        if (fase != Jugando_ || enCiudad || enCasino || enPatio) return Vector2.zero;

        int gel = Llevo(false), cubos = Llevo(true);
        if (cubos > 0 && (gel == 0 || cubos + gel >= Capacidad))
        {
            int h = Activo(huecos[1]) && Plano(yo.pos, huecos[1].pos) < Plano(yo.pos, huecos[0].pos) ? 1 : 0;
            return IrADepositar(10 + h, huecos[h].pos);
        }
        int trit = 0;
        for (int i = 1; i < trits.Length; i++) if (Activa(trits[i]) && Plano(yo.pos, trits[i].pos) < Plano(yo.pos, trits[trit].pos)) trit = i;
        // Entrega al juntar un buen monton, sin esperar a llenar una mochila enorme
        if (gel >= Mathf.Min(Capacidad, 30)) entregando = true;
        if (gel == 0) entregando = false;
        if (entregando || gel > 0 && gel + cubos >= Capacidad) return IrADepositar(trit, trits[trit].pos);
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

        double dps = Math.Max(Dano / Intervalo, Tiene("rayo") ? RayoDps : 0);
        if (Tiene("cebo") && Time.time >= imanListo && bichos.Count > 10) UsarIman();
        CambiarHerramienta(Tiene("rayo") && RayoDps > Dano / Intervalo ? 2 : 0);
        // Como una persona: la gelatina que mas dinero da por segundo, contando golpes y paseo
        Bicho bicho = null; double mejorRitmo = 0;
        foreach (var b in bichos)
        {
            double ritmo = ValorBicho[b.tipo] * (b.oro ? 10 : 1) / (b.hp / dps + 0.6 + Plano(b.t.position, yo.pos) / 8 + Plano(b.t.position, trits[trit].pos) / 25);
            if (ritmo > mejorRitmo) { mejorRitmo = ritmo; bicho = b; }
        }
        float db = bicho == null ? 999 : Plano(bicho.t.position, yo.pos);
        giroX = 18;
        if (bicho != null)
        {
            float alcance = yo.herramienta == 2 ? RayoAlcance : Alcance;
            if (db > alcance * 0.85f) return Ir(bicho.t.position, bicho.t.position);
            Quieto(bicho.t.position + Vector3.up * 0.5f);
            if (yo.herramienta == 2) yo.usando = true; else Atacar();
            return Vector2.zero;
        }
        var centro = new Vector3(0, 0, ZGelatinas + 3);
        return gel > 0 ? IrADepositar(trit, trits[trit].pos) : Ir(centro, centro);
    }
}
