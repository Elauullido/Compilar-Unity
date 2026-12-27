using UnityEngine;

// Menus con estetica de bar, dibujados por codigo.
public partial class CanteraBrava
{
    Texture2D texMadera, texPizarra, texCirculo, texBrillo, texBotella;
    static readonly Color Crema = new Color(0.98f, 0.93f, 0.80f), Tinta = new Color(0.22f, 0.13f, 0.08f),
                          Laton = new Color(0.86f, 0.66f, 0.25f), Cerveza = new Color(0.95f, 0.66f, 0.10f);

    void PrepararBar()
    {
        if (texMadera != null) return;
        var azar = new System.Random(3);
        texMadera = new Texture2D(256, 128, TextureFormat.RGBA32, false);
        texPizarra = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 256; x++)
            {
                int tabla = y / 32;
                float veta = Mathf.PerlinNoise(x * 0.02f + tabla * 7, y * 0.22f);
                float v = 0.78f + veta * 0.34f + (tabla % 2) * 0.07f + (float)azar.NextDouble() * 0.05f;
                if (y % 32 < 2 || (x + tabla * 97) % 256 < 2) v *= 0.55f;
                texMadera.SetPixel(x, y, new Color(v, v, v, 1));
                if (x < 128)
                {
                    float t = 0.88f + Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.2f + (float)azar.NextDouble() * 0.06f;
                    texPizarra.SetPixel(x, y, new Color(t, t, t, 1));
                }
            }
        texMadera.Apply(); texPizarra.Apply();
        texCirculo = Dibujar((x, y) => (x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f) <= 0.25f);
        texBotella = Dibujar((x, y) =>
        {
            float dx = Mathf.Abs(x - 0.5f);
            if (y < 0.6f) return dx < 0.3f && (y > 0.03f || dx < 0.26f);
            if (y < 0.74f) return dx < Mathf.Lerp(0.3f, 0.11f, (y - 0.6f) / 0.14f);
            return dx < 0.11f && y < 0.94f;
        });
        texBrillo = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        texBrillo.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1 - d);
                texBrillo.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        texBrillo.Apply();
    }

    void Pintar(Rect r, Texture2D t, Color c) { GUI.color = c; GUI.DrawTexture(r, t); GUI.color = Color.white; }
    void Circulo(float x, float y, float d, Color c) { Pintar(new Rect(x - d / 2, y - d / 2, d, d), texCirculo, c); }

    // Texto sin sombra, para papel
    void Letra(Rect r, string s, int tam, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        GUIStyle e = new GUIStyle(GUI.skin.label) { fontSize = tam, alignment = a, fontStyle = FontStyle.Bold, wordWrap = true };
        e.normal.textColor = c;
        GUI.Label(r, s, e);
    }

    void Madera(Rect r, Color tono)
    {
        texMadera.wrapMode = TextureWrapMode.Repeat;
        GUI.color = tono;
        GUI.DrawTextureWithTexCoords(r, texMadera, new Rect(0, 0, r.width / 256f, r.height / 128f));
        GUI.color = Color.white;
    }

    // Tablon de madera con marco de laton y remaches
    void Tablon(Rect r, Color tono)
    {
        Fondo(new Rect(r.x + 4, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.45f));
        Fondo(r, Laton);
        Madera(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), tono);
        for (int i = 0; i < 4; i++) Circulo(i % 2 == 0 ? r.x + 9 : r.xMax - 9, i < 2 ? r.y + 9 : r.yMax - 9, 6, Laton);
    }

    bool BotonBar(Rect r, string s, Color tono, int tam, bool activo = true)
    {
        bool encima = activo && r.Contains(Event.current.mousePosition);
        Tablon(r, encima ? Color.Lerp(tono, Color.white, 0.2f) : tono);
        Texto(r, s, tam, activo ? Crema : new Color(0.65f, 0.6f, 0.55f));
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && activo;
    }

    void Botella(float x, float baseY, float alto, Color c)
    {
        float an = alto * 0.5f;
        Pintar(new Rect(x - an / 2, baseY - alto, an, alto), texBotella, c);
        Fondo(new Rect(x - an * 0.2f, baseY - alto * 0.55f, an * 0.07f, alto * 0.45f), new Color(1, 1, 1, 0.35f));
        Fondo(new Rect(x - an * 0.3f, baseY - alto * 0.42f, an * 0.6f, alto * 0.2f), Crema);
        Circulo(x, baseY - alto * 0.32f, an * 0.22f, c);
        Fondo(new Rect(x - an * 0.13f, baseY - alto * 0.98f, an * 0.26f, alto * 0.07f), Laton);
    }

    void Jarra(float x, float baseY, float t)
    {
        // asa
        Circulo(x + t * 0.42f, baseY - t * 0.45f, t * 0.56f, new Color(0.85f, 0.92f, 0.95f, 0.85f));
        Circulo(x + t * 0.43f, baseY - t * 0.45f, t * 0.32f, new Color(0.2f, 0.11f, 0.06f, 1));
        Fondo(new Rect(x - t * 0.38f, baseY - t * 0.92f, t * 0.76f, t * 0.92f), new Color(0.85f, 0.92f, 0.95f, 0.9f));
        Fondo(new Rect(x - t * 0.31f, baseY - t * 0.84f, t * 0.62f, t * 0.76f), Cerveza);
        for (int i = 0; i < 3; i++) Fondo(new Rect(x - t * 0.2f + i * t * 0.18f, baseY - t * 0.75f, t * 0.05f, t * 0.6f), new Color(1, 0.9f, 0.5f, 0.5f));
        for (int i = 0; i < 4; i++) Circulo(x - t * 0.3f + i * t * 0.2f, baseY - t * (0.9f + (i % 2) * 0.09f), t * 0.3f, Color.white);
    }

    void Repisas(float x, float ancho, float h, int semilla)
    {
        Color[] c = { new Color(0.18f, 0.55f, 0.25f), new Color(0.62f, 0.28f, 0.08f), new Color(0.15f, 0.4f, 0.7f),
                      new Color(0.65f, 0.12f, 0.18f), new Color(0.8f, 0.65f, 0.15f), new Color(0.45f, 0.2f, 0.55f) };
        int cuantas = Mathf.Max(2, (int)(ancho / 40));
        for (int fila = 0; fila < 3; fila++)
        {
            float y = 232 + fila * (h - 360) / 2.2f;
            for (int i = 0; i < cuantas; i++)
            {
                int k = semilla + fila * 3 + i;
                Botella(x + (i + 0.5f) * ancho / cuantas, y, 66 + (k * 7) % 4 * 8, c[k % c.Length]);
            }
            Tablon(new Rect(x - 2, y, ancho + 4, 16), new Color(0.45f, 0.26f, 0.13f));
        }
    }

    void Lampara(float x, float largo)
    {
        Pintar(new Rect(x - 110, largo - 70, 220, 220), texBrillo, new Color(1f, 0.75f, 0.3f, 0.3f));
        Fondo(new Rect(x - 2, 0, 4, largo), new Color(0.05f, 0.04f, 0.04f));
        Circulo(x, largo + 8, 34, new Color(0.16f, 0.14f, 0.13f));
        Fondo(new Rect(x - 27, largo + 8, 54, 11), new Color(0.16f, 0.14f, 0.13f));
        Circulo(x, largo + 26, 18, new Color(1f, 0.93f, 0.6f));
    }

    void Neon(Rect r, string s, int tam, Color c)
    {
        float parpadeo = Mathf.PerlinNoise(Time.time * 7, 0) > 0.74f ? 0.55f : 1;
        Pintar(new Rect(r.x - 40, r.y - 30, r.width + 80, r.height + 60), texBrillo, new Color(c.r, c.g, c.b, 0.45f * parpadeo));
        GUIStyle e = new GUIStyle(GUI.skin.label) { fontSize = tam, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        e.normal.textColor = new Color(c.r, c.g, c.b, 0.45f * parpadeo);
        for (int i = 0; i < 8; i++) GUI.Label(new Rect(r.x + Mathf.Cos(i * 0.785f) * 3, r.y + Mathf.Sin(i * 0.785f) * 3, r.width, r.height), s, e);
        e.normal.textColor = Color.Lerp(c, Color.white, 0.65f) * parpadeo + new Color(0, 0, 0, 1 - parpadeo);
        GUI.Label(r, s, e);
    }

    // Don Codicia, el cantinero
    void Cantinero(float x, float y)
    {
        Color piel = new Color(0.90f, 0.66f, 0.48f), pelo = new Color(0.13f, 0.09f, 0.07f);
        Circulo(x, y + 52, 92, new Color(0.45f, 0.08f, 0.10f));
        Fondo(new Rect(x - 17, y + 16, 34, 52), Crema);
        Fondo(new Rect(x - 12, y + 18, 24, 9), pelo);
        Circulo(x, y - 8, 60, piel);
        Fondo(new Rect(x - 34, y - 36, 68, 8), pelo);
        Fondo(new Rect(x - 22, y - 62, 44, 28), pelo);
        Fondo(new Rect(x - 22, y - 43, 44, 6), Laton);
        for (int s = -1; s <= 1; s += 2)
        {
            Circulo(x + s * 11, y - 13, 7, pelo);
            Fondo(new Rect(x + s * 11 - 8, y - 23, 16, 4), pelo);
            Circulo(x + s * 11, y + 6, 20, pelo);
            Circulo(x + s * 22, y + 2, 9, pelo);
        }
        Circulo(x, y - 1, 13, new Color(0.83f, 0.52f, 0.38f));
    }

    void FondoBar(float w, float h, float lado)
    {
        Fondo(new Rect(0, 0, w, h), new Color(0.13f, 0.07f, 0.05f));
        Madera(new Rect(0, 0, w, h), new Color(0.30f, 0.16f, 0.10f));
        Repisas(12, lado, h, 0);
        Repisas(w - lado - 12, lado, h, 4);
        Lampara(lado * 0.55f + 12, 112);
        Lampara(w - lado * 0.55f - 12, 122);
        // Barra
        Madera(new Rect(0, h - 104, w, 104), new Color(0.55f, 0.30f, 0.13f));
        Fondo(new Rect(0, h - 112, w, 12), Laton);
        Fondo(new Rect(0, h - 100, w, 4), new Color(0, 0, 0, 0.4f));
    }

    // ---------- Pantallas ----------
    void PantallaInicio(float w, float h)
    {
        float lado = Mathf.Min(220, (w - 660) / 2 - 30);
        FondoBar(w, h, lado);
        Neon(new Rect(w / 2 - 300, 34, 600, 90), "CANTERA BRAVA", 62, new Color(1f, 0.25f, 0.55f));
        Neon(new Rect(w / 2 - 200, 116, 400, 40), "★  BAR & CANTERA  ★", 26, new Color(0.2f, 0.85f, 1f));

        Rect papel = new Rect(w / 2 - 250, 178, 500, 290);
        Tablon(papel, new Color(0.45f, 0.26f, 0.13f));
        Fondo(new Rect(papel.x + 18, papel.y + 18, papel.width - 36, papel.height - 36), Crema);
        Letra(new Rect(papel.x, 205, 500, 36), "LA CUENTA", 30, Tinta);
        Letra(new Rect(papel.x, 240, 500, 24), "- - - - - - - - - - - - - - - - - - - -", 18, Tinta);
        Letra(new Rect(papel.x, 264, 500, 50), "Debes $" + System.Math.Ceiling(deuda), 40, new Color(0.72f, 0.1f, 0.08f));
        Letra(new Rect(papel.x + 45, 320, 410, 66), "\"Pica, rompe alcancías y alimenta el hoyo. Y me pagas.\"\n— Don Codicia", 18, Tinta);
        Letra(new Rect(papel.x + 45, 398, 410, 50), "Aprieta E o AGARRAR para recoger, y echa las piedras al hoyo.", 16, new Color(0.4f, 0.22f, 0.55f));

        Jarra(w / 2 - 300, h - 108, 92);
        Jarra(w / 2 + 300, h - 108, 92);
        if (BotonBar(new Rect(w / 2 - 190, h - 190, 380, 74), "JUGAR RONDA " + ronda, new Color(0.25f, 0.55f, 0.22f), 30)) Empezar();
    }

    void PantallaArbol(float w, float h)
    {
        float lado = Mathf.Clamp(w / 2 - 418 - 36, 90, 200);
        FondoBar(w, h, lado);

        // Caja registradora
        Tablon(new Rect(10, 8, 250, 92), new Color(0.45f, 0.26f, 0.13f));
        Texto(new Rect(26, 14, 220, 40), "$ " + System.Math.Floor(plata), 32, Modelos.Oro, TextAnchor.MiddleLeft);
        Texto(new Rect(26, 54, 230, 40), "Ronda " + (ronda - 1) + ": +$" + System.Math.Floor(ganadoRonda) + "\n" + rotasRonda + " rotas · " + alcanciasRonda + " alcancías", 14, Crema, TextAnchor.MiddleLeft);

        // La cuenta
        Rect cuenta = new Rect(w - 260, 6, 248, 100);
        Fondo(new Rect(cuenta.x + 4, cuenta.y + 5, cuenta.width, cuenta.height), new Color(0, 0, 0, 0.45f));
        Fondo(cuenta, Crema);
        Circulo(cuenta.center.x, cuenta.y + 4, 14, new Color(0.8f, 0.15f, 0.1f));
        Letra(new Rect(cuenta.x, cuenta.y + 10, cuenta.width, 30), "LA CUENTA: $" + System.Math.Ceiling(deuda), 20, Tinta);
        double pago = System.Math.Min(System.Math.Floor(plata), deuda);
        if (deuda > 0 && BotonBar(new Rect(cuenta.x + 16, cuenta.y + 46, cuenta.width - 32, 46), "Abonar $" + pago, new Color(0.7f, 0.18f, 0.13f), 18, pago > 0)) Abonar();
        if (deuda <= 0) Letra(new Rect(cuenta.x, cuenta.y + 44, cuenta.width, 46), "¡PAGADA!", 28, new Color(0.15f, 0.5f, 0.2f));

        string[] pestanas = { "JUEGO", "HERRAMIENTAS" };
        for (int i = 0; i < 2; i++)
            if (BotonBar(new Rect(w / 2 - 225 + i * 230, 16, 220, 56), pestanas[i], tab == i ? new Color(0.85f, 0.45f, 0.1f) : new Color(0.38f, 0.22f, 0.12f), 22))
            { tab = i; elegido = null; }

        // Pizarra del arbol
        Rect pizarra = new Rect(w / 2 - 432, 110, 864, 490);
        Tablon(pizarra, new Color(0.45f, 0.26f, 0.13f));
        texPizarra.wrapMode = TextureWrapMode.Repeat;
        GUI.color = new Color(0.10f, 0.19f, 0.15f);
        GUI.DrawTextureWithTexCoords(new Rect(pizarra.x + 10, pizarra.y + 10, pizarra.width - 20, pizarra.height - 20), texPizarra, new Rect(0, 0, 6, 4));
        GUI.color = Color.white;

        const float ancho = 170, alto = 60, paso = 79;
        System.Func<Nodo, Rect> caja = n => new Rect(w / 2 - 415 + n.col * 220, 124 + n.fila * paso, ancho, alto);
        Color tiza = new Color(0.92f, 0.95f, 0.9f, 0.65f);
        foreach (Nodo n in Arbol)
        {
            if (n.tab != tab || n.padre == null || N(n.padre) == 0) continue;
            Rect a = caja(Buscar(n.padre)), b = caja(n);
            float medio = b.y - 10;
            Fondo(new Rect(a.center.x - 1.5f, a.yMax, 3, medio - a.yMax), tiza);
            Fondo(new Rect(Mathf.Min(a.center.x, b.center.x) - 1.5f, medio - 1.5f, Mathf.Abs(a.center.x - b.center.x) + 3, 3), tiza);
            Fondo(new Rect(b.center.x - 1.5f, medio, 3, b.y - medio), tiza);
        }
        foreach (Nodo n in Arbol)
        {
            if (n.tab != tab || (n.padre != null && N(n.padre) == 0)) continue;
            Rect r = caja(n);
            int nivel = N(n.id);
            bool max = nivel >= n.max, puede = !max && Falta(n) == null && plata >= Costo(n);
            Color tono = max ? new Color(0.78f, 0.56f, 0.10f) : puede ? new Color(0.24f, 0.55f, 0.20f) : new Color(0.36f, 0.27f, 0.22f);
            if (elegido == n) Fondo(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white);
            string abajo = max ? (n.max == 1 ? "COMPRADO" : "MÁXIMO") : (n.max > 1 ? nivel + "/" + n.max + "  ·  " : "") + "$" + Costo(n);
            if (BotonBar(r, n.nombre + "\n" + abajo, tono, 16)) Comprar(n);
            if (r.Contains(Event.current.mousePosition)) elegido = n;
        }

        // Don Codicia detras de la barra, con su globo de dialogo
        Cantinero(62, h - 112);
        Rect globo = new Rect(132, h - 94, w - 462, 78);
        Fondo(globo, Crema);
        Fondo(new Rect(globo.x - 12, globo.y + 28, 12, 14), Crema);
        string dice = deuda > 0 ? "\"Me debes $" + System.Math.Ceiling(deuda) + ". No te olvides.\"  Toca una mejora para comprarla." : "\"Estamos a mano. La casa invita.\"";
        if (elegido != null) dice = elegido.nombre + ": " + elegido.info + (Falta(elegido) != null ? "\nNecesitas antes: " + Falta(elegido) : "");
        Letra(new Rect(globo.x + 14, globo.y, globo.width - 90, globo.height), dice, 18, Tinta, TextAnchor.MiddleLeft);
        Jarra(globo.xMax - 40, h - 22, 58);
        if (BotonBar(new Rect(w - 300, h - 94, 284, 78), "RONDA " + ronda + "  ▶", new Color(0.25f, 0.55f, 0.22f), 28)) SiguienteRonda();
    }

    void Victoria(float w, float h)
    {
        Rect r = new Rect(w / 2 - 310, h / 2 - 170, 620, 340);
        Fondo(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.7f));
        Tablon(r, new Color(0.45f, 0.26f, 0.13f));
        Neon(new Rect(r.x, r.y + 24, r.width, 70), "¡CUENTA PAGADA!", 44, new Color(1f, 0.75f, 0.15f));
        Jarra(w / 2 - 70, r.y + 220, 100);
        Jarra(w / 2 + 60, r.y + 220, 100);
        Texto(new Rect(r.x + 20, r.y + 226, r.width - 40, 34), "Salud. La cantera es tuya.", 22, Crema);
        if (BotonBar(new Rect(w / 2 - 130, r.y + 268, 260, 56), "Seguir jugando", new Color(0.25f, 0.55f, 0.22f), 22)) gano = false;
    }
}
