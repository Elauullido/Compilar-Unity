using System;
using System.Collections.Generic;
using UnityEngine;

// El comerciante (cada 3 dias) y la sala de robots
public partial class Juego
{
    const int CadaMercader = 3;
    static readonly string[] Rarezas = { "guante", "botas", "escudo", "trebol", "arena", "pocion", "vendaje" };

    bool HayMercader => fase == Descanso_ && ronda > 1 && (ronda - 1) % CadaMercader == 0;

    // Tres cosas distintas cada visita, iguales en todas las pantallas
    string[] Oferta()
    {
        var azar = new System.Random(ronda * 977 + 13);
        var bolsa = new List<string>(Rarezas);
        var tres = new string[3];
        for (int i = 0; i < 3; i++) { int k = azar.Next(bolsa.Count); tres[i] = bolsa[k]; bolsa.RemoveAt(k); }
        return tres;
    }

    void CrearRarezas()
    {
        Rareza("guante", "Guante magnético", "Recoges solo lo que tengas cerca", 0.8);
        Rareza("botas", "Botas turbo", "Corres 20% más rápido", 0.6);
        Rareza("escudo", "Peto de goma", "Las mordidas duelen la mitad", 0.6);
        Rareza("trebol", "Trébol de la suerte", "+6% de gelatinas doradas", 0.9);
        Rareza("arena", "Reloj de arena", "+40 s solo el próximo día", 0.25);
        Rareza("pocion", "Poción vendedora", "Ventas x1,5 solo el próximo día", 0.35);
        Rareza("vendaje", "Armadura de vendas", "Te deja llevar 9 vendas al tiro", 0.3);
    }
    // El precio es una parte de la cuota del momento
    readonly Dictionary<string, double> factorRareza = new Dictionary<string, double>();
    void Rareza(string id, string n, string d, double factor)
    {
        A("mercader", id, n, d, 1, 100, 1);
        factorRareza[id] = factor;
    }

    bool SeVende(string id) => HayMercader && Array.IndexOf(Oferta(), id) >= 0;

