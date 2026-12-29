using System;
using System.Collections.Generic;
using UnityEngine;

// La mesa de blackjack: crupier, 4 asientos, cartas y botones puestos sobre el paño
public partial class Juego
{
    const float AltoMesa = 1.005f;
    Transform crupier, brazoCrupier, controlesMesa;
    readonly Transform[] fichas = new Transform[3];
    Transform pedalRepartir, pedalPedir, pedalPlantarse;
    readonly List<Transform> naipes = new List<Transform>();
    struct Naipe { public Vector3 pos; public int valor; public bool llego; }
    readonly List<Naipe> naipesVistos = new List<Naipe>();
    Vector3 Zapato => PosMesaCartas + new Vector3(-0.55f, AltoMesa + 0.12f, 1.55f);

    void CrearMesaCartas(Transform c, Material pano)
    {
        var t = Grupo("MesaCartas", PosMesaCartas - CasinoCentro, c);
        Caja(Madera, new Vector3(0, 0.91f, 0), new Vector3(1.75f, 0.14f, 3.4f), t, 0.05f, 1);
        Caja(pano, new Vector3(0, 0.985f, 0), new Vector3(1.55f, 0.03f, 3.4f), t, 0);
        foreach (float s in new[] { -1f, 1f })
        {
            Cilindro(Madera, new Vector3(0, 0.91f, s * 1.7f), 0.875f, 0.14f, t);
            Cilindro(pano, new Vector3(0, 0.984f, s * 1.7f), 0.775f, 0.028f, t);
            Cilindro(Madera, new Vector3(0, 0.45f, s * 1.3f), 0.16f, 0.9f, t);
        }
        var cuero = Mat(Hex(0x7a1f2e), Tex.Tela, 0.2f);
        for (int i = 0; i < 4; i++)
        {
            var p = PosAsiento(i) - PosMesaCartas + new Vector3(0.1f, 0, 0);
            Cilindro(Acero, p + Vector3.up * 0.28f, 0.07f, 0.56f, t);
            Cilindro(cuero, p + Vector3.up * 0.6f, 0.3f, 0.12f, t);
        }
        // Caja de las cartas y las fichas de la casa
        Caja(Negro, Zapato - PosMesaCartas, new Vector3(0.3f, 0.18f, 0.4f), t, 0.04f);
        for (int i = 0; i < 6; i++) Cilindro(Mat(Hex(i % 3 == 0 ? 0xe53935 : i % 3 == 1 ? 0x1e88e5 : 0x212121), Tex.Liso, 0.6f), new Vector3(-0.62f, AltoMesa + 0.06f, -0.45f + i * 0.18f), 0.075f, 0.12f, t);

        // El crupier: camisa oscura y humita
        crupier = ModeloAvatar(8);
        crupier.SetParent(t, false);
        crupier.localPosition = new Vector3(-1.25f, 0, 0);
        crupier.localRotation = Rot(0, 90, 0);
        var armaC = crupier.Find("BD/Arma");
        if (armaC != null) armaC.gameObject.SetActive(false);
        brazoCrupier = crupier.Find("BD");
        var rojo = Mat(Hex(0xd50000), Tex.Tela);
        foreach (float x in new[] { -1f, 1f }) Cono(rojo, new Vector3(x * 0.1f, 1.34f, 0.21f), 0.055f, 0.1f, crupier).localRotation = Rot(0, 0, x * 90);

        // Lo que se toca, frente al asiento de quien esta sentado
        controlesMesa = Grupo("Controles", Vector3.zero, t);
        var colores = new[] { 0x1e88e5, 0x8e24aa, 0xfb8c00 };
        for (int i = 0; i < 3; i++)
        {
            fichas[i] = Grupo("Ficha", new Vector3(0.42f, AltoMesa, (i - 1) * 0.3f), controlesMesa);
            for (int k = 0; k <= i + 1; k++)
            {
                Cilindro(Mat(Hex(colores[i]), Tex.Liso, 0.6f), new Vector3(0, 0.02f + k * 0.035f, 0), 0.095f, 0.03f, fichas[i]);
                Cilindro(Blanco, new Vector3(0, 0.02f + k * 0.035f, 0), 0.05f, 0.033f, fichas[i]);
            }
        }
        pedalRepartir = Pedal(0xffc22e, 0, 0.5f);
        pedalPedir = Pedal(0x2fb6f5, -0.23f, 0.4f);
        pedalPlantarse = Pedal(0xff8f2b, 0.23f, 0.4f);
    }

