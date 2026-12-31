using System;
using System.Collections.Generic;
using UnityEngine;

// Fabrica de formas: cajas redondeadas, figuras de revolucion, tubos... todo con color por vertice
public class Forma
{
    public readonly List<Vector3> v = new List<Vector3>();
    public readonly List<Vector3> n = new List<Vector3>();
    public readonly List<Color> c = new List<Color>();
    public readonly List<int> t = new List<int>();

    public static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);

    void Rejilla(int ancho, int alto, Func<int, int, (Vector3, Vector3)> f, Color col, Vector3 pos, Quaternion rot, Vector3 esc)
    {
        int b = v.Count;
        for (int y = 0; y <= alto; y++)
            for (int x = 0; x <= ancho; x++)
            {
                var (p, nn) = f(x, y);
                v.Add(pos + rot * Vector3.Scale(p, esc));
                n.Add((rot * new Vector3(nn.x / Mathf.Max(0.001f, esc.x), nn.y / Mathf.Max(0.001f, esc.y), nn.z / Mathf.Max(0.001f, esc.z))).normalized);
                c.Add(col);
            }
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
            {
                int i = b + y * (ancho + 1) + x, j = i + ancho + 1;
                Tri(i, j, i + 1); Tri(i + 1, j, j + 1);
            }
    }

    // orienta cada triangulo segun sus normales
    void Tri(int a, int b, int d)
    {
        var cara = Vector3.Cross(v[b] - v[a], v[d] - v[a]);
        if (Vector3.Dot(cara, n[a] + n[b] + n[d]) >= 0) { t.Add(a); t.Add(b); t.Add(d); }
        else { t.Add(a); t.Add(d); t.Add(b); }
    }

    public Forma Esfera(Color col, Vector3 pos, Vector3 radios, int seg = 16)
    {
        Rejilla(seg, seg * 2 / 3, (x, y) =>
        {
            float a = x * Mathf.PI * 2 / seg, e = -Mathf.PI / 2 + y * Mathf.PI / (seg * 2 / 3);
            var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
            return (d, d);
        }, col, pos, Quaternion.identity, radios);
        return this;
    }

    // caja con cantos redondeados
    public Forma Caja(Color col, Vector3 pos, Vector3 tam, float r = 0.1f, Quaternion? rot = null)
    {
        var q = rot ?? Quaternion.identity;
        r = Mathf.Min(r, Mathf.Min(tam.x, Mathf.Min(tam.y, tam.z)) * 0.49f);
        var h = tam / 2 - Vector3.one * r;
        const int S = 3;
        for (int cara = 0; cara < 6; cara++)
        {
            int eje = cara / 2; float signo = cara % 2 == 0 ? 1 : -1;
            int u = (eje + 1) % 3, w = (eje + 2) % 3;
            float[] pu = Cortes(h[u], r, S), pw = Cortes(h[w], r, S);
            Rejilla(pu.Length - 1, pw.Length - 1, (x, y) =>
            {
                var p = Vector3.zero; p[eje] = signo * (h[eje] + r); p[u] = pu[x]; p[w] = pw[y];
                var dentro = new Vector3(Mathf.Clamp(p.x, -h.x, h.x), Mathf.Clamp(p.y, -h.y, h.y), Mathf.Clamp(p.z, -h.z, h.z));
                var d = (p - dentro).normalized;
                return (dentro + d * r, d);
            }, col, pos, q, Vector3.one);
        }
        return this;
    }

    static float[] Cortes(float h, float r, int s)
    {
        var l = new List<float>();
        for (int i = 0; i <= s; i++) l.Add(-h - r * Mathf.Cos(i * Mathf.PI / 2 / s));
        for (int i = 0; i <= s; i++) l.Add(h + r * Mathf.Sin(i * Mathf.PI / 2 / s));
        return l.ToArray();
    }

    // figura de revolucion: puntos (radio, altura) de abajo hacia arriba
    public Forma Torno(Color col, Vector3 pos, Vector2[] perfil, int seg = 20, Quaternion? rot = null, Vector3? esc = null)
    {
        for (int k = 0; k < perfil.Length - 1; k++)
        {
            var a = perfil[k]; var b = perfil[k + 1];
            var d = (b - a).normalized; var nn = new Vector2(d.y, -d.x);
            Rejilla(seg, 1, (x, y) =>
            {
                var p = y == 0 ? a : b; float g = x * Mathf.PI * 2 / seg, cs = Mathf.Cos(g), sn = Mathf.Sin(g);
                return (new Vector3(cs * p.x, p.y, sn * p.x), new Vector3(cs * nn.x, nn.y, sn * nn.x));
            }, col, pos, rot ?? Quaternion.identity, esc ?? Vector3.one);
        }
        return this;
    }

    public Forma Cilindro(Color col, Vector3 pos, float abajo, float arriba, float alto, int seg = 18, Quaternion? rot = null)
    {
        float m = Mathf.Min(0.06f, alto * 0.2f);
        return Torno(col, pos, new[] { new Vector2(0, 0), new Vector2(Mathf.Max(0, abajo - m), 0), new Vector2(abajo, m), new Vector2(arriba, alto - m), new Vector2(Mathf.Max(0, arriba - m), alto), new Vector2(0, alto) }, seg, rot);
    }

    public Forma Cono(Color col, Vector3 pos, float radio, float alto, int seg = 18, Quaternion? rot = null) =>
        Torno(col, pos, new[] { new Vector2(0, 0), new Vector2(radio, 0), new Vector2(radio * 0.93f, alto * 0.09f), new Vector2(0.04f, alto), new Vector2(0, alto + 0.02f) }, seg, rot);

    // tubo que sigue un camino
    public Forma Tubo(Color col, Vector3[] camino, float radio, int seg = 8)
    {
        for (int k = 0; k < camino.Length - 1; k++)
        {
            var d = camino[k + 1] - camino[k]; if (d.magnitude < 0.001f) continue;
            var q = Quaternion.FromToRotation(Vector3.up, d.normalized);
            Rejilla(seg, 1, (x, y) =>
            {
                float g = x * Mathf.PI * 2 / seg; var nn = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g));
                return (nn * radio + Vector3.up * (y * d.magnitude), nn);
            }, col, camino[k], q, Vector3.one);
            Esfera(col, camino[k + 1], Vector3.one * radio, 8);
        }
        Esfera(col, camino[0], Vector3.one * radio, 8);
        return this;
    }

    public Forma Aro(Color col, Vector3 pos, float radio, float grosor, Quaternion rot, int seg = 32)
    {
        Rejilla(seg, 10, (x, y) =>
        {
            float a = x * Mathf.PI * 2 / seg, b = y * Mathf.PI * 2 / 10;
            var centro = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            var nn = centro * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
            return (centro * radio + nn * grosor, nn);
        }, col, pos, rot, Vector3.one);
        return this;
    }

    // disco o anillo plano mirando arriba
    public Forma Suelo(Color col, Vector3 pos, float r0, float r1, int seg = 64)
    {
        Rejilla(seg, 4, (x, y) =>
        {
            float a = x * Mathf.PI * 2 / seg, r = Mathf.Lerp(r0, r1, y / 4f);
            return (new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Vector3.up);
        }, col, pos, Quaternion.identity, Vector3.one);
        return this;
    }

    public Mesh Malla()
    {
        var m = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    public GameObject Objeto(string nombre, Transform padre, Material mat, int capa = 0, Vector3? pos = null)
    {
        var o = new GameObject(nombre) { layer = capa };
        if (padre != null) o.transform.SetParent(padre, false);
        if (pos != null) o.transform.localPosition = pos.Value;
        o.AddComponent<MeshFilter>().sharedMesh = Malla();
        o.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return o;
    }
}
