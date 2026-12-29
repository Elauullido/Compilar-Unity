using System;
using System.Collections.Generic;
using UnityEngine;

// Las otras dos mesas del casino: blackjack (izquierda) y los tres vasos (derecha)
public partial class Juego
{
    static readonly Vector3 PosMesaCartas = CasinoCentro + new Vector3(-5.9f, 0, 4.4f);
    static readonly Vector3 PosMesaVasos = CasinoCentro + new Vector3(5.9f, 0, 4.4f);

    class Mano21 { public double apuesta; public readonly List<int> yo = new List<int>(), casa = new List<int>(); }
    readonly Dictionary<int, Mano21> manos = new Dictionary<int, Mano21>();

    // Lo que ve este jugador. 0 sin partida, 1 jugando, 2 ganaste, 3 perdiste, 4 empate
    int estado21;
    string misCartas = "", cartasCasa = "";
    double apuesta21;

    int vasoElegido, vasoBueno;
    double apuestaVasos, premioVasos;
    float vasosDesde = -10;
    int apuestaSel = 0;

    static int Puntos(List<int> mano)
    {
        int total = 0, ases = 0;
        foreach (int c in mano) { total += c == 1 ? 11 : Math.Min(10, c); if (c == 1) ases++; }
        while (total > 21 && ases-- > 0) total -= 10;
        return total;
    }
    static int Carta21() => UnityEngine.Random.Range(1, 14);

    void CrearMesas()
    {
        var c = casinoRaiz;
        var pano = Mat(Hex(0x1f7a46), Tex.Tela, 0.05f);
        var t = Grupo("MesaCartas", PosMesaCartas - CasinoCentro, c);
        Cilindro(Madera, new Vector3(0, 0.45f, 0), 0.2f, 0.9f, t);
        Cilindro(Madera, new Vector3(0, 0.92f, 0), 1.05f, 0.1f, t);
        Cilindro(pano, new Vector3(0, 0.98f, 0), 0.92f, 0.04f, t);
        for (int i = 0; i < 4; i++) Caja(Blanco, new Vector3(-0.35f + i * 0.22f, 1.012f, -0.2f + (i % 2) * 0.05f), new Vector3(0.18f, 0.01f, 0.27f), t, 0).localRotation = Rot(0, i * 9 - 12, 0);
        for (int i = 0; i < 5; i++) Cilindro(Mat(Hex(i % 2 == 0 ? 0xe53935 : 0x1e88e5), Tex.Liso, 0.6f), new Vector3(0.45f, 1.02f + i * 0.035f, 0.3f), 0.1f, 0.03f, t);
        var v = Grupo("MesaVasos", PosMesaVasos - CasinoCentro, c);
        Cilindro(Madera, new Vector3(0, 0.45f, 0), 0.2f, 0.9f, v);
        Cilindro(Madera, new Vector3(0, 0.92f, 0), 1.05f, 0.1f, v);
        Cilindro(Mat(Hex(0x6a2f9e), Tex.Tela, 0.05f), new Vector3(0, 0.98f, 0), 0.92f, 0.04f, v);
        var rojo = Mat(Hex(0xd32f2f), Tex.Liso, 0.8f);
        for (int i = -1; i <= 1; i++) Malla(Torno("vaso", 16, V(0.22f, 0), V(0.15f, 0.4f), V(0, 0.41f)), rojo, new Vector3(0, 1.0f, i * 0.45f), v);
        Bola(Oro, new Vector3(-0.4f, 1.05f, 0), Vector3.one * 0.13f, v);
    }

    void Jugar21(Jugador j, int accion)
    {
        if (fase != Jugando_) return;
        manos.TryGetValue(j.id, out var m);
        if (accion < 3)
        {
            if (m != null) return;
            double bet = Apuesta(j, accion);
            if (j.dinero < bet) return;
            j.dinero -= bet;
            m = manos[j.id] = new Mano21 { apuesta = bet };
            m.yo.Add(Carta21()); m.yo.Add(Carta21()); m.casa.Add(Carta21());
            if (Puntos(m.yo) == 21) Cerrar21(j, m);
            else Informar21(j, m, 1, 0);
        }
        else if (m == null) return;
        else if (accion == 3)
        {
            m.yo.Add(Carta21());
            if (Puntos(m.yo) >= 21) Cerrar21(j, m);
            else Informar21(j, m, 1, 0);
        }
        else Cerrar21(j, m);
    }

