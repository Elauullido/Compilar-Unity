using System;
using System.Collections.Generic;
using UnityEngine;

// Una puerta en la zona de las gelatinas lleva al casino: tragamonedas con el dinero del juego.
// Hay una maquina por jugador en la sala. Lo que ganas va a tu bolsillo, no cuenta para la cuota.
public partial class Juego
{
    static readonly Vector3 CasinoCentro = new Vector3(-200, 0, 0);
    static readonly float[] Fracciones = { 0.1f, 0.25f, 0.5f };
    const float ZPuerta = 14;
    Vector3 PosPuerta => new Vector3(-Ancho / 2 + 0.7f, 0, ZPuerta);

    bool enCasino;
    Vector3 posAntesCasino;
    float giroAntesCasino;
    Transform casinoRaiz;
    readonly List<Transform> tragamonedas = new List<Transform>();
    readonly List<(float cuando, Jugador j, double premio)> pagos = new List<(float, Jugador, double)>();
    readonly int[] rodillos = { 0, 1, 2 };
    float girando = -10, ganancia, apostado;
    int maquina;

    // ---------- La puerta ----------
    void ModeloPuerta(Transform padre, float x, float z, float giro)
    {
        var t = Grupo("Puerta", new Vector3(x, 0, z), padre);
        t.localRotation = Rot(0, giro, 0);
        var marco = Mat(Hex(0x3a1f5c), Tex.Metal, 0.5f, 0.4f);
        Caja(Mat(Hex(0x7a1f2e), Tex.Madera, 0.3f), new Vector3(0, 1.25f, 0.06f), new Vector3(1.7f, 2.5f, 0.12f), t, 0.04f, 1);
        foreach (float s in new[] { -1f, 1f })
        {
            Caja(marco, new Vector3(s * 0.98f, 1.35f, 0.1f), new Vector3(0.22f, 2.7f, 0.25f), t, 0.06f, 1);
            Caja(Brillante(Hex(0xff3fa4), 1.2f), new Vector3(s * 1.14f, 1.35f, 0.14f), new Vector3(0.05f, 2.7f, 0.05f), t, 0);
        }
        Caja(marco, new Vector3(0, 2.82f, 0.1f), new Vector3(2.4f, 0.55f, 0.28f), t, 0.08f, 1);
        for (int i = 0; i < 9; i++) Bola(Brillante(Hex(i % 2 == 0 ? 0xffd23c : 0x3fe0ff), 1.4f), new Vector3(-1 + i * 0.25f, 2.82f, 0.27f), Vector3.one * 0.13f, t);
        Bola(Oro, new Vector3(0.55f, 1.2f, 0.17f), Vector3.one * 0.13f, t);
        for (int i = 0; i < 3; i++) Malla(Toro(0.2f - i * 0.06f, 0.025f), Brillante(Hex(0xffd23c)), new Vector3(0, 1.85f, 0.14f), t, false).localRotation = Rot(90, 0, 0);
    }

    void CrearCasino()
    {
        casinoRaiz = Grupo("Casino", CasinoCentro);
        var c = casinoRaiz;
        var alfombra = Mat(Hex(0x8c1f3f), Tex.Tela, 0.05f);
        var muro = Mat(Hex(0x3b2366), Tex.Tela, 0.1f);
        Caja(alfombra, new Vector3(0, -0.25f, 5), new Vector3(16, 0.5f, 10), c, 0, 1.2f);
        Caja(muro, new Vector3(0, 2, 10.25f), new Vector3(17, 4, 0.5f), c, 0, 0.6f);
        Caja(muro, new Vector3(0, 2, -0.25f), new Vector3(17, 4, 0.5f), c, 0, 0.6f);
        foreach (float s in new[] { -1f, 1f })
        {
            Caja(muro, new Vector3(s * 8.25f, 2, 5), new Vector3(0.5f, 4, 10), c, 0, 0.6f);
            Caja(Brillante(Hex(0xff3fa4)), new Vector3(s * 7.96f, 3.3f, 5), new Vector3(0.05f, 0.08f, 10), c, 0);
            Caja(Brillante(Hex(0x3fe0ff)), new Vector3(s * 7.96f, 0.25f, 5), new Vector3(0.05f, 0.08f, 10), c, 0);
        }
        Caja(Brillante(Hex(0xffd23c)), new Vector3(0, 3.3f, 9.97f), new Vector3(16, 0.08f, 0.05f), c, 0);
        Caja(Mat(Hex(0x1d1238), Tex.Liso), new Vector3(0, 4.1f, 5), new Vector3(16, 0.2f, 10), c, 0);
        for (int i = 0; i < 24; i++) Bola(Brillante(Hex(i % 3 == 0 ? 0xffd23c : i % 3 == 1 ? 0xff3fa4 : 0x3fe0ff), 1.3f), new Vector3(-6 + (i % 8) * 1.7f, 3.95f, 2 + (i / 8) * 3), Vector3.one * 0.16f, c);
        foreach (float x in new[] { -4f, 4f })
        {
            var l = Grupo("Luz", new Vector3(x, 3.2f, 5), c).gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.range = 12; l.intensity = 0.8f; l.color = Hex(x < 0 ? 0xffa0d0 : 0x9fd8ff);
        }
        ModeloPuerta(c, 0, 0.05f, 0);
        CrearMesas();
    }

