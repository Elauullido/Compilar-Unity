using System;
using System.Collections.Generic;
using UnityEngine;

// El "kit" de interfaz: letras, colores, formas suaves, iconos y controles animados
public partial class Juego
{
    static readonly Color Tinta = Hex(0x17102b), Noche = Hex(0x251a42), Uva = Hex(0x37285e), Crema = Hex(0xfff4dc), Apagado = Hex(0xb9a9df);
    static readonly Color Lima = Hex(0x78d63a), Rosa = Hex(0xff5c93), Cielo = Hex(0x2fb6f5), Dorado = Hex(0xffc22e), Morado = Hex(0x9a66f5), Rojo = Hex(0xf0524a), Gris = Hex(0x5f5484), Naranja = Hex(0xff8f2b);

    static Font fTitulo, fTexto;
    static Texture2D tRedondo, tSuave, tCirculo, tDegradado, tLado, tFranjas;
    static readonly Texture2D[] dibujos = new Texture2D[16];
    static Texture2D cursorT;
    enum Ico { Jugar, Mundo, Engranaje, Puerta, Carro, Ciudad, Flecha, Atras, Pausa, Moneda, Mochila, Reloj, Candado, Girar, Equis, Gota }

    readonly Dictionary<int, GUIStyle> estilos = new Dictionary<int, GUIStyle>();
    readonly Dictionary<int, float> animados = new Dictionary<int, float>();
    int encima;