    void Cerrar21(Jugador j, Mano21 m)
    {
        int mio = Puntos(m.yo);
        // La casa pide hasta llegar a 17
        while (m.casa.Count < 2 || mio <= 21 && Puntos(m.casa) < 17) m.casa.Add(Carta21());
        int suyo = Puntos(m.casa);
        bool natural = mio == 21 && m.yo.Count == 2;
        int res = mio > 21 ? 3 : suyo > 21 || mio > suyo ? 2 : mio == suyo ? 4 : 3;
        double premio = res == 2 ? Math.Floor(m.apuesta * (natural ? 2.5 : 2)) : res == 4 ? m.apuesta : 0;
        j.dinero += premio;
        Informar21(j, m, res, premio);
        manos.Remove(j.id);
        Guardar();
    }

    static string Cartas(List<int> l) => string.Join(".", l.ConvertAll(x => x.ToString()).ToArray());

    void Informar21(Jugador j, Mano21 m, int res, double premio)
    {
        Evento("j " + j.id + " " + res + " " + Cartas(m.yo) + " " + Cartas(m.casa) + " " + m.apuesta.ToString("R"));
        if (j == yo) Ver21(res, Cartas(m.yo), Cartas(m.casa), m.apuesta);
    }

    void Ver21(int res, string mias, string casa, double bet)
    {
        estado21 = res; misCartas = mias; cartasCasa = casa; apuesta21 = bet;
        Sonar(res == 2 ? sExito : sPop, 0.6f, res == 3 ? 0.6f : 1.1f);
    }

    void JugarVasos(Jugador j, int cuanto, int vaso)
    {
        if (fase != Jugando_ || Time.time < j.tApuesta) return;
        double bet = Apuesta(j, cuanto);
        if (j.dinero < bet) return;
        j.tApuesta = Time.time + 1.5f;
        j.dinero -= bet;
        int bueno = UnityEngine.Random.Range(0, 3);
        double premio = bueno == vaso ? bet * 2 : 0;
        if (premio > 0) pagos.Add((Time.time + 1.2f, j, premio));
        Evento("h " + j.id + " " + vaso + " " + bueno + " " + bet.ToString("R") + " " + premio.ToString("R"));
        if (j == yo) VerVasos(vaso, bueno, bet, premio);
    }

    void VerVasos(int vaso, int bueno, double bet, double premio)
    {
        vasoElegido = vaso; vasoBueno = bueno; apuestaVasos = bet; premioVasos = premio;
        vasosDesde = Time.time;
        Sonar(sTrit, 0.5f, 1.3f);
    }

    void Pedir21(int accion) { if (esInvitado) red.Todos("K " + accion); else Jugar21(yo, accion); }
    void PedirVasos(int cuanto, int vaso) { if (esInvitado) red.Todos("H " + cuanto + " " + vaso); else JugarVasos(yo, cuanto, vaso); }

    // ---------- Pantallas ----------
    void ElegirApuesta(float y)
    {
        for (int i = 0; i < 3; i++)
            if (Boton(new Rect(W / 2 - 300 + i * 205, y, 190, 56), (apuestaSel == i ? "► " : "") + "$" + Num(Apuesta(yo, i)), apuestaSel == i ? Naranja : Uva)) apuestaSel = i;
    }

    static readonly string[] NombreCarta = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

    void Fila21(string texto, float y)
    {
        if (texto == "") return;
        var partes = texto.Split('.');
        float x = W / 2 - partes.Length * 39;
        var lista = new List<int>();
        for (int i = 0; i < partes.Length; i++)
        {
            int c = int.Parse(partes[i]);
            lista.Add(c);
            var f = new Rect(x + i * 78, y, 70, 96);
            Carta(f, Crema, 10);
            Texto(f, NombreCarta[c], 34, c % 2 == 0 ? Rojo : Tinta, TextAnchor.MiddleCenter, true);
        }
        Titular(new Rect(x + partes.Length * 78 + 6, y + 30, 60, 36), Puntos(lista).ToString(), 28, Dorado);
    }

