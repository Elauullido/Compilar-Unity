using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Pantallas, arbol de mejoras, controles tactiles y prueba automatica.
public partial class CanteraBrava
{
    class Nodo { public string id, nombre, info, padre; public int tab, max, costo; public float sube, col, fila; }

    static Nodo Nuevo(int tab, string id, string padre, float col, float fila, string nombre, int max, int costo, float sube, string info)
    { return new Nodo { tab = tab, id = id, padre = padre, col = col, fila = fila, nombre = nombre, max = max, costo = costo, sube = sube, info = info }; }

    static readonly Nodo[] Arbol = {
        // Mejoras del juego
        Nuevo(0, "tiempo", null, 1.5f, 0, "Más tiempo", 10, 20, 1.6f, "+3 segundos por ronda"),
        Nuevo(0, "rocas", "tiempo", 0.5f, 1, "Más rocas", 6, 25, 1.7f, "+3 rocas en la cantera"),
        Nuevo(0, "bolsa", "tiempo", 2, 1, "Bolsa grande", 8, 20, 1.6f, "+8 espacios en la bolsa"),
        Nuevo(0, "botas", "tiempo", 3, 1, "Botas", 5, 30, 1.8f, "Caminas más rápido"),
        Nuevo(0, "cobre", "rocas", 0, 2, "Cobre", 1, 60, 1, "Aparece cobre: vale $3"),
        Nuevo(0, "hierro", "cobre", 0, 3, "Hierro", 1, 250, 1, "Aparece hierro: vale $8"),
        Nuevo(0, "oro", "hierro", 0, 4, "Oro", 1, 900, 1, "Aparece oro: vale $22"),
        Nuevo(0, "diamante", "oro", 0, 5, "Diamante", 1, 3000, 1, "Aparece diamante: vale $65"),
        Nuevo(0, "cerdos", "rocas", 1, 2, "Alcancías", 6, 45, 1.8f, "Salen más cerditos con monedas"),
        Nuevo(0, "cerdooro", "cerdos", 1, 3, "Cerdo dorado", 3, 250, 2.2f, "Alcancías doradas: 5 veces más"),
        Nuevo(0, "iman", "bolsa", 2, 2, "Imán", 5, 40, 1.8f, "Recoges desde más lejos"),
        Nuevo(0, "gloton", "iman", 2, 3, "Hoyo glotón", 10, 120, 1.7f, "El hoyo paga 20% más"),
        Nuevo(0, "robot", "botas", 3, 2, "Robot minero", 5, 150, 2.1f, "Un robot pica solo"),
        Nuevo(0, "motor", "robot", 3, 3, "Motor turbo", 5, 200, 1.9f, "Robots más rápidos y fuertes"),
        // Herramientas
        Nuevo(1, "filo", null, 1.5f, 0, "Filo", 15, 15, 1.55f, "+35% de fuerza"),
        Nuevo(1, "rapidez", "filo", 0, 1, "Rapidez", 8, 30, 1.7f, "Golpeas más seguido"),
        Nuevo(1, "critico", "rapidez", 0, 2, "Crítico", 5, 70, 1.9f, "+10% de golpe triple"),
        Nuevo(1, "dinamita", "critico", 0, 3, "Dinamita", 4, 300, 2.1f, "A veces explota al romper"),
        Nuevo(1, "phierro", "filo", 1.5f, 1, "Pico de hierro", 1, 90, 1, "Rompe hierro"),
        Nuevo(1, "mazo", "phierro", 1.5f, 2, "Mazo", 1, 400, 1, "Rompe oro y golpea en área"),
        Nuevo(1, "taladro", "mazo", 1, 3, "Taladro", 1, 1100, 1, "Mantén apretado. Rompe oro"),
        Nuevo(1, "pdiamante", "mazo", 2, 3, "Pico de diamante", 1, 2800, 1, "Rompe diamante"),
        Nuevo(1, "onda", "filo", 3, 1, "Onda de choque", 3, 180, 2.4f, "Cada golpe daña rocas cercanas"),
    };
    static readonly string[] HId = { null, "phierro", "mazo", "taladro", "pdiamante" };

    readonly Dictionary<string, int> niveles = new Dictionary<string, int>();
    int tab;
    Nodo elegido;