    // ---------- Recursos ----------
    static Texture2D Pintar(int w, int h, Func<float, float, Color> f, bool mip = true)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, mip) { wrapMode = TextureWrapMode.Clamp, filterMode = mip ? FilterMode.Trilinear : FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) px[y * w + x] = f((x + 0.5f) / w, 1 - (y + 0.5f) / h);
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    void CrearEstilo()
    {
        if (tRedondo != null) return;
        fTitulo = Resources.Load<Font>("Fuentes/Titulo");
        fTexto = Resources.Load<Font>("Fuentes/Texto");
        tRedondo = Pintar(128, 128, (u, v) => new Color(1, 1, 1, Mathf.Clamp01(64 - new Vector2(u * 128 - 64, v * 128 - 64).magnitude)));
        tCirculo = tRedondo;
        tSuave = Pintar(128, 128, (u, v) => { float a = Mathf.Clamp01(1 - new Vector2(u * 2 - 1, v * 2 - 1).magnitude); return new Color(1, 1, 1, a * a * (3 - 2 * a)); });
        tDegradado = Pintar(4, 64, (u, v) => new Color(1, 1, 1, v), false);
        tLado = Pintar(64, 4, (u, v) => new Color(1, 1, 1, Mathf.Pow(1 - u, 1.4f)), false);
        tFranjas = Pintar(64, 64, (u, v) => new Color(1, 1, 1, Mathf.Repeat((u + v) * 4, 1) < 0.5f ? 0.22f : 0), false);
        tFranjas.wrapMode = TextureWrapMode.Repeat;
        for (int i = 0; i < dibujos.Length; i++) dibujos[i] = Dibujo((Ico)i);
        // Puntero propio, con borde oscuro
        cursorT = Pintar(32, 32, (u, v) =>
        {
            var p = new Vector2(u, v);
            if (Dentro(p, 0.1f, 0.06f, 0.1f, 0.78f, 0.3f, 0.6f, 0.45f, 0.93f, 0.62f, 0.85f, 0.47f, 0.54f, 0.74f, 0.54f)) return Crema;
            for (int k = 0; k < 8; k++)
                if (Dentro(p + new Vector2(Mathf.Cos(k * 0.785f), Mathf.Sin(k * 0.785f)) * 0.07f, 0.1f, 0.06f, 0.1f, 0.78f, 0.3f, 0.6f, 0.45f, 0.93f, 0.62f, 0.85f, 0.47f, 0.54f, 0.74f, 0.54f)) return Tinta;
            return Color.clear;
        }, false);
        if (!Application.isMobilePlatform) Cursor.SetCursor(cursorT, new Vector2(3, 2), CursorMode.Auto);
    }

    static bool Dentro(Vector2 p, params float[] q)
    {
        bool d = false;
        for (int i = 0, j = q.Length - 2; i < q.Length; j = i, i += 2)
            if (q[i + 1] > p.y != q[j + 1] > p.y && p.x < (q[j] - q[i]) * (p.y - q[i + 1]) / (q[j + 1] - q[i + 1]) + q[i]) d = !d;
        return d;
    }
    static bool Disco(Vector2 p, float x, float y, float r) => (p - new Vector2(x, y)).sqrMagnitude < r * r;
    static bool Rec(Vector2 p, float x0, float y0, float x1, float y1) => p.x > x0 && p.x < x1 && p.y > y0 && p.y < y1;

    // Iconos dibujados por formula (coordenadas de 0 a 1, origen arriba a la izquierda)
    static bool Forma(Ico i, Vector2 p)
    {
        var c = p - new Vector2(0.5f, 0.5f);
        float r = c.magnitude, a = Mathf.Atan2(c.y, c.x);
        switch (i)
        {
            case Ico.Jugar: return Dentro(p, 0.24f, 0.12f, 0.88f, 0.5f, 0.24f, 0.88f);
            case Ico.Mundo:
                if (r > 0.44f) return false;
                return r > 0.36f || Mathf.Abs(c.y) < 0.035f || Mathf.Abs(c.x) < 0.035f || Mathf.Abs(Mathf.Abs(c.y) - 0.21f) < 0.03f || Mathf.Abs(c.x * c.x / 0.044f + c.y * c.y / 0.17f - 1) < 0.18f;
            case Ico.Engranaje: return r > 0.15f && r < (Mathf.Cos(a * 8) > 0.2f ? 0.46f : 0.35f);
            case Ico.Puerta: return Rec(p, 0.14f, 0.1f, 0.54f, 0.9f) && !Disco(p, 0.44f, 0.52f, 0.05f) || Rec(p, 0.58f, 0.43f, 0.76f, 0.57f) || Dentro(p, 0.72f, 0.28f, 0.94f, 0.5f, 0.72f, 0.72f);
            case Ico.Carro: return Dentro(p, 0.22f, 0.26f, 0.92f, 0.26f, 0.8f, 0.62f, 0.32f, 0.62f) || Dentro(p, 0.06f, 0.12f, 0.24f, 0.12f, 0.36f, 0.66f, 0.82f, 0.66f, 0.82f, 0.74f, 0.29f, 0.74f, 0.17f, 0.2f, 0.06f, 0.2f) || Disco(p, 0.38f, 0.85f, 0.08f) || Disco(p, 0.74f, 0.85f, 0.08f);
            case Ico.Ciudad:
                if (Rec(p, 0.4f, 0.12f, 0.64f, 0.9f)) return !(Rec(p, 0.46f, 0.22f, 0.58f, 0.3f) || Rec(p, 0.46f, 0.38f, 0.58f, 0.46f) || Rec(p, 0.46f, 0.54f, 0.58f, 0.62f));
                if (Rec(p, 0.08f, 0.54f, 0.36f, 0.9f) || Dentro(p, 0.06f, 0.56f, 0.22f, 0.36f, 0.38f, 0.56f)) return !Rec(p, 0.17f, 0.68f, 0.27f, 0.9f);
                return Rec(p, 0.68f, 0.4f, 0.92f, 0.9f) && !Rec(p, 0.75f, 0.5f, 0.85f, 0.6f);
            case Ico.Flecha: return Rec(p, 0.12f, 0.37f, 0.58f, 0.63f) || Dentro(p, 0.5f, 0.14f, 0.9f, 0.5f, 0.5f, 0.86f);
            case Ico.Atras: return Rec(p, 0.42f, 0.37f, 0.88f, 0.63f) || Dentro(p, 0.5f, 0.14f, 0.1f, 0.5f, 0.5f, 0.86f);
            case Ico.Pausa: return Rec(p, 0.24f, 0.16f, 0.43f, 0.84f) || Rec(p, 0.57f, 0.16f, 0.76f, 0.84f);
            case Ico.Moneda:
                if (r < 0.46f && r > 0.37f) return true;
                var q = new float[20];
                for (int k = 0; k < 10; k++)
                {
                    float g = k * Mathf.PI / 5 - Mathf.PI / 2, l = k % 2 == 0 ? 0.29f : 0.13f;
                    q[k * 2] = 0.5f + Mathf.Cos(g) * l; q[k * 2 + 1] = 0.51f + Mathf.Sin(g) * l;
                }
                return Dentro(p, q);
            case Ico.Mochila: return (Rec(p, 0.2f, 0.34f, 0.8f, 0.82f) || Disco(p, 0.5f, 0.42f, 0.3f) && p.y < 0.42f || Disco(p, 0.3f, 0.82f, 0.1f) || Disco(p, 0.7f, 0.82f, 0.1f) || Rec(p, 0.3f, 0.82f, 0.7f, 0.92f) || Mathf.Abs((p - new Vector2(0.5f, 0.18f)).magnitude - 0.12f) < 0.035f && p.y < 0.18f) && !Rec(p, 0.32f, 0.54f, 0.68f, 0.6f);
            case Ico.Reloj: return r < 0.46f && r > 0.36f || Rec(p, 0.46f, 0.24f, 0.54f, 0.54f) || Rec(p, 0.46f, 0.46f, 0.7f, 0.54f);
            case Ico.Candado: return Rec(p, 0.2f, 0.45f, 0.8f, 0.9f) && !Disco(p, 0.5f, 0.63f, 0.07f) && !Rec(p, 0.47f, 0.63f, 0.53f, 0.78f) || p.y <= 0.45f && Mathf.Abs((p - new Vector2(0.5f, 0.34f)).magnitude - 0.2f) < 0.055f && p.y < 0.36f || Rec(p, 0.245f, 0.34f, 0.355f, 0.46f) || Rec(p, 0.645f, 0.34f, 0.755f, 0.46f);
            case Ico.Girar: return r > 0.26f && r < 0.4f && !(a > -1.3f && a < 0.1f) || Dentro(p, 0.62f, 0.4f, 0.98f, 0.4f, 0.8f, 0.64f);
            case Ico.Equis: return r < 0.46f && (Mathf.Abs(c.x - c.y) < 0.11f || Mathf.Abs(c.x + c.y) < 0.11f) && Mathf.Abs(c.x) < 0.3f;
            default: return Disco(p, 0.5f, 0.66f, 0.28f) || Dentro(p, 0.5f, 0.06f, 0.76f, 0.56f, 0.24f, 0.56f);
        }
    }

    static Texture2D Dibujo(Ico i) => Pintar(96, 96, (u, v) =>
    {
        int n = 0;
        for (int a = 0; a < 3; a++)
            for (int b = 0; b < 3; b++) if (Forma(i, new Vector2(u + (a - 1) / 288f, v + (b - 1) / 288f))) n++;
        return new Color(1, 1, 1, n / 9f);
    });

    // ---------- Formas ----------
    static Color Alfa(Color c, float a) { c.a *= a; return c; }
    static Color Claro(Color c, float k) { var r = Color.Lerp(c, Color.white, k); r.a = c.a; return r; }
    static Color Oscurecer(Color c, float k) { var r = Color.Lerp(c, Tinta, k); r.a = c.a; return r; }

    // Estira una textura por sus nueve trozos: las esquinas no se deforman
    static void Nueve(Rect r, Texture2D t, float borde, float uv)
    {
        if (Event.current.type != EventType.Repaint) return;
        float k = Screen.height / 720f;
        r = Rect.MinMaxRect(Mathf.Round(r.x * k) / k, Mathf.Round(r.y * k) / k, Mathf.Round(r.xMax * k) / k, Mathf.Round(r.yMax * k) / k);
        borde = Mathf.Floor(Mathf.Min(borde, Mathf.Min(r.width, r.height) / 2) * k) / k;
        float[] xs = { r.x, r.x + borde, r.xMax - borde, r.xMax }, ys = { r.y, r.y + borde, r.yMax - borde, r.yMax };
        float[] us = { 0, uv, 1 - uv, 1 }, vs = { 1, 1 - uv, uv, 0 };
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (xs[i + 1] - xs[i] <= 0 || ys[j + 1] - ys[j] <= 0) continue;
                GUI.DrawTextureWithTexCoords(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
            }
    }

    void Redondo(Rect r, Color c, float radio)
    {
        var antes = GUI.color;
        GUI.color = c * antes;
        Nueve(r, tRedondo, radio, 0.5f);
        GUI.color = antes;
    }

    void Imagen(Rect r, Texture t, Color c)
    {
        var antes = GUI.color;
        GUI.color = c * antes;
        GUI.DrawTexture(r, t);
        GUI.color = antes;
    }

    void Fondo(Rect r, Color c) => Imagen(r, Texture2D.whiteTexture, c);
    void Sombrita(Rect r, float a) { var antes = GUI.color; GUI.color = new Color(0, 0, 0, a) * antes; Nueve(r, tSuave, Mathf.Min(r.width, r.height) * 0.3f, 0.5f); GUI.color = antes; }
    void Dib(Ico i, Rect r, Color c) => Imagen(r, dibujos[(int)i], c);
    void Circulo(Vector2 centro, float radio, Color c) => Imagen(new Rect(centro.x - radio, centro.y - radio, radio * 2, radio * 2), tCirculo, c);

    // Tarjeta con sombra, borde grueso, brillo interior y degradado
    void Carta(Rect r, Color c, float radio = 22)
    {
        Sombrita(new Rect(r.x - 14, r.y - 6, r.width + 28, r.height + 28), 0.55f * c.a);
        Redondo(r, Alfa(Tinta, c.a), radio);
        var a = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6);
        Redondo(a, Alfa(Claro(c, 0.16f), c.a), radio - 3);
        var b = new Rect(a.x + 2, a.y + 2, a.width - 4, a.height - 4);
        Redondo(b, c, radio - 5);
        Imagen(new Rect(b.x + 6, b.y + b.height * 0.45f, b.width - 12, b.height * 0.55f - 6), tDegradado, new Color(0, 0, 0, 0.18f * c.a));
    }

    // ---------- Texto ----------
    GUIStyle Letra(int talla, TextAnchor ancla, bool titulo, bool envolver)
    {
        int k = talla * 100 + (int)ancla * 4 + (titulo ? 2 : 0) + (envolver ? 1 : 0);
        GUIStyle e;
        if (estilos.TryGetValue(k, out e)) return e;
        e = new GUIStyle { font = titulo ? fTitulo : fTexto, fontSize = talla, alignment = ancla, wordWrap = envolver, clipping = TextClipping.Overflow };
        return estilos[k] = e;
    }

    void Texto(Rect r, string s, int talla, Color c, TextAnchor ancla = TextAnchor.MiddleCenter, bool titulo = false, float borde = 0, bool envolver = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        var e = Letra(talla, ancla, titulo, envolver);
        float a = c.a * GUI.color.a;
        if (borde > 0)
        {
            e.normal.textColor = Alfa(Tinta, a);
            for (int i = 0; i < 12; i++)
                GUI.Label(new Rect(r.x + Mathf.Cos(i * 0.5236f) * borde, r.y + Mathf.Sin(i * 0.5236f) * borde, r.width, r.height), s, e);
            GUI.Label(new Rect(r.x, r.y + borde * 1.9f, r.width, r.height), s, e);
        }
        else
        {
            e.normal.textColor = new Color(0, 0, 0, 0.5f * a);
            GUI.Label(new Rect(r.x, r.y + 2, r.width, r.height), s, e);
        }
        e.normal.textColor = c;
        GUI.Label(r, s, e);
    }

    void Titular(Rect r, string s, int talla, Color c) => Texto(r, s, talla, c, TextAnchor.MiddleCenter, true, Mathf.Max(2, talla * 0.07f));

    // Cinta de titulo que sobresale del panel
    void Cintillo(float cx, float y, float ancho, string s, Color c, int talla = 40)
    {
        var r = new Rect(cx - ancho / 2, y, ancho, talla + 34);
        Carta(new Rect(r.x - 26, r.y + 14, 60, r.height - 14), Oscurecer(c, 0.35f), 12);
        Carta(new Rect(r.xMax - 34, r.y + 14, 60, r.height - 14), Oscurecer(c, 0.35f), 12);
        Carta(r, c, 20);
        Redondo(new Rect(r.x + 14, r.y + 8, r.width - 28, r.height * 0.3f), new Color(1, 1, 1, 0.18f), 10);
        Titular(new Rect(r.x, r.y - 2, r.width, r.height), s, talla, Crema);
    }

    // ---------- Controles ----------
    float Animar(int clave, bool activo)
    {
        float v;
        animados.TryGetValue(clave, out v);
        if (Event.current.type == EventType.Repaint) animados[clave] = v = Mathf.MoveTowards(v, activo ? 1 : 0, Time.unscaledDeltaTime * 9);
        return v;
    }

    bool Sobre(Rect r, bool activo)
    {
        bool s = activo && GUI.enabled && !tactil && r.Contains(Event.current.mousePosition);
        int k = (int)r.x * 1000 + (int)r.y;
        if (Event.current.type == EventType.Repaint)
        {
            if (s && encima != k) { encima = k; Sonar(sPop, 0.18f, 1.5f); }
            else if (!s && encima == k) encima = 0;
        }
        return s;
    }

    // Cuerpo de un boton con relieve; devuelve la cara donde dibujar el contenido
    Rect Relieve(Rect r, Color c, bool activo, float radio = 18)
    {
        bool sobre = Sobre(r, activo);
        float h = Animar((int)r.x * 977 + (int)r.y * 13 + (int)r.width, sobre);
        bool apretado = sobre && Input.GetMouseButton(0);
        if (!activo) c = Color.Lerp(c, Gris, 0.75f);
        var o = new Rect(r.x - h * 3, r.y - h * 2, r.width + h * 6, r.height + h * 3);
        float labio = Mathf.Clamp(r.height * 0.1f, 4, 9), baja = apretado ? labio - 2 : 0;
        Sombrita(new Rect(o.x - 8, o.y, o.width + 16, o.height + 18), 0.5f);
        Redondo(new Rect(o.x, o.y + baja, o.width, o.height - baja), h > 0 ? Color.Lerp(Tinta, Crema, h) : Tinta, radio);
        var cuerpo = new Rect(o.x + 3, o.y + 3 + baja, o.width - 6, o.height - 6 - baja);
        Redondo(cuerpo, Oscurecer(c, 0.38f), radio - 3);
        var cara = new Rect(cuerpo.x, cuerpo.y, cuerpo.width, cuerpo.height - (labio - baja));
        Redondo(cara, Claro(c, h * 0.14f), radio - 3);
        Redondo(new Rect(cara.x + 7, cara.y + 4, cara.width - 14, Mathf.Min(34, cara.height * 0.36f)), new Color(1, 1, 1, activo ? 0.22f : 0.08f), radio - 8);
        return cara;
    }

    bool Pulsado(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);

    bool Boton(Rect r, string texto, Color c, int icono = -1, bool activo = true)
    {
        var cara = Relieve(r, c, activo);
        int talla = Mathf.RoundToInt(Mathf.Min(32, r.height * 0.42f));
        float lado = r.height * 0.52f;
        var tinta = activo ? Crema : Apagado;
        if (icono >= 0 && texto == "") Dib((Ico)icono, new Rect(cara.center.x - lado / 2, cara.center.y - lado / 2, lado, lado), tinta);
        else if (icono >= 0)
        {
            var i = new Rect(cara.x + 18, cara.center.y - lado / 2, lado, lado);
            Dib((Ico)icono, new Rect(i.x, i.y + 3, lado, lado), Alfa(Tinta, 0.6f));
            Dib((Ico)icono, i, tinta);
            Texto(new Rect(i.xMax + 8, cara.y, cara.xMax - i.xMax - 16, cara.height), texto, talla, tinta, TextAnchor.MiddleCenter, true, 2);
        }
        else Texto(cara, texto, talla, tinta, TextAnchor.MiddleCenter, true, 2);
        bool b = Pulsado(r) && activo;
        if (b) Sonar(sPop, 0.5f, 0.9f);
        return b;
    }

    void Barra(Rect r, float k, Color c, bool franjas = false)
    {
        float radio = r.height / 2;
        Redondo(r, Tinta, radio);
        var d = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6);
        Redondo(d, Hex(0x3b2f5e), radio - 3);
        k = Mathf.Clamp01(k);
        if (k <= 0.005f) return;
        var l = new Rect(d.x, d.y, Mathf.Max(d.height, d.width * k), d.height);
        Redondo(l, c, radio - 3);
        if (franjas && Event.current.type == EventType.Repaint && l.width > d.height)
            GUI.DrawTextureWithTexCoords(new Rect(l.x + radio, l.y, l.width - radio * 2, l.height), tFranjas, new Rect(-Time.unscaledTime * 0.8f, 0, l.width / 40, l.height / 40));
        Redondo(new Rect(l.x + 4, l.y + 2, l.width - 8, l.height * 0.32f), new Color(1, 1, 1, 0.3f), l.height * 0.16f);
    }

    float Deslizador(Rect r, float v, float min, float max)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var e = Event.current;
        var zona = new Rect(r.x - 14, r.y - 8, r.width + 28, r.height + 16);
        if (e.type == EventType.MouseDown && zona.Contains(e.mousePosition)) { GUIUtility.hotControl = id; e.Use(); }
        if (GUIUtility.hotControl == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Used))
            v = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width));
        if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
        float k = Mathf.InverseLerp(min, max, v);
        Barra(new Rect(r.x, r.center.y - 8, r.width, 16), k, Lima);
        Circulo(new Vector2(r.x + r.width * k, r.center.y), 17, Tinta);
        Circulo(new Vector2(r.x + r.width * k, r.center.y), 13, Crema);
        Circulo(new Vector2(r.x + r.width * k, r.center.y), 5, Lima);
        return v;
    }

    // Selector con flechas: devuelve -1, 0 o 1
    int Selector(Rect r, string valor)
    {
        int d = 0;
        Redondo(r, Tinta, r.height / 2);
        Redondo(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Hex(0x3b2f5e), r.height / 2);
        Texto(r, valor, 21, Crema, TextAnchor.MiddleCenter, true);
        if (Boton(new Rect(r.x, r.y, r.height + 4, r.height), "", Morado, (int)Ico.Atras)) d = -1;
        if (Boton(new Rect(r.xMax - r.height - 4, r.y, r.height + 4, r.height), "", Morado, (int)Ico.Flecha)) d = 1;
        return d;
    }

    // Tecla dibujada, para las ayudas de teclado
    float Tecla(float x, float y, string t)
    {
        float w = Mathf.Max(30, 14 + t.Length * 11);
        Redondo(new Rect(x, y, w, 30), Tinta, 8);
        Redondo(new Rect(x + 2, y + 2, w - 4, 23), Crema, 6);
        Texto(new Rect(x, y - 1, w, 28), t, 16, Tinta, TextAnchor.MiddleCenter, true);
        return w;
    }
}