    void PantallaCartas()
    {
        Velo(0.65f);
        var r = new Rect(W / 2 - 340, 90, 680, 600);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 46, 420, "BLACKJACK", Lima, 40);
        Texto(new Rect(r.x, r.y + 56, r.width, 22), "La casa", 16, Apagado);
        Fila21(estado21 == 0 ? "" : cartasCasa, r.y + 82);
        Texto(new Rect(r.x, r.y + 190, r.width, 22), "Tú", 16, Apagado);
        Fila21(estado21 == 0 ? "" : misCartas, r.y + 216);
        string t = estado21 == 0 ? "Llega a 21 sin pasarte" : estado21 == 1 ? "¿Pides otra o te plantas?" : estado21 == 2 ? "¡GANASTE!" : estado21 == 3 ? "Perdiste $" + Num(apuesta21) : "Empate: recuperas tu apuesta";
        Titular(new Rect(r.x, r.y + 326, r.width, 40), t, 28, estado21 == 2 ? Lima : Dorado);
        if (estado21 == 1)
        {
            if (Boton(new Rect(W / 2 - 230, r.y + 390, 220, 64), "Pedir carta", Cielo)) Pedir21(3);
            if (Boton(new Rect(W / 2 + 10, r.y + 390, 220, 64), "Plantarse", Naranja)) Pedir21(4);
        }
        else
        {
            ElegirApuesta(r.y + 380);
            if (Boton(new Rect(W / 2 - 130, r.y + 448, 260, 54), "Repartir", Lima, -1, dinero >= Apuesta(yo, apuestaSel))) Pedir21(apuestaSel);
        }
        if (Boton(new Rect(W / 2 - 110, r.yMax - 70, 220, 52), "Levantarse", Gris, (int)Ico.Atras)) panel = Panel.Ninguno;
    }

    void PantallaVasos()
    {
        Velo(0.65f);
        var r = new Rect(W / 2 - 340, 100, 680, 570);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 56, 440, "LOS 3 VASOS", Morado, 40);
        float t = Time.time - vasosDesde;
        bool mostrado = t >= 1.1f && t < 100;
        bool mezclando = t < 1.1f;
        for (int i = 0; i < 3; i++)
        {
            float mueve = mezclando ? Mathf.Sin(Time.time * 18 + i * 2.1f) * 60 : 0;
            var f = new Rect(W / 2 - 280 + i * 200 + mueve, r.y + 90, 160, 170);
            bool sube = mostrado && (i == vasoElegido || i == vasoBueno);
            if (mostrado && i == vasoBueno) Bola2D(new Vector2(f.center.x, f.yMax - 20), 20, Dorado);
            var v = new Rect(f.x + 30, f.y + (sube ? -20 : 30), 100, 120);
            Carta(v, mostrado && i == vasoElegido ? Naranja : Rojo, 30);
            Texto(v, (i + 1).ToString(), 40, Crema, TextAnchor.MiddleCenter, true);
        }
        string texto = mezclando ? "Mezclando..." : mostrado ? premioVasos > 0 ? "¡La encontraste! +$" + Num(premioVasos) : "No estaba ahí: -$" + Num(apuestaVasos) : "Elige apuesta y después un vaso";
        Titular(new Rect(r.x, r.y + 280, r.width, 40), texto, 28, mostrado && premioVasos > 0 ? Lima : Dorado);
        ElegirApuesta(r.y + 336);
        for (int i = 0; i < 3; i++)
            if (Boton(new Rect(W / 2 - 300 + i * 205, r.y + 408, 190, 56), "Vaso " + (i + 1), Cielo, -1, !mezclando && dinero >= Apuesta(yo, apuestaSel))) PedirVasos(apuestaSel, i);
        Texto(new Rect(r.x, r.y + 470, r.width, 22), "La moneda está en 1 de cada 3. Si aciertas, se duplica tu apuesta.", 15, Apagado);
        if (Boton(new Rect(W / 2 - 110, r.yMax - 66, 220, 50), "Levantarse", Gris, (int)Ico.Atras)) panel = Panel.Ninguno;
    }
}
