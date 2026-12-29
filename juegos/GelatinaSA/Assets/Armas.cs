using System;
using System.Collections.Generic;
using UnityEngine;

// Mazo, aspiradora, rayo, espada, escopeta de sal y bombas
public partial class Juego
{
    static readonly string[] IdArma = { "", "asp", "rayo", "espada", "escopeta", "bomba" };
    static readonly string[] NombreArma = { "Mazo", "Aspiradora", "Rayo", "Espada", "Escopeta", "Bombas" };

    bool DisponibleH(int h) => h == 0 || h > 0 && h < IdArma.Length && Tiene(IdArma[h]);

    float Cadencia(int h) => h == 3 ? 0.45f * Mathf.Pow(0.93f, N("espvel")) : h == 4 ? 1.2f * Mathf.Pow(0.92f, N("recarga")) : h == 5 ? 4f * Mathf.Pow(0.93f, N("mecha")) : Intervalo;
    double DanoEspada => Dano * 0.3 * Math.Pow(1.15, N("filo"));
    double DanoEscopeta => Dano * 1.4 * Math.Pow(1.2, N("calibre"));
    double DanoBomba => Dano * 2 * Math.Pow(1.18, N("polvora"));
    float RadioBomba => 2f + 0.2f * N("onda");

    // Donde caera la bomba segun hacia donde mires
    Vector3 PuntoBomba()
    {
        float d = giroX > 6 ? Mathf.Clamp(1.7f / Mathf.Tan(giroX * Mathf.Deg2Rad), 2, 10) : 10;
        return yo.pos + Quaternion.Euler(0, yo.giro, 0) * Vector3.forward * d;
    }

    // Un golpe pedido por el jugador (clic o boton)
    void Atacar()
    {
        int h = yo.herramienta;
        if (enCiudad || enCasino || enPatio || fase != Jugando_ || h == 1 || h == 2 || Time.time < tRepetirGolpe) return;
        tRepetirGolpe = Time.time + Cadencia(h);
        golpePendiente = 0;
        animGolpe = 1;
        temblor = Mathf.Max(temblor, h == 4 ? 0.3f : 0.1f);
        Sonar(h == 4 ? sTrit : sGolpe, h == 4 ? 1 : 0.6f, h == 3 ? 1.8f : h == 4 ? 0.5f : UnityEngine.Random.Range(0.85f, 1.15f));
        PedirGolpe(h == 5 ? PuntoBomba() : Vector3.zero);
    }

    // Aguanta un mensaje atrasado sin perder el golpe
    static bool Turno(ref float t, float cada)
    {
        if (Time.time < t - cada * 0.8f) return false;
        t = Mathf.Max(t, Time.time) + cada * 0.9f;
        return true;
    }

    // Anfitrion: aplica el dano del arma que tenga en la mano
    void Golpear(Jugador j, Vector3 meta)
    {
        int h = j.herramienta;
        if (fase != Jugando_ || h == 1 || h == 2 || !Turno(ref j.tGolpe, Cadencia(h))) return;
        Evento("g " + j.id + " " + h + " " + F(meta.x) + " " + F(meta.z));
        if (h == 5)
        {
            double dano = DanoBomba;
            float radio = RadioBomba;
            if (Plano(meta, j.pos) > 12) meta = j.pos;
            FxGolpe(j, h, meta, () => { foreach (var b in EnZona(meta, b => Plano(b.t.position, meta) < radio, 6)) Danar(b, dano); });
            return;
        }
        if (j != yo) FxGolpe(j, h, meta, null);
        else if (h == 4) Disparo(yo.pos, yo.giro);
        if (h == 3 || h == 4)
        {
            float alcance = h == 3 ? 2.6f : 7f, angulo = h == 3 ? 45 : 18;
            double dano = h == 3 ? DanoEspada : DanoEscopeta;
            foreach (var b in EnZona(j.pos, b => Plano(b.t.position, j.pos) < alcance && Angulo(j, b.t.position) < angulo, h == 3 ? 3 : 4)) Danar(b, dano);
            return;
        }
        var objetivo = Apuntado(j, Alcance, 40);
        if (objetivo == null) return;
        var centro = objetivo.t.position;
        float area = 0.4f * N("tamano");
        for (int i = bichos.Count - 1; i >= 0; i--)
        {
            var b = bichos[i];
            if (b != objetivo && Plano(b.t.position, centro) > area) continue;
            Danar(b, Dano);
        }
    }

