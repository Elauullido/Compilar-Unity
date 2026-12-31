using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// Recortes, animacion por fotogramas y volumen dibujado del sonido
public partial class Juego
{
    const float PasoCuadro = .1f;   // 10 fotogramas por segundo
    const int Barras = 24;

    // ---------- fotogramas clave ----------
    static Clave Valor(Pieza p, float t)
    {
        var c = p.claves;
        if (c.Count == 0) return new Clave();
        int i = 0;
        while (i + 1 < c.Count && c[i + 1].t <= t + .01f) i++;
        var a = c[i];
        if (!p.suave || i + 1 >= c.Count || t <= a.t) return a;
        var b = c[i + 1];
        float k = Mathf.Clamp01((t - a.t) / Mathf.Max(.001f, b.t - a.t));
        return new Clave { t = t, x = Mathf.Lerp(a.x, b.x, k), y = Mathf.Lerp(a.y, b.y, k), s = Mathf.Lerp(a.s, b.s, k), g = Mathf.Lerp(a.g, b.g, k), a = Mathf.Lerp(a.a, b.a, k) };
    }

    // la clave del fotograma t; si no existe la crea copiando lo que se ve en ese momento
    static Clave PonerClave(Pieza p, float t)
    {
        t = Mathf.Max(0, Mathf.Round(t / PasoCuadro) * PasoCuadro);
        var k = p.claves.Find(q => Mathf.Abs(q.t - t) < .04f);
        if (k != null) return k;
        var v = Valor(p, t);
        k = new Clave { t = t, x = v.x, y = v.y, s = v.s, g = v.g, a = v.a };
        p.claves.Add(k); p.claves.Sort((a, b) => a.t.CompareTo(b.t));
        return k;
    }

    static Rect CajaDe(Pieza p)
    {
        if (p.puntos.Count < 6) return new Rect(0, 0, 1, 1);
        float x0 = 1, y0 = 1, x1 = 0, y1 = 0;
        for (int i = 0; i + 1 < p.puntos.Count; i += 2)
        {
            x0 = Mathf.Min(x0, p.puntos[i]); x1 = Mathf.Max(x1, p.puntos[i]);
            y0 = Mathf.Min(y0, p.puntos[i + 1]); y1 = Mathf.Max(y1, p.puntos[i + 1]);
        }
        return Rect.MinMaxRect(x0, y0, Mathf.Max(x0 + .02f, x1), Mathf.Max(y0 + .02f, y1));
    }

    // ---------- dibujo ----------
    readonly Dictionary<string, Texture2D> mascaras = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, RenderTexture> fijos = new Dictionary<string, RenderTexture>();
    RenderTexture movil; Material matRecorte;

    static bool Dentro(List<float> p, float x, float y)
    {
        bool d = false;
        for (int i = 0, j = p.Count - 2; i + 1 < p.Count; j = i, i += 2)
            if ((p[i + 1] > y) != (p[j + 1] > y) && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) d = !d;
        return d;
    }