    int N(string id) { int v; return niveles.TryGetValue(id, out v) ? v : 0; }
    bool Tengo(int h) { return h == 0 || N(HId[h]) > 0; }
    static Nodo Buscar(string id) { foreach (Nodo n in Arbol) if (n.id == id) return n; return null; }
    int Costo(Nodo n) { return Mathf.RoundToInt(n.costo * Mathf.Pow(n.sube, N(n.id))); }

    // Algunos minerales necesitan antes la herramienta que los rompe
    string Falta(Nodo n)
    {
        int h = HNivel[MejorHerramienta()];
        if (n.id == "hierro" && h < 1) return "Pico de hierro";
        if (n.id == "oro" && h < 2) return "Mazo";
        if (n.id == "diamante" && h < 3) return "Pico de diamante";
        return null;
    }

    void Comprar(Nodo n)
    {
        elegido = n;
        if (N(n.id) >= n.max || Falta(n) != null || plata < Costo(n)) { sonido.PlayOneShot(sNo); return; }
        plata -= Costo(n);
        niveles[n.id] = N(n.id) + 1;
        sonido.PlayOneShot(sPlata);
        Equipar(MejorHerramienta());
        Guardar();
    }

    string Niveles()
    {
        var l = new List<string>();
        foreach (var p in niveles) l.Add(p.Key + "=" + p.Value);
        return string.Join(",", l.ToArray());
    }

    void LeerNiveles(string s)
    {
        foreach (string par in s.Split(','))
        {
            string[] q = par.Split('=');
            int v;
            if (q.Length == 2 && int.TryParse(q[1], out v)) niveles[q[0]] = v;
        }
    }

    void Abonar()
    {
        double pago = System.Math.Min(System.Math.Floor(plata), deuda);
        if (pago <= 0) return;
        plata -= pago; deuda -= pago;
        sonido.PlayOneShot(sPlata);
        if (deuda <= 0) gano = true;
        Guardar();
    }

    // ---------- Celular ----------
    float Esc { get { return Mathf.Min(Screen.height / 720f, Screen.width / 1100f); } }

    void Tactil()
    {
        float alto = Screen.height;
        foreach (Touch t in Input.touches)
        {
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (t.phase == TouchPhase.Began)
            {
                Vector2 g = new Vector2(t.position.x / Esc, (alto - t.position.y) / Esc);
                float w = Screen.width / Esc, h = alto / Esc;
                if (g.x > w - 210 && g.y > h - 210) { dedoPicar = t.fingerId; picaTactil = true; }
                else if (t.position.x < Screen.width * 0.4f && t.position.y < alto * 0.65f && dedoMover < 0) { dedoMover = t.fingerId; origen = t.position; }
                else if (dedoMirar < 0 && t.position.y < alto * 0.8f) dedoMirar = t.fingerId;
            }
            if (t.fingerId == dedoMover) joystick = fin ? Vector2.zero : Vector2.ClampMagnitude((t.position - origen) / (alto * 0.12f), 1);
            if (t.fingerId == dedoMirar)
            {
                yaw += t.deltaPosition.x / alto * 170;
                pitch = Mathf.Clamp(pitch - t.deltaPosition.y / alto * 170, -60, 75);
            }
            if (fin && t.fingerId == dedoMover) dedoMover = -1;
            if (fin && t.fingerId == dedoMirar) dedoMirar = -1;
            if (fin && t.fingerId == dedoPicar) dedoPicar = -1;
        }
    }

    // ---------- Dibujo ----------
    void Fondo(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }

