using UnityEngine;

// Todo lo que se dibuja en pantalla, con estilo propio
public partial class Juego
{
    float avance, avanceVisto;
    string etapa = "";

    static readonly string[] Consejos = {
        "Habla con los demás: cada celda ve cosas distintas.",
        "La trampilla guarda hasta tres objetos.",
        "El código de la sala está oculto por si estás en directo.",
        "Lo que no te sirve a ti, le sirve a otro." };

    float Escala => Screen.height / 720f;
    float W => Screen.width / Escala;
    const float H = 720;

    Rect BotonUsar => new Rect(W - 170, H - 250, 140, 110);
    Rect BotonSoltar => new Rect(W - 170, H - 130, 140, 70);
    Rect BotonCelda => new Rect(W - 320, H - 210, 140, 70);
    Rect BotonChat => new Rect(W - 160, 100, 130, 56);
    Rect BotonMenu => new Rect(W - 160, 30, 130, 56);
    Rect Hueco(int k) => new Rect(W / 2 - Sala.MaxMano * 45 + k * 90, H - 94, 84, 70);
    int Casilla(Vector2 p) { for (int k = 0; k < Sala.MaxMano; k++) if (Hueco(k).Contains(p)) return k; return -1; }

    GUIStyle eTitulo, eSub, eTexto, eChico, eBoton, eCampo, eBarra;
    Texture2D blanco, tBoton, tSobre, tCampo;