    void PantallaMercader()
    {
        Velo(0.75f);
        var r = new Rect(W / 2 - 480, 90, 960, 590);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 46, 560, "EL COMERCIANTE", Morado, 40);
        Titular(new Rect(r.x, r.y + 56, r.width, 30), "«Psst... cosas que no vas a ver en ninguna tienda»", 20, Dorado);
        var oferta = Oferta();
        for (int i = 0; i < 3; i++)
        {
            var u = Mejora(oferta[i]);
            var f = new Rect(r.x + 24 + i * 308, r.y + 110, 296, 340);
            Carta(f, Uva, 22);
            Bola2D(new Vector2(f.center.x, f.y + 80), 52, ColorBicho[(i * 3 + u.id.Length) % NumTipos]);
            Titular(new Rect(f.x + 8, f.y + 150, f.width - 16, 30), u.nombre, 22, Crema);
            Texto(new Rect(f.x + 18, f.y + 188, f.width - 36, 70), u.desc, 17, Apagado, TextAnchor.UpperCenter, false, 0, true);
            bool tengo = u.nivel >= u.max;
            if (Boton(new Rect(f.x + 28, f.yMax - 72, f.width - 56, 52), tengo ? "COMPRADO" : "$" + Num(Coste(u)), Lima, -1, !tengo && dinero >= Coste(u))) PedirCompra(u);
        }
        Titular(new Rect(r.x, r.y + 462, r.width, 34), "Tienes $" + Num(dinero), 24, Claro(Lima, 0.4f));
        if (Boton(new Rect(W / 2 - 110, r.yMax - 74, 220, 56), "Volver", Gris, (int)Ico.Atras)) panel = Panel.Descanso;
    }

    void Bola2D(Vector2 c, float radio, Color color)
    {
        Circulo(c, radio, color);
        Circulo(c + new Vector2(-radio * 0.3f, -radio * 0.35f), radio * 0.22f, new Color(1, 1, 1, 0.65f));
    }

    // ---------- Sala de robots ----------
    static readonly Vector3 PosConsola = new Vector3(-7.5f, 0, 0.9f);
    static readonly string[] ModoRecolector = { "El más cercano", "El más lejano", "El más valioso", "El más reciente" };
    static readonly string[] ModoCazador = { "La más cercana", "La más lejana", "La más valiosa", "La más débil" };
    readonly int[] modosRobot = new int[6], modosCaz = new int[5];
    Transform consola;

    void AnimarConsola()
    {
        bool hay = NumRobots + NumCazadores > 0;
        if (consola == null)
        {
            if (!hay) return;
            consola = Grupo("Consola", PosConsola);
            Caja(Oscuro, new Vector3(0, 0.5f, 0), new Vector3(1.5f, 1f, 0.6f), consola, 0.08f, 1);
            Caja(Brillante(Hex(0x3fe0ff), 1), new Vector3(0, 1.35f, 0), new Vector3(1.3f, 0.7f, 0.08f), consola, 0.02f);
            for (int i = 0; i < 5; i++) Bola(Brillante(Hex(i % 2 == 0 ? 0x4ddb45 : 0xffd23c)), new Vector3(-0.5f + i * 0.25f, 1.02f, 0.25f), Vector3.one * 0.11f, consola);
            foreach (float s in new[] { -1f, 1f }) Caja(Acero, new Vector3(s * 0.95f, 1.1f, -0.1f), new Vector3(0.1f, 2.2f, 0.1f), consola, 0.02f);
            Caja(Amarillo, new Vector3(0, 2.25f, -0.1f), new Vector3(2f, 0.3f, 0.12f), consola, 0.04f, 1);
        }
        consola.gameObject.SetActive(hay);
    }

    void PonerModo(bool cazador, int i, int modo)
    {
        var lista = cazador ? modosCaz : modosRobot;
        if (i < 0 || i >= lista.Length) return;
        lista[i] = Mathf.Clamp(modo, 0, 3);
        foreach (var r in cazador ? cazadores : robots) { if (r.meta != null) r.meta.reservada = false; r.meta = null; r.presa = null; }
    }

    void PedirModo(bool cazador, int i, int modo)
    {
        if (esInvitado) red.Todos("W " + (cazador ? 1 : 0) + " " + i + " " + modo);
        PonerModo(cazador, i, modo);
    }

    // Recolector: que cosa del suelo va a buscar
    Cosa Elegir(Robot r, int modo)
    {
        Cosa mejor = null;
        double puntos = double.MinValue;
        foreach (var c in suelo)
        {
            if (c.reservada) continue;
            double d = Plano(c.t.position, r.t.position);
            double p = modo == 0 ? -d : modo == 1 ? d : modo == 2 ? c.valor - d * 0.001 : c.id;
            if (p > puntos) { puntos = p; mejor = c; }
        }
        return mejor;
    }

    // Cazador: prefiere las que puede aplastar
    Bicho Elegir(Robot r, int modo, double fuerza)
    {
        Bicho mejor = null;
        double puntos = double.MinValue;
        foreach (var b in bichos)
        {
            double d = Plano(b.t.position, r.t.position);
            double p = modo == 0 ? -d : modo == 1 ? d : modo == 2 ? ValorBicho[b.tipo] * (b.oro ? 10 : 1) * (b.fusion ? 3 : 1) - d * 0.01 : -b.hp - d * 0.001;
            if (b.hp > fuerza * 12) p -= 1e12;
            if (p > puntos) { puntos = p; mejor = b; }
        }
        return mejor;
    }

    void PantallaRobots()
    {
        Velo(0.7f);
        var r = new Rect(W / 2 - 480, 80, 960, 610);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 36, 520, "SALA DE ROBOTS", Cielo, 40);
        Titular(new Rect(r.x, r.y + 48, r.width, 30), "Recolectores: " + NumRobots + "     ·     Cazadores: " + NumCazadores, 22, Dorado);
        for (int col = 0; col < 2; col++)
        {
            bool caz = col == 1;
            int n = caz ? NumCazadores : NumRobots;
            float x = r.x + 24 + col * 466;
            if (n == 0) Texto(new Rect(x, r.y + 130, 446, 40), caz ? "Aún no tienes cazadores" : "Aún no tienes recolectores", 18, Apagado);
            for (int i = 0; i < n && i < (caz ? modosCaz : modosRobot).Length; i++)
            {
                var f = new Rect(x, r.y + 92 + i * 72, 446, 64);
                Carta(f, Uva, 16);
                GUI.DrawTexture(new Rect(f.x + 6, f.y + 4, 56, 56), iconos[caz ? 104 : 103]);
                Texto(new Rect(f.x + 68, f.y, 120, 64), (caz ? "Cazador " : "Robot ") + (i + 1), 19, Crema, TextAnchor.MiddleLeft, true);
                int modo = (caz ? modosCaz : modosRobot)[i];
                int d = Selector(new Rect(f.x + 186, f.y + 10, 250, 44), (caz ? ModoCazador : ModoRecolector)[modo]);
                if (d != 0) PedirModo(caz, i, (modo + d + 4) % 4);
            }
        }
        if (Boton(new Rect(W / 2 - 110, r.yMax - 70, 220, 54), "Cerrar", Gris, (int)Ico.Atras)) panel = Panel.Ninguno;
    }
}
