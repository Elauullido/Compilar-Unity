using System;
using System.Collections.Generic;
using UnityEngine;

// Rondas (cuota contra reloj) y la ciudad que se construye entre rondas
public partial class Juego
{
    const int Sala_ = 0, Jugando_ = 1, Descanso_ = 2, Derrota_ = 3, Victoria_ = 4;
    const int RondaFinal = 50;
    // Cuota de cada ronda, calibrada con el bot de pruebas (se paga de la plata ganada)
    static readonly double[] Cuotas = {
        100, 180, 260, 350, 420, 500, 600, 700, 850, 1000,
        1150, 1300, 1450, 1600, 1800, 1600, 1800, 2100, 2400, 2800,
        3300, 3800, 4400, 5100, 6000, 6900, 8000, 9400, 10900, 12500,
        14400, 16400, 18700, 21800, 25000, 28900, 32800, 37400, 42900, 49100,
        56200, 64000, 72500, 81900, 93600, 105300, 117000, 132600, 148200, 171600 };

    int ronda = 1, fase = Sala_, mejorRonda = 1;
    float resta;
    double vendido;
    bool enCiudad;

    // Con mas gente la cuota sube, porque cada uno cobra el total
    // Como la cuota se paga de la plata de todos, es mas baja que lo que se alcanza a vender
    double CuotaDe(int r) => Math.Round(Cuotas[Mathf.Clamp(r, 1, RondaFinal) - 1] * (r % CadaHorda == 0 ? 0.6 : 1) * Math.Pow(1.12, Math.Max(0, r - RondaFinal)) * (1 + 0.7 * (Jugadores - 1)));
    double Cuota => CuotaDe(ronda);
    float DuracionRonda => 100 + 12 * N("reloj") + 3 * Mathf.Min(10, Edificios(5)) + (Tiene("arena") ? 40 : 0);
    // Lo que puso cada uno al terminar el ultimo dia
    double ParteCuota => Math.Ceiling(CuotaDe(ronda - 1) / Jugadores);

    // ---------- Fases ----------
    void EmpezarRonda()
    {
        resta = DuracionRonda;
        vendido = 0;
        CurarATodos();
        PrepararHorda();
        vistas21.Clear();
        manos.Clear();
        EntrarFase(Jugando_);
    }

    void TerminarRonda()
    {
        if (vendido >= Cuota)
        {
            // La cuota se reparte entre los que juegan
            double parte = Math.Ceiling(Cuota / Jugadores);
            foreach (var j in Todos()) j.dinero = Math.Max(0, j.dinero - parte);
            RevisarPatios(ronda);
            porId["arena"].nivel = porId["pocion"].nivel = 0;
            bool final = ronda == RondaFinal && !ganado;
            if (final) { ganado = true; final_ = -1; }
            ronda++;
            mejorRonda = Math.Max(mejorRonda, ronda);
            EntrarFase(final ? Victoria_ : Descanso_);
        }
        else if (prueba && !pruebaDerrota) { ronda++; EntrarFase(Descanso_); }
        else { Embargar(); Conseguir(quiebra ? 5 : 4); EntrarFase(Derrota_); }
        Guardar();
    }

    // Pierdes: todo vuelve a la ronda 1 (la ciudad se queda)
    void ReiniciarRondas()
    {
        dinero = vendido = 0;
        tiempoJugado = 0;
        ronda = 1;
        ganado = false;
        patiosHechos = patiosFallados = 0;
        Array.Clear(modosRobot, 0, modosRobot.Length);
        Array.Clear(modosCaz, 0, modosCaz.Length);
        deuda = 0;
        prestado = quiebra = false;
        foreach (var u in mejoras) u.nivel = 0;
        foreach (var o in otros.Values) { o.dinero = 0; o.niveles.Clear(); }
        pagos.Clear();
        ausentes.Clear();
        final_ = -1;
        VaciarFabrica();
        ActualizarFabrica(true);
        Guardar();
    }