    // Las armas de zona solo alcanzan unas pocas a la vez, las mas cercanas
    List<Bicho> EnZona(Vector3 centro, Func<Bicho, bool> dentro, int maximo)
    {
        var lista = bichos.FindAll(b => dentro(b));
        lista.Sort((a, b) => Plano(a.t.position, centro).CompareTo(Plano(b.t.position, centro)));
        if (lista.Count > maximo) lista.RemoveRange(maximo, lista.Count - maximo);
        return lista;
    }

    // El invitado ve el efecto al momento, sin esperar al anfitrion
    void PredecirGolpe(Vector3 meta)
    {
        int h = yo.herramienta;
        if (h == 5) { FxGolpe(yo, h, meta, null); return; }
        if (h == 4) Disparo(yo.pos, yo.giro);
        if (h == 0) { var o = Apuntado(yo, Alcance, 40); if (o != null) o.dolor = 1; return; }
        foreach (var b in bichos)
            if (Plano(b.t.position, yo.pos) < (h == 3 ? 2.6f : 7f) && Angulo(yo, b.t.position) < (h == 3 ? 45 : 18)) b.dolor = 1;
    }

    // ---------- Efectos ----------
    void FxGolpe(Jugador j, int h, Vector3 meta, Action alCaer)
    {
        if (j != yo) j.anim = 1;
        meta = EnSuelo(meta);
        if (h == 4) Disparo(j.pos, j.giro);
        if (h != 5) return;
        var bomba = Grupo("BombaAire", j.pos + Vector3.up * 1.4f);
        ModeloBomba(bomba, false);
        bomba.localScale = Vector3.one * 2.2f;
        Lanzar(bomba, meta + Vector3.up * 0.2f, () =>
        {
            Explosion(meta);
            Destroy(bomba.gameObject);
            alCaer?.Invoke();
        });
    }

    void Chispa(Vector3 p, Vector3 v, Color c, float tam, float vida) =>
        trozos.Add(new Trozo { t = Bola(Brillante(c, 1.1f), p, Vector3.one * tam, null), v = v, vida = vida });

    void Disparo(Vector3 desde, float giro)
    {
        for (int i = 0; i < 16; i++)
        {
            var d = Quaternion.Euler(UnityEngine.Random.Range(-9f, 9f), giro + UnityEngine.Random.Range(-18f, 18f), 0) * Vector3.forward;
            Chispa(desde + Vector3.up * 1.3f + d * 0.9f, d * UnityEngine.Random.Range(14f, 24f), Hex(i % 3 == 0 ? 0xffd45a : 0xf2f6ff), 0.05f, 0.3f);
        }
    }

    void Explosion(Vector3 p)
    {
        for (int i = 0; i < 40; i++)
        {
            var v = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(4f, 9f);
            v.y = Mathf.Abs(v.y);
            Chispa(p + Vector3.up * 0.4f, v, Hex(i % 3 == 0 ? 0xffe066 : i % 3 == 1 ? 0xff7a1a : 0xff3d2e), UnityEngine.Random.Range(0.12f, 0.34f), UnityEngine.Random.Range(0.3f, 0.6f));
        }
        float cerca = Plano(p, yo.pos);
        if (cerca < 12) { temblor = Mathf.Max(temblor, 0.5f - cerca * 0.03f); Sonar(sPlof, 1, 0.35f); }
    }

    // Objeto que vuela solo para verse (no cuenta)
    Transform Fantasma(int tipo, bool cubo, bool oro, Vector3 pos) => cubo ? ModeloCubo(ColorDe(tipo, oro), pos) : ModeloGelatina(ColorDe(tipo, oro), pos);
    void FxVuelo(int tipo, bool cubo, bool oro, Vector3 desde, Vector3 hasta)
    {
        var t = Fantasma(tipo, cubo, oro, desde);
        Lanzar(t, hasta, () => Destroy(t.gameObject));
        vuelos[vuelos.Count - 1].deMano = true;
    }
    void FxVuelo(int tipo, bool cubo, bool oro, Vector3 desde, Transform hacia)
    {
        var t = Fantasma(tipo, cubo, oro, desde);
        vuelos.Add(new Volando { t = t, desde = desde, destino = hacia, fin = () => Destroy(t.gameObject) });
    }

