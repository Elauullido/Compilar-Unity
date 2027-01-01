using UnityEngine;

// Estilo "sticker": bordes gruesos, sombras duras y colores fuertes. Lienzo de 1280x720.
public static class UI
{
    public static bool Oscuro = true;
    public static readonly Color Borde = C(0x160e28);
    public static readonly Color Coral = C(0xff4f6d), Menta = C(0x19d3b1), Sol = C(0xffc93c), Violeta = C(0x7c5cff), Cielo = C(0x3fb8ff), Blanco = Color.white;
    public static Color Tarjeta => Oscuro ? C(0x2b2052) : C(0xffffff);
    public static Color Tinta => Oscuro ? C(0xfdf9ff) : C(0x1f1538);
    public static Color Suave => Oscuro ? C(0xb7a9e0) : C(0x6f6291);
    public static Color Campo => Oscuro ? C(0x3d3070) : C(0xf0e9ff);

    static GUIStyle texto, campo;
    static Font titulo, normal;
    static Texture2D degradadoOscuro, degradadoClaro;

    public static Color C(int rgb, float a = 1) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);
    public static Color Alfa(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    public static void Caja(Rect r, Color c, float radio = 0) =>
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    public static Rect Crecer(Rect r, float n) => new Rect(r.x - n, r.y - n, r.width + n * 2, r.height + n * 2);

    // Forma con borde
    public static void Forma(Rect r, Color c, float radio, float borde = 4)
    {
        Caja(Crecer(r, borde), Borde, radio + borde);
        Caja(r, c, radio);
    }

    public static void Circulo(float x, float y, float radio, Color c) => Caja(new Rect(x - radio, y - radio, radio * 2, radio * 2), c, radio);
    public static void Bola(float x, float y, float radio, Color c, float borde = 4)
    {
        Circulo(x, y, radio + borde, Borde);
        Circulo(x, y, radio, c);
    }

    public static void Panel(Rect r, Color? color = null, float radio = 26)
    {
        Caja(new Rect(r.x - 4, r.y + 6, r.width + 8, r.height + 6), Alfa(Borde, 0.45f), radio + 4);
        Forma(r, color ?? Tarjeta, radio);
    }

    static void Preparar()
    {
        if (texto != null) return;
        titulo = Resources.Load<Font>("Titulo");
        normal = Resources.Load<Font>("Texto");
        texto = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false, clipping = TextClipping.Overflow };
        texto.padding = new RectOffset(0, 0, 0, 0);
    }

    public static void Texto(Rect r, string t, int tam, Color c, TextAnchor ancla = TextAnchor.MiddleCenter, bool grande = false)
    {
        Preparar();
        texto.font = grande ? titulo : normal;
        texto.fontSize = tam; texto.alignment = ancla;
        texto.normal.textColor = texto.hover.textColor = c;
        GUI.Label(r, t, texto);
    }

    // Titulo con contorno, legible sobre cualquier fondo
    public static void Rotulo(Rect r, string t, int tam, Color c, TextAnchor ancla = TextAnchor.MiddleCenter, float borde = 3)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Texto(new Rect(r.x + Mathf.Cos(a) * borde, r.y + Mathf.Sin(a) * borde, r.width, r.height), t, tam, Borde, ancla, true);
        }
        Texto(new Rect(r.x, r.y + borde + 2, r.width, r.height), t, tam, Borde, ancla, true);
        Texto(r, t, tam, c, ancla, true);
    }

    public static bool Boton(Rect r, string t, Color? color = null, int tam = 24, string icono = null)
    {
        var c = color ?? Campo;
        var e = Event.current;
        bool sobre = GUI.enabled && r.Contains(e.mousePosition);
        float baja = sobre && Input.GetMouseButton(0) ? 5 : sobre ? -2 : 0;
        if (!GUI.enabled) c = Color.Lerp(c, Oscuro ? C(0x4a4266) : C(0xcfc8de), 0.75f);
        float radio = Mathf.Min(20, r.height / 2);
        Caja(new Rect(r.x - 4, r.y - 4 + 7, r.width + 8, r.height + 8), Borde, radio + 4);
        var cuerpo = new Rect(r.x, r.y + baja, r.width, r.height);
        Forma(cuerpo, sobre ? Color.Lerp(c, Color.white, 0.15f) : c, radio);
        Caja(new Rect(cuerpo.x + 10, cuerpo.y + 5, cuerpo.width - 20, cuerpo.height * 0.2f), Alfa(Color.white, 0.22f), cuerpo.height * 0.1f);
        bool claro = c.r * 0.3f + c.g * 0.6f + c.b * 0.1f > 0.62f;
        var tinta = claro ? Borde : Color.white;
        var zona = cuerpo;
        if (icono != null)
        {
            Icono(icono, cuerpo.x + 38, cuerpo.y + cuerpo.height / 2, tinta, c);
            zona = new Rect(cuerpo.x + 50, cuerpo.y, cuerpo.width - 60, cuerpo.height);
        }
        Texto(zona, t, tam, tinta, TextAnchor.MiddleCenter, true);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    public static void Icono(string cual, float x, float y, Color c, Color fondo)
    {
        if (cual == "mas") { Caja(new Rect(x - 13, y - 4, 26, 8), c, 4); Caja(new Rect(x - 4, y - 13, 8, 26), c, 4); }
        else if (cual == "gente") { Circulo(x - 7, y - 8, 7, c); Circulo(x + 10, y - 6, 6, c); Caja(new Rect(x - 17, y + 1, 20, 14), c, 9); Caja(new Rect(x + 4, y + 2, 15, 13), c, 7); }
        else if (cual == "cel") { Caja(new Rect(x - 10, y - 16, 20, 32), c, 5); Caja(new Rect(x - 7, y - 12, 14, 22), fondo, 2); }
        else if (cual == "cine") { Caja(new Rect(x - 15, y - 6, 30, 20), c, 4); for (int i = 0; i < 3; i++) Caja(new Rect(x - 15 + i * 11, y - 15, 8, 7), c, 2); }
        else if (cual == "duda") { Circulo(x, y, 15, c); Texto(new Rect(x - 15, y - 16, 30, 30), "?", 24, fondo, TextAnchor.MiddleCenter, true); }
        else if (cual == "mic") { Caja(new Rect(x - 7, y - 16, 14, 23), c, 7); Caja(new Rect(x - 13, y + 3, 4, 9), c, 2); Caja(new Rect(x + 9, y + 3, 4, 9), c, 2); Caja(new Rect(x - 13, y + 10, 26, 4), c, 2); Caja(new Rect(x - 2, y + 12, 4, 7), c, 1); }
    }

    public static void Avatar(float x, float y, float radio, string nombre, int i)
    {
        Color[] cs = { Coral, Menta, Sol, Violeta, Cielo, C(0xff8a3d), C(0x8bd450), C(0xf06bd0) };
        Bola(x, y, radio, cs[(i % 8 + 8) % 8], 3);
        var letra = string.IsNullOrEmpty(nombre) ? "?" : nombre.Substring(0, 1).ToUpperInvariant();
        Texto(new Rect(x - radio, y - radio - 1, radio * 2, radio * 2), letra, Mathf.RoundToInt(radio * 1.15f), Borde, TextAnchor.MiddleCenter, true);
    }

    public static string Entrada(Rect r, string valor, int max, int tam = 26)
    {
        Preparar();
        Forma(r, Campo, 14, 3);
        if (campo == null)
        {
            campo = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter, font = normal };
            foreach (var e in new[] { campo.normal, campo.hover, campo.focused, campo.active }) e.background = null;
        }
        campo.fontSize = tam;
        campo.normal.textColor = campo.hover.textColor = campo.focused.textColor = campo.active.textColor = Tinta;
        GUI.skin.settings.cursorColor = Tinta;
        return GUI.TextField(r, valor, max, campo);
    }

    static Texture2D Degradado(Color arriba, Color abajo)
    {
        var t = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int i = 0; i < 128; i++) t.SetPixel(0, i, Color.Lerp(abajo, arriba, i / 127f));
        t.Apply();
        return t;
    }

    // Fondo animado, en pixeles de pantalla
    public static void Fondo(float w, float h, float t)
    {
        if (degradadoOscuro == null)
        {
            degradadoOscuro = Degradado(C(0x3b2383), C(0x140d2c));
            degradadoClaro = Degradado(C(0xfff4dc), C(0xffc9d2));
        }
        GUI.DrawTexture(new Rect(0, 0, w, h), Oscuro ? degradadoOscuro : degradadoClaro, ScaleMode.StretchToFill);
        Color[] cs = { Coral, Menta, Sol, Violeta };
        for (int i = 0; i < 16; i++)
        {
            float x = Mathf.Repeat(i * 0.6180339f, 1) * w;
            float y = h - Mathf.Repeat(t * (0.012f + i % 4 * 0.006f) + i * 0.137f, 1.2f) * h;
            Circulo(x, y, h * (0.012f + i % 5 * 0.009f), Alfa(cs[i % 4], Oscuro ? 0.13f : 0.2f));
        }
        float ancho = w / 48;
        for (int i = 0; i < 48; i++)
        {
            float alto = h * (0.025f + 0.05f * Mathf.Abs(Mathf.Sin(t * 1.3f + i * 0.7f) * Mathf.Sin(i * 0.31f + t * 0.4f)));
            Caja(new Rect(i * ancho + ancho * 0.18f, h - alto, ancho * 0.64f, alto + 10), Alfa(cs[i % 4], Oscuro ? 0.22f : 0.3f), ancho * 0.3f);
        }
    }
}
