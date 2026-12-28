using System;
using UnityEngine;

// Menu principal, sala, descanso entre rondas, pausa, ajustes y pantalla de juego
public partial class Juego
{
    Panel volverAjustes;
    bool confirmarNueva, invertirY, sombras = true;
    float volumen = 1;

    static readonly Color Azul = new Color(0.12f, 0.45f, 0.75f), Gris = new Color(0.27f, 0.3f, 0.43f), Rojo = new Color(0.75f, 0.22f, 0.22f), Morado = new Color(0.55f, 0.3f, 0.75f), Naranja = new Color(0.85f, 0.52f, 0.08f);

    void CargarAjustes()
    {
        sens = PlayerPrefs.GetFloat("sens", 2);
        volumen = PlayerPrefs.GetFloat("volumen", 1);
        invertirY = PlayerPrefs.GetInt("invertirY", 0) == 1;
        sombras = PlayerPrefs.GetInt("sombras", Application.isMobilePlatform ? 0 : 1) == 1;
        AplicarAjustes();
    }

    void AplicarAjustes()
    {
        AudioListener.volume = volumen;
        QualitySettings.shadows = sombras ? ShadowQuality.All : ShadowQuality.Disable;
    }

    void OnGUI()
    {
        if (cam == null || muerto || texRedonda == null) return;
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        switch (panel)
        {
            case Panel.Inicio: MenuPrincipal(); return;
            case Panel.Multi: MenuMulti(); return;
            case Panel.Ajustes: Ajustes(); return;
            case Panel.Sala: Lobby(); return;
        }
        if (enCiudad) { PantallaCiudad(); return; }
        if (panel == Panel.Ninguno) Carteles();
        Marcador();
        if (panel == Panel.Ninguno) Juego2D();
        if (panel == Panel.Descanso) Descanso();
        if (panel == Panel.Tienda) Tienda();
        if (panel == Panel.Menu) MenuPausa();
        if (panel == Panel.Derrota) Derrota();
        if (panel == Panel.Victoria) Victoria();
    }

    void Titulo(float y)
    {
        var verde = new Color(0.55f, 1f, 0.5f);
        var e = new GUIStyle(sGrande) { fontSize = 76 };
        Sombra(new Rect(0, y, W, 90), "GELATINA S.A.", e, verde);
        float bote = Mathf.Sin(Time.unscaledTime * 3) * 8;
        GUI.DrawTexture(new Rect(W / 2 - 370, y - 4 + bote, 90, 90), iconos[0]);
        GUI.DrawTexture(new Rect(W / 2 + 280, y - 4 - bote, 90, 90), iconos[2]);
    }

