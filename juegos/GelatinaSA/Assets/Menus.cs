using System;
using System.Collections.Generic;
using UnityEngine;

// Menu principal, sala, descanso entre rondas, pausa, ajustes y ciudad
public partial class Juego
{
    Panel volverAjustes;
    bool confirmarNueva, invertirY, pantallaCompleta = true, vsync = true, verFps;
    float volumen = 1, campoVision = 68, fps = 60;
    int calidad = 2, limiteFps = 144;
    GUIStyle sCampo;
    static readonly string[] NombreCalidad = { "Baja", "Media", "Alta" };
    static readonly int[] Limites = { 30, 60, 120, 144, 240, 0 };

    // ---------- Ajustes guardados ----------
    void CargarAjustes()
    {
        bool movil = Application.isMobilePlatform;
        sens = PlayerPrefs.GetFloat("sens", 2);
        volumen = PlayerPrefs.GetFloat("volumen", 1);
        campoVision = PlayerPrefs.GetFloat("fov", 68);
        invertirY = PlayerPrefs.GetInt("invertirY", 0) == 1;
        calidad = PlayerPrefs.GetInt("calidad", movil ? 0 : 2);
        vsync = PlayerPrefs.GetInt("vsync", movil ? 0 : 1) == 1;
        limiteFps = PlayerPrefs.GetInt("limiteFps", movil ? 60 : 144);
        verFps = PlayerPrefs.GetInt("verFps", 0) == 1;
        pantallaCompleta = Screen.fullScreen;
        AplicarAjustes();
    }

    void AplicarAjustes()
    {
        AudioListener.volume = volumen;
        if (cam != null) cam.fieldOfView = campoVision;
        QualitySettings.shadows = calidad == 0 ? ShadowQuality.Disable : calidad == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
        QualitySettings.shadowDistance = calidad == 2 ? 45 : 28;
        QualitySettings.antiAliasing = calidad == 0 ? 0 : calidad == 1 ? 2 : 4;
        QualitySettings.pixelLightCount = calidad == 0 ? 2 : calidad == 1 ? 4 : 8;
        QualitySettings.anisotropicFiltering = calidad == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
        QualitySettings.vSyncCount = vsync ? 1 : 0;
        Application.targetFrameRate = vsync && !Application.isMobilePlatform || limiteFps == 0 ? -1 : limiteFps;
    }

    void GuardarAjustes()
    {
        PlayerPrefs.SetFloat("sens", sens);
        PlayerPrefs.SetFloat("volumen", volumen);
        PlayerPrefs.SetFloat("fov", campoVision);
        PlayerPrefs.SetInt("invertirY", invertirY ? 1 : 0);
        PlayerPrefs.SetInt("calidad", calidad);
        PlayerPrefs.SetInt("vsync", vsync ? 1 : 0);
        PlayerPrefs.SetInt("limiteFps", limiteFps);
        PlayerPrefs.SetInt("verFps", verFps ? 1 : 0);
        AplicarAjustes();
    }

    // ---------- Reparto ----------
    void OnGUI()
    {
        if (muerto || tRedondo == null) return;
        // El bot no necesita dibujar la interfaz salvo para las fotos
        if (prueba && !pruebaRed && listo && jugando && enFoto == 0 && cortina < 0) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        if (!listo) { PantallaCarga(); return; }
        if (sCampo == null)
        {
            sCampo = new GUIStyle { font = fTitulo, fontSize = 30, alignment = TextAnchor.MiddleCenter };
            sCampo.normal.textColor = sCampo.focused.textColor = sCampo.hover.textColor = Crema;
        }
        GUI.skin.settings.cursorColor = Crema;
        GUI.enabled = !EnCortina;
        Pantalla();
        GUI.enabled = true;
        DibujarCortina();
        if (verFps)
        {
            if (Event.current.type == EventType.Repaint) fps = Mathf.Lerp(fps, 1 / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.05f);
            Texto(new Rect(W - 130, 692, 118, 24), Mathf.RoundToInt(fps) + " FPS", 16, Crema, TextAnchor.MiddleRight);
        }
    }