    void VaciarFabrica()
    {
        vuelos.Clear();
        foreach (var b in bichos) Destroy(b.t.gameObject);
        bichos.Clear();
        foreach (var c in suelo) Destroy(c.t.gameObject);
        suelo.Clear();
        var jugadores = new List<Jugador>(otros.Values) { yo };
        foreach (var j in jugadores) { foreach (var c in j.carga) if (c.t != null) Destroy(c.t.gameObject); j.carga.Clear(); j.herramienta = 0; Array.Clear(j.cuenta, 0, j.cuenta.Length); }
        foreach (var t in trits)
        {
            foreach (var lista in new IEnumerable<Cosa>[] { t.cola, t.bandeja, t.enCinta }) foreach (var c in lista) if (c.t != null) Destroy(c.t.gameObject);
            t.cola.Clear(); t.bandeja.Clear(); t.enCinta.Clear();
            t.enCola = 0;
        }
        foreach (var r in robots) Destroy(r.t.gameObject);
        foreach (var r in cazadores) Destroy(r.t.gameObject);
        robots.Clear(); cazadores.Clear();
    }

    // Lo que pasa en la pantalla de cada jugador al cambiar de fase
    void EntrarFase(int f)
    {
        fase = f;
        yo.listo = false;
        foreach (var o in otros.Values) o.listo = false;
        if (enCiudad) SalirCiudad();
        if (enCasino) SalirCasino();
        if (enPatio) SalirPatio();
        if (f == Jugando_)
        {
            panel = Panel.Ninguno;
            yo.pos = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, 2.2f);
            yo.giro = 0;
            giroX = 12;
            rondaDesde = Time.unscaledTime;
            avisoHasta = 0;
        }
        else if (f == Sala_) panel = Panel.Sala;
        else if (f == Descanso_) { panel = Panel.Descanso; Sonar(sExito, 0.8f, 1); }
        else if (f == Derrota_) { panel = Panel.Derrota; Sonar(sZap, 0.8f, 0.4f); }
        else { panel = Panel.Victoria; Sonar(sExito, 1, 0.8f); }
    }

    // ---------- Pausa y listos en linea ----------
    int pausas;
    bool EnMenuPausa => panel == Panel.Menu || panel == Panel.Ajustes && volverAjustes == Panel.Menu || historia >= 0;
    // Solo se detiene cuando todos los que juegan estan en pausa
    bool Pausado => fase == Jugando_ && pausas >= Jugadores;

    void ContarPausas()
    {
        pausas = EnMenuPausa ? 1 : 0;
        foreach (var o in otros.Values) if (o.enPausa) pausas++;
    }

    bool EnGrupo => red != null && otros.Count > 0;
    int Listos
    {
        get
        {
            int n = yo.listo ? 1 : 0;
            foreach (var o in otros.Values) if (o.listo) n++;
            return n;
        }
    }

    // Anfitrion: la ronda empieza cuando estan todos
    void RevisarListos()
    {
        if (esInvitado || !EnGrupo || fase != Descanso_ || Listos < Jugadores || EnCortina) return;
        yo.listo = false;
        foreach (var o in otros.Values) o.listo = false;
        Transicion("Ronda " + ronda, EmpezarRonda);
    }

    // ---------- Ciudad ----------
    static readonly Vector3 Centro = new Vector3(200, 0, 0);
    static readonly string[] NombreEdificio = { "", "Casa", "Parque", "Taller", "Banco", "Torre del reloj" };
    static readonly string[] Ventaja = { "", "+1 de mochila", "+2% de ventas", "Trituras 3% más rápido", "+6% de ventas", "+3 s por ronda (máx. 10)" };
    static readonly double[] PrecioEdificio = { 0, 150, 300, 800, 4000, 8000 };
    readonly char[] ciudad = "0000000000000000000000000".ToCharArray();
    readonly Transform[] obras = new Transform[25];
    readonly char[] dibujado = new char[25];
    Transform ciudadRaiz, marca;
    int parcela = -1;
    Vector3 posFabrica;

    int Edificios(int tipo) { int n = 0; foreach (var c in ciudad) if (c - '0' == tipo) n++; return n; }
    double Precio(int tipo) => Math.Floor(PrecioEdificio[tipo] * Math.Pow(1.5, Edificios(tipo)));
    static Vector3 PosParcela(int i) => Centro + new Vector3((i % 5 - 2) * 6, 0, (i / 5) * 6 + 6);

    // La ciudad es de todos; cada obra la paga quien la encarga
    void Construir(int i, int tipo, Jugador quien)
    {
        if (fase != Descanso_ && fase != Victoria_ || i < 0 || i >= 25 || tipo < 0 || tipo > 5) return;
        if (tipo == 0)
        {
            int viejo = ciudad[i] - '0';
            if (viejo == 0) return;
            ciudad[i] = '0';
            quien.dinero += Math.Floor(PrecioEdificio[viejo] / 2);
        }
        else
        {
            if (ciudad[i] != '0' || quien.dinero < Precio(tipo)) return;
            quien.dinero -= Precio(tipo);
            ciudad[i] = (char)('0' + tipo);
            Sonar(sExito, 0.6f, 1.2f);
        }
        Guardar();
    }

    void IrCiudad()
    {
        if (ciudadRaiz == null) CrearCiudad();
        posFabrica = yo.pos;
        enCiudad = true;
        ciudadRaiz.gameObject.SetActive(true);
        yo.pos = Centro + new Vector3(0, 0, -1.5f);
        yo.giro = 0;
        giroX = 8;
        panel = Panel.Ninguno;
        cam.backgroundColor = Hex(0x8fd0ff);
    }

    void SalirCiudad()
    {
        enCiudad = false;
        parcela = -1;
        yo.pos = posFabrica;
        if (ciudadRaiz != null) ciudadRaiz.gameObject.SetActive(false);
        cam.backgroundColor = Color.black;
        if (fase == Descanso_) panel = Panel.Descanso;
        if (fase == Victoria_) panel = Panel.Victoria;
    }

    void CrearCiudad()
    {
        ciudadRaiz = Grupo("Ciudad", Centro);
        var cesped = Mat(Hex(0x6cbf4a), Tex.Piedra, 0.05f);
        var calle = Mat(Hex(0x55585f), Tex.Hormigon, 0.1f);
        Caja(cesped, new Vector3(0, -0.3f, 15), new Vector3(90, 0.5f, 90), ciudadRaiz, 0, 0.3f);
        for (int k = 0; k <= 5; k++)
        {
            Caja(calle, new Vector3(-15 + k * 6, -0.04f, 18), new Vector3(1.4f, 0.04f, 31.4f), ciudadRaiz, 0, 0.4f);
            Caja(calle, new Vector3(0, -0.035f, 3 + k * 6), new Vector3(31.4f, 0.04f, 1.4f), ciudadRaiz, 0, 0.4f);
        }
        var azar = new System.Random(11);
        for (int i = 0; i < 60; i++)
        {
            float lado = i % 2 == 0 ? -1 : 1;
            var p = i < 40 ? new Vector3(lado * (18 + (float)azar.NextDouble() * 7), 0, -4 + (i / 2) * 2.1f) : new Vector3(-20 + (i - 40) * 2.1f, 0, 37 + (float)azar.NextDouble() * 6);
            Arbol(ciudadRaiz, p, 0.9f + (float)azar.NextDouble() * 0.7f);
        }
        // Montanas y nubes a lo lejos
        for (int i = 0; i < 9; i++) Cono(Mat(Hex(0x5f8f6a), Tex.Piedra), new Vector3(-48 + i * 12, -1, 58 + (i % 3) * 4), 9 + i % 3 * 2, 10 + i % 4 * 2.5f, ciudadRaiz);
        for (int i = 0; i < 7; i++)
            for (int k = 0; k < 3; k++) Bola(Brillante(Color.white, 0.55f), new Vector3(-36 + i * 12 + k * 1.8f, 17 + (i % 3) * 2 + (k == 1 ? 0.6f : 0), 40), new Vector3(3.2f, 1.7f, 2), ciudadRaiz);
        marca = Grupo("Marca", Vector3.zero, ciudadRaiz);
        foreach (float s in new[] { -1f, 1f })
        {
            Caja(Brillante(Hex(0xffd32a), 1), new Vector3(s * 2.1f, 0.06f, 0), new Vector3(0.14f, 0.08f, 4.34f), marca, 0);
            Caja(Brillante(Hex(0xffd32a), 1), new Vector3(0, 0.06f, s * 2.1f), new Vector3(4.34f, 0.08f, 0.14f), marca, 0);
        }
        for (int i = 0; i < 25; i++) dibujado[i] = ' ';
    }

    void Arbol(Transform padre, Vector3 p, float s)
    {
        Cilindro(Madera, p + Vector3.up * 0.7f * s, 0.18f * s, 1.4f * s, padre);
        Bola(Mat(Hex(0x2f8f46), Tex.Piedra), p + Vector3.up * 1.9f * s, Vector3.one * 1.6f * s, padre);
        Bola(Mat(Hex(0x46a95a), Tex.Piedra), p + new Vector3(0.3f * s, 2.45f * s, 0), Vector3.one * 1f * s, padre);
    }

    Transform ModeloEdificio(int tipo, int i)
    {
        var t = Grupo("Edificio", PosParcela(i) - Centro, ciudadRaiz);
        var vidrio = Brillante(Hex(0x9fdcff), 0.7f);
        if (tipo == 0)
        {
            Caja(Mat(Hex(0x9c7b52), Tex.Piedra), new Vector3(0, 0.02f, 0), new Vector3(4, 0.04f, 4), t, 0, 0.5f);
            Cilindro(Madera, new Vector3(1.6f, 0.4f, -1.6f), 0.06f, 0.8f, t);
            Caja(Madera, new Vector3(1.6f, 0.85f, -1.6f), new Vector3(0.7f, 0.4f, 0.08f), t, 0.02f, 1);
        }
        else if (tipo == 1)
        {
            var paredes = new[] { 0xf2e2bd, 0xf7b7a3, 0xbfe0f0, 0xd6ecb0 }[i % 4];
            Caja(Mat(Hex(paredes), Tex.Tela), new Vector3(0, 1.1f, 0), new Vector3(3, 2.2f, 2.8f), t, 0.06f, 1);
            Malla(Torno("techo", 4, V(0, 0), V(2.5f, 0), V(0.05f, 1.4f)), Mat(Hex(0xc0392b), Tex.Ladrillo), new Vector3(0, 2.2f, 0), t).localRotation = Rot(0, 45, 0);
            Caja(Madera, new Vector3(0, 0.65f, -1.42f), new Vector3(0.7f, 1.3f, 0.08f), t, 0.03f, 1);
            foreach (float x in new[] { -0.95f, 0.95f }) Caja(vidrio, new Vector3(x, 1.35f, -1.42f), new Vector3(0.6f, 0.6f, 0.06f), t, 0.02f);
            Caja(Mat(Hex(0xa84532), Tex.Ladrillo), new Vector3(0.9f, 3, 0.5f), new Vector3(0.45f, 1.1f, 0.45f), t, 0.03f, 1);
        }
        else if (tipo == 2)
        {
            Caja(Mat(Hex(0x58b947), Tex.Piedra), new Vector3(0, 0.05f, 0), new Vector3(4, 0.1f, 4), t, 0, 0.6f);
            Arbol(t, new Vector3(-1.2f, 0, 1), 0.85f);
            Arbol(t, new Vector3(1.3f, 0, 1.2f), 0.65f);
            Cilindro(Mat(Hex(0xc9ced6), Tex.Piedra), new Vector3(0.2f, 0.25f, -0.5f), 0.9f, 0.4f, t);
            Cilindro(Gel(Hex(0x4fc3f7)), new Vector3(0.2f, 0.48f, -0.5f), 0.75f, 0.06f, t);
            Cilindro(Mat(Hex(0xc9ced6), Tex.Piedra), new Vector3(0.2f, 0.75f, -0.5f), 0.14f, 0.8f, t);
            Bola(Gel(Hex(0x81d4fa)), new Vector3(0.2f, 1.3f, -0.5f), Vector3.one * 0.45f, t);
        }
        else if (tipo == 3)
        {
            Caja(Mat(Hex(0x8b93a5), Tex.Metal, 0.4f, 0.4f), new Vector3(0, 1, 0), new Vector3(3.6f, 2, 3), t, 0.06f, 0.8f);
            for (int k = -1; k <= 1; k++) Caja(Mat(Hex(0x454b5c), Tex.Metal), new Vector3(k * 1.15f, 2.2f, 0), new Vector3(1.1f, 0.35f, 3.05f), t, 0.12f, 1).localRotation = Rot(0, 0, 18);
            Cilindro(Mat(Hex(0xb5473a), Tex.Ladrillo), new Vector3(1.3f, 3, 0.9f), 0.3f, 2, t);
            Caja(Amarillo, new Vector3(0, 0.75f, -1.52f), new Vector3(1.5f, 1.5f, 0.06f), t, 0.02f, 1);
        }
        else if (tipo == 4)
        {
            var marmol = Mat(Hex(0xece6d8), Tex.Hormigon, 0.5f);
            Caja(marmol, new Vector3(0, 0.15f, 0), new Vector3(4, 0.3f, 3.6f), t, 0.04f, 1);
            Caja(marmol, new Vector3(0, 1.6f, 0.4f), new Vector3(3.4f, 2.6f, 2.4f), t, 0.05f, 1);
            for (int k = 0; k < 4; k++) Cilindro(marmol, new Vector3(-1.35f + k * 0.9f, 1.55f, -1.2f), 0.17f, 2.5f, t);
            Caja(marmol, new Vector3(0, 3, -0.1f), new Vector3(3.8f, 0.35f, 3.2f), t, 0.05f, 1);
            Malla(Torno("fronton", 4, V(0, 0), V(2.4f, 0), V(0.05f, 0.8f)), marmol, new Vector3(0, 3.17f, -0.1f), t).localRotation = Rot(0, 45, 0);
            Bola(Oro, new Vector3(0, 4.1f, -0.1f), Vector3.one * 0.5f, t);
        }
        else
        {
            var ladrillo = Mat(Hex(0xd9a066), Tex.Ladrillo);
            Caja(ladrillo, new Vector3(0, 3, 0), new Vector3(1.9f, 6, 1.9f), t, 0.08f, 0.7f);
            Caja(Mat(Hex(0xece6d8), Tex.Hormigon), new Vector3(0, 6.3f, 0), new Vector3(2.3f, 0.6f, 2.3f), t, 0.08f, 1);
            Malla(Torno("aguja", 4, V(0, 0), V(1.6f, 0), V(0.03f, 2.2f)), Mat(Hex(0x2e6b8f), Tex.Metal, 0.5f, 0.4f), new Vector3(0, 6.6f, 0), t).localRotation = Rot(0, 45, 0);
            Cilindro(Blanco, new Vector3(0, 5, -0.98f), 0.6f, 0.08f, t).localRotation = Rot(90, 0, 0);
            Caja(Negro, new Vector3(0, 5.2f, -1.04f), new Vector3(0.07f, 0.45f, 0.03f), t, 0);
            Caja(Negro, new Vector3(0.14f, 5, -1.04f), new Vector3(0.32f, 0.07f, 0.03f), t, 0);
            Caja(Madera, new Vector3(0, 0.7f, -0.97f), new Vector3(0.8f, 1.4f, 0.08f), t, 0.03f, 1);
        }
        return t;
    }

    void AnimarCiudad()
    {
        if (!enCiudad) return;
        for (int i = 0; i < 25; i++)
        {
            if (dibujado[i] == ciudad[i]) continue;
            dibujado[i] = ciudad[i];
            if (obras[i] != null) Destroy(obras[i].gameObject);
            obras[i] = ModeloEdificio(ciudad[i] - '0', i);
        }
        // La parcela que estas mirando (no cambia con el menu abierto)
        if (panel == Panel.Construir) { marca.gameObject.SetActive(parcela >= 0); if (parcela >= 0) marca.position = PosParcela(parcela); return; }
        var rayo = new Ray(cam.transform.position, cam.transform.forward);
        var punto = rayo.direction.y < -0.02f ? rayo.GetPoint(Mathf.Min(14, -rayo.origin.y / rayo.direction.y)) : yo.pos + Quaternion.Euler(0, yo.giro, 0) * Vector3.forward * 6;
        parcela = -1;
        float mejor = 4;
        for (int i = 0; i < 25; i++)
        {
            float d = Plano(PosParcela(i), punto);
            if (d < mejor && Plano(PosParcela(i), yo.pos) < 11) { mejor = d; parcela = i; }
        }
        marca.gameObject.SetActive(parcela >= 0);
        if (parcela >= 0) marca.position = PosParcela(parcela);
    }

    bool TransitableCiudad(Vector3 p)
    {
        var d = p - Centro;
        if (Mathf.Abs(d.x) > 16 || d.z < -4 || d.z > 34) return false;
        for (int i = 0; i < 25; i++)
            if (ciudad[i] != '0' && ciudad[i] != '2' && Mathf.Abs(p.x - PosParcela(i).x) < 2 && Mathf.Abs(p.z - PosParcela(i).z) < 2) return false;
        return true;
    }
}