    Transform Pedal(int color, float z, float ancho)
    {
        var p = Grupo("Pedal", new Vector3(0.65f, AltoMesa, z), controlesMesa);
        Caja(Mat(Hex(color), Tex.Liso, 0.7f), new Vector3(0, 0.015f, 0), new Vector3(0.18f, 0.03f, ancho), p, 0.012f);
        return p;
    }

    void AnimarMesa()
    {
        if (crupier == null) return;
        naipesVistos.Clear();
        float repartiendo = 0;
        foreach (var j in Todos())
        {
            Vista21 v;
            int asiento = j == yo ? (panel == Panel.Cartas ? miAsiento : -1) : AsientoDe(j.pos);
            if (asiento < 0 || !vistas21.TryGetValue(j.id, out v)) continue;
            float z = PosAsiento(asiento).z;
            // Se reparte de a una: dos tuyas, la de la casa, y despues las demas
            for (int i = 0; i < v.yo.Length; i++)
                Naipes(new Vector3(PosMesaCartas.x + 0.12f, AltoMesa + i * 0.003f, z + (i - (v.yo.Length - 1) / 2f) * 0.15f), v.yo[i], v.desde + (i < 2 ? i * 0.3f : 0), ref repartiendo);
            if (j != yo) continue;
            for (int i = 0; i < v.casa.Length; i++)
                Naipes(new Vector3(PosMesaCartas.x - 0.36f, AltoMesa + i * 0.003f, PosMesaCartas.z + (i - (v.casa.Length - 1) / 2f) * 0.2f), v.casa[i], v.desde + 0.6f + i * 0.3f, ref repartiendo);
        }
        for (int i = naipesVistos.Count; i < naipes.Count; i++) naipes[i].gameObject.SetActive(false);
        brazoCrupier.localRotation = repartiendo > 0 ? Rot(-70 - Mathf.Sin(Time.time * 18) * 25, 0, 0) : Rot(Mathf.Sin(Time.time * 1.5f) * 4, 0, 0);
        bool sentado = panel == Panel.Cartas;
        controlesMesa.gameObject.SetActive(sentado);
        if (!sentado) return;
        controlesMesa.position = new Vector3(PosMesaCartas.x, 0, PosAsiento(miAsiento).z);
        Vista21 mia;
        bool jugando_ = vistas21.TryGetValue(yo.id, out mia) && mia.res == 1;
        for (int i = 0; i < 3; i++)
        {
            fichas[i].gameObject.SetActive(!jugando_);
            fichas[i].localScale = Vector3.one * (apuestaSel == i ? 1.3f : 1);
        }
        pedalRepartir.gameObject.SetActive(!jugando_);
        pedalPedir.gameObject.SetActive(jugando_);
        pedalPlantarse.gameObject.SetActive(jugando_);
    }

    void Naipes(Vector3 destino, int valor, float sale, ref float repartiendo)
    {
        float k = Mathf.Clamp01((Time.time - sale) / 0.35f);
        if (Time.time < sale) return;
        if (k < 1) repartiendo = 1;
        int n = naipesVistos.Count;
        if (n >= naipes.Count)
        {
            var g = Grupo("Naipe", Vector3.zero, casinoRaiz);
            Caja(Blanco, Vector3.zero, new Vector3(0.19f, 0.006f, 0.13f), g, 0);
            naipes.Add(g);
        }
        naipes[n].gameObject.SetActive(true);
        var p = Vector3.Lerp(Zapato, destino, k);
        p.y += Mathf.Sin(k * Mathf.PI) * 0.25f;
        naipes[n].position = p;
        naipes[n].rotation = Rot(0, (1 - k) * 200, 0);
        naipesVistos.Add(new Naipe { pos = p, valor = valor, llego = k >= 1 });
    }

