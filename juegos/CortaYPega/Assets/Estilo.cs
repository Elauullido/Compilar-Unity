using System;
using System.Collections.Generic;
using UnityEngine;

// Kit de interfaz sobre un lienzo de 1280x720: paneles de caricatura, botones, deslizadores
public partial class Juego
{
    static readonly Color Tinta = Forma.Hex(0x2a1433), Crema = Forma.Hex(0xfff3d6), Rojo = Forma.Hex(0xd92d4e), Amarillo = Forma.Hex(0xffc93c),
        Turquesa = Forma.Hex(0x1fc8b4), Azul = Forma.Hex(0x4f7cff), Blanco = Color.white, Morado = Forma.Hex(0x6b3fa0), Gris = Forma.Hex(0xcfc4dd);

    Font fTitulo, fTexto;
    Texture2D tPunto, tDisco, tEstrella, tCortina, tVolado;
    readonly Dictionary<string, GUIStyle> estilos = new Dictionary<string, GUIStyle>();
    readonly Dictionary<int, float> alzas = new Dictionary<int, float>();
    float escala = 1; Vector2 margen;

    static Texture2D Pintar(int w, int h, Func<int, int, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
        t.SetPixels(px); t.Apply();
        return t;
    }

    void CrearEstilo()
    {
        fTitulo = Resources.Load<Font>("Fuentes/Titulo");
        fTexto = Resources.Load<Font>("Fuentes/Texto");
        tPunto = Pintar(2, 2, (x, y) => Color.white);
        tDisco = Pintar(64, 64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(31.5f - Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)))));
        tEstrella = Pintar(64, 64, (x, y) =>
        {
            var p = new Vector2(x - 31.5f, y - 31.5f);
            float a = Mathf.Atan2(p.x, p.y), s = Mathf.PI * 2 / 5, b = Mathf.Abs(Mathf.Repeat(a + s / 2, s) - s / 2);
            var q = new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * p.magnitude;
            var v0 = new Vector2(31, 0); var v1 = new Vector2(Mathf.Cos(s / 2), Mathf.Sin(s / 2)) * 15;
            var e = v1 - v0; var d = q - v0;
            return new Color(1, 1, 1, Mathf.Clamp01((e.x * d.y - e.y * d.x) / e.magnitude));
        });
        tCortina = Pintar(96, 4, (x, y) => { float k = Mathf.Sin(x / 96f * Mathf.PI * 2 * 2) * .5f + .5f; return Color.Lerp(Forma.Hex(0x7a0f2b), Forma.Hex(0xd02d52), k); });
        tVolado = Pintar(128, 64, (x, y) => { float borde = 22 - Mathf.Sin(x / 128f * Mathf.PI) * 20; float k = Mathf.Sin(x / 128f * Mathf.PI * 4) * .5f + .5f; return y < borde ? Color.clear : y < borde + 6 ? Forma.Hex(0xffc93c) : Color.Lerp(Forma.Hex(0x8d1232), Forma.Hex(0xc4264a), k); });
    }

    // caja redondeada con borde oscuro y sombra, estirable sin deformarse
    GUIStyle Caja(Color fondo, int radio, int borde, int sombra)
    {
        string k = ColorUtility.ToHtmlStringRGBA(fondo) + radio + "_" + borde + "_" + sombra;
        GUIStyle s;
        if (estilos.TryGetValue(k, out s) && s.normal.background != null) return s;
        int lado = radio * 2 + 4, alto = lado + sombra;
        float D(float x, float y) // distancia al borde, positiva adentro
        {
            float qx = Mathf.Abs(x - lado / 2f) - (lado / 2f - radio), qy = Mathf.Abs(y - lado / 2f) - (lado / 2f - radio);
            return radio - new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude - Mathf.Min(Mathf.Max(qx, qy), 0);
        }
        var t = Pintar(lado, alto, (x, y) =>
        {
            float arriba = alto - y - .5f; // desde arriba
            float d = D(x + .5f, arriba);
            float a = Mathf.Clamp01(d + .5f);
            var c = d < borde ? new Color(Tinta.r, Tinta.g, Tinta.b, borde > 0 ? 1 : fondo.a) : fondo;
            if (borde == 0) c = fondo;
            c.a *= a;
            if (sombra > 0 && a < 1)
            {
                float sa = Mathf.Clamp01(D(x + .5f, arriba - sombra) + .5f) * .85f;
                float total = c.a + sa * (1 - c.a);
                if (total > 0) c = new Color((c.r * c.a + Tinta.r * sa * (1 - c.a)) / total, (c.g * c.a + Tinta.g * sa * (1 - c.a)) / total, (c.b * c.a + Tinta.b * sa * (1 - c.a)) / total, total);
            }
            return c;
        });
        s = new GUIStyle { border = new RectOffset(radio + 1, radio + 1, radio + 1, radio + 1 + sombra) };
        s.normal.background = t;
        return estilos[k] = s;
    }

    void Panel(Rect r, Color? c = null, int radio = 18)
    {
        if (Event.current.type == EventType.Repaint) Caja(c ?? Crema, radio, 4, 7).Draw(new Rect(r.x, r.y, r.width, r.height + 7), false, false, false, false);
    }
    void Plano(Rect r, Color c, int radio = 8, int borde = 0)
    {
        if (Event.current.type == EventType.Repaint) Caja(c, Mathf.Min(radio, (int)(Mathf.Min(r.width, r.height) / 2) - 1), borde, 0).Draw(r, false, false, false, false);
    }
    void Tinte(Rect r, Color c) { var a = GUI.color; GUI.color = c; GUI.DrawTexture(r, tPunto); GUI.color = a; }
    void Icono(Rect r, Texture2D t, Color c) { var a = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = a; }

    GUIStyle EstiloTexto(int tam, TextAnchor ancla, bool titulo, bool envolver)
    {
        string k = "t" + tam + (int)ancla + (titulo ? "T" : "") + (envolver ? "w" : "");
        GUIStyle s;
        if (estilos.TryGetValue(k, out s)) return s;
        s = new GUIStyle { font = titulo ? fTitulo : fTexto, fontSize = tam, alignment = ancla, wordWrap = envolver, clipping = TextClipping.Clip, richText = false };
        return estilos[k] = s;
    }

    void Escribir(Rect r, string s, int tam = 20, Color? c = null, TextAnchor ancla = TextAnchor.MiddleCenter, bool titulo = false, bool envolver = true)
    {
        var e = EstiloTexto(tam, ancla, titulo, envolver);
        e.normal.textColor = c ?? Tinta;
        GUI.Label(r, s, e);
    }

    void Titulo(Rect r, string s, int tam, Color c, TextAnchor ancla = TextAnchor.MiddleCenter)
    {
        var e = EstiloTexto(tam, ancla, true, false); e.clipping = TextClipping.Overflow;
        float g = Mathf.Max(2, tam / 16f);
        e.normal.textColor = Tinta;
        for (int i = 0; i < 12; i++) GUI.Label(new Rect(r.x + Mathf.Cos(i * .524f) * g, r.y + Mathf.Sin(i * .524f) * g, r.width, r.height), s, e);
        GUI.Label(new Rect(r.x, r.y + g * 2, r.width, r.height), s, e);
        e.normal.textColor = c; GUI.Label(r, s, e);
    }

    bool Boton(Rect r, string s, Color? color = null, int tam = 20, bool activo = true, bool marcado = false)
    {
        var c = color ?? Amarillo;
        if (!activo) c = Gris;
        var ev = Event.current;
        bool sobre = activo && r.Contains(ev.mousePosition);
        int id = (int)(r.x * 7 + r.y * 131 + r.width * 17) + s.GetHashCode();
        float alza;
        alzas.TryGetValue(id, out alza);
        if (ev.type == EventType.Repaint) { alza = Mathf.MoveTowards(alza, sobre ? (Input.GetMouseButton(0) ? -3 : 3) : 0, 40 * Time.unscaledDeltaTime); alzas[id] = alza; }
        var d = new Rect(r.x, r.y - alza, r.width, r.height);
        if (marcado && ev.type == EventType.Repaint) Caja(Azul, 16, 0, 0).Draw(new Rect(d.x - 5, d.y - 5, d.width + 10, d.height + 14), false, false, false, false);
        if (ev.type == EventType.Repaint) Caja(sobre ? Color.Lerp(c, Color.white, .22f) : c, 12, 3, 5).Draw(new Rect(d.x, d.y, d.width, d.height + 5), false, false, false, false);
        float luz = c.r * .3f + c.g * .59f + c.b * .11f;
        Escribir(new Rect(d.x + 4, d.y, d.width - 8, d.height), s, tam, luz < .5f ? Blanco : Tinta, TextAnchor.MiddleCenter, true);
        if (activo && ev.type == EventType.MouseDown && ev.button == 0 && r.Contains(ev.mousePosition)) { ev.Use(); GUIUtility.keyboardControl = 0; Sonar(efectos[0], .12f, 2.4f); return true; }
        return false;
    }

    string Campo(Rect r, string v, int largo, int tam = 22, string pista = "")
    {
        Plano(r, Blanco, 12, 3);
        var e = EstiloTexto(tam, TextAnchor.MiddleLeft, false, false);
        e.normal.textColor = e.focused.textColor = e.hover.textColor = e.active.textColor = Tinta;
        GUI.skin.settings.cursorColor = Tinta;
        var dentro = new Rect(r.x + 14, r.y + 2, r.width - 28, r.height - 4);
        v = GUI.TextField(dentro, v, largo, e);
        if (v == "" && pista != "") Escribir(dentro, pista, tam, new Color(Tinta.r, Tinta.g, Tinta.b, .4f), TextAnchor.MiddleLeft, false, false);
        return v;
    }

    readonly Dictionary<int, bool> tirando = new Dictionary<int, bool>();
    float Deslizar(Rect r, float v, float min, float max, Color? c = null)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var ev = Event.current;
        if (ev.type == EventType.MouseDown && new Rect(r.x - 6, r.y - 4, r.width + 12, r.height + 8).Contains(ev.mousePosition)) { GUIUtility.hotControl = id; ev.Use(); }
        if (GUIUtility.hotControl == id)
        {
            if (ev.type == EventType.MouseDrag || ev.type == EventType.Used || ev.type == EventType.MouseDown) v = Mathf.Lerp(min, max, (ev.mousePosition.x - r.x) / r.width);
            if (ev.type == EventType.MouseDrag) ev.Use();
            if (ev.type == EventType.MouseUp) { GUIUtility.hotControl = 0; ev.Use(); }
        }
        float k = max > min ? Mathf.Clamp01((v - min) / (max - min)) : 0;
        var barra = new Rect(r.x, r.center.y - 6, r.width, 12);
        Plano(barra, Blanco, 6, 2);
        if (k > .02f) Plano(new Rect(barra.x, barra.y, barra.width * k, 12), c ?? Rojo, 6, 2);
        Icono(new Rect(r.x + r.width * k - 12, r.center.y - 12, 24, 24), tDisco, Tinta);
        Icono(new Rect(r.x + r.width * k - 8, r.center.y - 8, 16, 16), tDisco, c ?? Rojo);
        return Mathf.Clamp(v, min, max);
    }

    // etiqueta + flechas para elegir de una lista
    int Selector(Rect r, string etiqueta, string[] opciones, int i, bool activo = true)
    {
        Escribir(new Rect(r.x, r.y, r.width, 22), etiqueta, 15, Morado, TextAnchor.MiddleLeft, true);
        var fila = new Rect(r.x, r.y + 24, r.width, r.height - 24);
        Plano(fila, Blanco, 12, 3);
        Escribir(new Rect(fila.x + 34, fila.y, fila.width - 68, fila.height), opciones[Mathf.Clamp(i, 0, opciones.Length - 1)], 18);
        if (activo)
        {
            if (Boton(new Rect(fila.x + 3, fila.y + 3, 32, fila.height - 9), "<", Amarillo, 18)) i = (i + opciones.Length - 1) % opciones.Length;
            if (Boton(new Rect(fila.xMax - 35, fila.y + 3, 32, fila.height - 9), ">", Amarillo, 18)) i = (i + 1) % opciones.Length;
        }
        return i;
    }

    void Avatar(Rect r, Jugador j)
    {
        Icono(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), tDisco, Tinta);
        if (j.foto != null) GUI.DrawTexture(r, j.foto, ScaleMode.StretchToFill, true, 0, Color.white, 0, r.width / 2);
        else
        {
            Icono(r, tDisco, Colores[j.color % 8]);
            Escribir(r, j.nombre.Length > 0 ? j.nombre.Substring(0, 1).ToUpper() : "?", (int)(r.height * .55f), Blanco, TextAnchor.MiddleCenter, true);
        }
    }

    void Cortinas(float ancho = 70)
    {
        float W = Screen.width / escala, H = Screen.height / escala;
        var izq = -margen.x / escala; var arr = -margen.y / escala;
        GUI.DrawTextureWithTexCoords(new Rect(izq, arr, ancho, H), tCortina, new Rect(0, 0, ancho / 96f, 1));
        GUI.DrawTextureWithTexCoords(new Rect(izq + W - ancho, arr, ancho, H), tCortina, new Rect(0, 0, ancho / 96f, 1));
        for (float x = izq; x < izq + W; x += 128) GUI.DrawTexture(new Rect(x, arr, 128, 46), tVolado);
    }

    void FondoTeatro()
    {
        float W = Screen.width / escala, H = Screen.height / escala;
        var r = new Rect(-margen.x / escala, -margen.y / escala, W, H);
        Tinte(r, Forma.Hex(0x3a1a52));
        var a = GUI.color; GUI.color = new Color(1, 1, 1, .05f);
        float d = Time.unscaledTime * 20 % 80;
        for (float y = r.y - 80 + d; y < r.yMax; y += 80)
            for (float x = r.x - 80 + d; x < r.xMax; x += 80) GUI.DrawTexture(new Rect(x + (((int)((y - d) / 80)) % 2) * 40, y, 26, 26), tEstrella);
        GUI.color = a;
    }
}