    void Pantalla()
    {
        if (historia >= 0 && jugando) { PantallaHistoria(); return; }
        switch (panel)
        {
            case Panel.Inicio: MenuPrincipal(); return;
            case Panel.Multi: MenuMulti(); return;
            case Panel.Ajustes: Ajustes(); return;
            case Panel.Sala: Lobby(); return;
        }
        if (enCiudad) { PantallaCiudad(); return; }
        if (panel == Panel.Ninguno) { Carteles(); Marcador(); Juego2D(); }
        if (panel == Panel.Descanso) Descanso();
        if (panel == Panel.Tienda) Tienda();
        if (panel == Panel.Apuesta) { Marcador(); PantallaApuesta(); }
        if (panel == Panel.Menu) { Marcador(); MenuPausa(); }
        if (panel == Panel.Derrota) Derrota();
        if (panel == Panel.Victoria) Victoria();
        if (panel == Panel.Vestuario) PantallaVestuario();
        if (panel == Panel.Cartas && enCasino) InterfazMesa();
        if (panel == Panel.Vasos) { Marcador(); PantallaVasos(); }
        if (panel == Panel.Robots) { Marcador(); PantallaRobots(); }
        if (panel == Panel.Mercader) PantallaMercader();
    }

    void Velo(float a) => Fondo(new Rect(0, 0, W, 720), Alfa(Tinta, a));

    void Logo(Rect r, int talla)
    {
        var l = new Rect(r.x, r.y, r.width, talla * 1.15f);
        Texto(new Rect(l.x, l.y + 6, l.width, l.height), "GELATINA", talla, Oscurecer(Lima, 0.3f), TextAnchor.MiddleCenter, true, talla * 0.085f);
        Texto(l, "GELATINA", talla, Lima, TextAnchor.MiddleCenter, true);
        // Mitad de arriba mas clara: brillo de gelatina
        GUI.BeginGroup(new Rect(l.x, l.y, l.width, l.height * 0.48f));
        Texto(new Rect(0, 0, l.width, l.height), "GELATINA", talla, Claro(Lima, 0.45f), TextAnchor.MiddleCenter, true);
        GUI.EndGroup();
        var s = new Rect(r.center.x - talla * 0.8f, l.yMax - talla * 0.06f, talla * 1.6f, talla * 0.58f);
        Carta(s, Rosa, 14);
        Titular(s, "S. A.", Mathf.RoundToInt(talla * 0.38f), Crema);
    }

    // ---------- Menu principal ----------
    Transform escaparate, heroe;

    void CrearEscaparate()
    {
        escaparate = Grupo("Escaparate", Vector3.zero);
        var puestos = new[] { new Vector4(0.9f, 12.3f, 1.9f, -1), new Vector4(1.45f, 10.6f, 0.85f, 0), new Vector4(2.45f, 11.9f, 1.1f, 1), new Vector4(2.3f, 13.4f, 1.25f, 2), new Vector4(-0.7f, 13.6f, 1.3f, 3) };
        foreach (var p in puestos)
        {
            var g = Grupo("Muestra", new Vector3(p.x, 0, p.y), escaparate);
            g.localScale = Vector3.one * p.z;
            g.rotation = Quaternion.LookRotation(g.position - new Vector3(-0.3f, 0, 7.4f));
            ModeloBicho(p.w < 0 ? 0 : (int)p.w, p.w < 0, g);
        }
        // El protagonista, con su polera
        heroe = ModeloAvatar(yo.atuendo);
        heroe.position = new Vector3(0.1f, 0, 10.5f);
        heroe.rotation = Quaternion.LookRotation(new Vector3(-0.3f, 0, 7.4f) - heroe.position);
    }

