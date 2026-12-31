using System;
using System.Collections.Generic;
using UnityEngine;

// La Isla Jalea: plaza, pueblo, feria, playa, bosque, escenario y castillo
public partial class Juego
{
    public const float Radio = 74;
    public static readonly string[] Horas = { "De día", "Atardecer", "De noche" };
    public static readonly string[] Lugares = { "Plaza", "Pueblo", "Feria", "Playa", "Bosque", "Escenario", "Castillo", "Cancha" };
    public static readonly Vector3[] Puntos = { new Vector3(0, 0, 9), new Vector3(-30, 0, 4), new Vector3(33, 0, 2), new Vector3(2, 0, -52), new Vector3(-32, 0, -30), new Vector3(0, 0, 27), new Vector3(34, 0, 30), new Vector3(-30, 0, 32) };

    Transform isla, ruedaT, carruselT;
    readonly List<Transform> nubes = new List<Transform>(), globos = new List<Transform>();
    readonly List<Vector4> solidos = new List<Vector4>(); // x, z, radio
    Light sol;
    Forma lote, brillos;
    System.Random azar;

    float Az(float a, float b) => a + (float)azar.NextDouble() * (b - a);
    static Color H(int h) => Forma.Hex(h);

    void Solido(float x, float z, float r) => solidos.Add(new Vector4(x, z, r));

    // cada zona se junta en pocas mallas para que corra fluido
    void Soltar(string n)
    {
        if (lote.v.Count > 0) lote.Objeto(n, isla, matToon);
        if (brillos.v.Count > 0) brillos.Objeto(n + " luz", isla, matLuz);
        lote = new Forma(); brillos = new Forma();
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    void CrearIsla()
    {
        azar = new System.Random(77);
        isla = new GameObject("Isla").transform;
        lote = new Forma(); brillos = new Forma();

        // terreno y mar
        var suelo = new Forma();
        suelo.Suelo(H(0x8fdc62), V(0, 0, 0), 0, 58, 90);
        suelo.Suelo(H(0xffe29a), V(0, -0.01f, 0), 57.5f, 78, 90);
        suelo.Torno(H(0xd9a95f), V(0, -3, 0), Perfil(81, 0, 79, 2.2f, 78, 2.98f), 90);
        suelo.Suelo(H(0x2fb2e8), V(0, -0.7f, 0), 78, 420, 90);
        for (int i = 0; i < 46; i++)
        {
            float a = Az(0, 6.28f), r = Az(9, 52);
            suelo.Suelo(H(i % 2 == 0 ? 0x7fd455 : 0xa2e872), V(Mathf.Cos(a) * r, 0.004f + i * 0.00012f, Mathf.Sin(a) * r), 0, Az(1.5f, 4.5f), 18);
        }
        suelo.Objeto("suelo", isla, matFino);
        for (int i = 0; i < 3; i++) lote.Aro(H(0xe8fbff), V(0, -0.66f, 0), 81 + i * 6, 0.12f, Quaternion.Euler(90, 0, 0), 120);

        // caminos
        var camino = new Forma();
        camino.Suelo(H(0xf6d7a8), V(0, 0.02f, 0), 0, 15, 60);
        camino.Suelo(H(0xe4b87f), V(0, 0.025f, 0), 13.6f, 15, 60);
        camino.Suelo(H(0xfbe6c4), V(0, 0.03f, 0), 5, 6.2f, 48);
        for (int i = 1; i < Puntos.Length; i++)
        {
            var d = Puntos[i]; int n = Mathf.CeilToInt(d.magnitude / 1.5f);
            for (int k = 8; k <= n; k++)
            {
                var p = d * (k / (float)n);
                camino.Suelo(H(0xf6d7a8), V(p.x + Az(-.2f, .2f), 0.015f + (k % 3) * 0.001f, p.z + Az(-.2f, .2f)), 0, Az(1.7f, 2.1f), 14);
                if (k % 2 == 0) camino.Suelo(H(0xe4b87f), V(p.x + Az(-1.2f, 1.2f), 0.035f, p.z + Az(-1.2f, 1.2f)), 0, Az(.2f, .4f), 8);
            }
        }
        camino.Objeto("caminos", isla, matFino);

        Fuente();
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4 + Mathf.PI / 8;
            Farol(Mathf.Cos(a) * 14.2f, Mathf.Sin(a) * 14.2f);
            if (i % 2 == 0) Banca(Mathf.Cos(a + .25f) * 12.4f, Mathf.Sin(a + .25f) * 12.4f, -(a + .25f) * Mathf.Rad2Deg - 90);
            else Macetero(Mathf.Cos(a + .25f) * 12.6f, Mathf.Sin(a + .25f) * 12.6f);
        }
        Soltar("plaza");

        // pueblo
        int[] pared = { 0xffb3a7, 0xa7d8ff, 0xfff0a0, 0xc9b3ff, 0xb6f0c2, 0xffd1ec, 0xffcf8f };
        int[] techo = { 0xd92d4e, 0x4f7cff, 0x8b4fd1, 0xff8a3d, 0x1f9e8f };
        var casas = new[] { V(-22, 0, 13), V(-33, 0, 15), V(-43, 0, 6), V(-43, 0, -7), V(-33, 0, -10), V(-22, 0, -11), V(-17, 0, 22), V(19, 0, -19), V(29, 0, -22) };
        for (int i = 0; i < casas.Length; i++)
        {
            var c = casas[i]; var mira = i < 7 ? V(-30, 0, 3) - c : -c;
            Casa(c.x, c.z, H(pared[i % 7]), H(techo[i % 5]), Mathf.Atan2(mira.x, mira.z) * Mathf.Rad2Deg, i % 3);
        }
        Puesto(-25, 1, H(0xff5d73), 0); Puesto(-31, -1, H(0x4f7cff), 1); Puesto(-37, 2, H(0x7ed957), 2);
        Auto(-24, 8, H(0xff5d73), 20); Auto(-39, -2, H(0xffc93c), 100); Auto(12, -20, H(0x4f7cff), -40);
        Cartel(-16, 3, H(0xffc93c));
        Soltar("pueblo");

        Feria(); Soltar("feria");
        Playa(); Soltar("playa");
        Bosque(); Soltar("bosque");
        Escenario(0, 35); Soltar("escenario");
        Castillo(37, 37); Soltar("castillo");
        Cancha(-32, 35); Soltar("cancha");

        // vegetacion suelta
        for (int i = 0; i < 230; i++)
        {
            float a = Az(0, 6.28f), r = Az(17, 56), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            if (Ocupado(x, z, 2.2f) || CercaCamino(x, z, 3.2f)) continue;
            int tipo = azar.Next(10);
            if (tipo < 2) Arbol(x, z, azar.Next(3), Az(.8f, 1.25f));
            else if (tipo < 4) Arbusto(x, z);
            else if (tipo < 8) Flores(x, z);
            else Roca(x, z, Az(.4f, 1.1f));
            if (i % 45 == 44) Soltar("plantas");
        }
        for (int i = 0; i < 260; i++)
        {
            float a = Az(0, 6.28f), r = Az(16, 56), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            if (Ocupado(x, z, .5f) || CercaCamino(x, z, 2.2f)) continue;
            for (int k = 0; k < 4; k++) lote.Cono(H(0x5fbf45), V(x + Az(-.3f, .3f), 0, z + Az(-.3f, .3f)), .07f, Az(.25f, .5f), 5);
        }
        Soltar("pasto");

        // islotes y montanas lejanas
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + 0.3f, r = Az(125, 165);
            var p = V(Mathf.Cos(a) * r, -1, Mathf.Sin(a) * r);
            lote.Esfera(H(0xffe29a), p, V(13, 2, 13), 20);
            lote.Cono(H(i % 2 == 0 ? 0x57b86a : 0x7a9fe0), p, Az(7, 11), Az(10, 22), 9);
        }
        Soltar("lejos");

