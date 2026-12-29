using System;
using System.Collections.Generic;
using UnityEngine;

// El trabajador de la fabrica, con su polera contra las gelatinas, y sus animaciones
public partial class Juego
{
    static Texture2D estampado;
    Material matPolera;
    Mesh mallaEstampa;

    // Senal de prohibido con una gelatina dentro
    Material Polera
    {
        get
        {
            if (matPolera != null) return matPolera;
            if (estampado == null)
                estampado = Pintar(256, 256, (u, v) =>
                {
                    var p = new Vector2(u - 0.5f, v - 0.5f);
                    float r = p.magnitude;
                    bool barra = r < 0.4f && Mathf.Abs(p.x - p.y) < 0.055f;
                    if (r > 0.36f && r < 0.47f || barra) return Hex(0xe5282f);
                    // Gelatina: cupula con base plana y ojos
                    var g = new Vector2(p.x / 0.25f, (p.y - 0.11f) / (p.y < 0.11f ? 0.33f : 0.08f));
                    if (g.x * g.x + g.y * g.y < 1)
                    {
                        foreach (float x in new[] { -0.085f, 0.085f })
                        {
                            float d = new Vector2(p.x - x, p.y - 0.01f).magnitude;
                            if (d < 0.028f) return Tinta;
                            if (d < 0.06f) return Color.white;
                        }
                        return g.x * g.x + g.y * g.y > 0.78f ? Hex(0x2e7d32) : Hex(0x66cc33);
                    }
                    return Hex(0xf7f4ec);
                });
            matPolera = new Material(Resources.Load<Material>("Base")) { color = Color.white, mainTexture = estampado };
            matPolera.SetFloat("_Glossiness", 0.05f);
            return matPolera;
        }
    }