    void AnimarEscaparate()
    {
        if (escaparate == null) return;
        if (escaparate.gameObject.activeSelf == jugando) { escaparate.gameObject.SetActive(!jugando); heroe.gameObject.SetActive(!jugando); }
        if (jugando) return;
        AnimarCuerpo(heroe, 0, 0, -45 - Mathf.Sin(Time.unscaledTime * 2) * 8);
        for (int i = 0; i < escaparate.childCount; i++)
        {
            var c = escaparate.GetChild(i).GetChild(0);
            float h = Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 2.6f + i * 1.9f));
            c.localPosition = new Vector3(0, h * 0.3f, 0);
            float k = h > 0 ? -h * 0.1f : Mathf.Sin(Time.unscaledTime * 9 + i) * 0.03f;
            c.localScale = new Vector3(1 + k, 1 - k, 1 + k);
        }
    }

    void MenuPrincipal()
    {
        Imagen(new Rect(0, 0, Mathf.Min(W, 820), 720), tLado, Alfa(Tinta, 0.96f));
        Logo(new Rect(30, 34, 500, 200), 100);
        float x = 80, y = 248, ancho = 400;
        bool hayPartida = ronda > 1;
        if (Boton(new Rect(x, y, ancho, 76), hayPartida ? "CONTINUAR · Ronda " + ronda : "JUGAR", Lima, (int)Ico.Jugar)) JugarDesdeMenu();
        y += 88;
        if (hayPartida)
        {
            if (Boton(new Rect(x, y, ancho, 60), confirmarNueva ? "¿Seguro? Se pierde" : "NUEVA PARTIDA", confirmarNueva ? Rojo : Naranja, (int)Ico.Girar))
            {
                if (confirmarNueva) Transicion("Nueva partida", () => { ReiniciarRondas(); EmpezarSolo(); }); else confirmarNueva = true;
            }
            y += 72;
        }
        if (Boton(new Rect(x, y, ancho, 66), "JUGAR ONLINE", Cielo, (int)Ico.Mundo)) { panel = Panel.Multi; estadoRed = ""; }
        y += 78;
        if (Boton(new Rect(x, y, ancho, 60), "AJUSTES", Morado, (int)Ico.Engranaje)) { volverAjustes = Panel.Inicio; panel = Panel.Ajustes; }
        y += 72;
        if (!tactil && Boton(new Rect(x, y, ancho, 60), "SALIR", Rojo, (int)Ico.Puerta)) Application.Quit();

        var m = new Rect(W - 236, 20, 216, 54);
        Carta(m, Noche, 18);
        Texto(m, "Mejor ronda: " + mejorRonda, 20, Dorado, TextAnchor.MiddleCenter, true);
        var fin = new Rect(W - 236, 82, 216, 40);
        Carta(fin, Noche, 16);
        Texto(fin, "Finales: " + CuantosFinales + " / " + NombreFinal.Length, 17, Crema, TextAnchor.MiddleCenter, true);
        Texto(new Rect(W - 620, 668, 596, 30), "Aplasta, tritura, vende y sobrevive " + RondaFinal + " rondas", 22, Crema, TextAnchor.MiddleRight, true, 2);
        if (!tactil) { float w = Tecla(x, 672, "Enter"); Texto(new Rect(x + w + 8, 672, 100, 30), "jugar", 16, Apagado, TextAnchor.MiddleLeft); }
        if (estadoRed != "") Texto(new Rect(0, 640, W, 30), estadoRed, 20, Rosa);
    }

    void JugarDesdeMenu() => Transicion(ronda > 1 ? "Volviendo a la fábrica" : "Ronda 1", EmpezarSolo);

    void Campo(Rect r, ref string s, int largo)
    {
        Redondo(r, Tinta, 16);
        Redondo(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Hex(0x3b2f5e), 13);
        s = GUI.TextField(r, s, largo, sCampo);
    }

    void MenuMulti()
    {
        if (codigo == "") codigo = PlayerPrefs.GetString("ultimaSala", "");
        Velo(0.72f);
        Cintillo(W / 2, 34, 500, "JUGAR ONLINE", Cielo);
        Texto(new Rect(0, 124, W, 30), "Hasta 4 jugadores por internet, con un código de sala", 20, Apagado);
        Texto(new Rect(0, 164, W, 28), "TU NOMBRE", 20, Crema, TextAnchor.MiddleCenter, true);
        var nombre = yo.nombre;
        Campo(new Rect(W / 2 - 170, 196, 340, 52), ref nombre, 12);
        yo.nombre = Limpio(nombre);

        var a = new Rect(W / 2 - 430, 278, 410, 280);
        Carta(a, Noche);
        Titular(new Rect(a.x, a.y + 20, a.width, 44), "Crear sala", 34, Dorado);
        Texto(new Rect(a.x + 30, a.y + 76, a.width - 60, 80), "Sigues tu partida (ronda " + ronda + ") e invitas a tus amigos con un código.", 19, Crema, TextAnchor.MiddleCenter, false, 0, true);
        if (Boton(new Rect(a.x + 40, a.y + 178, a.width - 80, 72), "CREAR", Lima, (int)Ico.Jugar) && yo.nombre != "" && Conectar(true, "")) Transicion("Abriendo la sala", EmpezarSala);

        var b = new Rect(W / 2 + 20, 278, 410, 280);
        Carta(b, Noche);
        Titular(new Rect(b.x, b.y + 20, b.width, 44), "Unirse", 34, Rosa);
        Texto(new Rect(b.x, b.y + 68, b.width, 26), "Escribe el código de la sala", 18, Apagado);
        Campo(new Rect(b.x + 80, b.y + 102, b.width - 160, 56), ref codigo, 6);
        codigo = codigo.ToUpperInvariant();
        if (Boton(new Rect(b.x + 40, b.y + 178, b.width - 80, 72), "UNIRSE", Rosa, (int)Ico.Flecha, codigo.Length == 6) && yo.nombre != "" && Conectar(false, codigo)) Transicion("Entrando a la sala", EmpezarSala);

        Texto(new Rect(0, 574, W, 30), estadoRed, 20, Rosa);
        if (Boton(new Rect(W / 2 - 130, 622, 260, 62), "VOLVER", Gris, (int)Ico.Atras)) panel = Panel.Inicio;
    }

    void Lobby()
    {
        Velo(0.65f);
        var r = new Rect(W / 2 - 310, 76, 620, 612);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 40, 340, "TU SALA", Cielo, 36);
        Texto(new Rect(r.x, r.y + 56, r.width, 26), "Pasa este código a tus amigos", 18, Apagado);
        string cod = red != null ? CodigoVisible : "------";
        for (int i = 0; i < cod.Length; i++)
        {
            var f = new Rect(W / 2 - cod.Length * 36 + i * 72, r.y + 90, 64, 78);
            Carta(f, Uva, 14);
            Titular(f, cod[i].ToString(), 46, Dorado);
        }
        if (red != null && Boton(new Rect(W / 2 - 250, r.y + 184, 240, 50), verCodigo ? "Ocultar código" : "Mostrar código", Morado)) verCodigo = !verCodigo;
        if (red != null && Boton(new Rect(W / 2 + 10, r.y + 184, 240, 50), "Copiar código", Cielo)) GUIUtility.systemCopyBuffer = red.Codigo;
        var jugadores = new List<string> { yo.nombre + " (tú)" };
        foreach (var j in otros.Values) jugadores.Add(j.nombre);
        for (int i = 0; i < 4; i++)
        {
            var f = new Rect(W / 2 - 250 + (i % 2) * 254, r.y + 254 + (i / 2) * 74, 246, 64);
            bool hay = i < jugadores.Count;
            Carta(f, hay ? Uva : Oscurecer(Noche, 0.3f), 16);
            if (hay) Dib(Ico.Gota, new Rect(f.x + 14, f.y + 12, 40, 40), ColorBicho[i]);
            Texto(new Rect(f.x + 58, f.y, f.width - 66, f.height), hay ? jugadores[i] : "Libre", 22, hay ? Crema : Gris, TextAnchor.MiddleCenter, true);
        }
        if (esInvitado) Texto(new Rect(r.x, r.y + 430, r.width, 60), "Esperando a que el anfitrión empiece...", 22, Crema);
        else if (Boton(new Rect(W / 2 - 180, r.y + 430, 360, 74), "EMPEZAR", Lima, (int)Ico.Jugar)) Transicion("¡Vamos!", () => { if (ronda > 1) EntrarFase(Descanso_); else EmpezarRonda(); });
        if (Boton(new Rect(W / 2 - 130, r.y + 526, 260, 56), "Salir de la sala", Rojo, (int)Ico.Puerta)) Transicion("Menú principal", () => Salir(""));
    }

    void EmpezarSolo()
    {
        confirmarNueva = false;
        jugando = true;
        if (ronda > 1) EntrarFase(Descanso_);
        else EmpezarRonda();
        EmpezarHistoria();
    }

    void EmpezarSala()
    {
        PlayerPrefs.SetString("nombre", yo.nombre);
        jugando = true;
        EntrarFase(Sala_);
        EmpezarHistoria();
    }

    // ---------- Ajustes ----------
    void Ajustes()
    {
        Velo(0.78f);
        float ancho = Mathf.Min(1040, W - 24), col = (ancho - 60) / 2;
        var r = new Rect(W / 2 - ancho / 2, 80, ancho, 530);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 40, 360, "AJUSTES", Morado);
        var a = new Rect(r.x + 20, r.y + 74, col, 430);
        var b = new Rect(a.xMax + 20, a.y, col, 430);
        Carta(a, Uva, 18); Carta(b, Uva, 18);
        Titular(new Rect(a.x, a.y + 10, a.width, 40), "Juego", 30, Dorado);
        Titular(new Rect(b.x, b.y + 10, b.width, 40), "Gráficos", 30, Dorado);
        bool cambio = false;

        float y = a.y + 70;
        cambio |= Regla(a, ref y, "Sensibilidad", ref sens, 0.5f, 5, sens.ToString("0.0"));
        cambio |= Regla(a, ref y, "Volumen", ref volumen, 0, 1, Mathf.RoundToInt(volumen * 100) + "%");
        cambio |= Regla(a, ref y, "Campo de visión", ref campoVision, 55, 95, Mathf.RoundToInt(campoVision) + "°");
        if (Opcion(a, ref y, "Invertir vertical", invertirY ? "Sí" : "No") != 0) { invertirY = !invertirY; cambio = true; }

        y = b.y + 66;
        int d = Opcion(b, ref y, "Calidad", NombreCalidad[calidad]);
        if (d != 0) { calidad = (calidad + d + 3) % 3; cambio = true; }
        if (!tactil)
        {
            if (Opcion(b, ref y, "Pantalla completa", pantallaCompleta ? "Sí" : "No") != 0)
            {
                pantallaCompleta = !pantallaCompleta;
                var res = Screen.currentResolution;
                if (pantallaCompleta) Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
            d = Opcion(b, ref y, "Resolución", Screen.width + " × " + Screen.height);
            if (d != 0) CambiarResolucion(d);
            if (Opcion(b, ref y, "Sincronía vertical", vsync ? "Sí" : "No") != 0) { vsync = !vsync; cambio = true; }
        }
        d = Opcion(b, ref y, "Límite de FPS", limiteFps == 0 ? "Sin límite" : limiteFps.ToString());
        if (d != 0) { int i = Mathf.Max(0, Array.IndexOf(Limites, limiteFps)); limiteFps = Limites[(i + d + Limites.Length) % Limites.Length]; cambio = true; }
        if (Opcion(b, ref y, "Mostrar FPS", verFps ? "Sí" : "No") != 0) { verFps = !verFps; cambio = true; }
        if (cambio) GuardarAjustes();

        if (Boton(new Rect(W / 2 - 140, r.yMax + 22, 280, 64), "LISTO", Lima, (int)Ico.Atras)) panel = volverAjustes;
    }

    bool Regla(Rect col, ref float y, string nombre, ref float v, float min, float max, string texto)
    {
        Texto(new Rect(col.x + 26, y, col.width - 52, 30), nombre, 20, Crema, TextAnchor.MiddleLeft);
        Texto(new Rect(col.x + 26, y, col.width - 52, 30), texto, 20, Dorado, TextAnchor.MiddleRight, true);
        float n = Deslizador(new Rect(col.x + 36, y + 36, col.width - 72, 30), v, min, max);
        y += 94;
        if (Mathf.Approximately(n, v)) return false;
        v = n;
        return true;
    }

    int Opcion(Rect col, ref float y, string nombre, string valor)
    {
        Texto(new Rect(col.x + 22, y, col.width - 270, 44), nombre, 19, Crema, TextAnchor.MiddleLeft);
        int d = Selector(new Rect(col.xMax - 250, y, 230, 44), valor);
        y += 60;
        return d;
    }

    void CambiarResolucion(int paso)
    {
        var lista = new List<Vector2Int>();
        foreach (var r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (r.height >= 600 && !lista.Contains(v)) lista.Add(v);
        }
        if (lista.Count == 0) return;
        int i = lista.IndexOf(new Vector2Int(Screen.width, Screen.height));
        i = i < 0 ? lista.Count - 1 : (i + paso + lista.Count) % lista.Count;
        Screen.SetResolution(lista[i].x, lista[i].y, Screen.fullScreenMode);
    }

    // ---------- Pausa ----------
    void MenuPausa()
    {
        Velo(0.7f);
        var r = new Rect(W / 2 - 250, 150, 500, 440);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 110, 320, "PAUSA", Lima);
        Texto(new Rect(r.x, r.y + 58, r.width, 30), EnGrupo ? (Pausado ? "Juego detenido: todos en pausa" : "En pausa " + pausas + " de " + Jugadores + " · se detiene cuando pausen todos") : "Ronda " + ronda + " · juego detenido", 19, Apagado);
        if (Boton(new Rect(r.x + 60, r.y + 108, 380, 72), "Seguir jugando", Lima, (int)Ico.Jugar)) panel = Panel.Ninguno;
        if (Boton(new Rect(r.x + 60, r.y + 196, 380, 68), "Ajustes", Morado, (int)Ico.Engranaje)) { volverAjustes = Panel.Menu; panel = Panel.Ajustes; }
        if (Boton(new Rect(r.x + 60, r.y + 280, 380, 68), "Menú principal", Rojo, (int)Ico.Puerta)) Transicion("Menú principal", () => Salir(""));
        Texto(new Rect(r.x, r.y + 376, r.width, 30), "Al salir, la ronda actual empieza de nuevo", 17, Apagado);
    }

    // ---------- Entre rondas ----------
    void Descanso()
    {
        Velo(0.68f);
        Cintillo(W / 2, 40, 640, ronda > 1 ? "¡RONDA " + (ronda - 1) + " SUPERADA!" : "DESCANSO", Naranja, 46);
        var info = new Rect(W / 2 - 330, 142, 660, 52);
        Carta(info, Noche, 26);
        int hito = ronda - 1;
        if (hito >= 10 && hito <= 40 && hito % 10 == 0) Pildora(W / 2, 208, Diario[hito / 10 - 1], 17, Dorado);
        Texto(info, "Ronda " + ronda + ":  vende $" + Num(Cuota) + " en " + (int)DuracionRonda + " s     ·     Tienes $" + Num(dinero), 20, Crema, TextAnchor.MiddleCenter, true);
        if (Tarjeton(new Rect(W / 2 - 444, 226, 280, 340), "CIUDAD", "Construye tu ciudadcita", Morado, 105, "1")) IrALaCiudad();
        if (Tarjeton(new Rect(W / 2 - 140, 226, 280, 340), "TIENDA", "Herramientas y mejoras", Cielo, 100, "2")) AbrirTienda();
        string listos = Listos + " de " + Jugadores + " listos";
        if (Tarjeton(new Rect(W / 2 + 164, 226, 280, 340), EnGrupo && yo.listo ? "¡LISTO!" : "CONTINUAR", EnGrupo ? listos : "Jugar la ronda " + ronda, EnGrupo && yo.listo ? Naranja : Lima, -1, "Enter")) Continuar();
        var menu = new Rect(W / 2 - 130, 632, 260, 56);
        if (ronda > 1)
            Texto(new Rect(0, 566, W, 22), (avisoPatio != "" ? avisoPatio + "  ·  " : "") + "Cada uno puso $" + Num(ParteCuota) + " de la cuota" + (ronda % CadaHorda == 0 ? "  ·  ¡CUIDADO: mañana hay HORDA!" : ""), 17, ronda % CadaHorda == 0 || avisoPatio != "" ? Naranja : Crema);
        if (HayMercader && Boton(new Rect(W - 300, 142, 280, 56), "¡Llegó el comerciante!", Morado, (int)Ico.Carro)) panel = Panel.Mercader;
        if (deuda > 0)
        {
            Texto(new Rect(0, 586, W, 28), "Debes $" + Num(deuda) + " a Juanito (se lleva el 5% de cada venta). Si pierdes debiendo, se borra todo.", 18, Naranja);
            menu.x = W / 2 - 290;
            if (Boton(new Rect(W / 2 + 10, 632, 320, 56), "Pagar todo: $" + Num(deuda), Lima, (int)Ico.Moneda, dinero >= deuda)) PedirPago();
        }
        else Texto(new Rect(0, 590, W, 28), "Las mejoras duran hasta que pierdas. La ciudad, para siempre.", 18, Apagado);
        if (Boton(menu, "Menú principal", Gris, (int)Ico.Puerta)) Transicion("Menú principal", () => { Guardar(); Salir(""); });
    }

    void IrALaCiudad() { yo.listo = false; Transicion("Rumbo a tu ciudad", IrCiudad); }
    void AbrirTienda() { yo.listo = false; panel = Panel.Tienda; categoria = "comprar"; }
    void Continuar()
    {
        if (EnGrupo) { yo.listo = !yo.listo; Sonar(sPop, 0.5f, yo.listo ? 1.4f : 0.8f); }
        else if (!esInvitado) Transicion("Ronda " + ronda, EmpezarRonda);
    }

    bool Tarjeton(Rect r, string titulo, string texto, Color c, int icono, string tecla)
    {
        var cara = Relieve(r, c, true, 26);
        var circulo = new Vector2(cara.center.x, cara.y + 150);
        Imagen(new Rect(circulo.x - 120, circulo.y - 120, 240, 240), tSuave, new Color(1, 1, 1, 0.4f));
        float sube = Mathf.Sin(Time.unscaledTime * 2 + r.x * 0.01f) * 5;
        if (icono >= 0) GUI.DrawTexture(new Rect(circulo.x - 84, circulo.y - 84 + sube, 168, 168), iconos[icono]);
        else Dib(Ico.Jugar, new Rect(circulo.x - 58, circulo.y - 62 + sube, 124, 124), Crema);
        Titular(new Rect(cara.x, cara.y + 18, cara.width, 46), titulo, 38, Crema);
        Texto(new Rect(cara.x + 14, cara.y + 246, cara.width - 28, 34), texto, 20, Crema, TextAnchor.MiddleCenter, true);
        if (!tactil) Tecla(cara.center.x - Mathf.Max(30, 14 + tecla.Length * 11) / 2, cara.y + 288, tecla);
        bool b = Pulsado(r);
        if (b) Sonar(sPop, 0.5f, 0.9f);
        return b;
    }

    void Derrota()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.2f, 0.01f, 0.07f, 0.78f));
        var r = new Rect(W / 2 - 330, 130, 660, 500);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 90, 440, quiebra ? "¡EN QUIEBRA!" : "¡PERDISTE!", Rojo, 52);
        Texto(new Rect(r.x, r.y + 86, r.width, 34), quiebra ? "No le pagaste a Juanito: se llevó todo, hasta tu ciudad" : "Don Chancho se quedó con la fábrica", 22, Crema);
        Titular(new Rect(r.x, r.y + 126, r.width, 60), "Ronda " + ronda + "  ·  Final: " + NombreFinal[quiebra ? 5 : 4], 30, Dorado);
        Barra(new Rect(r.x + 80, r.y + 194, r.width - 160, 36), (float)(vendido / Cuota), Rojo);
        Texto(new Rect(r.x + 80, r.y + 194, r.width - 160, 36), "$" + Num(vendido) + " de $" + Num(Cuota), 20, Crema, TextAnchor.MiddleCenter, true, 2);
        float y = r.y + 252;
        if (esInvitado) { Texto(new Rect(r.x, y + 20, r.width, 40), prestado ? "Esperando al anfitrión..." : "El anfitrión decide si piden prestado...", 22, Dorado); y += 100; }
        else
        {
            if (!prestado)
            {
                if (Boton(new Rect(r.x + 60, y, 540, 64), "Pedir prestado a tu primo Juanito", Naranja, (int)Ico.Moneda)) PedirPrestamo();
                Texto(new Rect(r.x, y + 68, r.width, 24), "Presta $" + Num(Prestable) + " y devuelves $" + Num(Math.Ceiling(Prestable * (1 + Interes))) + ". Repites esta ronda.", 17, Crema);
                Texto(new Rect(r.x, y + 90, r.width, 22), "Solo una vez. Si pierdes sin pagarle, se borra todo.", 15, Apagado);
                y += 118;
            }
            if (Boton(new Rect(r.x + 90, y, 480, 56), "Empezar desde la ronda 1", Lima, (int)Ico.Girar)) Reintentar();
            y += 66;
        }
        if (Boton(new Rect(r.x + 90, y, 480, 54), "Menú principal", Gris, (int)Ico.Puerta)) Transicion("Menú principal", () => { if (!esInvitado) ReiniciarRondas(); Salir(""); });
    }

    void Reintentar() { if (!esInvitado) Transicion("Ronda 1", () => { ReiniciarRondas(); EmpezarRonda(); }); }

    // ---------- Atajos de teclado en los menus ----------
    void Atajos()
    {
        if (tactil || EnCortina) return;
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        if (panel == Panel.Inicio && enter) JugarDesdeMenu();
        else if (panel == Panel.Derrota && enter) Reintentar();
        else if (panel == Panel.Descanso && !enCiudad)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) IrALaCiudad();
            else if (Input.GetKeyDown(KeyCode.Alpha2)) AbrirTienda();
            else if (enter) Continuar();
        }
        else if (panel == Panel.Construir && parcela >= 0 && ciudad[parcela] == '0')
            for (int i = 1; i <= 5; i++)
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) && dinero >= Precio(i)) { PedirObra(parcela, i); panel = Panel.Ninguno; }
    }

    // ---------- Ciudad ----------
    void PantallaCiudad()
    {
        ChipDinero();
        Cintillo(W / 2, 8, 300, "TU CIUDAD", Lima, 30);
        if (Boton(new Rect(W - 200, 14, 184, 62), "VOLVER", Rojo, (int)Ico.Atras)) { Transicion("De vuelta a la fábrica", SalirCiudad); return; }
        foreach (var j in otros.Values) Mundo(j.avatar.position + Vector3.up * 2.15f, j.nombre, Cielo);
        if (panel == Panel.Construir) { MenuConstruir(); return; }

        Circulo(new Vector2(W / 2, 360), 6, Tinta);
        Circulo(new Vector2(W / 2, 360), 3.5f, Crema);
        if (parcela >= 0)
        {
            int tipo = ciudad[parcela] - '0';
            Aviso(400, tipo == 0 ? "Construir aquí" : NombreEdificio[tipo] + ": " + Ventaja[tipo], Crema, tactil ? "" : "E");
        }
        Pildora(W / 2, 668, "Mira un terreno de cerca para construir. Cada edificio da una ventaja en las rondas.", 17, Crema);
        if (tactil) ControlesTactiles(false);
    }

    void MenuConstruir()
    {
        if (parcela < 0) { panel = Panel.Ninguno; return; }
        Velo(0.55f);
        int actual = ciudad[parcela] - '0';
        if (actual == 0)
        {
            Cintillo(W / 2, 96, 460, "¿QUÉ CONSTRUYES?", Morado, 36);
            float ancho = Mathf.Min(220, (W - 40) / 5);
            for (int i = 1; i <= 5; i++)
            {
                var f = new Rect(W / 2 - ancho * 2.5f + (i - 1) * ancho + 5, 200, ancho - 10, 360);
                bool puede = dinero >= Precio(i);
                Carta(f, Noche, 20);
                Imagen(new Rect(f.center.x - 90, f.y + 6, 180, 180), tSuave, Alfa(Morado, 0.8f));
                GUI.DrawTexture(new Rect(f.center.x - 68, f.y + 28, 136, 136), iconos[105 + i]);
                Titular(new Rect(f.x, f.y + 172, f.width, 34), NombreEdificio[i], i == 5 ? 21 : 28, Dorado);
                Texto(new Rect(f.x + 10, f.y + 212, f.width - 20, 56), Ventaja[i], 17, Crema, TextAnchor.MiddleCenter, false, 0, true);
                if (Boton(new Rect(f.x + 12, f.yMax - 80, f.width - 24, 62), "$" + Num(Precio(i)), Lima, -1, puede)) { PedirObra(parcela, i); panel = Panel.Ninguno; }
                if (!tactil) Tecla(f.x + 10, f.y + 10, i.ToString());
            }
        }
        else
        {
            var r = new Rect(W / 2 - 240, 170, 480, 380);
            Carta(r, Noche, 26);
            Cintillo(W / 2, 130, 380, NombreEdificio[actual], Morado, 34);
            GUI.DrawTexture(new Rect(W / 2 - 80, r.y + 66, 160, 160), iconos[105 + actual]);
            Texto(new Rect(r.x, r.y + 236, r.width, 30), Ventaja[actual], 20, Crema);
            if (Boton(new Rect(r.x + 70, r.y + 286, 340, 66), "Demoler (+$" + Num(Math.Floor(PrecioEdificio[actual] / 2)) + ")", Rojo, (int)Ico.Equis)) { PedirObra(parcela, 0); panel = Panel.Ninguno; }
        }
        if (Boton(new Rect(W / 2 - 110, 596, 220, 58), "Cerrar", Gris, (int)Ico.Atras)) panel = Panel.Ninguno;
    }
}
