using System;
using System.Collections.Generic;
using UnityEngine;

// Las 16 gelatinas, donde aparecen y el iman que las junta
public partial class Juego
{
    const int NumTipos = 16;
    const float ZGelatinas = 11;
    static readonly string[] NombreBicho = { "Lima", "Chicle", "Glaciar", "Uva", "Lava", "Galaxia", "Menta", "Durazno", "Cereza", "Miel", "Coco", "Océano", "Pantano", "Cuarzo", "Mora", "Medusa" };
    static readonly double[] VidaBicho = Serie(2, 1.74, NumTipos);
    static readonly double[] ValorBicho = Serie(10, 1.36, NumTipos);

    static double[] Serie(double desde, double crece, int n)
    {
        var v = new double[n];
        for (int i = 0; i < n; i++) v[i] = Math.Round(desde * Math.Pow(crece, i));
        return v;
    }

    // Cada ronda las gelatinas aguantan mas
    double DurezaRonda => (1 + 0.045 * (ronda - 1)) * Math.Pow(1.035, Math.Max(0, ronda - 16)) * (1 + 0.35 * (Jugadores - 1));

    // Cada ampliacion trae una especie nueva, que se mezcla con las de antes
    static int TiposCon(int sala) => Mathf.Min(NumTipos, 1 + sala);
    int MaxBichos => Mathf.Min(80, 16 + 4 * nivelSala + 2 * N("poblacion"));
    float tAparece;

    Vector3 Dentro(Vector3 p)
    {
        float x = Ancho / 2 - Franja - 0.7f;
        return new Vector3(Mathf.Clamp(p.x, -x, x), 0, Mathf.Clamp(p.z, ZGelatinas, Largo - 1));
    }

    Vector3 PuntoAzar()
    {
        float x = Ancho / 2 - Franja - 0.7f;
        for (int intento = 0; ; intento++)
        {
            var p = new Vector3(UnityEngine.Random.Range(-x, x), 0, UnityEngine.Random.Range(ZGelatinas, Largo - 1));
            bool libre = true;
            foreach (var t in trits) if (Plano(p, t.pos) < 3 || Plano(p, t.salida) < 2) libre = false;
            foreach (var h in huecos) if (Plano(p, h.pos) < 3) libre = false;
            if (HayPiso2 && p.z > ZEscalera - 0.5f && p.z < ZArriba + 0.5f) libre = false;
            if (libre || intento > 8) return p;
        }
    }

    // Pasitos cortos desde donde esta
    Vector3 Paseo(Vector3 desde)
    {
        var p = Dentro(desde + new Vector3(UnityEngine.Random.Range(-5f, 5f), 0, UnityEngine.Random.Range(-5f, 5f)));
        // Ni suben ni bajan la escalera solas
        if (HayPiso2) p.z = desde.z > ZArriba ? Mathf.Max(p.z, ZArriba + 0.5f) : Mathf.Min(p.z, ZEscalera - 0.5f);
        return p;
    }

    void Aparecer(float dt)
    {
        tAparece += dt;
        float cada = Reaparicion / (nivelSala * 0.5f + 1) / (EnHorda ? 1.6f : 1) / (bichos.Count < MaxBichos / 2 ? 3 : 1);
        if (bichos.Count >= MaxBichos || tAparece < cada || suelo.Count >= 90) return;
        tAparece = 0;
        var p = PuntoAzar();
        // En el segundo piso salen gigantes: aguantan 6 veces mas y valen 6 veces mas
        var nueva = CrearBicho(TipoAzar(), UnityEngine.Random.value < ProbOro, p, siguienteId++, HayPiso2 && p.z > ZArriba);
        nueva.busca = !EnHorda && UnityEngine.Random.value < 0.1f;
    }

    int TipoAzar()
    {
        int tipos = TiposCon(nivelSala), verdes = 0;
        foreach (var b in bichos) if (b.tipo == 0) verdes++;
        // La verde sale siempre
        if (verdes < 3) return 0;
        float total = 0;
        for (int i = 0; i < tipos; i++) total += Peso(i, tipos);
        float r = UnityEngine.Random.value * total;
        for (int i = 0; i < tipos; i++) { r -= Peso(i, tipos); if (r <= 0) return i; }
        return 0;
    }