    Mesh Estampa()
    {
        if (mallaEstampa != null) return mallaEstampa;
        mallaEstampa = new Mesh
        {
            vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) },
            uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
            triangles = new[] { 0, 2, 1, 2, 3, 1 }
        };
        mallaEstampa.RecalculateNormals();
        mallaEstampa.RecalculateTangents();
        return mallaEstampa;
    }

    Transform ModeloAvatar(int id)
    {
        var t = Grupo("Avatar", new Vector3(0, 0, 1.8f));
        var color = new[] { Hex(0x1e88e5), Hex(0xfb8c00), Hex(0x8e24aa), Hex(0x43a047) }[Mathf.Abs(id) % 4];
        var gorra = Mat(color, Tex.Tela);
        var tela = Mat(Hex(0xf7f4ec), Tex.Tela);
        var piel = Mat(Hex(0xffcc9c), Tex.Liso, 0.3f);
        var jeans = Mat(Hex(0x33486e), Tex.Tela);
        foreach (float x in new[] { -1f, 1f })
        {
            var pierna = Grupo(x < 0 ? "PI" : "PD", new Vector3(x * 0.16f, 0.72f, 0), t);
            Caja(jeans, new Vector3(0, -0.32f, 0), new Vector3(0.22f, 0.66f, 0.26f), pierna, 0.08f, 3);
            Caja(Mat(Hex(0x4a3b32), Tex.Tela), new Vector3(0, -0.66f, 0.05f), new Vector3(0.24f, 0.13f, 0.36f), pierna, 0.05f, 3);
            var brazo = Grupo(x < 0 ? "BI" : "BD", new Vector3(x * 0.42f, 1.3f, 0), t);
            Caja(tela, new Vector3(0, -0.1f, 0), new Vector3(0.19f, 0.26f, 0.22f), brazo, 0.08f, 3);
            Caja(piel, new Vector3(0, -0.36f, 0), new Vector3(0.13f, 0.34f, 0.15f), brazo, 0.06f, 3);
            Bola(piel, new Vector3(0, -0.56f, 0), Vector3.one * 0.17f, brazo);
        }
        Caja(tela, new Vector3(0, 1.05f, 0), new Vector3(0.64f, 0.68f, 0.38f), t, 0.12f, 3);
        foreach (float z in new[] { 1f, -1f })
        {
            var e = Malla(Estampa(), Polera, new Vector3(0, 1.07f, z * 0.1935f), t, false);
            e.localScale = new Vector3(0.44f, 0.44f, 1);
            if (z > 0) e.localRotation = Rot(0, 180, 0);
        }
        Bola(piel, new Vector3(0, 1.62f, 0), Vector3.one * 0.46f, t);
        Bola(gorra, new Vector3(0, 1.76f, -0.01f), new Vector3(0.52f, 0.28f, 0.52f), t);
        Caja(gorra, new Vector3(0, 1.74f, 0.27f), new Vector3(0.3f, 0.05f, 0.22f), t, 0.02f);
        foreach (float x in new[] { -0.09f, 0.09f })
        {
            Bola(Blanco, new Vector3(x, 1.64f, 0.205f), Vector3.one * 0.09f, t);
            Bola(Negro, new Vector3(x, 1.64f, 0.245f), Vector3.one * 0.048f, t);
        }
        Caja(Mat(Hex(0x8a4b3a)), new Vector3(0, 1.52f, 0.22f), new Vector3(0.12f, 0.025f, 0.02f), t, 0.008f);
        // Las armas en la mano derecha
        var mano_ = Grupo("Arma", new Vector3(0, -0.56f, 0.06f), t.Find("BD"));
        for (int h = 0; h < IdArma.Length; h++)
        {
            var a = ModeloArma(h, mano_);
            foreach (var x in a.GetComponentsInChildren<Transform>()) if (x != null && x.name == "Mano") DestroyImmediate(x.gameObject);
            a.localRotation = Rot(h == 0 || h == 3 ? 70 : 62, 0, 0);
            a.localScale = Vector3.one * 1.15f;
            a.gameObject.SetActive(h == 0);
        }
        return t;
    }

    void QuitarAvatar(Jugador j)
    {
        if (j.avatar != null) Destroy(j.avatar.gameObject);
        if (j.arcos != null) foreach (var l in j.arcos) Destroy(l.gameObject);
        j.arcos = null;
    }

    void AnimarCuerpo(Transform t, float paso_, float fuerza, float armaX)
    {
        float s = Mathf.Sin(paso_) * 38 * fuerza;
        t.Find("PI").localRotation = Rot(s, 0, 0);
        t.Find("PD").localRotation = Rot(-s, 0, 0);
        t.Find("BI").localRotation = Rot(-s * 0.9f, 0, -5);
        t.Find("BD").localRotation = Rot(armaX + s * 0.25f, 0, 5);
    }

    void AnimarJugadores(float dt)
    {
        foreach (var j in otros.Values)
        {
            var t = j.avatar;
            var antes = t.position;
            var sig = esInvitado ? Vector3.Lerp(j.desde, j.meta, Tramo(j.tMeta)) : Vector3.Lerp(antes, j.meta, dt * 14);
            // Cambios grandes (entrar al casino, empezar ronda) son saltos
            t.position = Plano(antes, j.meta) > 8 ? j.meta : sig;
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, j.giro, 0), dt * 12);
            if (esInvitado) j.pos = j.meta;
            float vel = Mathf.Min(10, Plano(antes, t.position) / Mathf.Max(dt, 0.001f));
            j.andar = Mathf.Lerp(j.andar, Mathf.Clamp01(vel / 3), dt * 8);
            j.paso += dt * (6 + vel);
            j.anim = Mathf.Max(0, j.anim - dt / 0.3f);
            float golpe = j.anim > 0 ? Mathf.Sin((1 - j.anim) * Mathf.PI) : 0;
            float armaX = j.usando && (j.herramienta == 1 || j.herramienta == 2) || j.herramienta == 4 ? -80 + golpe * 20 : -35 - golpe * 120;
            AnimarCuerpo(t, j.paso, j.andar, armaX);
            var mano_ = t.Find("BD").Find("Arma");
            for (int h = 0; h < mano_.childCount; h++) mano_.GetChild(h).gameObject.SetActive(h == j.herramienta);
            EfectosDe(j, dt);
        }
    }

    // Rayo y aspiradora de los demas
    void EfectosDe(Jugador j, float dt)
    {
        if (j.arcos != null) foreach (var l in j.arcos) l.enabled = false;
        if (!j.usando || fase != Jugando_) return;
        var frente = Quaternion.Euler(0, j.giro, 0) * Vector3.forward;
        var boca = j.avatar.position + Vector3.up * 1.15f + frente * 0.8f;
        if (j.herramienta == 1)
        {
            j.tChispa -= dt;
            if (j.tChispa > 0) return;
            j.tChispa = 0.05f;
            var p = boca + Quaternion.Euler(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(-25f, 25f), 0) * frente * UnityEngine.Random.Range(1.2f, 2.6f);
            Chispa(p, (boca - p) * 5, Hex(0xcfefff), 0.06f, 0.18f);
        }
        else if (j.herramienta == 2)
        {
            if (j.arcos == null)
            {
                j.arcos = new LineRenderer[4];
                for (int i = 0; i < 4; i++) j.arcos[i] = NuevoArco();
            }
            actual = j;
            var cadena = Cadena(j);
            actual = null;
            for (int i = 0; i < cadena.Count && i < j.arcos.Length; i++) boca = Arco(j.arcos[i], boca, cadena[i].t.position + Vector3.up * 0.5f);
        }
    }

    LineRenderer NuevoArco()
    {
        var l = new GameObject("Arco").AddComponent<LineRenderer>();
        l.sharedMaterial = Brillante(Hex(0x8af6ff), 1.5f);
        l.widthMultiplier = 0.045f;
        l.positionCount = 7;
        l.enabled = false;
        return l;
    }

    Vector3 Arco(LineRenderer l, Vector3 desde, Vector3 hasta)
    {
        l.enabled = true;
        for (int k = 0; k < 7; k++)
            l.SetPosition(k, Vector3.Lerp(desde, hasta, k / 6f) + (k == 0 || k == 6 ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 0.13f));
        return hasta;
    }
}