    Transform ModeloTragamonedas(int i)
    {
        var t = Grupo("Tragamonedas", Vector3.zero, casinoRaiz);
        var cuerpo = Mat(new[] { Hex(0x1e88e5), Hex(0xfb8c00), Hex(0x8e24aa), Hex(0x43a047) }[i % 4], Tex.Metal, 0.7f, 0.4f);
        Caja(cuerpo, new Vector3(0, 0.55f, 0), new Vector3(1.3f, 1.1f, 0.9f), t, 0.12f, 1);
        Caja(cuerpo, new Vector3(0, 1.65f, 0.1f), new Vector3(1.3f, 1.15f, 0.7f), t, 0.14f, 1);
        Caja(Oro, new Vector3(0, 1.12f, -0.2f), new Vector3(1.4f, 0.08f, 0.8f), t, 0.03f, 1);
        Caja(Negro, new Vector3(0, 1.62f, -0.26f), new Vector3(1.02f, 0.6f, 0.06f), t, 0.02f);
        for (int k = 0; k < 3; k++)
        {
            Caja(Blanco, new Vector3((k - 1) * 0.31f, 1.62f, -0.29f), new Vector3(0.27f, 0.46f, 0.03f), t, 0.02f);
            Bola(Gel(k == 0 ? ColorBicho[0] : k == 1 ? ColorBicho[1] : ColorBicho[2]), new Vector3((k - 1) * 0.31f, 1.6f, -0.33f), new Vector3(0.2f, 0.19f, 0.08f), t);
        }
        Caja(Mat(Hex(0xffd23c), Tex.Liso, 0.8f), new Vector3(0, 2.34f, 0.05f), new Vector3(1.1f, 0.26f, 0.5f), t, 0.1f, 1);
        for (int k = 0; k < 7; k++) Bola(Brillante(Hex(k % 2 == 0 ? 0xff3fa4 : 0x3fe0ff), 1.4f), new Vector3(-0.45f + k * 0.15f, 2.52f, 0), Vector3.one * 0.09f, t);
        Cilindro(Acero, new Vector3(0.75f, 1.45f, -0.1f), 0.035f, 0.6f, t);
        Bola(Mat(Hex(0xe53935), Tex.Liso, 0.85f), new Vector3(0.75f, 1.8f, -0.1f), Vector3.one * 0.19f, t);
        Caja(Negro, new Vector3(0, 0.72f, -0.47f), new Vector3(0.6f, 0.12f, 0.05f), t, 0.02f);
        return t;
    }

    void AnimarCasino()
    {
        // Pagos pendientes: la plata llega cuando paran los rodillos
        for (int i = pagos.Count - 1; i >= 0; i--)
            if (Time.time >= pagos[i].cuando) { pagos[i].j.dinero += pagos[i].premio; pagos.RemoveAt(i); Guardar(); }
        if (!enCasino) return;
        AnimarMesa();
        int n = Mathf.Clamp(Jugadores, 1, 4);
        while (tragamonedas.Count < n) tragamonedas.Add(ModeloTragamonedas(tragamonedas.Count));
        for (int i = 0; i < tragamonedas.Count; i++)
        {
            tragamonedas[i].gameObject.SetActive(i < n);
            tragamonedas[i].localPosition = new Vector3((i - (n - 1) / 2f) * 3, 0, 8.6f);
        }
    }

    bool TransitableCasino(Vector3 p)
    {
        var d = p - CasinoCentro;
        if (Mathf.Abs(d.x) > 7.4f || d.z < 0.6f || d.z > 9.4f) return false;
        if (d.x < -4.3f && Mathf.Abs(d.z - 4.5f) < 2.5f || Plano(p, PosMesaVasos) < 1.35f) return false;
        foreach (var m in tragamonedas) if (m.gameObject.activeSelf && Mathf.Abs(p.x - m.position.x) < 1.05f && Mathf.Abs(p.z - m.position.z) < 0.9f) return false;
        return true;
    }

    void EntrarCasino()
    {
        if (enCasino || enCiudad) return;
        if (casinoRaiz == null) CrearCasino();
        casinoRaiz.gameObject.SetActive(true);
        posAntesCasino = yo.pos;
        giroAntesCasino = yo.giro;
        enCasino = true;
        yo.pos = CasinoCentro + new Vector3(0, 0, 2.2f);
        yo.giro = 0;
        giroX = 8;
        AnimarCasino();
    }