    // alfa = dentro del recorte; rojo = dentro pero lejos del borde (el resto es el contorno blanco)
    Texture2D Mascara(Pieza p)
    {
        const int W = 384, H = 216, B = 3;
        var clave = string.Join(",", p.puntos.Select(v => v.ToString("0.000")).ToArray());
        Texture2D t;
        if (mascaras.TryGetValue(clave, out t)) return t;
        var caja = CajaDe(p);
        var d = new bool[W * H];
        for (int y = 0; y < H; y++)
        {
            float v = (y + .5f) / H;
            for (int x = 0; x < W; x++)
            {
                float u = (x + .5f) / W;
                d[y * W + x] = p.puntos.Count < 6 || (caja.Contains(new Vector2(u, v)) && Dentro(p.puntos, u, v));
            }
        }
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!d[y * W + x]) continue;
                bool borde = x < B || y < B || x >= W - B || y >= H - B || !d[y * W + x - B] || !d[y * W + x + B] || !d[(y - B) * W + x] || !d[(y + B) * W + x];
                px[(H - 1 - y) * W + x] = new Color32(borde ? (byte)0 : (byte)255, 0, 0, 255);
            }
        t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(px); t.Apply();
        if (mascaras.Count > 60) { foreach (var m in mascaras.Values) Destroy(m); mascaras.Clear(); }
        return mascaras[clave] = t;
    }

    // la imagen de origen de una pieza en el segundo t de la pieza
    RenderTexture Fuente(Pieza p, float t)
    {
        Recurso r;
        if (!recursos.TryGetValue(p.rec, out r) || r.tipo > 1) return null;
        if (!p.fijo && r.tipo == 0)
        {
            if (movil == null) movil = new RenderTexture(960, 540, 24) { antiAliasing = 4 };
            return Filmar(r, p.desde + t, movil) ? movil : null;
        }
        var k = p.rec + "|" + p.desde.ToString("0.00");
        RenderTexture rt;
        if (fijos.TryGetValue(k, out rt) && rt.IsCreated()) return rt;
        if (fijos.Count > 16) { foreach (var v in fijos.Values) v.Release(); fijos.Clear(); }
        rt = Lienzo(640, 360);
        if (!Filmar(r, p.desde, rt)) return null;
        return fijos[k] = rt;
    }

    // esquinas en pantalla (0..1, y hacia abajo), medidas en 16:9 para que el giro no deforme
    static Vector2[] Esquinas(Rect caja, Clave v)
    {
        float w = caja.width * v.s * 16, h = caja.height * v.s * 9;
        var q = Quaternion.Euler(0, 0, v.g);
        var r = new Vector2[4];
        var rel = new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, h), new Vector2(-w, h) };
        for (int i = 0; i < 4; i++) { Vector2 e = q * (Vector3)(rel[i] / 2); r[i] = new Vector2(v.x + e.x / 16, v.y + e.y / 9); }
        return r;
    }

    void DibujarPieza(Pieza p, float t, RenderTexture destino, float alfa)
    {
        var fuente = Fuente(p, t);
        if (fuente == null) return;
        if (matRecorte == null) matRecorte = new Material(Resources.Load<Shader>("Recorte"));
        var v = Valor(p, t);
        var c = CajaDe(p);
        var e = Esquinas(c, v);
        var uv = new[] { new Vector2(c.xMin, c.yMin), new Vector2(c.xMax, c.yMin), new Vector2(c.xMax, c.yMax), new Vector2(c.xMin, c.yMax) };
        if (p.volteada) uv = new[] { uv[1], uv[0], uv[3], uv[2] };
        matRecorte.SetTexture("_MainTex", fuente);
        matRecorte.SetTexture("_Mascara", Mascara(p));
        matRecorte.SetFloat("_Alfa", Mathf.Clamp01(v.a * alfa));
        var antes = RenderTexture.active; RenderTexture.active = destino;
        GL.PushMatrix(); GL.LoadOrtho(); matRecorte.SetPass(0); GL.Begin(GL.QUADS);
        for (int i = 0; i < 4; i++) { GL.TexCoord2(uv[i].x, 1 - uv[i].y); GL.Vertex3(e[i].x, 1 - e[i].y, 0); }
        GL.End(); GL.PopMatrix();
        RenderTexture.active = antes;
    }

    void DibujarPiezas(Proyecto p, float t, RenderTexture destino, int cebolla)
    {
        for (int i = 0; i < p.piezas.Count; i++)
        {
            var q = p.piezas[i];
            if (t < q.inicio - .001f || t >= q.inicio + q.dur) continue;
            float lt = t - q.inicio;
            // papel cebolla: el fotograma anterior en transparente para calcar el movimiento
            if (i == cebolla && lt >= PasoCuadro * .9f) DibujarPieza(q, lt - PasoCuadro, destino, .3f);
            DibujarPieza(q, lt, destino, 1);
        }
    }

    // ---------- editar piezas ----------
    void AgregarPieza(Recurso r, List<float> puntos, float desde, bool fijo)
    {
        if (proy.escenas.Count == 0) proy.escenas.Add(new Escena { tipo = 3, color = 3, dur = 4 });
        float ini = Mathf.Clamp(cursorT, 0, Mathf.Max(0, proy.Largo - .5f));
        var p = new Pieza { rec = r.id, puntos = puntos, desde = desde, fijo = fijo || r.tipo == 1, inicio = ini, dur = Mathf.Min(3, Mathf.Max(.5f, proy.Largo - ini)) };
        var c = CajaDe(p);
        bool entera = puntos.Count < 6;
        p.claves.Add(new Clave { x = entera ? .5f : c.center.x, y = entera ? .5f : c.center.y, s = entera ? .45f : 1 });
        PararTodo(); proy.piezas.Add(p); cursorT = ini; Elegir(4, proy.piezas.Count - 1);
    }

    int piezaArrastrada = -1; Vector2 agarrePieza;

    // arrastrar una pieza sobre la vista previa marca su posicion en ese fotograma
    void ArrastrarPieza(Rect vr)
    {
        var ev = Event.current;
        if (ev.rawType == EventType.MouseUp) piezaArrastrada = -1;
        var m = new Vector2((ev.mousePosition.x - vr.x) / vr.width, (ev.mousePosition.y - vr.y) / vr.height);
        if (ev.type == EventType.MouseDown && ev.button == 0 && vr.Contains(ev.mousePosition))
        {
            for (int i = proy.piezas.Count - 1; i >= 0; i--)
            {
                var p = proy.piezas[i];
                if (cursorT < p.inicio - .001f || cursorT >= p.inicio + p.dur) continue;
                var v = Valor(p, cursorT - p.inicio);
                var c = CajaDe(p);
                Vector2 d = Quaternion.Euler(0, 0, -v.g) * new Vector3((m.x - v.x) * 16, (m.y - v.y) * 9, 0);
                if (Mathf.Abs(d.x) > c.width * v.s * 8 || Mathf.Abs(d.y) > c.height * v.s * 4.5f) continue;
                PararTodo(); Elegir(4, i); piezaArrastrada = i; agarrePieza = m - new Vector2(v.x, v.y); ev.Use();
                return;
            }
        }
        if (ev.type == EventType.MouseDrag && piezaArrastrada >= 0 && piezaArrastrada < proy.piezas.Count)
        {
            var p = proy.piezas[piezaArrastrada];
            var k = PonerClave(p, cursorT - p.inicio);
            k.x = Mathf.Clamp(m.x - agarrePieza.x, -.3f, 1.3f); k.y = Mathf.Clamp(m.y - agarrePieza.y, -.3f, 1.3f);
            refrescar = true; ev.Use();
        }
    }

    void IrAFotograma(Pieza p, int n)
    {
        PararTodo();
        n = Mathf.Max(0, n);
        float t = n * PasoCuadro;
        if (t >= p.dur - .001f) p.dur = t + PasoCuadro;
        // si la animacion pasa del final del video, se alarga la ultima escena (menos las grabadas)
        float falta = p.inicio + p.dur - proy.Largo;
        if (falta > 0 && proy.escenas.Count > 0)
        {
            var e = proy.escenas[proy.escenas.Count - 1];
            if (e.tipo != 0 && proy.Largo + falta <= Maximo) e.dur += falta;
            else { p.dur = Mathf.Max(PasoCuadro, proy.Largo - p.inicio); t = Mathf.Min(t, p.dur - PasoCuadro); }
        }
        cursorT = p.inicio + t + .001f; refrescar = true;
    }

    void PropiedadesPieza(Pieza p)
    {
        int n = Mathf.Max(0, Mathf.FloorToInt((cursorT - p.inicio) / PasoCuadro + .05f));
        int total = Mathf.Max(1, Mathf.RoundToInt(p.dur / PasoCuadro));
        float lt = n * PasoCuadro;
        bool hayClave = p.claves.Any(q => Mathf.Abs(q.t - lt) < .04f);
        Escribir(new Rect(910, 76, 340, 20), "Arrastra el recorte en la pantalla en cada fotograma", 13, Morado);
        if (Boton(new Rect(908, 100, 78, 34), "< Atrás", Blanco, 14, n > 0)) IrAFotograma(p, n - 1);
        Escribir(new Rect(990, 100, 184, 34), "Fotograma " + (n + 1) + "/" + total + (hayClave ? " ●" : ""), 15, Tinta, TextAnchor.MiddleCenter, true);
        if (Boton(new Rect(1178, 100, 74, 34), "Sigue >", Azul, 14)) IrAFotograma(p, n + 1);
        var v = Valor(p, lt);
        float y = 140;
        float s = Fila(ref y, "Tamaño", v.s, .08f, 3, "0.00");
        float g = Fila(ref y, "Giro", v.g, -180, 180, "0");
        float a = Fila(ref y, "Opacidad", v.a, 0, 1, "0.00");
        if (Mathf.Abs(s - v.s) > .001f || Mathf.Abs(g - v.g) > .01f || Mathf.Abs(a - v.a) > .001f) { var k = PonerClave(p, lt); k.s = s; k.g = g; k.a = a; refrescar = true; }
        if (Boton(new Rect(908, 290, 168, 30), p.suave ? "Movimiento: suave" : "Movimiento: a saltos", Amarillo, 13)) { p.suave = !p.suave; refrescar = true; }
        if (Boton(new Rect(1084, 290, 168, 30), "Quitar este punto", Blanco, 13, hayClave && n > 0)) { p.claves.RemoveAll(q => Mathf.Abs(q.t - lt) < .04f); refrescar = true; }
        if (Boton(new Rect(908, 326, 110, 30), "Voltear", Blanco, 13)) { p.volteada = !p.volteada; refrescar = true; }
        Recurso r;
        if (recursos.TryGetValue(p.rec, out r) && r.tipo == 0)
        {
            if (Boton(new Rect(1024, 326, 228, 30), p.fijo ? "Video: congelado" : "Video: en movimiento", Turquesa, 13)) { p.fijo = !p.fijo; refrescar = true; }
            Escribir(new Rect(908, 358, 90, 22), "Desde " + p.desde.ToString("0.0"), 13, Morado, TextAnchor.MiddleLeft, true);
            float d = Deslizar(new Rect(1008, 359, 240, 20), p.desde, 0, Mathf.Max(0, r.dur - .1f));
            if (Mathf.Abs(d - p.desde) > .001f) { p.desde = d; refrescar = true; }
        }
    }

    // ---------- recortar ----------
    Recurso recortando; float recorteT; bool recorteRect, trazando;
    readonly List<float> trazo = new List<float>();
    RenderTexture recorteVista; string recorteVisto = "";

    void EmpezarRecorte(Recurso r)
    {
        PararTodo(); recortando = r; recorteT = r.tipo == 0 ? r.dur * .4f : 0; trazo.Clear(); trazando = false; recorteVisto = "";
        GUIUtility.keyboardControl = 0;
    }

    void PantallaRecorte()
    {
        var ev = Event.current;
        var r = recortando;
        Panel(new Rect(16, 10, 1248, 694));
        Titulo(new Rect(40, 22, 600, 44), "Recortar", 32, Amarillo, TextAnchor.MiddleLeft);
        Reloj(new Rect(1150, 22, 100, 42));
        var vr = new Rect(40, 78, 960, 540);
        if (recorteVista == null) recorteVista = Lienzo(960, 540);
        var k = r.id + recorteT.ToString("0.00");
        if (ev.type == EventType.Repaint && (k != recorteVisto || !recorteVista.IsCreated())) { Filmar(r, recorteT, recorteVista); recorteVisto = k; }
        GUI.DrawTexture(vr, recorteVista);

        var m = new Vector2(Mathf.Clamp01((ev.mousePosition.x - vr.x) / vr.width), Mathf.Clamp01((ev.mousePosition.y - vr.y) / vr.height));
        if (ev.type == EventType.MouseDown && ev.button == 0 && vr.Contains(ev.mousePosition)) { trazo.Clear(); trazo.Add(m.x); trazo.Add(m.y); trazando = true; ev.Use(); }
        if (trazando && ev.type == EventType.MouseDrag)
        {
            if (recorteRect)
            {
                float ax = trazo[0], ay = trazo[1];
                trazo.Clear(); trazo.AddRange(new[] { ax, ay, m.x, ay, m.x, m.y, ax, m.y });
            }
            else if (trazo.Count < 240 && Vector2.Distance(m, new Vector2(trazo[trazo.Count - 2], trazo[trazo.Count - 1])) > .008f) { trazo.Add(m.x); trazo.Add(m.y); }
            ev.Use();
        }
        if (ev.rawType == EventType.MouseUp) trazando = false;

        if (ev.type == EventType.Repaint)
            for (int i = 0; i + 1 < trazo.Count; i += 2)
            {
                int j = (i + 2) % trazo.Count;
                var a = new Vector2(vr.x + trazo[i] * vr.width, vr.y + trazo[i + 1] * vr.height);
                var b = new Vector2(vr.x + trazo[j] * vr.width, vr.y + trazo[j + 1] * vr.height);
                int pasos = 1 + (int)(Vector2.Distance(a, b) / 6);
                for (int q = 0; q < pasos; q++)
                {
                    var c = Vector2.Lerp(a, b, q / (float)pasos);
                    Icono(new Rect(c.x - 4, c.y - 4, 8, 8), tDisco, Tinta); Icono(new Rect(c.x - 2.5f, c.y - 2.5f, 5, 5), tDisco, Amarillo);
                }
            }

        if (r.tipo == 0)
        {
            Escribir(new Rect(40, 626, 300, 20), "Momento del video: " + recorteT.ToString("0.0") + " s", 15, Morado, TextAnchor.MiddleLeft, true);
            recorteT = Deslizar(new Rect(40, 654, 940, 22), recorteT, 0, Mathf.Max(0, r.dur - .1f), Turquesa);
        }
        else Escribir(new Rect(40, 634, 940, 40), "Dibuja el contorno de lo que quieres recortar", 18, Morado);

        Escribir(new Rect(1024, 90, 220, 80), "Arrastra sobre la imagen para marcar el recorte", 17);
        if (Boton(new Rect(1024, 186, 220, 46), recorteRect ? "Forma: rectángulo" : "Forma: a mano", Blanco, 17)) { recorteRect = !recorteRect; trazo.Clear(); }
        if (Boton(new Rect(1024, 242, 220, 46), "Borrar trazo", Blanco, 17, trazo.Count > 0)) trazo.Clear();
        bool listo = trazo.Count >= 6;
        if (Boton(new Rect(1024, 330, 220, 64), r.tipo == 0 ? "Recortar congelado" : "Recortar", Turquesa, 19, listo)) { AgregarPieza(r, new List<float>(trazo), recorteT, true); recortando = null; return; }
        if (r.tipo == 0 && Boton(new Rect(1024, 406, 220, 64), "Recortar en movimiento", Azul, 18, listo)) { AgregarPieza(r, new List<float>(trazo), recorteT, false); recortando = null; return; }
        if (Boton(new Rect(1024, 554, 220, 52), "Cancelar", Rojo, 20)) recortando = null;
    }

    // ---------- sonido: tono y volumen dibujado ----------
    static bool Plana(Sonido s) => !s.lejos && s.desde <= 0 && s.hasta <= 0 && s.curva.All(v => v > .99f);

    static float Curva(List<float> c, float f)
    {
        if (c.Count == 0) return 1;
        float x = Mathf.Clamp01(f) * (c.Count - 1);
        int i = (int)x;
        return Mathf.Lerp(c[i], c[Mathf.Min(c.Count - 1, i + 1)], x - i);
    }

    readonly Dictionary<string, AudioClip> procesados = new Dictionary<string, AudioClip>();

    // el clip del sonido con la curva de volumen aplicada (y apagado si suena lejos)
    AudioClip Procesado(Sonido s)
    {
        Recurso r = null;
        if (s.sfx < 0 && !recursos.TryGetValue(s.rec, out r)) return null;
        var sb = new StringBuilder(s.sfx >= 0 ? "s" + s.sfx : "r" + s.rec).Append(s.lejos ? "L" : "").Append(':').Append(s.desde.ToString("0.00")).Append('-').Append(s.hasta.ToString("0.00"));
        foreach (var v in s.curva) sb.Append(',').Append(v.ToString("0.00"));
        AudioClip c;
        if (procesados.TryGetValue(sb.ToString(), out c)) return c;

        float[] d; int hz = 22050;
        if (r != null && r.toques.Count > 0)
        {
            d = new float[(int)(Mathf.Max(.1f, r.dur) * hz)];
            foreach (var q in r.toques)
            {
                var e = efectos[q.s % efectos.Length];
                var m = new float[e.samples]; e.GetData(m, 0);
                for (int i = 0, o = (int)(q.t * hz); i < m.Length && o < d.Length; i++, o++) d[o] += m[i];
            }
        }
        else
        {
            var e = s.sfx >= 0 ? efectos[s.sfx % efectos.Length] : r.datos != "" ? Voz(r) : null;
            if (e == null) return null;
            d = new float[e.samples]; e.GetData(d, 0); hz = e.frequency;
        }
        // solo la parte elegida
        int a = Mathf.Clamp((int)(s.desde * hz), 0, d.Length - 1), b = s.hasta > 0 ? Mathf.Clamp((int)(s.hasta * hz), a + 1, d.Length) : d.Length;
        if (a > 0 || b < d.Length) { var parte = new float[b - a]; Array.Copy(d, a, parte, 0, b - a); d = parte; }
        float suave = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float g = Curva(s.curva, i / (float)Mathf.Max(1, d.Length - 1));
            float x = d[i];
            if (s.lejos) { suave += Mathf.Lerp(.07f, 1, g * g) * (x - suave); x = suave; }
            d[i] = Mathf.Clamp(x * g, -1, 1);
        }
        c = AudioClip.Create("mezclado", d.Length, 1, hz, false); c.SetData(d, 0);
        if (procesados.Count > 40) { foreach (var v in procesados.Values) Destroy(v); procesados.Clear(); }
        return procesados[sb.ToString()] = c;
    }

    int barraAnterior = -1;

    static List<float> Forma24(Func<float, float> f) => Enumerable.Range(0, Barras).Select(i => f(i / (float)(Barras - 1))).ToList();

    float LargoFuente(Sonido s)
    {
        Recurso r;
        return s.sfx >= 0 ? DurEfecto[s.sfx] : recursos.TryGetValue(s.rec, out r) ? r.dur : 1;
    }
    float LargoSonido(Sonido s) => Mathf.Max(.05f, (s.hasta > 0 ? s.hasta : LargoFuente(s)) - s.desde);

    int puntaRecorte = -1;

    // barra con dos puntas: desde donde y hasta donde suena
    void RecorteDeSonido(ref float y, Sonido s)
    {
        float total = Mathf.Max(.1f, LargoFuente(s)), de = s.desde, a = s.hasta > 0 ? s.hasta : total;
        Escribir(new Rect(910, y, 220, 20), "Recortar (mueve las puntas)", 14, Morado, TextAnchor.MiddleLeft, true);
        Escribir(new Rect(1120, y, 130, 20), de.ToString("0.0") + " a " + a.ToString("0.0") + " s", 14, Tinta, TextAnchor.MiddleRight);
        var g = new Rect(920, y + 24, 320, 16);
        Plano(g, Gris, 6, 2);
        float x0 = g.x + g.width * de / total, x1 = g.x + g.width * a / total;
        Tinte(new Rect(x0, g.y + 2, x1 - x0, g.height - 4), Turquesa);
        Icono(new Rect(x0 - 10, g.y - 2, 20, 20), tDisco, Tinta); Icono(new Rect(x1 - 10, g.y - 2, 20, 20), tDisco, Rojo);
        var ev = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        float m = Mathf.Clamp01((ev.mousePosition.x - g.x) / g.width) * total;
        if (ev.type == EventType.MouseDown && new Rect(g.x - 10, g.y - 6, g.width + 20, g.height + 12).Contains(ev.mousePosition))
        {
            GUIUtility.hotControl = id; puntaRecorte = Mathf.Abs(m - de) <= Mathf.Abs(m - a) ? 0 : 1;
        }
        if (GUIUtility.hotControl == id && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
        {
            if (puntaRecorte == 0) s.desde = Mathf.Clamp(m, 0, a - .1f);
            else s.hasta = m >= total - .02f ? 0 : Mathf.Max(de + .1f, m);
            PararTodo(); ev.Use();
        }
        if (GUIUtility.hotControl == id && ev.rawType == EventType.MouseUp) GUIUtility.hotControl = 0;
        y += 48;
    }

    // parte en dos el bloque elegido donde esta el cursor, para poder borrar un pedazo
    void Cortar()
    {
        PararTodo();
        var (ini, dur) = Tramo(selPista, selI);
        float lt = cursorT - ini;
        if (lt < .15f || lt > dur - .15f) { Aviso("Pon la línea roja dentro del bloque, donde quieras cortar."); return; }
        if (selPista == 0)
        {
            var e = proy.escenas[selI];
            var b = JsonUtility.FromJson<Escena>(JsonUtility.ToJson(e));
            e.dur = lt; b.dur = dur - lt; b.desde = e.desde + lt * e.vel;
            proy.escenas.Insert(selI + 1, b);
        }
        else
        {
            var s = proy.sonidos[selI];
            var b = JsonUtility.FromJson<Sonido>(JsonUtility.ToJson(s));
            float corte = s.desde + lt * s.tono, k = lt / dur;
            if (s.curva.Count == Barras)
            {
                var c = s.curva;
                s.curva = Forma24(f => Curva(c, f * k)); b.curva = Forma24(f => Curva(c, k + f * (1 - k)));
            }
            s.hasta = corte; b.desde = corte; b.inicio = cursorT;
            proy.sonidos.Insert(selI + 1, b);
        }
        selI++; refrescar = true;
    }

    void PropiedadesSonido(Sonido s, float fin)
    {
        float y = 76;
        RecorteDeSonido(ref y, s);
        s.vol = Fila(ref y, "Volumen general", s.vol, 0, 1);
        float tono = Mathf.Log(s.tono, 2);
        float n = Fila(ref y, tono < -.05f ? "Tono: más grave" : tono > .05f ? "Tono: más agudo" : "Tono: normal (grave ← → agudo)", tono, -1, 1, "+0.00;-0.00;0");
        s.tono = Mathf.Abs(n) < .05f ? 1 : Mathf.Pow(2, n);

        Escribir(new Rect(910, y, 340, 20), "Volumen por fotogramas (pinta las barras)", 14, Morado, TextAnchor.MiddleLeft, true);
        var g = new Rect(912, y + 22, 336, 80);
        Plano(new Rect(g.x - 4, g.y - 4, g.width + 8, g.height + 8), Blanco, 8, 2);
        float ancho = g.width / Barras;
        for (int i = 0; i < Barras; i++)
        {
            float v = s.curva.Count == Barras ? s.curva[i] : 1;
            Tinte(new Rect(g.x + i * ancho + 1, g.yMax - Mathf.Max(2, v * g.height), ancho - 2, Mathf.Max(2, v * g.height)), Azul);
        }
        var ev = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if (ev.type == EventType.MouseDown && g.Contains(ev.mousePosition)) { GUIUtility.hotControl = id; barraAnterior = -1; }
        if (GUIUtility.hotControl == id && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
        {
            if (s.curva.Count != Barras) s.curva = Forma24(f => 1);
            int i = Mathf.Clamp((int)((ev.mousePosition.x - g.x) / ancho), 0, Barras - 1);
            float v = Mathf.Clamp01((g.yMax - ev.mousePosition.y) / g.height);
            int de = barraAnterior < 0 ? i : barraAnterior;
            // rellena las barras que el raton salto
            for (int k = Mathf.Min(de, i); k <= Mathf.Max(de, i); k++) s.curva[k] = de == i ? v : Mathf.Lerp(s.curva[de], v, (k - de) / (float)(i - de));
            s.curva[i] = v; barraAnterior = i; ev.Use();
        }
        if (GUIUtility.hotControl == id && ev.rawType == EventType.MouseUp) GUIUtility.hotControl = 0;

        y += 112;
        if (Boton(new Rect(908, y, 82, 26), "Parejo", Blanco, 12)) s.curva = new List<float>();
        if (Boton(new Rect(995, y, 82, 26), "Aparece", Blanco, 12)) s.curva = Forma24(f => f);
        if (Boton(new Rect(1082, y, 82, 26), "Se aleja", Blanco, 12)) { s.curva = Forma24(f => Mathf.Lerp(1, .08f, f)); s.lejos = true; }
        if (Boton(new Rect(1169, y, 82, 26), "Se acerca", Blanco, 12)) { s.curva = Forma24(f => Mathf.Lerp(.08f, 1, f)); s.lejos = true; }
        if (Boton(new Rect(908, y + 30, 343, 24), s.lejos ? "Al bajar suena lejano: SÍ" : "Al bajar suena lejano: NO", s.lejos ? Turquesa : Blanco, 12)) s.lejos = !s.lejos;
    }
}