    // La especie mas nueva sale mas seguido
    static float Peso(int i, int tipos) => i == tipos - 1 ? 2.5f : i == 0 ? 1.8f : i >= tipos - 4 ? 1.3f : 0.6f;

    // ---------- Iman de gelatinas ----------
    const float DuraIman = 5;
    class Iman { public Vector3 pos; public float fin, radio; public Transform t; }
    readonly List<Iman> imanes = new List<Iman>();
    float imanListo;
    float RadioIman => 6 + 0.7f * N("ceboradio");
    float RecargaIman => 90 - 5 * N("cebocarga");

    void UsarIman()
    {
        if (!Tiene("cebo") || fase != Jugando_ || enCiudad || enCasino || enPatio || Time.time < imanListo) return;
        imanListo = Time.time + RecargaIman;
        Sonar(sZap, 0.8f, 1.6f);
        if (esInvitado) red.Todos("Q " + Donde());
        else PonerIman(yo);
    }

    // Anfitrion: cae unos pasos delante de quien lo lanza
    void PonerIman(Jugador j)
    {
        if (fase != Jugando_ || N("cebo") == 0 || !Turno(ref j.tIman, RecargaIman)) return;
        var p = Dentro(j.pos + Quaternion.Euler(0, j.giro, 0) * Vector3.forward * 5);
        float radio = RadioIman;
        CrearIman(p, radio);
        Evento("q " + F(p.x) + " " + F(p.z) + " " + F(radio));
    }

    void CrearIman(Vector3 p, float radio)
    {
        p = EnSuelo(p);
        var t = Grupo("Iman", p);
        Cilindro(Acero, new Vector3(0, 0.6f, 0), 0.06f, 1.2f, t);
        Cilindro(Oscuro, new Vector3(0, 0.06f, 0), 0.35f, 0.12f, t);
        Bola(Brillante(Hex(0xff3fa4), 1.5f), new Vector3(0, 1.45f, 0), Vector3.one * 0.55f, t);
        for (int i = 0; i < 3; i++) Malla(Toro(1f, 0.035f), Brillante(Hex(0xff8ac6), 1.2f), new Vector3(0, 0.08f, 0), t, false);
        imanes.Add(new Iman { pos = p, radio = radio, fin = Time.time + DuraIman, t = t });
    }

    void AnimarImanes(float dt)
    {
        for (int i = imanes.Count - 1; i >= 0; i--)
        {
            var m = imanes[i];
            if (Time.time >= m.fin || fase != Jugando_) { Destroy(m.t.gameObject); imanes.RemoveAt(i); continue; }
            // Anillos que se cierran hacia el centro
            for (int k = 0; k < 3; k++)
            {
                float e = Mathf.Max(0.1f, m.radio * (1 - Mathf.Repeat(Time.time * 0.8f + k / 3f, 1)));
                m.t.GetChild(3 + k).localScale = new Vector3(e, 1, e);
            }
        }
    }

    // Devuelve true si algun iman esta tirando de la gelatina
    bool Atraer(Bicho b, float dt)
    {
        foreach (var m in imanes)
        {
            float d = Plano(b.t.position, m.pos);
            if (d > m.radio) continue;
            var sitio = m.pos + Quaternion.Euler(0, b.id * 137.5f, 0) * Vector3.forward * (0.8f + b.id % 5 * 0.45f);
            b.t.position = Vector3.MoveTowards(b.t.position, Dentro(sitio), dt * 3);
            b.meta = b.t.position;
            return true;
        }
        return false;
    }

    // ---------- Modelos ----------
    static readonly Color[] ColorBicho = {
        Hex(0x4ddb45), Hex(0xff5ea8), Hex(0x3db4ff), Hex(0xa64dff), Hex(0xff6a1f), Hex(0x2b2f8f),
        Hex(0x35e0b5), Hex(0xffa978), Hex(0xd90f35), Hex(0xe69b00), Hex(0xf1e9dc), Hex(0x0b6fb8),
        Hex(0x6f8b23), Hex(0xf7a8ff), Hex(0x5a1459), Hex(0x8ff4ff) };