    static Texture2D Liso(Color borde, Color centro)
    {
        var t = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) t.SetPixel(x, y, x == 0 || y == 0 || x == 7 || y == 7 ? borde : centro);
        t.Apply();
        return t;
    }

    void Estilos()
    {
        if (eTitulo != null) return;
        blanco = Liso(Color.white, Color.white);
        var hueso = new Color(0.86f, 0.83f, 0.76f);
        tBoton = Liso(new Color(0.45f, 0.4f, 0.34f), new Color(0.09f, 0.085f, 0.08f, 0.94f));
        tSobre = Liso(new Color(0.85f, 0.2f, 0.14f), new Color(0.22f, 0.06f, 0.05f, 0.96f));
        tCampo = Liso(new Color(0.5f, 0.47f, 0.4f), new Color(0.02f, 0.02f, 0.02f, 0.95f));
        GUIStyle Letra(Font f, int tam, Color c) => new GUIStyle { font = f, fontSize = tam, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = c } };
        eTitulo = Letra(fuenteTitulo, 110, hueso);
        eSub = Letra(fuenteTitulo, 34, hueso);
        eTexto = Letra(fuenteTexto, 24, hueso);
        eChico = Letra(fuenteTexto, 19, new Color(0.7f, 0.68f, 0.63f));
        eBoton = Letra(fuenteTexto, 26, hueso);
        eBoton.border = new RectOffset(2, 2, 2, 2);
        eBoton.normal.background = tBoton;
        eBoton.hover.background = eBoton.active.background = tSobre;
        eBoton.hover.textColor = eBoton.active.textColor = Color.white;
        eCampo = Letra(fuenteTexto, 30, Color.white);
        eCampo.border = new RectOffset(2, 2, 2, 2);
        eCampo.normal.background = eCampo.focused.background = tCampo;
        eCampo.focused.textColor = eCampo.hover.textColor = Color.white;
        eCampo.clipping = TextClipping.Clip;
        eBarra = new GUIStyle { border = new RectOffset(2, 2, 2, 2), normal = { background = tCampo } };
    }

    void Caja(Rect r, Color c) { var a = GUI.color; GUI.color = c; GUI.DrawTexture(r, blanco); GUI.color = a; }
    void Marco(Rect r) => GUI.Box(r, GUIContent.none, eBarra);
    bool Boton(float x, float y, float w, float h, string s) => GUI.Button(new Rect(x, y, w, h), s, eBoton);
    bool Centro(float y, string s, float w = 360)
    {
        if (!GUI.Button(new Rect(W / 2 - w / 2, y, w, 58), s, eBoton)) return false;
        Sonar("tecla");
        return true;
    }
    void Texto(float y, string s, GUIStyle e, float alto = 40) => GUI.Label(new Rect(W / 2 - 500, y, 1000, alto), s, e);

    float Deslizar(float y, string s, float v, float min, float max)
    {
        GUI.Label(new Rect(W / 2 - 330, y, 240, 40), s + "  " + v.ToString("0.00"), eTexto);
        var r = new Rect(W / 2 - 60, y + 12, 360, 16);
        Marco(r);
        Caja(new Rect(r.x + 3, r.y + 3, (r.width - 6) * Mathf.InverseLerp(min, max, v), r.height - 6), new Color(0.7f, 0.16f, 0.12f));
        var ev = Event.current;
        if ((ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag) && new Rect(r.x - 15, r.y - 14, r.width + 30, 44).Contains(ev.mousePosition))
        {
            v = Mathf.Lerp(min, max, Mathf.InverseLerp(r.x, r.xMax, ev.mousePosition.x));
            ev.Use();
        }
        return v;
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        if (fuenteTitulo == null) return;
        Estilos();
        switch (pantalla)
        {
            case Pantalla.Carga: Carga(); break;
            case Pantalla.Inicio: Inicio(); break;
            case Pantalla.Practica: Practica(); break;
            case Pantalla.Unirse: PantallaUnirse(); break;
            case Pantalla.Opciones: Opciones(); break;
            case Pantalla.Lobby: Lobby(); break;
            case Pantalla.Juego: if (!intro) Hud(); DibujarCine(); break;
            case Pantalla.Final: Final(); DibujarCine(); break;
        }
    }

    void Carga()
    {
        if (Event.current.type == EventType.Repaint) avanceVisto = Mathf.MoveTowards(avanceVisto, avance, Time.deltaTime * 0.8f);
        Caja(new Rect(0, 0, W, H), new Color(0.015f, 0.015f, 0.018f));
        // Candado dibujado con rectangulos
        float cx = W / 2;
        var gris_ = new Color(0.5f, 0.47f, 0.42f);
        Caja(new Rect(cx - 38, 130, 14, 60), gris_); Caja(new Rect(cx + 24, 130, 14, 60), gris_); Caja(new Rect(cx - 38, 126, 76, 14), gris_);
        Caja(new Rect(cx - 56, 180, 112, 86), new Color(0.55f, 0.13f, 0.1f));
        Caja(new Rect(cx - 8, 205, 16, 16), Color.black); Caja(new Rect(cx - 4, 215, 8, 28), Color.black);
        Texto(300, "CERROJO", eTitulo, 130);
        var r = new Rect(cx - 220, 500, 440, 20);
        Marco(r);
        Caja(new Rect(r.x + 3, r.y + 3, (r.width - 6) * avanceVisto, r.height - 6), new Color(0.72f, 0.16f, 0.12f));
        Texto(530, etapa + "...", eTexto);
        Texto(640, Consejos[(int)(Time.realtimeSinceStartup / 3) % Consejos.Length], eChico);
    }

    void Velo(float a = 0.45f) => Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, a));

    void Inicio()
    {
        Velo();
        Texto(70, "CERROJO", eTitulo, 130);
        Texto(200, "Nadie sale solo", eSub);
        if (Centro(285, "Crear sala")) { aviso = "Creando sala..."; CrearSala(); }
        if (Centro(355, "Unirse con código")) { pantalla = Pantalla.Unirse; aviso = ""; codigo = ""; }
        if (Centro(425, "Jugar solo")) { pantalla = Pantalla.Practica; aviso = ""; }
        if (Centro(495, "Opciones")) { volverDeOpciones = pantalla; pantalla = Pantalla.Opciones; }
        if (Centro(565, "Salir")) Application.Quit();
        GUI.Label(new Rect(W / 2 - 290, 642, 180, 40), "Tu nombre", eChico);
        nombre = GUI.TextField(new Rect(W / 2 - 120, 640, 240, 44), nombre, 14, eCampo);
        Texto(684, aviso, eChico, 30);
    }

    void Practica()
    {
        Velo();
        Texto(90, "JUGAR SOLO", eSub, 60);
        Texto(160, "Controlas todas las celdas y cambias con " + (tactil ? "el botón CELDA" : "Tab") + ".", eTexto);
        for (int n = 2; n <= 4; n++) if (Centro(150 + n * 75, n + " celdas")) Practicar(n);
        if (Centro(540, "Volver")) pantalla = Pantalla.Inicio;
    }

    void PantallaUnirse()
    {
        Velo();
        Texto(120, "UNIRSE A UNA SALA", eSub, 60);
        Texto(210, "Escribe el código", eTexto);
        var r = new Rect(W / 2 - 180, 260, 360, 64);
        codigo = (verCodigo ? GUI.TextField(r, codigo, 6, eCampo) : GUI.PasswordField(r, codigo, '*', 6, eCampo)).ToUpperInvariant();
        if (Centro(340, verCodigo ? "Ocultar código" : "Mostrar código", 260)) verCodigo = !verCodigo;
        if (Centro(420, "Entrar")) { if (codigo.Trim().Length == 6) { aviso = "Entrando..."; Entrar(codigo); } else aviso = "El código tiene 6 letras"; }
        if (Centro(490, "Volver")) { pantalla = Pantalla.Inicio; aviso = ""; }
        Texto(580, aviso, eTexto);
    }

    void Opciones()
    {
        Velo(0.55f);
        Texto(60, "OPCIONES", eSub, 60);
        float g = Deslizar(160, "Gamma", gamma, 0.8f, 1.8f), s = Deslizar(220, "Saturación", saturacion, 0.5f, 1.6f);
        float gr = Deslizar(280, "Tono gris", gris, 0, 0.7f), v = Deslizar(340, "Volumen", volumen, 0, 1);
        sens = Deslizar(400, "Sensibilidad", sens, 0.5f, 5);
        float ve = Deslizar(450, "Tono película", verde, 0, 1);
        if (ve != verde) { verde = ve; AplicarImagen(); }
        if (g != gamma || s != saturacion || gr != gris || v != volumen) { gamma = g; saturacion = s; gris = gr; volumen = v; AplicarImagen(); }
        if (!tactil && Centro(510, Screen.fullScreen ? "Poner en ventana" : "Pantalla completa")) Screen.fullScreen = !Screen.fullScreen;
        if (Centro(580, "Volver"))
        {
            PlayerPrefs.SetFloat("gamma", gamma); PlayerPrefs.SetFloat("sat", saturacion); PlayerPrefs.SetFloat("gris", gris);
            PlayerPrefs.SetFloat("vol", volumen); PlayerPrefs.SetFloat("verde", verde); PlayerPrefs.SetFloat("sens", sens); PlayerPrefs.Save();
            pantalla = volverDeOpciones;
        }
    }

    // Codigo tapado por defecto: se puede copiar sin mostrarlo
    void PanelCodigo(float y)
    {
        Texto(y, "CÓDIGO DE LA SALA", eChico, 26);
        var r = new Rect(W / 2 - 190, y + 30, 380, 76);
        Marco(r);
        GUI.Label(r, verCodigo ? red.Codigo : "* * * * * *", eSub);
        if (Boton(W / 2 - 190, y + 114, 184, 52, verCodigo ? "Ocultar" : "Mostrar")) verCodigo = !verCodigo;
        if (Boton(W / 2 + 6, y + 114, 184, 52, "Copiar")) { GUIUtility.systemCopyBuffer = red.Codigo; Avisar("Código copiado"); }
    }

    void Lobby()
    {
        Velo();
        if (red == null) return;
        Texto(40, "SALA DE ESPERA", eSub, 60);
        PanelCodigo(115);
        var partes = lista == "" ? new string[0] : lista.Split(';');
        float y = 310;
        foreach (var p in partes)
        {
            var d = p.Split(':');
            if (d.Length == 2 && int.TryParse(d[0], out var c)) { Texto(y, "Celda " + (c + 1) + "  -  " + d[1], eTexto, 34); y += 36; }
        }
        if (invitado) Texto(480, "Esperando a que el anfitrión empiece...", eTexto);
        else if (otros.Count > 0) { if (Centro(480, "EMPEZAR")) { int n = 2; foreach (var o in otros.Values) n = Mathf.Max(n, o.celda + 1); Empezar(n); MandarEstado(); } }
        else Texto(480, "Pasa el código a tus amigos (de 2 a 4 jugadores)", eTexto);
        if (Centro(580, "Salir de la sala")) Salir("");
        if (tAviso > 0) Texto(660, aviso, eChico);
        if (Event.current.type == EventType.Repaint) tAviso -= Time.deltaTime;
    }

    void Hud()
    {
        if (sala == null) return;
        // Barra superior
        Caja(new Rect(20, 20, 470, 92), new Color(0, 0, 0, 0.55f));
        var izq = new GUIStyle(eTexto) { alignment = TextAnchor.MiddleLeft };
        var t = Mathf.Max(0, Mathf.CeilToInt(sala.tiempo));
        GUI.Label(new Rect(36, 24, 330, 30), "SALA " + (sala.nivel + 1) + "/" + Sala.Niveles + "  " + Sala.Titulos[sala.nivel], izq);
        var reloj = new GUIStyle(eSub) { alignment = TextAnchor.MiddleRight };
        if (t < 30) reloj.normal.textColor = new Color(1, 0.3f, 0.25f);
        GUI.Label(new Rect(360, 22, 115, 36), t / 60 + ":" + (t % 60).ToString("00"), reloj);
        GUI.Label(new Rect(36, 56, 440, 52), Sala.Pistas[sala.nivel], new GUIStyle(eChico) { alignment = TextAnchor.UpperLeft });
        GUI.Label(new Rect(36, 114, 440, 28), "Estás en la celda " + (celda + 1), new GUIStyle(eChico) { alignment = TextAnchor.MiddleLeft });
        if (enLinea) GUI.Label(new Rect(W - 470, 36, 290, 40), "Código: " + (verCodigo ? red.Codigo : "* * * * * *"), new GUIStyle(eChico) { alignment = TextAnchor.MiddleRight });
        for (int i = 0; i < mensajes.Count; i++)
            if (Time.time - mensajes[i].t < 9) GUI.Label(new Rect(36, 150 + i * 30, 600, 30), mensajes[i].s, new GUIStyle(eTexto) { alignment = TextAnchor.MiddleLeft });

        if (tTitulo > 0 && !pausa && !teclado && !chat)
        {
            var e = new GUIStyle(eSub) { fontSize = 58 };
            e.normal.textColor = new Color(0.9f, 0.86f, 0.78f, Mathf.Clamp01(tTitulo));
            Texto(170, Sala.Titulos[sala.nivel], e, 80);
        }
        if (sala.abierta && !pausa) Texto(150, "PUERTAS ABIERTAS\nEntren todos para seguir", eSub, 100);

        // Mira y ayuda
        bool libre = !pausa && !teclado && !chat;
        if (libre)
        {
            Caja(new Rect(W / 2 - 3, H / 2 - 3, 6, 6), new Color(1, 1, 1, 0.75f));
            var q = vista ? null : Apuntado(new Vector2(Screen.width / 2f, Screen.height / 2f));
            var s = Describir(q);
            if (s != "") Texto(H / 2 + 24, s, eTexto);
            if (tAviso > 0) Texto(H / 2 + 62, aviso, eSub, 44);
            if (valvula >= 0)
            {
                var r = new Rect(W / 2 - 120, H / 2 + 110, 240, 18);
                Marco(r);
                Caja(new Rect(r.x + 3, r.y + 3, (r.width - 6) * girando, r.height - 6), new Color(0.9f, 0.6f, 0.15f));
            }
        }
        // Lo que llevas
        var manos = Manos;
        for (int k = 0; k < Sala.MaxMano; k++)
        {
            var r = Hueco(k);
            GUI.Box(r, GUIContent.none, eBarra);
            if (k == sel && k < manos.Count) { Caja(new Rect(r.x, r.yMax - 6, r.width, 6), new Color(0.85f, 0.2f, 0.14f)); }
            if (k < manos.Count)
            {
                if (manos[k].tipo == Tipo.Llave) Caja(new Rect(r.x + 4, r.y + 4, r.width - 8, 6), TonoLlave[manos[k].dato]);
                GUI.Label(new Rect(r.x + 3, r.y + 6, r.width - 6, r.height - 10), Nombre(manos[k]), eChico);
            }
        }
        if (tactil && libre)
        {
            GUI.Box(BotonUsar, "USAR", eBoton);
            GUI.Box(BotonSoltar, "SOLTAR", eBoton);
            GUI.Box(BotonCelda, "CELDA", eBoton);
            GUI.Box(BotonChat, "CHAT", eBoton);
            GUI.Box(BotonMenu, "MENÚ", eBoton);
        }
        else if (!tactil && libre)
            GUI.Label(new Rect(20, H - 24, W, 22), "WASD moverte  ·  Clic usar  ·  Q soltar  ·  1-6 elegir  ·  Tab cambiar celda  ·  T chat  ·  Esc menú", new GUIStyle(eChico) { fontSize = 15, alignment = TextAnchor.MiddleLeft });

        if (teclado) Numeros();
        if (chat) Charla();
        if (pausa) Pausa();
    }

    void Numeros()
    {
        var a = sala.aparatos[tecladoDe];
        Velo(0.6f);
        Texto(70, "CÓDIGO", eSub, 50);
        var s = a.entrada.PadRight(3, '-');
        Texto(130, s[0] + "  " + s[1] + "  " + s[2], eTitulo, 110);
        for (int k = 0; k < 9; k++)
            if (Boton(W / 2 - 165 + k % 3 * 112, 260 + k / 3 * 84, 106, 78, (k + 1).ToString())) Accion("K " + tecladoDe + " " + (k + 1));
        if (Boton(W / 2 - 53, 512, 106, 78, "0")) Accion("K " + tecladoDe + " 0");
        if (Centro(610, "Cerrar", 240)) { teclado = false; Capturar(true); }
        if (tRojo > 0) Texto(236, "Código incorrecto", eTexto, 24);
    }

    static readonly string[] Frases = { "Mira la trampilla", "Necesito eso", "Te lo mandé", "Aprieta tu botón", "¡Rápido!", "Ya terminé" };

    void Charla()
    {
        Velo(0.55f);
        for (int k = 0; k < Frases.Length; k++)
            if (Boton(W / 2 - 330 + k % 2 * 336, 140 + k / 2 * 70, 324, 60, Frases[k])) Hablar(Frases[k]);
        var ev = Event.current;
        if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)) { Hablar(textoChat); chat = false; Capturar(true); ev.Use(); }
        GUI.SetNextControlName("chat");
        textoChat = GUI.TextField(new Rect(W / 2 - 330, 370, 500, 56), textoChat, 60, eCampo);
        if (!tactil) GUI.FocusControl("chat");
        if (Boton(W / 2 + 180, 370, 150, 56, "Enviar")) Hablar(textoChat);
        if (Centro(460, "Cerrar", 240)) { chat = false; Capturar(true); }
    }

    void Pausa()
    {
        if (pantallaPausa)
        {
            // Las opciones se dibujan solas para que no se pulsen los botones de atras
            Velo(0.85f);
            Opciones();
            if (pantalla != Pantalla.Juego) { pantalla = Pantalla.Juego; pantallaPausa = false; }
            return;
        }
        Velo(0.7f);
        Texto(40, "PAUSA", eSub, 60);
        if (enLinea) PanelCodigo(110);
        if (Centro(310, "Continuar")) { pausa = false; Capturar(true); }
        if (Centro(380, "Opciones")) { pantallaPausa = true; }
        float y = 450;
        if (!invitado) { if (Centro(y, "Reiniciar esta sala")) { Nivel(sala.nivel, sala.celdas); pausa = false; Capturar(true); } y += 70; }
        if (Centro(y, "Salir al menú")) { Salir(""); return; }
        if (tAviso > 0) Texto(660, aviso, eChico);
    }
    bool pantallaPausa;

    void Final()
    {
        Velo(0.7f);
        Texto(130, "ESCAPARON", eTitulo, 130);
        Texto(290, "Salieron las " + sala.celdas + " celdas en " + (int)total / 60 + " min " + (int)total % 60 + " s", eSub, 50);
        Texto(360, "Nadie se quedó atrás.", eTexto);
        if (Centro(480, "Volver al menú")) Salir("");
    }
}