    void Texto(Rect r, string s, int tam, Color c, TextAnchor a = TextAnchor.MiddleCenter)
    {
        GUIStyle e = new GUIStyle(GUI.skin.label) { fontSize = tam, alignment = a, fontStyle = FontStyle.Bold, wordWrap = true };
        e.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, e);
        e.normal.textColor = c;
        GUI.Label(r, s, e);
    }

    bool Boton(Rect r, string s, Color c, bool activo = true, int tam = 20)
    {
        Fondo(r, activo ? c : new Color(0.32f, 0.32f, 0.36f));
        Texto(r, s, tam, Color.white);
        return GUI.Button(r, GUIContent.none, GUIStyle.none) && activo;
    }

    static readonly Color Verde = new Color(0.18f, 0.62f, 0.28f), Oscuro = new Color(0.06f, 0.07f, 0.1f, 0.75f),
                          Naranja = new Color(0.95f, 0.5f, 0.1f), Rojo = new Color(1f, 0.45f, 0.35f);

    void OnGUI()
    {
        if (cam == null) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Esc, Esc, 1));
        float w = Screen.width / Esc, h = Screen.height / Esc;

        if (estado == Estado.Arbol) { PantallaArbol(w, h); if (gano) Victoria(w, h); return; }

        foreach (Flotante f in flotantes)
        {
            Vector3 p = cam.WorldToScreenPoint(f.p + Vector3.up * (1.2f - (f.muere - Time.time)));
            if (p.z > 0) Texto(new Rect(p.x / Esc - 120, (Screen.height - p.y) / Esc - 20, 240, 40), f.s, 26, f.c);
        }

        if (estado == Estado.Inicio)
        {
            Fondo(new Rect(w / 2 - 320, h / 2 - 190, 640, 380), new Color(0.07f, 0.08f, 0.12f, 0.94f));
            Texto(new Rect(w / 2 - 300, h / 2 - 175, 600, 60), "CANTERA BRAVA", 44, Modelos.Oro);
            Texto(new Rect(w / 2 - 290, h / 2 - 105, 580, 130),
                "Le debes $" + System.Math.Ceiling(deuda) + " a Don Codicia.\nPica, rompe alcancías y alimenta el hoyo antes de que se acabe el tiempo.", 23, Color.white);
            Texto(new Rect(w / 2 - 290, h / 2 + 30, 580, 50), "Las piedras de la bolsa se cobran solo si las echas al hoyo.", 18, new Color(0.8f, 0.7f, 1f));
            if (Boton(new Rect(w / 2 - 150, h / 2 + 95, 300, 70), "JUGAR RONDA " + ronda, Verde, true, 26)) Empezar();
            return;
        }

        // Plata, tiempo y hoyo
        Fondo(new Rect(12, 12, 220, 58), Oscuro);
        Texto(new Rect(24, 16, 200, 48), "$ " + System.Math.Floor(plata), 34, Modelos.Oro, TextAnchor.MiddleLeft);
        Fondo(new Rect(w / 2 - 110, 10, 220, 74), Oscuro);
        Texto(new Rect(w / 2 - 110, 8, 220, 54), Mathf.CeilToInt(tiempo).ToString(), 46, tiempo <= 5 ? Rojo : Color.white);
        Fondo(new Rect(w / 2 - 96, 66, 192, 10), new Color(1, 1, 1, 0.2f));
        Fondo(new Rect(w / 2 - 96, 66, 192 * tiempo / Duracion, 10), tiempo <= 5 ? Rojo : Verde);

        int nh = NivelHoyo;
        double desde = nh == 0 ? 0 : HoyoMeta[nh - 1];
        float avance = nh >= HoyoMeta.Length ? 1 : (float)((comido - desde) / (HoyoMeta[nh] - desde));
        Fondo(new Rect(w - 242, 12, 230, 58), Oscuro);
        Texto(new Rect(w - 242, 14, 230, 30), "HOYO nivel " + nh, 20, new Color(0.82f, 0.65f, 1f));
        Fondo(new Rect(w - 228, 50, 202, 10), new Color(1, 1, 1, 0.2f));
        Fondo(new Rect(w - 228, 50, 202 * avance, 10), new Color(0.65f, 0.3f, 0.95f));

        Vector3 ph = cam.WorldToScreenPoint(PHoyo + Vector3.up * 1.2f);
        if (ph.z > 0 && enBolsa > 0) Texto(new Rect(ph.x / Esc - 130, (Screen.height - ph.y) / Esc - 20, 260, 40), "▼ ECHA AQUÍ ▼", 22, new Color(0.85f, 0.7f, 1f));

        Texto(new Rect(w / 2 - 20, h / 2 - 20, 40, 40), "+", 28, Color.white);
        if (apuntada != null)
        {
            Texto(new Rect(w / 2 - 150, h / 2 + 32, 300, 28), apuntada.dorada ? "Alcancía dorada" : VNombre[apuntada.tipo], 20, Color.white);
            Fondo(new Rect(w / 2 - 100, h / 2 + 64, 200, 12), Oscuro);
            Fondo(new Rect(w / 2 - 100, h / 2 + 64, 200 * Mathf.Clamp01(apuntada.vida / apuntada.vidaMax), 12), new Color(0.95f, 0.3f, 0.25f));
        }

        Bolsa(h);
        int cuantas = 0;
        for (int i = 0; i < 5; i++) if (Tengo(i)) cuantas++;
        float x = w / 2 - cuantas * 75;
        for (int i = 0; cuantas > 1 && i < 5; i++)
        {
            if (!Tengo(i)) continue;
            if (Boton(new Rect(x + 3, h - 66, 144, 54), HNombre[i], i == equipada ? Naranja : new Color(0.1f, 0.11f, 0.15f, 0.8f), true, 17)) Equipar(i);
            x += 150;
        }
        if (tactil)
        {
            Fondo(new Rect(w - 190, h - 190, 150, 110), new Color(1, 1, 1, 0.25f));
            Texto(new Rect(w - 190, h - 190, 150, 110), "PICAR", 30, Color.white);
        }
        if (Time.time < avisoHasta) Texto(new Rect(w / 2 - 350, 100, 700, 40), aviso, 24, Color.white);
    }

    // ---------- Arbol de mejoras ----------
    void PantallaArbol(float w, float h)
    {
        Fondo(new Rect(0, 0, w, h), new Color(0.07f, 0.08f, 0.13f, 0.97f));

        Texto(new Rect(20, 8, 300, 40), "$ " + System.Math.Floor(plata), 34, Modelos.Oro, TextAnchor.MiddleLeft);
        Texto(new Rect(20, 50, 320, 50), "Ronda " + (ronda - 1) + ": +$" + System.Math.Floor(ganadoRonda) + "\n" + rotasRonda + " rotas · " + alcanciasRonda + " alcancías", 17, Color.white, TextAnchor.MiddleLeft);

        string[] pestanas = { "JUEGO", "HERRAMIENTAS" };
        for (int i = 0; i < 2; i++)
            if (Boton(new Rect(w / 2 - 225 + i * 230, 14, 220, 52), pestanas[i], tab == i ? Naranja : new Color(0.18f, 0.2f, 0.28f), true, 23)) { tab = i; elegido = null; }

        // Recordatorio de la deuda
        Fondo(new Rect(w - 290, 8, 278, 96), new Color(0.35f, 0.07f, 0.07f, 0.95f));
        Texto(new Rect(w - 290, 10, 278, 30), "DEUDA: $" + System.Math.Ceiling(deuda), 22, Color.white);
        double pago = System.Math.Min(System.Math.Floor(plata), deuda);
        if (deuda > 0 && Boton(new Rect(w - 270, 48, 238, 46), "Abonar $" + pago, new Color(0.75f, 0.18f, 0.15f), pago > 0, 19)) Abonar();
        if (deuda <= 0) Texto(new Rect(w - 290, 48, 278, 46), "¡PAGADA!", 24, Modelos.Oro);

        const float ancho = 176, alto = 62, paso = 82;
        System.Func<Nodo, Rect> caja = n => new Rect(w / 2 - 418 + n.col * 220, 120 + n.fila * paso, ancho, alto);
        Color linea = new Color(0.5f, 0.55f, 0.7f, 0.8f);
        foreach (Nodo n in Arbol)
        {
            if (n.tab != tab || n.padre == null || N(n.padre) == 0) continue;
            Rect a = caja(Buscar(n.padre)), b = caja(n);
            float medio = b.y - 11;
            Fondo(new Rect(a.center.x - 2, a.yMax, 4, medio - a.yMax), linea);
            Fondo(new Rect(Mathf.Min(a.center.x, b.center.x) - 2, medio - 2, Mathf.Abs(a.center.x - b.center.x) + 4, 4), linea);
            Fondo(new Rect(b.center.x - 2, medio, 4, b.y - medio), linea);
        }
        foreach (Nodo n in Arbol)
        {
            // Un nodo aparece cuando compraste el anterior
            if (n.tab != tab || (n.padre != null && N(n.padre) == 0)) continue;
            Rect r = caja(n);
            int nivel = N(n.id);
            bool max = nivel >= n.max, puede = !max && Falta(n) == null && plata >= Costo(n);
            Color c = max ? new Color(0.72f, 0.54f, 0.08f) : puede ? Verde : new Color(0.24f, 0.26f, 0.33f);
            if (elegido == n) Fondo(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Color.white);
            string abajo = max ? (n.max == 1 ? "COMPRADO" : "MÁXIMO") : (n.max > 1 ? nivel + "/" + n.max + "  ·  " : "") + "$" + Costo(n);
            if (Boton(r, n.nombre + "\n" + abajo, c, true, 17)) Comprar(n);
            if (r.Contains(Event.current.mousePosition)) elegido = n;
        }

        Fondo(new Rect(20, h - 92, w - 340, 74), Oscuro);
        string info = "Toca una mejora para comprarla.";
        if (elegido != null) info = elegido.nombre + ": " + elegido.info + (Falta(elegido) != null ? "\nNecesitas antes: " + Falta(elegido) : "");
        else if (deuda > 0) info = "Don Codicia: \"Me debes $" + System.Math.Ceiling(deuda) + ". No te olvides.\"\n" + info;
        Texto(new Rect(34, h - 92, w - 370, 74), info, 19, Color.white, TextAnchor.MiddleLeft);
        if (Boton(new Rect(w - 300, h - 92, 280, 74), "RONDA " + ronda + "  ▶", Verde, true, 28)) SiguienteRonda();
    }

    void Victoria(float w, float h)
    {
        Fondo(new Rect(w / 2 - 300, h / 2 - 130, 600, 260), new Color(0.1f, 0.08f, 0.02f, 0.97f));
        Texto(new Rect(w / 2 - 290, h / 2 - 115, 580, 60), "¡DEUDA PAGADA!", 40, Modelos.Oro);
        Texto(new Rect(w / 2 - 290, h / 2 - 40, 580, 50), "Don Codicia ya no te molesta. La cantera es tuya.", 22, Color.white);
        if (Boton(new Rect(w / 2 - 120, h / 2 + 40, 240, 60), "Seguir jugando", Verde)) gano = false;
    }

    // ---------- Bolsa ----------
    Texture2D texBolsa, texBorde, texAmarre;

    static bool DentroBolsa(float x, float y)
    {
        float dx = Mathf.Abs(x - 0.5f);
        if (y < 0.04f || y > 0.97f) return false;
        if (y <= 0.72f)
        {
            float cuerpo = Mathf.Pow(dx / 0.46f, 2.4f) + Mathf.Pow(Mathf.Abs(y - 0.36f) / 0.33f, 2.4f);
            return cuerpo <= 1 || (y > 0.5f && dx < Mathf.Lerp(0.36f, 0.13f, (y - 0.5f) / 0.22f));
        }
        return dx < 0.13f + (y - 0.72f) * 0.75f + (y > 0.9f ? Mathf.Sin(x * 40) * 0.015f : 0);
    }

    Texture2D Dibujar(System.Func<float, float, bool> forma)
    {
        const int an = 128, al = 150;
        Texture2D t = new Texture2D(an, al, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
            {
                int dentro = 0;
                for (int k = 0; k < 4; k++)
                    if (forma((x + 0.25f + 0.5f * (k % 2)) / an, (y + 0.25f + 0.5f * (k / 2)) / al)) dentro++;
                t.SetPixel(x, y, new Color(1, 1, 1, dentro / 4f));
            }
        t.Apply();
        return t;
    }

    void Bolsa(float h)
    {
        if (texBolsa == null)
        {
            texBolsa = Dibujar(DentroBolsa);
            texBorde = Dibujar((x, y) => DentroBolsa(x, y) && !(DentroBolsa(x - 0.04f, y) && DentroBolsa(x + 0.04f, y)
                && DentroBolsa(x, y - 0.035f) && DentroBolsa(x, y + 0.035f)));
            texAmarre = Dibujar((x, y) => Mathf.Abs(y - 0.735f) < 0.03f && Mathf.Abs(x - 0.5f) < 0.18f);
        }
        Rect r = new Rect(20, h - 162, 128, 150);
        float lleno = Mathf.Clamp01((float)enBolsa / Capacidad);
        bool llena = enBolsa >= Capacidad;
        GUI.color = new Color(0.25f, 0.18f, 0.1f, 0.45f);
        GUI.DrawTexture(r, texBolsa);
        float corte = enBolsa == 0 ? 0 : 0.04f + 0.93f * lleno;
        GUI.color = llena ? new Color(0.95f, 0.35f, 0.2f, 0.95f) : new Color(0.93f, 0.66f, 0.2f, 0.95f);
        GUI.DrawTextureWithTexCoords(new Rect(r.x, r.yMax - r.height * corte, r.width, r.height * corte), texBolsa, new Rect(0, 0, 1, corte));
        GUI.color = new Color(0.2f, 0.11f, 0.04f, 0.9f);
        GUI.DrawTexture(r, texBorde);
        GUI.color = new Color(0.85f, 0.2f, 0.15f, 1);
        GUI.DrawTexture(r, texAmarre);
        GUI.color = Color.white;
        Texto(new Rect(r.x, r.y - 34, r.width, 30), enBolsa + "/" + Capacidad, 26, llena ? Rojo : Color.white);
    }

    // ---------- Prueba automatica con capturas ----------
    IEnumerator Foto(string carpeta, string nombre)
    {
        yield return new WaitForSeconds(0.6f);
        ScreenCapture.CaptureScreenshot(carpeta + "/" + nombre + ".png");
        yield return new WaitForSeconds(0.6f);
    }

    // Pica como un jugador: se pone frente a una veta, la rompe y recoge
    IEnumerator Picar(int cuantas)
    {
        for (int k = 0; k < cuantas; k++)
        {
            Roca r = rocas.Find(o => o.viva && HNivel[equipada] >= VPide[o.tipo]);
            if (r == null) yield break;
            pos = r.t.position + new Vector3(0, 0, -2.2f); yaw = 0; pitch = 25;
            ColocarCamara(0);
            yield return null;
            for (int i = 0; i < 30 && r.viva; i++) { Golpear(); yield return new WaitForSeconds(Pausa + 0.02f); }
            yield return new WaitForSeconds(0.9f);
        }
    }

    IEnumerator Prueba(string carpeta)
    {
        yield return new WaitForSeconds(3);
        yield return Foto(carpeta, "1-inicio");
        Empezar();
        yield return Foto(carpeta, "2-ronda");
        yield return Picar(4);
        Debug.Log("PRUEBA bolsa: " + enBolsa + " rotas: " + rotasRonda);
        yield return Foto(carpeta, "3-bolsa");
        pos = PHoyo + new Vector3(0, 0, -2); yaw = 0; pitch = 30;
        yield return Foto(carpeta, "4-alimentando");
        yield return new WaitForSeconds(2);
        Debug.Log("PRUEBA plata tras hoyo: " + plata + " comido: " + comido);
        Terminar();
        yield return Foto(carpeta, "5-arbol-inicial");
        plata = 1000;
        Comprar(Buscar("tiempo")); Comprar(Buscar("rocas")); Comprar(Buscar("cobre")); Comprar(Buscar("cerdos")); Comprar(Buscar("bolsa"));
        yield return Foto(carpeta, "6-arbol-juego");
        plata = 100000;
        for (int v = 0; v < 3; v++)
            foreach (Nodo n in Arbol)
                if (n.padre == null || N(n.padre) > 0) { Comprar(n); }
        tab = 0; elegido = null;
        yield return Foto(carpeta, "7-arbol-juego-lleno");
        tab = 1;
        yield return Foto(carpeta, "8-arbol-herramientas");
        SiguienteRonda();
        pos = new Vector3(0, 0, -9); yaw = 0; pitch = 14;
        yield return new WaitForSeconds(3);
        ColocarCamara(0);
        yield return Foto(carpeta, "9-ronda-avanzada");
        Roca cerdo = rocas[0];
        cerdo.tipo = 5; cerdo.vida = cerdo.vidaMax = 7;
        foreach (Transform t in cerdo.t) Destroy(t.gameObject);
        Modelos.Alcancia(Modelos.Grupo("modelo", cerdo.t, Vector3.zero), false);
        cerdo.t.position = new Vector3(0, 0, 3); cerdo.viva = true; cerdo.t.gameObject.SetActive(true);
        Equipar(0);
        pos = new Vector3(0, 0, 0.4f); yaw = 0; pitch = 20;
        yield return Foto(carpeta, "10-alcancia");
        double antes = plata;
        for (int i = 0; i < 20 && cerdo.viva; i++) { Golpear(); yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(2);
        Debug.Log("PRUEBA alcancia: +" + (plata - antes) + " robots: " + robots.Count);
        tactil = true;
        yield return Foto(carpeta, "11-celular");
        tactil = false;
        Terminar();
        plata = 30000; tab = 0;
        Abonar();
        Debug.Log("PRUEBA deuda: " + deuda);
        yield return Foto(carpeta, "12-deuda-pagada");
        Application.Quit();
    }
}