    void SalirCasino()
    {
        if (!enCasino) return;
        enCasino = false;
        yo.pos = posAntesCasino;
        yo.giro = giroAntesCasino + 180;
        casinoRaiz.gameObject.SetActive(false);
        if (panel == Panel.Apuesta) panel = Panel.Ninguno;
    }

    // ---------- La apuesta (la decide el anfitrion) ----------
    double Apuesta(Jugador j, int cuanto) => Math.Floor(Math.Max(10, j.dinero * Fracciones[Mathf.Clamp(cuanto, 0, 2)]));

    void Apostar(Jugador j, int cuanto)
    {
        if (fase != Jugando_ || Time.time < j.tApuesta) return;
        double bet = Apuesta(j, cuanto);
        if (j.dinero < bet) return;
        j.tApuesta = Time.time + 2;
        j.dinero -= bet;
        // Se sortea primero el resultado y despues los dibujos
        float azar = UnityEngine.Random.value;
        int a, b, c;
        double premio;
        if (azar < 0.01f) { a = b = c = 4; premio = bet * 12; }
        else if (azar < 0.10f) { a = b = c = UnityEngine.Random.Range(0, 4); premio = bet * 3; }
        else if (azar < 0.45f)
        {
            a = b = UnityEngine.Random.Range(0, 5);
            c = (a + UnityEngine.Random.Range(1, 5)) % 5;
            if (UnityEngine.Random.value < 0.5f) { int x = c; c = b; b = x; }
            premio = Math.Floor(bet * 1.6);
        }
        else
        {
            a = UnityEngine.Random.Range(0, 5);
            b = (a + UnityEngine.Random.Range(1, 3)) % 5;
            c = (a + UnityEngine.Random.Range(3, 5)) % 5;
            premio = 0;
        }
        pagos.Add((Time.time + 1.8f, j, premio));
        Evento("r " + j.id + " " + a + " " + b + " " + c + " " + bet.ToString("R") + " " + premio.ToString("R"));
        if (j == yo) GirarRodillos(a, b, c, bet, premio);
        else SonarRodillos(j.id);
    }

    void GirarRodillos(int a, int b, int c, double bet, double premio)
    {
        rodillos[0] = a; rodillos[1] = b; rodillos[2] = c;
        apostado = (float)bet;
        ganancia = (float)premio;
        girando = Time.time;
        Sonar(sTrit, 0.5f, 1.6f);
    }

    void SonarRodillos(int id) { if (enCasino) Sonar(sTrit, 0.2f, 1.6f); }

    // ---------- Pantalla de la maquina ----------
    void PantallaApuesta()
    {
        Velo(0.6f);
        var r = new Rect(W / 2 - 330, 110, 660, 540);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 66, 440, "TRAGAMONEDAS", Rosa, 40);
        float t = Time.time - girando;
        bool parado = t >= 1.8f;
        for (int i = 0; i < 3; i++)
        {
            var f = new Rect(W / 2 - 225 + i * 155, r.y + 70, 140, 150);
            bool quieto = t >= 0.8f + i * 0.5f;
            int s = quieto ? rodillos[i] : (int)(Time.time * 14 + i * 2) % 5;
            Carta(f, Crema, 18);
            GUI.DrawTexture(new Rect(f.x + 14, f.y + 19 + (quieto ? 0 : Mathf.Sin(Time.time * 40 + i) * 10), 112, 112), iconos[s == 4 ? 111 : s * 2]);
        }
        string texto = !parado ? "Girando..." : girando < 0 ? "Elige cuánto apostar" : ganancia > 0 ? "¡GANASTE $" + Num(ganancia) + "!" : "Perdiste $" + Num(apostado);
        Titular(new Rect(r.x, r.y + 232, r.width, 46), texto, 32, parado && ganancia > apostado ? Lima : Dorado);
        for (int i = 0; i < 3; i++)
        {
            double bet = Apuesta(yo, i);
            var f = new Rect(W / 2 - 300 + i * 205, r.y + 300, 190, 70);
            if (Boton(f, "$" + Num(bet), i == 0 ? Cielo : i == 1 ? Morado : Naranja, -1, parado && dinero >= bet)) PedirApuesta(i);
            Texto(new Rect(f.x, f.yMax + 4, f.width, 22), Mathf.RoundToInt(Fracciones[i] * 100) + "% de tu dinero", 15, Apagado);
        }
        Texto(new Rect(r.x, r.y + 402, r.width, 24), "3 doradas: x12  ·  3 iguales: x3  ·  2 iguales: x1,6", 17, Crema);
        Texto(new Rect(r.x, r.y + 428, r.width, 22), "Dinero del juego. A la larga la casa gana. Lo ganado no suma a la cuota.", 15, Apagado);
        if (Boton(new Rect(W / 2 - 110, r.yMax - 72, 220, 56), "Levantarse", Gris, (int)Ico.Atras)) panel = Panel.Ninguno;
    }
}
