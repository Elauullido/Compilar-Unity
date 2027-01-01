using UnityEngine;

// Estilo visual: lienzo de 1280x720, modo claro y oscuro
public static class UI
{
    public static bool Oscuro = true;
    public static Color Fondo => Oscuro ? C(0x14121f) : C(0xf6f1e7);
    public static Color Tarjeta => Oscuro ? C(0x221f33) : C(0xffffff);
    public static Color Tinta => Oscuro ? C(0xf2effc) : C(0x201c2e);
    public static Color Suave => Oscuro ? C(0x9d97b8) : C(0x6d6880);
    public static Color Campo => Oscuro ? C(0x312d49) : C(0xe9e3d5);
    public static Color Acento => C(0xff5d73);
    public static Color Acento2 => C(0x2ec4a6);

    static GUIStyle texto, campo;

    public static Color C(int rgb, float a = 1) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);

    public static void Caja(Rect r, Color c, float radio = 0) =>
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radio);

    public static void Circulo(float x, float y, float radio, Color c) => Caja(new Rect(x - radio, y - radio, radio * 2, radio * 2), c, radio);

    public static void Texto(Rect r, string t, int tam, Color c, TextAnchor ancla = TextAnchor.MiddleCenter, bool negrita = false)
    {
        if (texto == null) texto = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false };
        texto.fontSize = tam; texto.alignment = ancla; texto.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
        texto.normal.textColor = texto.hover.textColor = c;
        GUI.Label(r, t, texto);
    }

    public static bool Boton(Rect r, string t, Color? color = null, int tam = 24)
    {
        var c = color ?? Campo;
        bool sobre = GUI.enabled && r.Contains(Event.current.mousePosition);
        var pintar = sobre ? Color.Lerp(c, Color.white, 0.15f) : c;
        if (!GUI.enabled) pintar.a = 0.35f;
        Caja(new Rect(r.x, r.y + 4, r.width, r.height), new Color(0, 0, 0, 0.18f), 14);
        Caja(r, pintar, 14);
        Texto(r, t, tam, color.HasValue ? Color.white : Tinta, TextAnchor.MiddleCenter, true);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    public static string Entrada(Rect r, string valor, int max, int tam = 26)
    {
        Caja(r, Campo, 12);
        if (campo == null)
        {
            campo = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter };
            foreach (var e in new[] { campo.normal, campo.hover, campo.focused, campo.active }) e.background = null;
        }
        campo.fontSize = tam;
        campo.normal.textColor = campo.hover.textColor = campo.focused.textColor = campo.active.textColor = Tinta;
        GUI.skin.settings.cursorColor = Tinta;
        return GUI.TextField(r, valor, max, campo);
    }
}