    // ---------- Lo escrito sobre la mesa ----------
    static readonly string[] NombreCarta = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

    bool EnPantalla(Vector3 mundo, out Vector2 p)
    {
        var v = cam.WorldToScreenPoint(mundo);
        p = new Vector2(v.x / Escala, 720 - v.y / Escala);
        return v.z > 0;
    }

    // Un rotulo sobre algo de la mesa; devuelve true si lo tocan
    bool Rotulo(Vector3 mundo, string texto, int talla, float ancho, float alto, float sube = 0)
    {
        Vector2 p;
        if (!EnPantalla(mundo, out p)) return false;
        var r = new Rect(p.x - ancho / 2, p.y - alto / 2, ancho, alto);
        Titular(new Rect(r.x, r.y + sube, r.width, r.height), texto, talla, Crema);
        return Pulsado(r);
    }

    void InterfazMesa()
    {
        foreach (var n in naipesVistos)
        {
            Vector2 p;
            if (n.llego && EnPantalla(n.pos + Vector3.up * 0.01f, out p))
                Texto(new Rect(p.x - 30, p.y - 20, 60, 40), NombreCarta[n.valor], 27, n.valor % 2 == 0 ? Rojo : Tinta, TextAnchor.MiddleCenter, true);
        }
        Vista21 v;
        vistas21.TryGetValue(yo.id, out v);
        float z = PosAsiento(miAsiento).z;
        var centro = new Vector3(PosMesaCartas.x, AltoMesa, z);
        bool repartido = v != null && Time.time > v.desde + 0.6f + v.casa.Length * 0.3f;
        Vector2 q;
        if (repartido)
        {
            string t = v.res == 1 ? "Tienes " + Puntos(new List<int>(v.yo)) : v.res == 2 ? "¡GANASTE!" : v.res == 3 ? "Perdiste $" + Num(v.apuesta) : "Empate";
            if (EnPantalla(centro + new Vector3(-0.1f, 0.1f, 0), out q)) Titular(new Rect(q.x - 160, q.y - 20, 320, 40), t, 28, v.res == 2 ? Lima : Dorado);
            if (EnPantalla(PosMesaCartas + new Vector3(-0.6f, 0.2f + AltoMesa, 0), out q)) Titular(new Rect(q.x - 100, q.y - 14, 200, 28), "La casa: " + Puntos(new List<int>(v.casa)), 18, Crema);
        }
        if (v != null && v.res == 1)
        {
            if (Rotulo(centro + new Vector3(0.65f, 0.04f, -0.23f), "PEDIR", 22, 150, 56)) Pedir21(3);
            if (Rotulo(centro + new Vector3(0.65f, 0.04f, 0.23f), "PLANTARSE", 22, 170, 56)) Pedir21(4);
        }
        else
        {
            for (int i = 0; i < 3; i++)
                if (Rotulo(centro + new Vector3(0.42f, 0.14f, (i - 1) * 0.3f), "$" + Num(Apuesta(yo, i)), apuestaSel == i ? 24 : 18, 110, 80, -26)) apuestaSel = i;
            if (Rotulo(centro + new Vector3(0.65f, 0.04f, 0), "REPARTIR", 22, 200, 56) && dinero >= Apuesta(yo, apuestaSel)) Pedir21(apuestaSel);
        }
        Titular(new Rect(W / 2 - 200, 20, 400, 36), "Tienes $" + Num(dinero), 28, Claro(Lima, 0.4f));
        if (Boton(new Rect(24, 640, 190, 56), "Pararse", Gris, (int)Ico.Atras)) Pararse();
    }
}
