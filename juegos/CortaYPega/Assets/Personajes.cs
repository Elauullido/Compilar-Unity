using System;
using System.Collections.Generic;
using UnityEngine;

// Personajes de caricatura con formas geometricas, articulados y animados por codigo
public partial class Juego
{
    public static readonly string[] Figuras = { "Gomita", "Dado", "Conito", "Frasco", "Dona", "Estrella" };
    public static readonly string[] Gorros = { "Ninguno", "Gorra", "Sombrero", "Corona", "Hélice", "Lazo" };
    public static readonly string[] Animaciones = { "Quieto", "Caminar", "Correr", "Saltar", "Bailar", "Saludar", "Caerse", "Girar", "Llorar", "Festejar", "Sentarse", "Asustado" };
    public static readonly Color[] Colores = { Forma.Hex(0xff5d73), Forma.Hex(0x4f7cff), Forma.Hex(0xffc93c), Forma.Hex(0x1fc8b4), Forma.Hex(0xb56cff), Forma.Hex(0xff8a3d), Forma.Hex(0x7ed957), Forma.Hex(0xff7ac8) };

    public class Muneco
    {
        public GameObject raiz; public Transform cuerpo, cara, bocaT, gorro;
        public Transform[] brazos = new Transform[2], piernas = new Transform[2], ojos = new Transform[2];
        public float fase;
    }

    Material matToon, matFino, matLuz;

    Muneco CrearMuneco(Jugador j, Transform padre, int capa)
    {
        var m = new Muneco { fase = UnityEngine.Random.value * 9 };
        m.raiz = new GameObject("Muneco " + j.nombre) { layer = capa };
        m.raiz.transform.SetParent(padre, false);
        m.cuerpo = Nodo("cuerpo", m.raiz.transform, Vector3.zero, capa);
        var col = Colores[Mathf.Abs(j.color) % Colores.Length];
        var oscuro = Color.Lerp(col, Color.black, 0.28f);
        var claro = Color.Lerp(col, Color.white, 0.45f);
        var blanco = Color.white; var tinta = Forma.Hex(0x2a1433);

        var f = new Forma();
        float frente = 0.6f, altoCabeza = 2.25f, caraY = 1.55f;
        switch (j.figura % Figuras.Length)
        {
            case 0: // gomita: gota redonda
                f.Torno(col, new Vector3(0, 0.55f, 0), Perfil(0, 0, .45f, .02f, .72f, .18f, .82f, .5f, .76f, .95f, .6f, 1.3f, .36f, 1.55f, 0, 1.66f), 28);
                f.Esfera(claro, new Vector3(0, 0.98f, 0.55f), new Vector3(0.48f, 0.34f, 0.26f));
                frente = 0.72f; caraY = 1.6f; altoCabeza = 2.2f; break;
            case 1: // dado
                f.Caja(col, new Vector3(0, 1.38f, 0), new Vector3(1.35f, 1.45f, 1.15f), 0.3f);
                f.Caja(claro, new Vector3(0, 0.99f, 0.56f), new Vector3(0.8f, 0.45f, 0.1f), 0.05f);
                foreach (var p in new[] { new Vector2(-.45f, 1.9f), new Vector2(.45f, .85f), new Vector2(.45f, 1.9f) }) f.Esfera(claro, new Vector3(p.x, p.y, -0.58f), new Vector3(.11f, .11f, .05f), 10);
                frente = 0.6f; caraY = 1.62f; altoCabeza = 2.1f; break;
            case 2: // conito
                f.Torno(col, new Vector3(0, 0.55f, 0), Perfil(0, 0, .75f, 0, .86f, .14f, .66f, .75f, .42f, 1.45f, .2f, 1.95f, 0, 2.05f), 28);
                f.Aro(blanco, new Vector3(0, 1.0f, 0), 0.74f, 0.07f, Quaternion.Euler(90, 0, 0));
                f.Aro(blanco, new Vector3(0, 2.0f, 0), 0.4f, 0.06f, Quaternion.Euler(90, 0, 0));
                frente = 0.6f; caraY = 1.5f; altoCabeza = 2.6f; break;
            case 3: // frasco: capsula con tapa
                f.Torno(col, new Vector3(0, 0.55f, 0), Perfil(0, 0, .4f, .03f, .6f, .2f, .64f, .4f, .64f, 1.2f, .56f, 1.45f, .38f, 1.6f, 0, 1.66f), 28);
                f.Cilindro(oscuro, new Vector3(0, 2.08f, 0), .42f, .42f, .22f);
                f.Caja(blanco, new Vector3(0, 0.98f, 0.62f), new Vector3(0.62f, 0.36f, 0.08f), 0.04f);
                frente = 0.64f; caraY = 1.66f; altoCabeza = 2.4f; break;
            case 4: // dona con glaseado
                f.Aro(col, new Vector3(0, 1.38f, 0), 0.55f, 0.4f, Quaternion.identity);
                f.Aro(claro, new Vector3(0, 1.38f, 0.14f), 0.55f, 0.3f, Quaternion.identity);
                f.Esfera(oscuro, new Vector3(0, 1.38f, -0.05f), new Vector3(0.45f, 0.45f, 0.2f));
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f, r = 0.45f + (i % 3) * 0.1f;
                    var p = new Vector3(Mathf.Cos(a) * r, 1.38f + Mathf.Sin(a) * r, 0.43f);
                    f.Tubo(Colores[(i + j.color + 1) % 8], new[] { p, p + new Vector3(Mathf.Cos(i) * 0.1f, Mathf.Sin(i) * 0.1f, 0.01f) }, 0.028f, 6);
                }
                frente = 0.46f; caraY = 1.95f; altoCabeza = 2.45f; break;
            default: // estrella
                f.Esfera(col, new Vector3(0, 1.4f, 0), new Vector3(0.72f, 0.72f, 0.5f), 22);
                for (int i = 0; i < 5; i++)
                {
                    float a = 90 + i * 72;
                    var q = Quaternion.Euler(0, 0, a - 90);
                    f.Torno(col, new Vector3(0, 1.4f, 0), Perfil(.42f, .4f, .3f, .7f, .14f, 1.02f, 0, 1.12f), 14, q, new Vector3(1, 1, 0.85f));
                }
                frente = 0.5f; caraY = 1.55f; altoCabeza = 2.55f; break;
        }
        f.Objeto("torso", m.cuerpo, matToon, capa);