    // ---------- Modelos ----------
    Transform ModeloArma(int h, Transform padre)
    {
        if (h == 0) return ModeloMazo(padre);
        if (h == 1) return ModeloAspiradora(padre);
        if (h == 2) return ModeloRayo(padre);
        if (h == 3) return ModeloEspada(padre);
        if (h == 4) return ModeloEscopeta(padre);
        var t = Grupo("Bombas", Vector3.zero, padre);
        ModeloBomba(t, true);
        return t;
    }

    Transform ModeloEspada(Transform padre)
    {
        var t = Grupo("Espada", Vector3.zero, padre);
        Cilindro(Mat(Hex(0x5d4037), Tex.Tela), new Vector3(0, 0.04f, 0), 0.026f, 0.18f, t);
        Bola(Oro, new Vector3(0, -0.07f, 0), Vector3.one * 0.065f, t);
        Caja(Oro, new Vector3(0, 0.15f, 0), new Vector3(0.22f, 0.04f, 0.055f), t, 0.015f);
        Caja(Mat(Hex(0xdfe7f5), Tex.Liso, 0.9f, 0.7f), new Vector3(0, 0.47f, 0), new Vector3(0.075f, 0.6f, 0.022f), t, 0.008f);
        Cono(Mat(Hex(0xdfe7f5), Tex.Liso, 0.9f, 0.7f), new Vector3(0, 0.76f, 0), 0.038f, 0.11f, t);
        Caja(Brillante(Hex(0x7cf0ff)), new Vector3(0, 0.45f, 0), new Vector3(0.012f, 0.5f, 0.026f), t, 0);
        Mano(t, new Vector3(0.01f, 0.03f, 0));
        return t;
    }

    Transform ModeloEscopeta(Transform padre)
    {
        var t = Grupo("Escopeta", Vector3.zero, padre);
        Caja(Madera, new Vector3(0, -0.03f, -0.14f), new Vector3(0.08f, 0.11f, 0.24f), t, 0.035f, 4);
        Caja(Oscuro, new Vector3(0, 0, 0.04f), new Vector3(0.09f, 0.1f, 0.2f), t, 0.025f, 4);
        foreach (float x in new[] { -0.027f, 0.027f })
        {
            Cilindro(Acero, new Vector3(x, 0.02f, 0.32f), 0.028f, 0.4f, t).localRotation = Rot(90, 0, 0);
            Cilindro(Negro, new Vector3(x, 0.02f, 0.525f), 0.018f, 0.01f, t).localRotation = Rot(90, 0, 0);
        }
        Caja(Madera, new Vector3(0, -0.035f, 0.27f), new Vector3(0.1f, 0.055f, 0.16f), t, 0.02f, 4);
        Cilindro(Blanco, new Vector3(0, 0.11f, 0.02f), 0.045f, 0.11f, t);
        Cilindro(Mat(Hex(0xe53935)), new Vector3(0, 0.175f, 0.02f), 0.048f, 0.025f, t);
        Mano(t, new Vector3(0, -0.12f, -0.07f));
        return t;
    }

    void ModeloBomba(Transform t, bool conMano)
    {
        Bola(Mat(Hex(0x23263a), Tex.Liso, 0.8f, 0.4f), new Vector3(0, 0.07f, 0), Vector3.one * 0.19f, t);
        Cilindro(Oscuro, new Vector3(0, 0.17f, 0), 0.035f, 0.05f, t);
        Cilindro(Mat(Hex(0xd7b377)), new Vector3(0.02f, 0.22f, 0), 0.008f, 0.08f, t).localRotation = Rot(0, 0, -25);
        Bola(Brillante(Hex(0xffb020), 1.5f), new Vector3(0.04f, 0.265f, 0), Vector3.one * 0.035f, t);
        if (conMano) Mano(t, new Vector3(0, -0.06f, -0.01f));
    }
}