    // ---------- Menu principal ----------
    void MenuPrincipal()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.02f, 0.02f, 0.06f, 0.45f));
        Titulo(46);
        Sombra(new Rect(0, 140, W, 30), "Aplasta, tritura, vende y sobrevive " + RondaFinal + " rondas", sCentro, Color.white);
        float x = W / 2 - 220, y = 200;
        bool hayPartida = ronda > 1;
        if (Boton(new Rect(x, y, 440, 74), hayPartida ? "CONTINUAR  (ronda " + ronda + ")" : "JUGAR", Verde)) EmpezarSolo();
        y += 88;
        if (hayPartida)
        {
            if (Boton(new Rect(x, y, 440, 62), confirmarNueva ? "¿Seguro? Se pierden las rondas" : "NUEVA PARTIDA", confirmarNueva ? Rojo : Naranja))
            {
                if (confirmarNueva) { ReiniciarRondas(); EmpezarSolo(); } else confirmarNueva = true;
            }
            y += 76;
        }
        if (Boton(new Rect(x, y, 440, 74), "MULTIJUGADOR ONLINE", Azul)) { panel = Panel.Multi; estadoRed = ""; }
        y += 88;
        if (Boton(new Rect(x, y, 440, 62), "AJUSTES", Gris)) { volverAjustes = Panel.Inicio; panel = Panel.Ajustes; }
        y += 76;
        if (!tactil && Boton(new Rect(x, y, 440, 62), "SALIR DEL JUEGO", Rojo)) Application.Quit();
        Sombra(new Rect(20, 680, 500, 30), "Mejor ronda: " + mejorRonda, sTexto, Dorado);
        if (estadoRed != "") Sombra(new Rect(0, 660, W, 36), estadoRed, sCentro, new Color(1f, 0.55f, 0.4f));
    }

    void MenuMulti()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.02f, 0.02f, 0.06f, 0.55f));
        Sombra(new Rect(0, 40, W, 60), "MULTIJUGADOR ONLINE", sGrande, new Color(0.6f, 0.9f, 1f));
        Sombra(new Rect(0, 108, W, 30), "Hasta 4 jugadores, por internet", sCentro, Color.white);
        Sombra(new Rect(0, 160, W, 28), "Tu nombre", sPrecio, Color.white);
        yo.nombre = Limpio(GUI.TextField(new Rect(W / 2 - 160, 192, 320, 50), yo.nombre, 12, sCampo));

        var a = new Rect(W / 2 - 420, 280, 400, 260);
        Caja2D(a, Tarjeta);
        Sombra(new Rect(a.x, a.y + 20, a.width, 36), "Crear sala", sCentro, Dorado);
        Sombra(new Rect(a.x, a.y + 76, a.width, 30), "Sigues tu partida (ronda " + ronda + ")", sPrecio, Color.white);
        Sombra(new Rect(a.x, a.y + 106, a.width, 30), "e invitas con un código", sPrecio, Color.white);
        if (Boton(new Rect(a.x + 40, a.y + 160, 320, 72), "CREAR", Azul) && yo.nombre != "" && Conectar(true, "")) EmpezarSala();

        var b = new Rect(W / 2 + 20, 280, 400, 260);
        Caja2D(b, Tarjeta);
        Sombra(new Rect(b.x, b.y + 20, b.width, 36), "Unirse a un amigo", sCentro, Dorado);
        Sombra(new Rect(b.x, b.y + 62, b.width, 26), "Código de su sala", sPrecio, Color.white);
        codigo = GUI.TextField(new Rect(b.x + 80, b.y + 96, 240, 50), codigo, 6, sCampo).ToUpperInvariant();
        if (Boton(new Rect(b.x + 40, b.y + 160, 320, 72), "UNIRSE", codigo.Length == 6 ? Morado : Gris) && codigo.Length == 6 && yo.nombre != "" && Conectar(false, codigo)) EmpezarSala();

        Sombra(new Rect(0, 560, W, 36), estadoRed, sCentro, new Color(1f, 0.55f, 0.4f));
        if (Boton(new Rect(W / 2 - 140, 620, 280, 62), "VOLVER", Gris)) panel = Panel.Inicio;
    }

    void Lobby()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.02f, 0.02f, 0.06f, 0.55f));
        var r = new Rect(W / 2 - 300, 60, 600, 600);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 20, r.width, 40), "SALA", sCentro, Color.white);
        Sombra(new Rect(r.x, r.y + 66, r.width, 70), red != null ? red.Codigo : "", new GUIStyle(sGrande) { fontSize = 66 }, Dorado);
        if (red != null && Boton(new Rect(r.x + 180, r.y + 148, 240, 50), "Copiar código", Azul)) GUIUtility.systemCopyBuffer = red.Codigo;
        float y = r.y + 220;
        Sombra(new Rect(r.x, y, r.width, 30), "Jugadores", sCentro, Color.white);
        y += 40;
        Fila(ref y, yo.nombre + " (tú)", r);
        foreach (var j in otros.Values) Fila(ref y, j.nombre, r);
        if (esInvitado) Sombra(new Rect(r.x, r.yMax - 160, r.width, 40), "Esperando a que el anfitrión empiece...", sCentro, Color.white);
        else if (Boton(new Rect(r.x + 120, r.yMax - 170, 360, 72), "EMPEZAR", Verde)) { if (ronda > 1) EntrarFase(Descanso_); else EmpezarRonda(); }
        if (Boton(new Rect(r.x + 180, r.yMax - 78, 240, 56), "Salir de la sala", Rojo)) Salir("");
    }

    void Fila(ref float y, string nombre, Rect r)
    {
        Caja2D(new Rect(r.x + 120, y, 360, 38), Gris);
        Sombra(new Rect(r.x + 120, y, 360, 38), nombre, sCentro, Color.white);
        y += 44;
    }

    void EmpezarSolo()
    {
        confirmarNueva = false;
        jugando = true;
        if (ronda > 1) EntrarFase(Descanso_);
        else EmpezarRonda();
    }

    void EmpezarSala()
    {
        PlayerPrefs.SetString("nombre", yo.nombre);
        jugando = true;
        EntrarFase(Sala_);
    }

    void Ajustes()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.02f, 0.02f, 0.06f, 0.6f));
        var r = new Rect(W / 2 - 320, 80, 640, 560);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 22, r.width, 56), "AJUSTES", sGrande, Color.white);
        float y = r.y + 110;
        Sombra(new Rect(r.x + 60, y, 300, 30), "Sensibilidad de la cámara", sTexto, Color.white);
        float s = GUI.HorizontalSlider(new Rect(r.x + 380, y + 8, 200, 30), sens, 0.5f, 5);
        y += 70;
        Sombra(new Rect(r.x + 60, y, 300, 30), "Volumen", sTexto, Color.white);
        float v = GUI.HorizontalSlider(new Rect(r.x + 380, y + 8, 200, 30), volumen, 0, 1);
        y += 70;
        if (s != sens || v != volumen) { sens = s; volumen = v; PlayerPrefs.SetFloat("sens", s); PlayerPrefs.SetFloat("volumen", v); AplicarAjustes(); }
        if (Boton(new Rect(r.x + 110, y, 420, 60), "Sombras: " + (sombras ? "SÍ" : "NO"), sombras ? Verde : Gris)) { sombras = !sombras; PlayerPrefs.SetInt("sombras", sombras ? 1 : 0); AplicarAjustes(); }
        y += 74;
        if (Boton(new Rect(r.x + 110, y, 420, 60), "Invertir eje vertical: " + (invertirY ? "SÍ" : "NO"), invertirY ? Verde : Gris)) { invertirY = !invertirY; PlayerPrefs.SetInt("invertirY", invertirY ? 1 : 0); }
        y += 96;
        if (Boton(new Rect(r.x + 180, y, 280, 62), "VOLVER", Azul)) panel = volverAjustes;
    }

    void MenuPausa()
    {
        var r = new Rect(W / 2 - 270, 120, 540, 480);
        Caja2D(r, new Color(0.08f, 0.09f, 0.15f, 0.97f));
        Sombra(new Rect(r.x, r.y + 18, r.width, 56), "PAUSA", sGrande, new Color(0.55f, 1f, 0.5f));
        Sombra(new Rect(r.x, r.y + 84, r.width, 30), red != null ? "Sala " + red.Codigo + " (la ronda no se detiene)" : "Ronda " + ronda, sPrecio, Color.white);
        if (Boton(new Rect(r.x + 90, r.y + 140, 360, 68), "Seguir jugando", Verde)) panel = Panel.Ninguno;
        if (Boton(new Rect(r.x + 90, r.y + 224, 360, 68), "Ajustes", Gris)) { volverAjustes = Panel.Menu; panel = Panel.Ajustes; }
        if (Boton(new Rect(r.x + 90, r.y + 308, 360, 68), "Salir al menú principal", Rojo)) Salir("");
        Sombra(new Rect(r.x, r.y + 400, r.width, 30), "Al salir, la ronda actual empieza de nuevo", sPrecio, new Color(0.75f, 0.8f, 0.95f));
    }

    // ---------- Entre rondas ----------
    void Descanso()
    {
        var r = new Rect(W / 2 - 420, 110, 840, 520);
        Caja2D(r, new Color(0.08f, 0.09f, 0.15f, 0.97f));
        Sombra(new Rect(r.x, r.y + 24, r.width, 56), ronda > 1 ? "¡RONDA " + (ronda - 1) + " SUPERADA!" : "DESCANSO", sGrande, Dorado);
        Sombra(new Rect(r.x, r.y + 92, r.width, 30), "Siguiente: ronda " + ronda + "  ·  vender $" + Num(Cuota) + " en " + (int)DuracionRonda + " s", sCentro, Color.white);
        if (Tarjeton(new Rect(r.x + 30, r.y + 150, 250, 250), "CIUDAD", "Construye tu\nciudadcita", Morado, -1)) IrCiudad();
        if (Tarjeton(new Rect(r.x + 295, r.y + 150, 250, 250), "TIENDA", "Herramientas,\nmáquinas y mejoras", Azul, 100)) { panel = Panel.Tienda; categoria = "comprar"; }
        if (esInvitado) Tarjeton(new Rect(r.x + 560, r.y + 150, 250, 250), "CONTINUAR", "Lo decide el\nanfitrión", Gris, 2);
        else if (Tarjeton(new Rect(r.x + 560, r.y + 150, 250, 250), "CONTINUAR", "Jugar la\nronda " + ronda, Verde, 2)) EmpezarRonda();
        Sombra(new Rect(r.x, r.y + 418, r.width, 28), "Lo que compres y construyas se queda hasta que pierdas (la ciudad, siempre)", sPrecio, new Color(0.75f, 0.8f, 0.95f));
        if (Boton(new Rect(r.x + 280, r.y + 452, 280, 52), "Menú principal", Gris)) { Guardar(); Salir(""); }
    }

    bool Tarjeton(Rect r, string titulo, string texto, Color c, int icono)
    {
        bool b = Boton(r, "", c);
        if (icono >= 0) GUI.DrawTexture(new Rect(r.x + 70, r.y + 56, 110, 110), iconos[icono]);
        else
        {
            // Dibujo de casitas
            for (int i = 0; i < 3; i++)
            {
                float x = r.x + 52 + i * 52, alto = i == 1 ? 82 : 54;
                Caja2D(new Rect(x, r.y + 156 - alto, 44, alto), Color.white);
                Caja2D(new Rect(x + 14, r.y + 132, 16, 24), Naranja);
            }
        }
        Sombra(new Rect(r.x, r.y + 14, r.width, 40), titulo, new GUIStyle(sCentro) { fontSize = 30 }, Color.white);
        Sombra(new Rect(r.x, r.y + 172, r.width, 64), texto, sPrecio, Color.white);
        return b;
    }

    void Derrota()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.25f, 0, 0, 0.55f));
        var r = new Rect(W / 2 - 320, 150, 640, 420);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 30, r.width, 60), "¡PERDISTE!", sGrande, new Color(1f, 0.4f, 0.35f));
        Sombra(new Rect(r.x, r.y + 112, r.width, 32), "Ronda " + ronda + ": vendiste $" + Num(vendido) + " de $" + Num(Cuota), sCentro, Color.white);
        Sombra(new Rect(r.x, r.y + 150, r.width, 32), "Don Chancho se quedó con la fábrica", sCentro, Color.white);
        if (esInvitado) Sombra(new Rect(r.x, r.y + 230, r.width, 40), "Esperando al anfitrión...", sCentro, Dorado);
        else if (Boton(new Rect(r.x + 90, r.y + 220, 460, 70), "Empezar desde la ronda 1", Verde)) { ReiniciarRondas(); EmpezarRonda(); }
        if (Boton(new Rect(r.x + 90, r.y + 310, 460, 62), "Menú principal", Gris)) { if (!esInvitado) ReiniciarRondas(); Salir(""); }
    }

    void Victoria()
    {
        var r = new Rect(W / 2 - 320, 150, 640, 420);
        Caja2D(r, Tarjeta);
        Sombra(new Rect(r.x, r.y + 30, r.width, 60), "¡DEUDA PAGADA!", sGrande, Dorado);
        var t = TimeSpan.FromSeconds(tiempoJugado);
        Sombra(new Rect(r.x, r.y + 112, r.width, 34), "Superaste las " + RondaFinal + " rondas en " + (int)t.TotalMinutes + " min", sCentro, Color.white);
        if (Boton(new Rect(r.x + 90, r.y + 200, 460, 70), "Seguir (rondas sin fin)", Verde)) EntrarFase(Descanso_);
        if (Boton(new Rect(r.x + 90, r.y + 290, 460, 62), "Menú principal", Gris)) { Guardar(); Salir(""); }
    }

    // ---------- Ciudad ----------
    void PantallaCiudad()
    {
        Caja2D(new Rect(12, 12, 260, 68), Tarjeta);
        Circulo(new Vector2(48, 46), 24, Dorado);
        Sombra(new Rect(30, 30, 36, 32), "$", sCentro, new Color(0.45f, 0.28f, 0));
        Sombra(new Rect(84, 24, 180, 46), Num(dinero), sDinero, new Color(0.6f, 1f, 0.55f));
        Sombra(new Rect(W / 2 - 300, 16, 600, 34), "TU CIUDAD", new GUIStyle(sCentro) { fontSize = 30 }, Color.white);
        if (Boton(new Rect(W - 230, 12, 218, 62), tactil ? "VOLVER" : "VOLVER [Esc]", Rojo)) { SalirCiudad(); return; }
        foreach (var j in otros.Values) Mundo(j.avatar.position + Vector3.up * 2.15f, j.nombre, new Color(0.6f, 0.9f, 1f));
        if (panel == Panel.Construir) { MenuConstruir(); return; }

        Circulo(new Vector2(W / 2, 360), 4, Color.white);
        if (parcela >= 0)
        {
            int tipo = ciudad[parcela] - '0';
            var r = new Rect(W / 2 - 220, 396, 440, 48);
            Caja2D(r, Tarjeta);
            Sombra(r, (tactil ? "" : "[E]  ") + (tipo == 0 ? "Construir aquí" : NombreEdificio[tipo] + ": " + Ventaja[tipo]), sCentro, Color.white);
        }
        Sombra(new Rect(0, 672, W, 30), "Mira un terreno de cerca para construir. Cada edificio da una ventaja en las rondas.", sPrecio, Color.white);
        if (tactil) ControlesTactiles(false);
    }

    void MenuConstruir()
    {
        if (parcela < 0) { panel = Panel.Ninguno; return; }
        int actual = ciudad[parcela] - '0';
        var r = new Rect(W / 2 - 320, 110, 640, 510);
        Caja2D(r, new Color(0.08f, 0.09f, 0.15f, 0.97f));
        Sombra(new Rect(r.x, r.y + 16, r.width, 40), actual == 0 ? "¿Qué construyes?" : NombreEdificio[actual], sCentro, Dorado);
        float y = r.y + 68;
        if (actual == 0)
            for (int i = 1; i <= 5; i++)
            {
                bool puede = dinero >= Precio(i);
                Sombra(new Rect(r.x + 30, y + 6, 330, 30), NombreEdificio[i], sTexto, Color.white);
                Sombra(new Rect(r.x + 30, y + 36, 330, 24), Ventaja[i], sChico, new Color(0.75f, 0.8f, 0.95f));
                if (Boton(new Rect(r.xMax - 210, y + 6, 180, 58), "$" + Num(Precio(i)), puede ? Verde : Gris) && puede) { PedirObra(parcela, i); panel = Panel.Ninguno; }
                y += 74;
            }
        else
        {
            Sombra(new Rect(r.x, y + 40, r.width, 30), Ventaja[actual], sCentro, Color.white);
            if (Boton(new Rect(r.x + 130, y + 120, 380, 68), "Demoler (+$" + Num(Math.Floor(PrecioEdificio[actual] / 2)) + ")", Rojo)) { PedirObra(parcela, 0); panel = Panel.Ninguno; }
        }
        if (Boton(new Rect(r.x + 220, r.yMax - 62, 200, 50), "Cerrar", Gris)) panel = Panel.Ninguno;
    }
}