        // cara
        m.cara = Nodo("cara", m.cuerpo, new Vector3(0, caraY, frente), capa);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.24f : 0.24f;
            m.ojos[i] = Nodo("ojo", m.cara, new Vector3(x, 0, 0), capa);
            new Forma().Esfera(blanco, Vector3.zero, new Vector3(.19f, .23f, .12f)).Objeto("blanco", m.ojos[i], matFino, capa);
            new Forma().Esfera(tinta, new Vector3(0, -0.02f, 0.1f), new Vector3(.095f, .12f, .05f), 12)
                .Esfera(blanco, new Vector3(0.035f, 0.035f, 0.15f), Vector3.one * 0.03f, 8).Objeto("pupila", m.ojos[i], matFino, capa);
            new Forma().Tubo(oscuro, new[] { new Vector3(x - .13f, .27f, .05f), new Vector3(x, .32f, .07f), new Vector3(x + .13f, .28f, .05f) }, 0.028f).Objeto("ceja", m.cara, matFino, capa);
            new Forma().Esfera(Forma.Hex(0xff8fa8), new Vector3(x * 1.75f, -0.24f, -0.03f), new Vector3(.1f, .06f, .05f), 10).Objeto("cachete", m.cara, matFino, capa);
        }
        m.bocaT = Nodo("boca", m.cara, new Vector3(0, -0.34f, 0.04f), capa);
        new Forma().Esfera(tinta, Vector3.zero, new Vector3(.17f, .09f, .06f), 14).Esfera(Forma.Hex(0xff5d73), new Vector3(0, -.035f, .035f), new Vector3(.09f, .04f, .04f), 10).Objeto("labios", m.bocaT, matFino, capa);

        // brazos con manos de guante y piernas con zapatillas
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1 : 1;
            float hombro = (j.figura % Figuras.Length) == 2 ? 0.55f : 0.72f;
            m.brazos[i] = Nodo("brazo", m.cuerpo, new Vector3(s * hombro, 1.3f, 0), capa);
            var b = new Forma();
            b.Tubo(oscuro, new[] { Vector3.zero, new Vector3(s * .24f, -.2f, 0), new Vector3(s * .3f, -.48f, .03f) }, 0.085f);
            b.Esfera(blanco, new Vector3(s * .31f, -.6f, .04f), new Vector3(.17f, .17f, .15f));
            b.Esfera(blanco, new Vector3(s * .19f, -.56f, .14f), Vector3.one * 0.075f, 10);
            b.Aro(col, new Vector3(s * .3f, -.47f, .03f), .1f, .045f, Quaternion.Euler(90, 0, 0), 14);
            b.Objeto("mano", m.brazos[i], matToon, capa);

            m.piernas[i] = Nodo("pierna", m.cuerpo, new Vector3(s * 0.3f, 0.68f, 0), capa);
            var p = new Forma();
            p.Tubo(oscuro, new[] { Vector3.zero, new Vector3(0, -.46f, 0) }, 0.1f);
            p.Caja(Colores[(j.color + 3) % 8], new Vector3(0, -.54f, .12f), new Vector3(.36f, .24f, .6f), .12f);
            p.Caja(blanco, new Vector3(0, -.645f, .12f), new Vector3(.39f, .08f, .63f), .04f);
            p.Objeto("pie", m.piernas[i], matToon, capa);
        }

        Gorro(j, m, altoCabeza, capa);

        // foto de perfil como cartelito sobre la cabeza
        if (j.foto != null)
        {
            var marco = Nodo("foto", m.cuerpo, new Vector3(0, altoCabeza + 0.85f, 0), capa);
            new Forma().Cilindro(col, new Vector3(0, 0, 0.02f), .55f, .55f, .08f, 32, Quaternion.Euler(-90, 0, 0)).Objeto("marco", marco, matFino, capa);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "cara-foto";
            Destroy(q.GetComponent<Collider>()); q.layer = capa;
            q.transform.SetParent(marco, false); q.transform.localPosition = new Vector3(0, 0, 0.04f); q.transform.localRotation = Quaternion.Euler(0, 180, 0); q.transform.localScale = Vector3.one * 0.92f;
            q.GetComponent<MeshRenderer>().material = new Material(Resources.Load<Shader>("Foto")) { mainTexture = j.foto };
        }
        return m;
    }

    void Gorro(Jugador j, Muneco m, float y, int capa)
    {
        var g = new Forma();
        var c = Colores[(j.color + 4) % 8];
        float base_ = y - 0.08f;
        switch (j.gorro % Gorros.Length)
        {
            case 1: g.Torno(c, new Vector3(0, base_, 0), Perfil(.46f, 0, .44f, .16f, .32f, .32f, 0, .4f)); g.Caja(c, new Vector3(0, base_ + .04f, .5f), new Vector3(.55f, .08f, .42f), .04f); g.Esfera(Color.white, new Vector3(0, base_ + .42f, 0), Vector3.one * .07f); break;
            case 2: g.Cilindro(Forma.Hex(0x2a1433), new Vector3(0, base_, 0), .68f, .68f, .08f, 24); g.Cilindro(Forma.Hex(0x2a1433), new Vector3(0, base_ + .06f, 0), .42f, .46f, .6f, 24); g.Cilindro(c, new Vector3(0, base_ + .1f, 0), .475f, .48f, .14f, 24); break;
            case 3:
                g.Cilindro(Forma.Hex(0xffc93c), new Vector3(0, base_, 0), .4f, .44f, .22f);
                for (int i = 0; i < 5; i++) { float a = i * 1.2566f; var p = new Vector3(Mathf.Cos(a) * .36f, base_ + .18f, Mathf.Sin(a) * .36f); g.Cono(Forma.Hex(0xffc93c), p, .12f, .3f, 10); g.Esfera(c, p + Vector3.up * .32f, Vector3.one * .065f, 8); }
                break;
            case 4:
                g.Torno(c, new Vector3(0, base_, 0), Perfil(.44f, 0, .4f, .18f, .24f, .3f, 0, .34f));
                g.Tubo(Forma.Hex(0x2a1433), new[] { new Vector3(0, base_ + .3f, 0), new Vector3(0, base_ + .56f, 0) }, .035f);
                var h = new Forma().Caja(Forma.Hex(0xff5d73), new Vector3(.24f, 0, 0), new Vector3(.45f, .04f, .14f), .02f).Caja(Forma.Hex(0x4f7cff), new Vector3(-.24f, 0, 0), new Vector3(.45f, .04f, .14f), .02f);
                m.gorro = h.Objeto("helice", m.cuerpo, matFino, capa, new Vector3(0, base_ + .58f, 0)).transform;
                break;
            case 5:
                foreach (var s in new[] { -1f, 1f }) g.Esfera(c, new Vector3(s * .22f, base_ + .14f, .1f), new Vector3(.22f, .16f, .09f));
                g.Esfera(Color.white, new Vector3(0, base_ + .14f, .12f), Vector3.one * .09f); break;
            default: return;
        }
        g.Objeto("gorro", m.cuerpo, matToon, capa);
    }

    static Vector2[] Perfil(params float[] p)
    {
        var r = new Vector2[p.Length / 2];
        for (int i = 0; i < r.Length; i++) r[i] = new Vector2(p[i * 2], p[i * 2 + 1]);
        return r;
    }

    static Transform Nodo(string n, Transform padre, Vector3 pos, int capa = 0)
    {
        var o = new GameObject(n) { layer = capa };
        o.transform.SetParent(padre, false); o.transform.localPosition = pos;
        return o.transform;
    }

    static void Posar(Muneco m, int anim, float t)
    {
        t += m.fase * 0.01f;
        var c = m.cuerpo;
        Vector3 pos = Vector3.zero, rot = Vector3.zero, esc = Vector3.one;
        Vector3 bi = new Vector3(0, 0, -6), bd = new Vector3(0, 0, 6), pi = Vector3.zero, pd = Vector3.zero;
        Vector3 boca = Vector3.one;
        float ojo = Mathf.Repeat(t + m.fase, 3.7f) < 0.12f ? 0.1f : 1f;
        float s(float f) => Mathf.Sin(t * f);
        switch (anim)
        {
            case 1: case 2:
            {
                float f = anim == 2 ? 14 : 8.5f, g = anim == 2 ? 62 : 36;
                pi.x = s(f) * g; pd.x = -pi.x; bi.x = -pi.x; bd.x = pi.x;
                pos.y = Mathf.Abs(s(f)) * (anim == 2 ? .2f : .09f); rot.x = anim == 2 ? 16 : 4; rot.z = s(f) * 4;
                if (anim == 2) boca = new Vector3(1.1f, 1.8f, 1);
                break;
            }
            case 3:
            {
                float k = Mathf.Abs(s(4.4f));
                pos.y = k * 1.6f; esc = k < .25f ? new Vector3(1.14f, .84f, 1.14f) : new Vector3(.94f, 1.08f, .94f);
                bi.z = -20 - k * 130; bd.z = 20 + k * 130; pi.x = -k * 35; pd.x = -k * 35; boca = new Vector3(1, 1.9f, 1); break;
            }
            case 4:
                rot.z = s(6) * 14; rot.y = s(3) * 35; pos.y = Mathf.Abs(s(6)) * .24f; pos.x = s(3) * .25f;
                bi.z = -95 - s(6) * 60; bd.z = 95 - s(6) * 60; pi.z = -Mathf.Max(0, s(6)) * 30; pd.z = Mathf.Max(0, -s(6)) * 30; boca = new Vector3(1.2f, 1.6f, 1); break;
            case 5: bd.z = 148 + s(10) * 24; rot.z = -s(2) * 4; break;
            case 6:
            {
                float k = Mathf.Clamp01(Mathf.Repeat(t, 2.8f) * 2.2f);
                rot.x = -88 * k * k; pos.y = .5f * k; pos.z = -.7f * k; bi.z = -130 * k; bd.z = 130 * k; pi.x = -30 * k; pd.x = -45 * k;
                boca = new Vector3(.8f, 2.4f, 1); if (k > .9f) ojo = .15f; break;
            }
            case 7: rot.y = t * 560 % 360; bi.z = -90; bd.z = 90; pos.y = .15f; break;
            case 8:
                rot.x = 14 + s(17) * 2; bi = new Vector3(-118, 0, 32); bd = new Vector3(-118, 0, -32); ojo = .14f; boca = new Vector3(1, 2 + s(12) * .5f, 1); break;
            case 9:
                pos.y = Mathf.Abs(s(7)) * .5f; bi.z = -155 + s(14) * 14; bd.z = 155 - s(14) * 14; boca = new Vector3(1.4f, 2.2f, 1); rot.y = s(3.5f) * 20; break;
            case 10: pos.y = -.42f; pi.x = -88; pd.x = -82; bi.z = -18; bd.z = 18; rot.x = -6; break;
            case 11:
                pos.x = s(42) * .045f; bi = new Vector3(-30, 0, -125); bd = new Vector3(-30, 0, 125); pos.z = -.15f; rot.x = -10; boca = new Vector3(.9f, 2.6f, 1); ojo = 1.3f; break;
            default:
                pos.y = s(2.4f) * .035f; esc = new Vector3(1 - s(2.4f) * .012f, 1 + s(2.4f) * .018f, 1); rot.y = s(.7f) * 5; break;
        }
        c.localPosition = pos; c.localRotation = Quaternion.Euler(rot); c.localScale = esc;
        m.brazos[0].localRotation = Quaternion.Euler(bi); m.brazos[1].localRotation = Quaternion.Euler(bd);
        m.piernas[0].localRotation = Quaternion.Euler(pi); m.piernas[1].localRotation = Quaternion.Euler(pd);
        m.ojos[0].localScale = m.ojos[1].localScale = new Vector3(ojo > 1 ? ojo : 1, ojo, 1);
        m.bocaT.localScale = boca;
        if (m.gorro != null) m.gorro.localRotation = Quaternion.Euler(0, t * (anim == 0 ? 120 : 700) % 360, 0);
    }
}