    Transform ModeloBicho(int tipo, bool oro, Transform padre)
    {
        var cuerpo = Grupo("Cuerpo", Vector3.zero, padre);
        var color = oro ? Hex(0xffc425) : ColorBicho[tipo];
        var gel = oro ? Oro : Gel(color);
        var solido = Mat(color * 0.75f, Tex.Liso, 0.8f);
        var nucleo = Mat(color * 0.7f, Tex.Liso, 0.6f);
        // Donde va la cara segun la forma
        float ojoY = 0.56f, ojoZ = -0.47f;
        bool nucleoNormal = true, boca = true;

        switch (tipo)
        {
            case 6: // cubo con antena
                Caja(gel, new Vector3(0, 0.46f, 0), new Vector3(1.05f, 0.9f, 1f), cuerpo, 0.16f);
                ojoY = 0.55f; ojoZ = -0.5f;
                Cilindro(Oscuro, new Vector3(0, 1.05f, 0), 0.022f, 0.3f, cuerpo);
                Bola(Brillante(Hex(0xff4d6d), 1.3f), new Vector3(0, 1.22f, 0), Vector3.one * 0.14f, cuerpo);
                break;
            case 7: // dos bolas apiladas
                Bola(gel, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.85f, 1.1f), cuerpo);
                Bola(gel, new Vector3(0, 0.98f, 0), Vector3.one * 0.72f, cuerpo);
                ojoY = 1.04f; ojoZ = -0.33f;
                Bola(Mat(Hex(0x66bb3a)), new Vector3(0.14f, 1.38f, 0), new Vector3(0.3f, 0.07f, 0.18f), cuerpo).localRotation = Rot(0, 0, 25);
                break;
            case 8: // dos cerezas unidas
                foreach (float x in new[] { -1f, 1f })
                {
                    Bola(gel, new Vector3(x * 0.34f, 0.4f, 0), Vector3.one * 0.8f, cuerpo);
                    Cilindro(Mat(Hex(0x4e7d32)), new Vector3(x * 0.17f, 0.97f, 0), 0.025f, 0.55f, cuerpo).localRotation = Rot(0, 0, x * 38);
                }
                Bola(Mat(Hex(0x66bb3a)), new Vector3(0.14f, 1.22f, 0), new Vector3(0.34f, 0.06f, 0.18f), cuerpo);
                ojoY = 0.5f; ojoZ = -0.42f; nucleoNormal = false;
                break;
            case 9: // charco ancho con gotas de miel
                Malla(Torno("torta", 22, V(0, 0), V(0.82f, 0), V(0.86f, 0.14f), V(0.76f, 0.36f), V(0.45f, 0.55f), V(0, 0.62f)), gel, Vector3.zero, cuerpo);
                for (int i = 0; i < 5; i++) Bola(gel, new Vector3(Mathf.Sin(i * 1.26f + 0.6f) * 0.55f, 0.46f, Mathf.Cos(i * 1.26f + 0.6f) * 0.55f), new Vector3(0.24f, 0.34f, 0.24f), cuerpo);
                ojoY = 0.42f; ojoZ = -0.66f; nucleoNormal = false;
                break;
            case 10: // piramide
                Malla(Torno("piramide", 4, V(0, 0), V(0.85f, 0), V(0.1f, 1.2f), V(0, 1.22f)), gel, Vector3.zero, cuerpo).localRotation = Rot(0, 45, 0);
                ojoY = 0.45f; ojoZ = -0.47f;
                Bola(Mat(Hex(0x6d4c41)), new Vector3(0, 1.24f, 0), Vector3.one * 0.18f, cuerpo);
                break;
            case 11: // gusano
                Bola(gel, new Vector3(0, 0.42f, -0.12f), Vector3.one * 0.86f, cuerpo);
                Bola(gel, new Vector3(0, 0.32f, 0.45f), Vector3.one * 0.66f, cuerpo);
                Bola(gel, new Vector3(0, 0.24f, 0.88f), Vector3.one * 0.48f, cuerpo);
                Cono(solido, new Vector3(0, 0.8f, -0.05f), 0.11f, 0.35f, cuerpo).localRotation = Rot(30, 0, 0);
                ojoY = 0.52f; ojoZ = -0.5f; nucleoNormal = false;
                break;
            case 12: // rosquilla con cabeza
                Malla(Toro(0.55f, 0.24f), gel, new Vector3(0, 0.26f, 0), cuerpo);
                Bola(gel, new Vector3(0, 0.62f, 0), Vector3.one * 0.7f, cuerpo);
                ojoY = 0.7f; ojoZ = -0.32f; nucleoNormal = false;
                for (int i = 0; i < 4; i++) Bola(solido, new Vector3(Mathf.Sin(i * 1.7f) * 0.55f, 0.48f, Mathf.Cos(i * 1.7f) * 0.55f), Vector3.one * 0.14f, cuerpo);
                break;
            case 13: // cristal
                Malla(Torno("cristal", 6, V(0, 0), V(0.42f, 0), V(0.66f, 0.45f), V(0.45f, 1f), V(0, 1.4f)), gel, Vector3.zero, cuerpo);
                foreach (float x in new[] { -1f, 1f }) Malla(Torno("cristal", 6), gel, new Vector3(x * 0.6f, 0, 0.1f), cuerpo).localScale = new Vector3(0.4f, 0.55f, 0.4f);
                ojoY = 0.58f; ojoZ = -0.5f; boca = false;
                break;
            case 14: // racimo
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 2.4f, alto = 0.22f + i * 0.075f, r = 0.45f - i * 0.03f;
                    Bola(gel, new Vector3(Mathf.Sin(a) * r, alto, Mathf.Cos(a) * r), Vector3.one * 0.52f, cuerpo);
                }
                Bola(gel, new Vector3(0, 0.5f, -0.2f), Vector3.one * 0.72f, cuerpo);
                ojoY = 0.56f; ojoZ = -0.52f;
                break;
            case 15: // medusa
                Malla(Torno("campana", 20, V(0, 0.45f), V(0.6f, 0.4f), V(0.66f, 0.55f), V(0.55f, 0.95f), V(0.3f, 1.18f), V(0, 1.24f)), gel, Vector3.zero, cuerpo);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f;
                    Cilindro(gel, new Vector3(Mathf.Sin(a) * 0.36f, 0.24f, Mathf.Cos(a) * 0.36f), 0.055f, 0.48f, cuerpo);
                }
                ojoY = 0.78f; ojoZ = -0.52f;
                break;
            default:
                Malla(Torno("gota", 24, V(0, 0), V(0.5f, 0), V(0.62f, 0.08f), V(0.63f, 0.22f), V(0.57f, 0.45f), V(0.47f, 0.66f), V(0.32f, 0.83f), V(0.16f, 0.92f), V(0, 0.95f)), gel, Vector3.zero, cuerpo);
                break;
        }

        // Nucleo opaco y cara
        if (nucleoNormal) Bola(nucleo, new Vector3(0, 0.32f, 0.04f), new Vector3(0.6f, 0.45f, 0.6f), cuerpo);
        var pupilas = Grupo("Pupilas", Vector3.zero, cuerpo);
        pupilas.localPosition = Vector3.zero;
        foreach (float x in new[] { -0.2f, 0.2f })
        {
            Bola(Blanco, new Vector3(x, ojoY, ojoZ), new Vector3(0.27f, 0.31f, 0.18f), cuerpo);
            Bola(Negro, new Vector3(x * 0.92f, ojoY - 0.01f, ojoZ - 0.08f), new Vector3(0.14f, 0.18f, 0.07f), pupilas);
            Bola(Brillante(Color.white), new Vector3(x * 0.92f + 0.035f, ojoY + 0.04f, ojoZ - 0.12f), Vector3.one * 0.045f, cuerpo);
            Bola(solido, new Vector3(x * 0.75f, 0.06f, -0.45f), new Vector3(0.28f, 0.13f, 0.3f), cuerpo);
        }
        CrearCaras(cuerpo, ojoY, ojoZ, boca);

        Adornos(tipo, cuerpo);
        if (oro)
        {
            float alto = tipo == 6 || tipo == 7 || tipo == 10 || tipo == 13 || tipo == 15 ? 1.4f : 0.99f;
            Cilindro(Oro, new Vector3(0, alto, 0), 0.2f, 0.1f, cuerpo);
            for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Cono(Oro, new Vector3(Mathf.Cos(a) * 0.17f, alto + 0.03f, Mathf.Sin(a) * 0.17f), 0.05f, 0.18f, cuerpo); }
            Bola(Brillante(Hex(0xff2d55)), new Vector3(0, alto, -0.2f), Vector3.one * 0.07f, cuerpo);
        }
        return cuerpo;
    }

    // Adornos de las seis primeras
    void Adornos(int tipo, Transform cuerpo)
    {
        if (tipo == 0)
        {
            Cilindro(Mat(Hex(0x2e7d32)), new Vector3(0, 1.02f, 0), 0.025f, 0.18f, cuerpo);
            foreach (float x in new[] { -1f, 1f }) Bola(Mat(Hex(0x66bb3a), Tex.Liso, 0.4f), new Vector3(x * 0.11f, 1.12f, 0), new Vector3(0.22f, 0.05f, 0.13f), cuerpo).localRotation = Rot(0, 0, x * 25);
        }
        if (tipo == 1)
        {
            var lazo = Mat(Hex(0xffffff), Tex.Tela);
            foreach (float x in new[] { -1f, 1f }) Cono(lazo, new Vector3(x * 0.22f, 0.93f, 0), 0.11f, 0.22f, cuerpo).localRotation = Rot(0, 0, x * 90);
            Bola(Mat(Hex(0xd81b60)), new Vector3(0, 0.93f, 0), Vector3.one * 0.13f, cuerpo);
        }
        if (tipo == 2)
        {
            var hielo = Mat(Hex(0xdff6ff), Tex.Liso, 0.95f, 0.2f);
            for (int i = -2; i <= 2; i++) Cono(hielo, new Vector3(i * 0.17f, 0.86f - Mathf.Abs(i) * 0.1f, 0.05f), 0.08f, 0.35f - Mathf.Abs(i) * 0.06f, cuerpo).localRotation = Rot(0, 0, -i * 22);
        }
        if (tipo == 3)
        {
            var cuerno = Mat(Hex(0xfff0c8), Tex.Liso, 0.5f);
            foreach (float x in new[] { -1f, 1f }) Cono(cuerno, new Vector3(x * 0.3f, 0.77f, -0.05f), 0.12f, 0.4f, cuerpo).localRotation = Rot(0, 0, -x * 35);
            for (int i = 0; i < 7; i++) Bola(Mat(Hex(0x7b1fa2), Tex.Liso, 0.85f), new Vector3(Mathf.Sin(i * 2.4f) * 0.48f, 0.25f + i * 0.07f, 0.12f + Mathf.Abs(Mathf.Cos(i * 2.4f)) * 0.36f), Vector3.one * 0.17f, cuerpo);
        }
        if (tipo == 4)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                Cono(Brillante(i % 2 == 0 ? Hex(0xffc21a) : Hex(0xff3d00)), new Vector3(Mathf.Cos(a) * 0.22f, 0.82f, Mathf.Sin(a) * 0.22f), 0.11f, 0.3f + (i % 3) * 0.1f, cuerpo);
            }
            foreach (float x in new[] { -0.2f, 0.2f }) Caja(Negro, new Vector3(x, 0.77f, -0.5f), new Vector3(0.24f, 0.06f, 0.06f), cuerpo, 0.02f).localRotation = Rot(0, 0, x > 0 ? 18 : -18);
        }
        if (tipo == 5)
        {
            for (int i = 0; i < 16; i++) Bola(Brillante(i % 3 == 0 ? Hex(0xffe066) : Color.white), new Vector3(Mathf.Sin(i * 2.4f) * (0.5f - i * 0.018f), 0.15f + i * 0.048f, Mathf.Cos(i * 2.4f) * (0.5f - i * 0.018f)), Vector3.one * (0.035f + (i % 3) * 0.012f), cuerpo);
            Malla(Toro(0.78f, 0.035f), Brillante(Hex(0xb388ff)), new Vector3(0, 0.45f, 0), cuerpo).localRotation = Rot(14, 0, 12);
        }
    }
}