        // nubes y globos aerostaticos
        for (int i = 0; i < 16; i++)
        {
            var f = new Forma();
            for (int k = 0; k < 6; k++) f.Esfera(Color.white, V(k * 2.1f - 5.2f, Az(-.4f, .8f) + (k > 0 && k < 5 ? .8f : 0), Az(-1, 1)), V(Az(2, 3), Az(1.3f, 2.2f), Az(1.6f, 2.4f)), 12);
            nubes.Add(f.Objeto("nube", isla, matFino, 0, V(Az(-120, 120), Az(30, 46), Az(-120, 120))).transform);
        }
        for (int i = 0; i < 4; i++)
        {
            var f = new Forma();
            var c = Colores[i * 2];
            f.Esfera(c, V(0, 4, 0), V(3, 3.6f, 3), 24);
            for (int k = 0; k < 4; k++) f.Aro(Color.white, V(0, 4, 0), 2.98f, .1f, Quaternion.Euler(0, k * 45, 0));
            f.Caja(H(0xa9683f), V(0, -.8f, 0), V(1.3f, 1, 1.3f), .15f);
            foreach (var s in new[] { -1f, 1f }) { f.Tubo(H(0x5a3b2a), new[] { V(s * .6f, -.3f, .6f), V(s * 1.6f, 1.6f, 1.2f) }, .04f); f.Tubo(H(0x5a3b2a), new[] { V(s * .6f, -.3f, -.6f), V(s * 1.6f, 1.6f, -1.2f) }, .04f); }
            globos.Add(f.Objeto("globo", isla, matToon, 0, V(Mathf.Cos(i * 1.7f) * 55, 18 + i * 3, Mathf.Sin(i * 1.7f) * 55)).transform);
        }

        sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional; sol.shadows = LightShadows.Soft; sol.shadowStrength = 0.75f;
    }

    bool Ocupado(float x, float z, float margen)
    {
        foreach (var s in solidos) if (new Vector2(x - s.x, z - s.y).magnitude < s.z + margen) return true;
        return false;
    }

    static bool CercaCamino(float x, float z, float d)
    {
        var p = new Vector2(x, z);
        if (p.magnitude < 16) return true;
        for (int i = 1; i < Puntos.Length; i++)
        {
            var b = new Vector2(Puntos[i].x, Puntos[i].z);
            float k = Mathf.Clamp01(Vector2.Dot(p, b) / b.sqrMagnitude);
            if ((p - b * k).magnitude < d || (p - b).magnitude < d + 4) return true;
        }
        return false;
    }

    void Fuente()
    {
        var piedra = H(0xd5d9ee); var agua = H(0x58d6f7);
        lote.Torno(piedra, V(0, 0, 0), Perfil(3.8f, 0, 4.1f, .2f, 3.9f, .4f, 3.95f, .9f, 4.2f, 1.05f, 3.9f, 1.15f, 3.5f, 1.05f, 3.4f, .6f), 40);
        brillos.Suelo(agua * 0.85f, V(0, .88f, 0), 0, 3.5f, 40);
        lote.Cilindro(piedra, V(0, .6f, 0), .7f, .45f, 2.2f);
        lote.Torno(piedra, V(0, 2.6f, 0), Perfil(.4f, 0, 1.8f, .45f, 2, .7f, 1.8f, .72f, 1.6f, .55f, 0, .5f), 32);
        lote.Cilindro(piedra, V(0, 3.1f, 0), .3f, .22f, 1.2f);
        lote.Esfera(H(0xffc93c), V(0, 4.7f, 0), Vector3.one * .48f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 0.628f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            brillos.Tubo(agua * 0.9f, new[] { d * .3f + V(0, 4.3f, 0), d * 1.2f + V(0, 4.55f, 0), d * 1.9f + V(0, 3.3f, 0) }, .06f, 6);
            brillos.Tubo(agua * 0.9f, new[] { d * 1.95f + V(0, 3.25f, 0), d * 2.5f + V(0, 2.4f, 0), d * 2.8f + V(0, .9f, 0) }, .07f, 6);
        }
        Solido(0, 0, 4.4f);
    }

    void Farol(float x, float z)
    {
        var f = H(0x3d3357);
        lote.Cilindro(f, V(x, 0, z), .35f, .22f, .4f);
        lote.Cilindro(f, V(x, .3f, z), .12f, .09f, 3.6f, 10);
        lote.Cono(f, V(x, 4.45f, z), .55f, .4f, 8);
        brillos.Esfera(H(0xfff0a8), V(x, 4.15f, z), V(.33f, .38f, .33f), 12);
        lote.Aro(f, V(x, 3.8f, z), .22f, .05f, Quaternion.Euler(90, 0, 0), 14);
        Solido(x, z, .35f);
    }

    void Banca(float x, float z, float giro)
    {
        var q = Quaternion.Euler(0, giro, 0); var p = V(x, 0, z);
        for (int i = 0; i < 3; i++)
        {
            lote.Caja(H(0xc07a46), p + q * V(0, .7f, -.3f + i * .3f), V(2.8f, .14f, .25f), .06f, q);
            lote.Caja(H(0xc07a46), p + q * V(0, 1 + i * .3f, -.55f), V(2.8f, .24f, .12f), .06f, q);
        }
        foreach (var s in new[] { -1.2f, 1.2f }) lote.Caja(H(0x3d3357), p + q * V(s, .4f, -.1f), V(.18f, .8f, .9f), .07f, q);
        Solido(x, z, 1.2f);
    }

    void Macetero(float x, float z)
    {
        lote.Torno(H(0xd9774a), V(x, 0, z), Perfil(0, 0, .6f, 0, .9f, .8f, 1, .9f, 1, 1.05f, .8f, 1.05f), 18);
        Ramo(x, 1.05f, z, .8f);
        Solido(x, z, 1);
    }

    void Ramo(float x, float y, float z, float r)
    {
        lote.Esfera(H(0x4fb84a), V(x, y, z), V(r, r * .5f, r), 12);
        for (int i = 0; i < 8; i++)
        {
            var p = V(x + Mathf.Cos(i * .8f) * r * .65f, y + r * .35f + (i % 3) * .06f, z + Mathf.Sin(i * .8f) * r * .65f);
            lote.Esfera(Colores[(i * 3 + Mathf.Abs((int)x)) % 8], p, Vector3.one * .16f, 8);
            lote.Esfera(H(0xfff6a0), p + V(0, .14f, 0), Vector3.one * .06f, 6);
        }
    }

    void Casa(float x, float z, Color pared, Color techo, float giro, int estilo)
    {
        var q = Quaternion.Euler(0, giro, 0); var o = V(x, 0, z);
        Vector3 P(float a, float b, float c) => o + q * V(a, b, c);
        float alto = estilo == 1 ? 6 : 4;
        var blanco = H(0xfff8ea); var madera = H(0x8a5232);
        lote.Caja(H(0xb9b2c9), P(0, .3f, 0), V(6.5f, .6f, 5.5f), .12f, q);
        lote.Caja(pared, P(0, .5f + alto / 2, 0), V(6, alto, 5), .25f, q);
        foreach (var sx in new[] { -2.95f, 2.95f }) foreach (var sz in new[] { -2.45f, 2.45f }) lote.Caja(blanco, P(sx, .5f + alto / 2, sz), V(.3f, alto, .3f), .1f, q);
        // techo a dos aguas con tejas
        float y0 = .5f + alto;
        for (int i = 0; i < 6; i++)
        {
            float k = i / 6f, ancho = Mathf.Lerp(3.45f, .25f, k);
            var t = i % 2 == 0 ? techo : Color.Lerp(techo, Color.black, .1f);
            lote.Caja(t, P(0, y0 + .2f + i * .42f, 0), V(ancho * 2 + .2f, .5f, 5.8f - i * .06f), .2f, q);
        }
        lote.Caja(blanco, P(0, y0 + .03f, 0), V(6.9f, .18f, 5.9f), .08f, q);
        lote.Caja(H(0xb0645a), P(1.9f, y0 + 2.1f, -1), V(.8f, 2, .8f), .08f, q);
        lote.Caja(H(0x5a3b3b), P(1.9f, y0 + 3.15f, -1), V(1, .2f, 1), .05f, q);
        // puerta con escalon y toldo
        lote.Caja(blanco, P(0, 1.75f, 2.52f), V(1.6f, 2.55f, .14f), .06f, q);
        lote.Caja(madera, P(0, 1.68f, 2.6f), V(1.3f, 2.35f, .12f), .05f, q);
        lote.Esfera(H(0xffc93c), P(.42f, 1.65f, 2.72f), Vector3.one * .1f, 8);
        lote.Caja(H(0xd5d9ee), P(0, .2f, 3.2f), V(2.2f, .4f, .9f), .1f, q);
        for (int i = 0; i < 5; i++) lote.Caja(i % 2 == 0 ? techo : blanco, P(-.8f + i * .4f, 3.2f, 2.95f), V(.4f, .12f, 1), .05f, q * Quaternion.Euler(22, 0, 0));
        for (int piso = 0; piso < (estilo == 1 ? 2 : 1); piso++)
            foreach (var s in new[] { -1.95f, 1.95f })
            {
                float wy = 2.35f + piso * 2.3f;
                lote.Caja(blanco, P(s, wy, 2.52f), V(1.35f, 1.35f, .14f), .06f, q);
                brillos.Caja(H(0x9fe6ff) * .8f, P(s, wy, 2.6f), V(1.08f, 1.08f, .06f), .02f, q);
                lote.Caja(blanco, P(s, wy, 2.65f), V(.09f, 1.1f, .05f), .02f, q);
                lote.Caja(blanco, P(s, wy, 2.65f), V(1.1f, .09f, .05f), .02f, q);
                foreach (var l in new[] { -.86f, .86f }) lote.Caja(techo, P(s + l, wy, 2.56f), V(.3f, 1.3f, .12f), .05f, q);
                lote.Caja(madera, P(s, wy - .85f, 2.75f), V(1.5f, .3f, .4f), .08f, q);
                for (int i = 0; i < 4; i++) { var p = P(s - .54f + i * .36f, wy - .62f, 2.8f); lote.Esfera(H(0x4fb84a), p, V(.2f, .14f, .16f), 8); lote.Esfera(Colores[(i * 2 + piso) % 8], p + V(0, .14f, 0), Vector3.one * .12f, 8); }
            }
        foreach (var s in new[] { -3.03f, 3.03f })
        {
            lote.Caja(blanco, P(s, 2.4f, 0), V(.12f, 1.3f, 1.5f), .05f, q);
            brillos.Caja(H(0x9fe6ff) * .8f, P(s * 1.015f, 2.4f, 0), V(.08f, 1.05f, 1.25f), .02f, q);
        }
        for (int i = 0; i < 9; i++)
        {
            float fx = -4 + i;
            if (Mathf.Abs(fx) < 1.5f) continue;
            lote.Caja(blanco, P(fx, .55f, 4.4f), V(.18f, 1.1f, .14f), .06f, q);
        }
        foreach (var s in new[] { -2.75f, 2.75f }) lote.Caja(blanco, P(s, .75f, 4.4f), V(2.7f, .14f, .08f), .03f, q);
        Solido(x, z, 3.5f);
    }

    void Puesto(float x, float z, Color c, int cosa)
    {
        lote.Caja(H(0xc07a46), V(x, .7f, z), V(3.2f, 1.4f, 1.4f), .12f);
        lote.Caja(H(0xfff8ea), V(x, 1.5f, z), V(3.5f, .2f, 1.7f), .08f);
        foreach (var s in new[] { -1.55f, 1.55f }) lote.Cilindro(H(0x8a5232), V(x + s, 1.5f, z - .5f), .09f, .09f, 2.2f, 8);
        for (int i = 0; i < 7; i++) lote.Caja(i % 2 == 0 ? c : Color.white, V(x - 1.5f + i * .5f, 3.75f, z), V(.52f, .16f, 2), .07f, Quaternion.Euler(14, 0, 0));
        for (int i = 0; i < 14; i++)
        {
            var p = V(x - 1.3f + (i % 7) * .43f, 1.78f, z - .3f + (i / 7) * .5f);
            if (cosa == 0) lote.Esfera(H(0xff4a4a), p, Vector3.one * .18f, 8);
            else if (cosa == 1) { lote.Cono(H(0xd9a066), p + V(0, .3f, 0), .14f, .35f, 8, Quaternion.Euler(180, 0, 0)); lote.Esfera(Colores[i % 8], p + V(0, .34f, 0), Vector3.one * .16f, 8); }
            else lote.Esfera(H(i % 2 == 0 ? 0xffa531 : 0xffe04a), p, Vector3.one * .19f, 8);
        }
        Solido(x, z, 1.8f);
    }

    void Auto(float x, float z, Color c, float giro)
    {
        var q = Quaternion.Euler(0, giro, 0); var o = V(x, 0, z);
        Vector3 P(float a, float b, float d) => o + q * V(a, b, d);
        lote.Caja(c, P(0, .95f, 0), V(4, 1, 2.2f), .45f, q);
        lote.Caja(c, P(-.3f, 1.8f, 0), V(2.2f, 1.1f, 2), .5f, q);
        foreach (var s in new[] { -1f, 1f }) lote.Caja(H(0xbfefff), P(-.3f, 1.85f, s * .99f), V(1.6f, .6f, .08f), .03f, q);
        lote.Caja(H(0xbfefff), P(.82f, 1.85f, 0), V(.08f, .65f, 1.6f), .03f, q);
        foreach (var a in new[] { -1.3f, 1.3f }) foreach (var b in new[] { -1.1f, 1.1f })
        {
            lote.Aro(H(0x2a1433), P(a, .55f, b), .36f, .2f, q, 20);
            lote.Esfera(H(0xd5d9ee), P(a, .55f, b), V(.25f, .25f, .12f), 10);
        }
        foreach (var s in new[] { -.65f, .65f }) brillos.Esfera(H(0xfff6a0), P(2, 1, s), V(.1f, .2f, .2f), 10);
        lote.Caja(H(0xd5d9ee), P(2.05f, .65f, 0), V(.2f, .25f, 2), .1f, q);
        Solido(x, z, 2.3f);
    }

    void Cartel(float x, float z, Color c)
    {
        lote.Cilindro(H(0x8a5232), V(x, 0, z), .12f, .1f, 2.6f, 8);
        for (int i = 0; i < 3; i++) lote.Caja(i == 1 ? H(0xfff8ea) : c, V(x + (i - 1) * .25f, 2.55f - i * .45f, z), V(1.8f, .36f, .14f), .1f, Quaternion.Euler(0, i * 70 - 60, 0));
        Solido(x, z, .5f);
    }

    void Feria()
    {
        // rueda de la fortuna que gira
        var centro = V(46, 11, -3);
        foreach (var s in new[] { -1.4f, 1.4f })
        {
            lote.Tubo(H(0x4f7cff), new[] { centro + V(s, 0, 0), V(46 + s, 0, -8) }, .28f);
            lote.Tubo(H(0x4f7cff), new[] { centro + V(s, 0, 0), V(46 + s, 0, 2) }, .28f);
        }
        var r = new Forma();
        var lado = Quaternion.Euler(0, 90, 0);
        r.Aro(H(0xff5d73), Vector3.zero, 9, .25f, lado, 60); r.Aro(H(0xffc93c), Vector3.zero, 5, .14f, lado, 40);
        r.Esfera(H(0xffc93c), Vector3.zero, Vector3.one * .9f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6; var p = V(0, Mathf.Sin(a) * 9, Mathf.Cos(a) * 9);
            r.Tubo(Color.white, new[] { Vector3.zero, p }, .08f, 6);
            r.Caja(Colores[i % 8], p + V(0, -.8f, 0), V(1.7f, 1.2f, 1.5f), .4f);
            r.Cono(Color.white, p + V(0, -.25f, 0), 1.1f, .5f, 10);
        }
        ruedaT = r.Objeto("rueda", isla, matToon, 0, centro).transform;
        Solido(46, -3, 4);

        // carrusel
        var o = V(34, 0, 12);
        lote.Cilindro(H(0xfff8ea), o, 5, 5, .6f, 36);
        lote.Aro(H(0xffc93c), o + V(0, .6f, 0), 5, .14f, Quaternion.Euler(90, 0, 0), 48);
        var c = new Forma();
        c.Cilindro(H(0xff5d73), V(0, .6f, 0), .6f, .6f, 5, 20);
        for (int i = 0; i < 16; i++) c.Cono(i % 2 == 0 ? H(0xd92d4e) : H(0xfff8ea), V(0, 5.3f, 0), 5.6f - i * .001f, 2.2f, 3, Quaternion.Euler(0, i * 22.5f, 0));
        c.Aro(H(0xffc93c), V(0, 5.35f, 0), 5.3f, .2f, Quaternion.Euler(90, 0, 0), 48);
        c.Esfera(H(0xffc93c), V(0, 7.7f, 0), Vector3.one * .45f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4; var p = V(Mathf.Cos(a) * 3.7f, 2 + (i % 2) * .6f, Mathf.Sin(a) * 3.7f);
            var q = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            c.Cilindro(H(0xffc93c), V(p.x, .6f, p.z), .08f, .08f, 4.8f, 8);
            c.Caja(Colores[i], p, V(.6f, .8f, 1.5f), .28f, q);
            c.Caja(Colores[i], p + q * V(0, .65f, .75f), V(.4f, .9f, .45f), .18f, q * Quaternion.Euler(20, 0, 0));
            c.Esfera(Colores[i], p + q * V(0, 1.1f, 1), V(.28f, .28f, .42f), 10);
        }
        carruselT = c.Objeto("carrusel", isla, matToon, 0, o).transform;
        Solido(34, 12, 5.3f);

        Puesto(25, -9, H(0xff7ac8), 1); Puesto(31, -10, H(0xffc93c), 2); Cartel(21, 5, H(0xff5d73));
        // arco de entrada con guirnaldas y globos
        foreach (var s in new[] { -4f, 4f }) { lote.Cilindro(H(0x8b4fd1), V(19, 0, s + 1), .5f, .4f, 6, 14); lote.Esfera(H(0xffc93c), V(19, 6.4f, s + 1), Vector3.one * .65f); Solido(19, s + 1, .6f); }
        var arco = new List<Vector3>();
        for (int i = 0; i <= 14; i++) arco.Add(V(19, 6 + Mathf.Sin(i / 14f * Mathf.PI) * 2, -3 + i * 8f / 14));
        lote.Tubo(H(0xff5d73), arco.ToArray(), .22f);
        for (int i = 1; i < 14; i++) brillos.Esfera(Colores[i % 8], arco[i] + V(0, -.35f, 0), Vector3.one * .2f, 8);
        for (int i = 0; i < 7; i++)
        {
            var b = V(26 + i % 3 * .7f, 0, 6 + i * .2f);
            var p = V(b.x + Az(-.8f, .8f), Az(3.2f, 4.6f), b.z + Az(-.8f, .8f));
            lote.Tubo(H(0x8a7f9a), new[] { b, p }, .015f, 4); lote.Esfera(Colores[i % 8], p + V(0, .4f, 0), V(.42f, .55f, .42f), 12);
        }
    }

    void Playa()
    {
        for (int i = 0; i < 16; i++)
        {
            float a = -Mathf.PI / 2 + Az(-1.1f, 1.1f), r = Az(58, 71), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            if (Ocupado(x, z, 2.5f)) continue;
            var c = Colores[i % 8];
            lote.Cilindro(Color.white, V(x, 0, z), .09f, .09f, 3, 8);
            for (int k = 0; k < 10; k++) lote.Cono(k % 2 == 0 ? c : Color.white, V(x, 2.55f, z), 2.1f - k * .001f, .9f, 3, Quaternion.Euler(0, k * 36, 0));
            lote.Caja(Colores[(i + 3) % 8], V(x + 1.6f, .1f, z), V(1.3f, .12f, 2.6f), .05f);
            lote.Caja(Color.white, V(x + 1.6f, .24f, z - .9f), V(.9f, .2f, .5f), .09f);
            Solido(x, z, .4f);
        }
        for (int i = 0; i < 12; i++)
        {
            float a = Az(0, 6.28f), r = Az(60, 72);
            Palmera(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
        // faro
        float fx = 27, fz = -60;
        for (int i = 0; i < 6; i++) lote.Cilindro(i % 2 == 0 ? H(0xd92d4e) : H(0xfff8ea), V(fx, i * 2, fz), 2.6f - i * .22f, 2.38f - i * .22f, 2, 24);
        lote.Cilindro(H(0x3d3357), V(fx, 12, fz), 1.9f, 1.9f, .35f); brillos.Cilindro(H(0xfff0a8), V(fx, 12.3f, fz), 1, 1, 1.4f); lote.Cono(H(0xd92d4e), V(fx, 13.7f, fz), 1.7f, 1.6f);
        Solido(fx, fz, 2.8f);
        // muelle y barco
        for (int i = 0; i < 20; i++) lote.Caja(H(i % 2 == 0 ? 0xc07a46 : 0xa9683f), V(-8, .25f, -72 - i), V(4, .25f, .92f), .08f);
        for (int i = 0; i < 6; i++) foreach (var s in new[] { -10f, -6f }) lote.Cilindro(H(0x6a4028), V(s, -2, -73 - i * 3.6f), .25f, .25f, 3.2f, 10);
        lote.Torno(H(0xa9683f), V(-18, -1.6f, -92), Perfil(0, 0, 3, .5f, 4.2f, 2.2f, 4.4f, 3, 3.8f, 3.1f), 24, null, V(1.7f, 1, 1));
        lote.Cilindro(H(0x6a4028), V(-18, 1.2f, -92), .25f, .2f, 9, 10);
        lote.Caja(Color.white, V(-18, 6.5f, -92), V(.2f, 4.5f, 6), .09f);
        lote.Caja(H(0xd92d4e), V(-18, 6.5f, -92), V(.24f, 1.2f, 6.05f), .09f);
        lote.Caja(H(0x2a1433), V(-18, 9.9f, -90.9f), V(.1f, 1, 2), .04f);
        // castillo de arena, pelotas y salvavidas
        foreach (var p in new[] { V(12, 0, -57), V(14.4f, 0, -57), V(12, 0, -59.4f), V(14.4f, 0, -59.4f) }) { lote.Cilindro(H(0xf2c56b), p, .6f, .5f, 1.4f, 12); lote.Cono(H(0xf2c56b), p + V(0, 1.4f, 0), .65f, .7f, 12); }
        lote.Caja(H(0xf2c56b), V(13.2f, .45f, -58.2f), V(2.4f, .9f, 2.4f), .1f);
        for (int i = 0; i < 5; i++) { var p = V(-20 + i * 5, .7f, -56 - (i % 2) * 5); lote.Esfera(Colores[i], p, Vector3.one * .7f); lote.Aro(Color.white, p, .7f, .05f, Quaternion.Euler(0, i * 40, 30), 24); }
        lote.Aro(H(0xff5d73), V(20, .35f, -55), 1, .35f, Quaternion.Euler(90, 0, 0));
    }

    void Palmera(float x, float z)
    {
        if (Ocupado(x, z, 1.5f)) return;
        var cima = V(x, 0, z);
        float dx = Az(-.25f, .25f), dz = Az(-.25f, .25f);
        for (int i = 0; i < 8; i++)
        {
            lote.Cilindro(H(i % 2 == 0 ? 0xb8773f : 0xa9683f), cima, .42f - i * .02f, .34f - i * .02f, .85f, 10);
            cima += V(dx * i * .35f, .8f, dz * i * .35f);
        }
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.898f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (int k = 0; k < 5; k++)
            {
                var p = cima + d * (k * .8f + .5f) + V(0, .5f - k * k * .12f, 0);
                lote.Esfera(H(k % 2 == 0 ? 0x2fa866 : 0x43c478), p, V(Mathf.Abs(d.x) * .45f + .4f - k * .05f, .12f, Mathf.Abs(d.z) * .45f + .4f - k * .05f), 8);
            }
        }
        for (int i = 0; i < 3; i++) lote.Esfera(H(0x7a4a2e), cima + V(Mathf.Cos(i * 2.1f) * .4f, -.2f, Mathf.Sin(i * 2.1f) * .4f), Vector3.one * .34f, 10);
        Solido(x, z, .5f);
    }

    void Arbol(float x, float z, int tipo, float e)
    {
        var tronco = H(0x8b5a3c);
        lote.Cilindro(tronco, V(x, 0, z), .45f * e, .25f * e, 2.2f * e, 10);
        lote.Tubo(tronco, new[] { V(x, 1.4f * e, z), V(x + .7f * e, 2.3f * e, z) }, .14f * e);
        if (tipo == 0)
        {
            for (int i = 0; i < 3; i++) lote.Torno(H(i % 2 == 0 ? 0x2fa866 : 0x3cbb72), V(x, (1.5f + i * 1.15f) * e, z), Perfil(0, 0, (2.1f - i * .45f) * e, .05f, (1.7f - i * .4f) * e, .35f * e, .1f, 2 * e, 0, 2.05f * e), 12);
        }
        else
        {
            var c = tipo == 1 ? H(0x5fd35f) : H(0xff9ecb);
            var c2 = Color.Lerp(c, Color.white, .18f);
            lote.Esfera(c, V(x, 3.5f * e, z), Vector3.one * 1.7f * e, 14);
            for (int i = 0; i < 6; i++) lote.Esfera(i % 2 == 0 ? c2 : c, V(x + Mathf.Cos(i) * 1.3f * e, (3.1f + (i % 3) * .5f) * e, z + Mathf.Sin(i) * 1.3f * e), Vector3.one * 1.05f * e, 10);
            if (tipo == 1) for (int i = 0; i < 7; i++) lote.Esfera(H(0xff4a4a), V(x + Mathf.Cos(i * .9f) * 2.1f * e, (2.9f + (i % 3) * .55f) * e, z + Mathf.Sin(i * .9f) * 2.1f * e), Vector3.one * .2f * e, 8);
        }
        Solido(x, z, .55f * e);
    }

    void Arbusto(float x, float z)
    {
        for (int i = 0; i < 4; i++) lote.Esfera(H(i % 2 == 0 ? 0x43b552 : 0x5fcc5a), V(x + Mathf.Cos(i * 1.6f) * .6f, .45f, z + Mathf.Sin(i * 1.6f) * .6f), Vector3.one * Az(.55f, .8f), 10);
    }

    void Flores(float x, float z)
    {
        var c = Colores[azar.Next(8)];
        for (int i = 0; i < 5; i++)
        {
            var p = V(x + Az(-1, 1), Az(.3f, .6f), z + Az(-1, 1));
            lote.Cilindro(H(0x3f9b3f), V(p.x, 0, p.z), .035f, .03f, p.y, 5);
            for (int k = 0; k < 5; k++) lote.Esfera(c, p + V(Mathf.Cos(k * 1.256f) * .13f, 0, Mathf.Sin(k * 1.256f) * .13f), V(.11f, .05f, .11f), 6);
            lote.Esfera(H(0xfff6a0), p + V(0, .04f, 0), Vector3.one * .07f, 6);
        }
    }

    void Roca(float x, float z, float r)
    {
        lote.Esfera(H(0xaeb2c8), V(x, r * .35f, z), V(r * 1.2f, r * .8f, r), 8);
        lote.Esfera(H(0xc4c8da), V(x + r * .7f, r * .2f, z + r * .4f), Vector3.one * r * .5f, 7);
        if (r > .7f) Solido(x, z, r);
    }

    void Bosque()
    {
        for (int i = 0; i < 70; i++)
        {
            float x = -34 + Az(-18, 16), z = -32 + Az(-18, 16);
            if (new Vector2(x, z).magnitude > 56 || Ocupado(x, z, 2) || CercaCamino(x, z, 3)) continue;
            Arbol(x, z, i % 4 == 0 ? 2 : 0, Az(.9f, 1.5f));
            if (i % 25 == 24) Soltar("bosque");
        }
        // hongos gigantes y campamento
        foreach (var p in new[] { V(-25, 0, -26), V(-28, 0, -38), V(-39, 0, -24), V(-22, 0, -35), V(-37, 0, -37) })
        {
            float e = Az(.7f, 1.5f); var c = azar.Next(2) == 0 ? H(0xd92d4e) : H(0x8b4fd1);
            lote.Cilindro(H(0xfff3d6), p, .5f * e, .35f * e, 2 * e, 14);
            lote.Torno(c, p + V(0, 1.7f * e, 0), Perfil(0, 0, 1.8f * e, .1f, 1.6f * e, .7f * e, .9f * e, 1.25f * e, 0, 1.4f * e), 24);
            for (int i = 0; i < 7; i++) lote.Esfera(Color.white, p + V(Mathf.Cos(i * .9f) * 1.15f * e, (1.7f + 1.05f) * e, Mathf.Sin(i * .9f) * 1.15f * e), V(.26f, .14f, .26f) * e, 8);
            Solido(p.x, p.z, .6f * e);
        }
        var f = Puntos[4];
        for (int i = 0; i < 9; i++) lote.Esfera(H(0xaeb2c8), f + V(Mathf.Cos(i * .7f) * 1.1f, .15f, Mathf.Sin(i * .7f) * 1.1f), V(.35f, .25f, .35f), 8);
        for (int i = 0; i < 4; i++) lote.Tubo(H(0x6a4028), new[] { f + V(Mathf.Cos(i * 1.57f) * .8f, .15f, Mathf.Sin(i * 1.57f) * .8f), f + V(0, .7f, 0) }, .13f);
        brillos.Cono(H(0xff8a2a), f + V(0, .3f, 0), .45f, 1.4f, 9); brillos.Cono(H(0xffe04a), f + V(.1f, .3f, .1f), .28f, 1, 8);
        lote.Cono(H(0x4f7cff), f + V(4.5f, 0, 1), 2.3f, 2.8f, 4); lote.Cono(H(0x2a1433), f + V(3.2f, 0, 1), .7f, 1.5f, 3); Solido(f.x + 4.5f, f.z + 1, 2.2f);
    }

    void Escenario(float x, float z)
    {
        lote.Caja(H(0xa9683f), V(x, .45f, z), V(15, .9f, 8), .2f);
        for (int i = 0; i < 15; i++) lote.Caja(H(i % 2 == 0 ? 0xc48150 : 0xb57646), V(x - 7 + i, .93f, z), V(.95f, .08f, 7.6f), .02f);
        lote.Caja(H(0x7a1030), V(x, 4.6f, z + 3.6f), V(15, 7.4f, .4f), .15f);
        for (int i = 0; i < 22; i++)
        {
            float px = x - 7.2f + i * .685f; bool borde = i < 5 || i > 16;
            lote.Cilindro(H(i % 2 == 0 ? 0xc4224a : 0xa81c3e), V(px, .95f, z + (borde ? 2.6f : 3.25f)), .4f, .34f, 6.9f, 12);
        }
        for (int i = 0; i < 11; i++) lote.Esfera(H(0xc4224a), V(x - 7 + i * 1.4f, 7.7f, z + 2.5f), V(.85f, .8f, .5f), 12);
        foreach (var s in new[] { -7.6f, 7.6f }) { lote.Cilindro(H(0xffc93c), V(x + s, 0, z + 2.3f), .45f, .4f, 8.5f, 16); lote.Esfera(H(0xffc93c), V(x + s, 8.8f, z + 2.3f), Vector3.one * .6f); }
        lote.Caja(H(0xffc93c), V(x, 8.3f, z + 2.3f), V(16.2f, 1, 1), .4f);
        for (int i = 0; i < 17; i++) brillos.Esfera(H(0xfff6c0), V(x - 7.5f + i * .94f, 8.3f, z + 1.75f), Vector3.one * .2f, 8);
        lote.Cilindro(H(0x3d3357), V(x, .95f, z - 1.5f), .4f, .3f, .15f); lote.Cilindro(H(0x3d3357), V(x, 1, z - 1.5f), .05f, .05f, 1.6f, 8); lote.Esfera(H(0x2a1433), V(x, 2.75f, z - 1.5f), V(.2f, .28f, .2f), 12);
        foreach (var s in new[] { -6f, 6f }) { lote.Caja(H(0x2a1433), V(x + s, 2, z - 1), V(1.6f, 2.1f, 1.2f), .15f); lote.Aro(H(0x8a7f9a), V(x + s, 1.6f, z - 1.65f), .45f, .09f, Quaternion.identity, 20); lote.Aro(H(0x8a7f9a), V(x + s, 2.6f, z - 1.65f), .24f, .07f, Quaternion.identity, 14); Solido(x + s, z - 1, 1); }
        // sillas del publico
        for (int fila = 0; fila < 3; fila++)
            for (int i = 0; i < 8; i++)
            {
                float px = x - 8.4f + i * 2.4f, pz = z - 9.5f - fila * 2.2f;
                if (Mathf.Abs(px - x) < 2) continue;
                lote.Caja(Colores[fila * 3], V(px, .6f, pz), V(1, .16f, .9f), .07f); lote.Caja(Colores[fila * 3], V(px, 1.1f, pz - .42f), V(1, .9f, .14f), .07f);
                lote.Cilindro(H(0x3d3357), V(px, 0, pz), .12f, .08f, .55f, 8);
            }
        for (int i = -7; i <= 7; i += 2) Solido(x + i, z + 1, 1.6f);
    }

    void Castillo(float x, float z)
    {
        var muro = H(0xffd9ec); var techo = H(0x8b4fd1);
        lote.Caja(muro, V(x, 3, z), V(10, 6, 7), .3f);
        for (int i = 0; i < 9; i++) { lote.Caja(muro, V(x - 4.4f + i * 1.1f, 6.3f, z - 3.2f), V(.6f, .7f, .6f), .1f); lote.Caja(muro, V(x - 4.4f + i * 1.1f, 6.3f, z + 3.2f), V(.6f, .7f, .6f), .1f); }
        foreach (var sx in new[] { -5.2f, 5.2f }) foreach (var sz in new[] { -3.6f, 3.6f })
        {
            lote.Cilindro(muro, V(x + sx, 0, z + sz), 1.6f, 1.4f, 8.5f, 24);
            lote.Cilindro(H(0xfff8ea), V(x + sx, 8.3f, z + sz), 1.7f, 1.7f, .5f, 24);
            lote.Cono(techo, V(x + sx, 8.8f, z + sz), 1.9f, 3.6f, 24);
            lote.Cilindro(H(0x3d3357), V(x + sx, 12.2f, z + sz), .05f, .05f, 1.6f, 6);
            lote.Caja(H(0xffc93c), V(x + sx + .5f, 13.4f, z + sz), V(1, .6f, .06f), .02f);
            brillos.Caja(H(0xfff0a8) * .8f, V(x + sx, 5.5f, z + sz - 1.46f), V(.5f, 1, .1f), .04f);
        }
        lote.Cilindro(muro, V(x, 6, z), 2, 1.8f, 5, 24); lote.Cono(techo, V(x, 11, z), 2.5f, 4.5f, 24); lote.Esfera(H(0xffc93c), V(x, 15.7f, z), Vector3.one * .4f);
        lote.Caja(H(0x6a4028), V(x, 1.7f, z - 3.52f), V(2.6f, 3.4f, .2f), .09f); lote.Cilindro(H(0x6a4028), V(x, 3.4f, z - 3.42f), 1.3f, 1.3f, .2f, 24, Quaternion.Euler(-90, 0, 0));
        foreach (var s in new[] { -2.8f, 2.8f }) { brillos.Caja(H(0x9fe6ff) * .8f, V(x + s, 4, z - 3.55f), V(1, 1.5f, .1f), .04f); lote.Caja(H(0xd92d4e), V(x + s * .65f, 2.6f, z - 3.62f), V(.8f, 2, .08f), .03f); }
        Solido(x, z, 5.6f); foreach (var sx in new[] { -5.2f, 5.2f }) foreach (var sz in new[] { -3.6f, 3.6f }) Solido(x + sx, z + sz, 1.7f);
    }

    void Cancha(float x, float z)
    {
        lote.Caja(H(0x57b857), V(x, .03f, z), V(16, .06f, 11), .02f);
        for (int i = 0; i < 4; i++) lote.Caja(H(0x63c662), V(x - 6 + i * 4, .065f, z), V(2, .02f, 11), .01f);
        lote.Caja(Color.white, V(x, .08f, z), V(.15f, .03f, 11), .01f); lote.Aro(Color.white, V(x, .08f, z), 2, .07f, Quaternion.Euler(90, 0, 0), 40);
        foreach (var s in new[] { -1f, 1f })
        {
            float gx = x + s * 7.6f;
            foreach (var d in new[] { -2f, 2f }) { lote.Tubo(Color.white, new[] { V(gx, 0, z + d), V(gx, 2.4f, z + d), V(gx + s * 1.2f, 0, z + d) }, .11f); Solido(gx, z + d, .2f); }
            lote.Tubo(Color.white, new[] { V(gx, 2.4f, z - 2), V(gx, 2.4f, z + 2) }, .11f);
            lote.Caja(Color.white, V(x + s * 7.9f, .08f, z), V(.15f, .03f, 11), .01f);
        }
        lote.Esfera(Color.white, V(x + 2, .55f, z + 1), Vector3.one * .55f);
        for (int i = 0; i < 6; i++) { var d = new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 1.7f), Mathf.Sin(i * 2.4f)).normalized; lote.Esfera(H(0x2a1433), V(x + 2, .55f, z + 1) + d * .48f, Vector3.one * .16f, 8); }
        for (int i = 0; i < 3; i++) lote.Caja(H(i % 2 == 0 ? 0x4f7cff : 0xffc93c), V(x, .4f + i * .55f, z + 6.8f + i * .8f), V(12, .25f, .8f), .1f);
    }

    void AplicarHora(int hora)
    {
        Color cielo = H(hora == 0 ? 0x8fd8ff : hora == 1 ? 0xffb37a : 0x1c1850);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 70; RenderSettings.fogEndDistance = 260;
        RenderSettings.fogColor = cielo;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = hora == 0 ? new Color(.56f, .55f, .66f) : hora == 1 ? new Color(.55f, .42f, .5f) : new Color(.3f, .31f, .55f);
        sol.color = hora == 0 ? H(0xfff4dc) : hora == 1 ? H(0xffa95c) : H(0x8fa4ff);
        sol.intensity = hora == 2 ? .55f : .95f;
        sol.transform.rotation = Quaternion.Euler(hora == 1 ? 22 : 48, -35, 0);
        matLuz.SetFloat("_Brillo", hora == 2 ? 1.1f : .35f);
        foreach (var c in new[] { principal, filmadora }) if (c != null) c.backgroundColor = cielo;
    }

    void MoverIsla(float t)
    {
        ruedaT.localRotation = Quaternion.Euler(t * 9 % 360, 0, 0);
        carruselT.localRotation = Quaternion.Euler(0, t * 22 % 360, 0);
        for (int i = 0; i < nubes.Count; i++) { var p = nubes[i].localPosition; p.x = Mathf.Repeat(i * 37 + t * 1.4f + 140, 280) - 140; nubes[i].localPosition = p; }
        for (int i = 0; i < globos.Count; i++) { var p = globos[i].localPosition; p.y = 18 + i * 3 + Mathf.Sin(t * .4f + i) * 2; globos[i].localPosition = p; }
    }
}
