using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Interfaz
public partial class Juego
{
    float escala = 1;
    Vector2 margen;
    int pagina;
    string preparado = "";
    bool verCodigo;
    Texture2D imgPortada, imgLogo, imgMascota;
    float finCarga = 2.8f;
    readonly float[] onda = new float[48];
    float ultimaOnda, cambioPantalla;
    Pantalla pantallaAnterior;

    static readonly string[] Frases = { "¡Acción!", "¿Aló? ¿Aló?", "Con sentimiento, po", "Otra toma...", "¡Más fuerte!", "Esto va al Oscar" };

    Rect APantalla(Rect r) => new Rect(margen.x + r.x * escala, margen.y + r.y * escala, r.width * escala, r.height * escala);

    static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);

    void CargarArte()
    {
        imgPortada = Resources.Load<Texture2D>("portada");
        imgLogo = Resources.Load<Texture2D>("logo");
        imgMascota = Resources.Load<Texture2D>("mascota");
    }

    void OnGUI()
    {
        escala = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        margen = new Vector2((Screen.width - 1280 * escala) / 2, (Screen.height - 720 * escala) / 2);
        if (Time.unscaledTime < finCarga) { Carga(); return; }

        UI.Fondo(Screen.width, Screen.height, Time.unscaledTime);
        GUI.matrix = Matrix4x4.TRS(margen, Quaternion.identity, new Vector3(escala, escala, 1));
        GUI.enabled = !Archivos.Ocupado;

        if (pantalla != pantallaAnterior) { pantallaAnterior = pantalla; cambioPantalla = Time.unscaledTime; }
        BarraSuperior();
        AvisoPreparando();

        switch (pantalla)
        {
            case Pantalla.Menu: PantallaMenu(); break;
            case Pantalla.Unirse: PantallaUnirse(); break;
            case Pantalla.Sala: PantallaSala(); break;
            case Pantalla.Partida: PantallaPartida(); break;
            case Pantalla.Paquetes: PantallaPaquetes(); break;
            case Pantalla.Editor: PantallaEditor(); break;
            case Pantalla.Ajustes: PantallaAyuda(); break;
        }

        GUI.enabled = true;
        // destello corto al cambiar de pantalla
        float p = (Time.unscaledTime - cambioPantalla) / 0.22f;
        if (p < 1 && !exportando) UI.Caja(R(0, 70, 1280, 660), UI.Alfa(UI.Violeta, 0.35f * (1 - p)));
        if (Time.unscaledTime < avisoHasta && !exportando)
        {
            UI.Panel(R(240, 636, 800, 62), UI.Sol, 20);
            UI.Texto(R(260, 636, 760, 62), aviso, 22, UI.Borde);
        }
    }

    void Carga()
    {
        UI.Caja(R(0, 0, Screen.width, Screen.height), UI.C(0x24145a));
        GUI.matrix = Matrix4x4.TRS(margen, Quaternion.identity, new Vector3(escala, escala, 1));
        GUI.DrawTexture(R(0, 0, 1280, 720), imgPortada, ScaleMode.ScaleToFit);
        float p = Mathf.Clamp01(Time.unscaledTime / Mathf.Max(0.1f, finCarga - 0.3f));
        UI.Forma(R(430, 608, 420, 22), UI.C(0x3d3070), 11);
        UI.Caja(R(430, 608, 420 * p, 22), UI.Sol, 11);
    }

    void BarraSuperior()
    {
        bool antes = GUI.enabled;
        GUI.enabled = antes && !exportando;
        if (pantalla != Pantalla.Menu) GUI.DrawTexture(R(20, 10, 235, 64), imgLogo, ScaleMode.ScaleToFit);
        if (UI.Boton(R(1085, 18, 165, 42), UI.Oscuro ? "Modo claro" : "Modo oscuro", null, 19))
        {
            UI.Oscuro = !UI.Oscuro;
            PlayerPrefs.SetInt("oscuro", UI.Oscuro ? 1 : 0);
        }
        if (pantalla != Pantalla.Menu && UI.Boton(R(960, 18, 105, 42), "Salir", UI.Coral, 19))
        {
            if (pantalla == Pantalla.Sala || pantalla == Pantalla.Partida) SalirSala();
            else { DetenerEscena(); CerrarEditor(); pantalla = pantalla == Pantalla.Editor ? Pantalla.Paquetes : Pantalla.Menu; pagina = 0; }
        }
        if (sala != null && sala.Conectada)
        {
            if (UI.Boton(R(765, 18, 175, 42), chatActivo ? "Voz: ON" : "Voz: OFF", chatActivo ? UI.Menta : (Color?)null, 19, "mic"))
            {
                if (!chatActivo && !micro.Encender()) Avisar("No hay micrófono o falta el permiso");
                else { chatActivo = !chatActivo; porMandar.Clear(); }
            }
            var hablan = estado.jugadores.Where(j => altavoces.TryGetValue(j.id, out var a) && Time.unscaledTime - a.UltimaVez < 0.6f)
                .Select(j => j.nombre).ToArray();
            if (hablan.Length > 0) UI.Rotulo(R(300, 16, 440, 46), "Habla: " + string.Join(", ", hablan), 22, UI.Menta, TextAnchor.MiddleRight, 2);
        }
        GUI.enabled = antes;
    }

    void PantallaMenu()
    {
        float t = Time.unscaledTime;
        GUI.DrawTexture(R(40, 55, 660, 180), imgLogo, ScaleMode.ScaleToFit);
        UI.Rotulo(R(40, 232, 660, 40), "Pon la voz. Roba la escena.", 30, UI.Blanco, TextAnchor.MiddleCenter, 2);
        float sube = Mathf.Sin(t * 2.2f) * 9;
        UI.Caja(R(150, 660, 230, 26), new Color(0, 0, 0, 0.25f), 13);
        GUI.DrawTexture(R(75, 290 + sube, 390, 390), imgMascota, ScaleMode.ScaleToFit);
        UI.Panel(R(425, 340 - sube, 265, 90), UI.Blanco, 30);
        UI.Bola(430, 438 - sube, 12, UI.Blanco, 4);
        UI.Texto(R(435, 340 - sube, 245, 90), Frases[(int)(t / 3) % Frases.Length], 30, UI.Borde, TextAnchor.MiddleCenter, true);

        UI.Panel(R(750, 95, 470, 590));
        UI.Texto(R(750, 110, 470, 32), "¿Cómo te llamas?", 22, UI.Suave);
        nombre = UI.Entrada(R(795, 148, 380, 54), nombre, 14, 28);
        if (UI.Boton(R(795, 232, 380, 70), "Crear sala en línea", UI.Coral, 30, "mas")) Conectar(true);
        if (UI.Boton(R(795, 326, 380, 70), "Unirse con código", UI.Menta, 30, "gente")) pantalla = Pantalla.Unirse;
        if (UI.Boton(R(795, 420, 380, 70), "Un solo aparato", UI.Violeta, 30, "cel")) CrearLocal();
        if (UI.Boton(R(795, 514, 380, 62), "Mis videos y paquetes", UI.Sol, 24, "cine")) { CargarPaquetes(); pantalla = Pantalla.Paquetes; pagina = 0; }
        if (UI.Boton(R(795, 600, 380, 58), "Cómo se juega", null, 23, "duda")) pantalla = Pantalla.Ajustes;
    }

    void PantallaUnirse()
    {
        GUI.DrawTexture(R(150, 190, 360, 360), imgMascota, ScaleMode.ScaleToFit);
        UI.Panel(R(560, 190, 560, 360));
        UI.Rotulo(R(560, 215, 560, 50), "Entra a la sala", 40, UI.Sol);
        UI.Texto(R(560, 272, 560, 30), "Escribe el código de 6 letras", 21, UI.Suave);
        codigo = UI.Entrada(R(640, 315, 400, 84), codigo, 6, 52).ToUpperInvariant();
        GUI.enabled = codigo.Trim().Length == 6;
        if (UI.Boton(R(640, 440, 400, 72), "¡ENTRAR!", UI.Menta, 34)) Conectar(false);
        GUI.enabled = true;
    }

    void PantallaAyuda()
    {
        UI.Rotulo(R(0, 80, 1280, 60), "Cómo se juega", 46, UI.Sol);
        string[] titulos = { "Junta gente", "Reparto", "Graba", "Estreno", "A reírse" };
        string[] textos =
        {
            "Crea una sala y pasa el código, o jueguen todos en un mismo aparato.",
            "Elige una escena y cada quien escoge su personaje.",
            "Mira la guía, sigue la onda de audio y di tu línea.",
            "Se ve la escena completa con sus voces. Se puede guardar como video.",
            "Sin puntajes: es para reírse. Repitan o cambien de escena."
        };
        Color[] cs = { UI.Coral, UI.Menta, UI.Violeta, UI.Sol, UI.Cielo };
        for (int i = 0; i < 5; i++)
        {
            float x = 40 + i * 244;
            UI.Panel(R(x, 185, 224, 350));
            UI.Bola(x + 112, 240, 36, cs[i], 5);
            UI.Texto(R(x + 72, 201, 80, 76), (i + 1).ToString(), 42, UI.Borde, TextAnchor.MiddleCenter, true);
            UI.Texto(R(x + 8, 292, 208, 46), titulos[i], 28, UI.Tinta, TextAnchor.MiddleCenter, true);
            UI.Texto(R(x + 16, 345, 192, 170), textos[i], 21, UI.Suave, TextAnchor.UpperCenter);
        }
        UI.Panel(R(190, 570, 900, 90));
        UI.Texto(R(210, 570, 860, 90), "Usa audífonos para que el chat de voz no haga eco. Para jugar en línea con videos, todos deben importar el mismo paquete .zip.", 21, UI.Tinta);
    }

    // El codigo se ve solo si se pide; copiar funciona igual
    void BotonesCodigo(float x, float y, float ancho)
    {
        UI.Texto(R(x, y, ancho, 28), "CÓDIGO DE SALA", 18, UI.Suave);
        var caja = R(x + 20, y + 32, ancho - 40, 66);
        UI.Forma(caja, UI.Campo, 18, 3);
        if (verCodigo) UI.Texto(caja, sala.Codigo, 46, UI.Tinta, TextAnchor.MiddleCenter, true);
        else for (int i = 0; i < 6; i++) UI.Bola(caja.x + caja.width / 2 - 85 + i * 34, caja.y + 33, 10, UI.Coral, 3);
        if (UI.Boton(R(x + 20, y + 112, ancho / 2 - 28, 42), verCodigo ? "Ocultar" : "Mostrar", null, 20)) verCodigo = !verCodigo;
        if (UI.Boton(R(x + ancho / 2 + 8, y + 112, ancho / 2 - 28, 42), "Copiar", UI.Sol, 20))
        {
            GUIUtility.systemCopyBuffer = sala.Codigo;
            Avisar("Código copiado");
        }
    }

    void Miniatura(Rect r, Escena e)
    {
        if (!e.EsVideo) { Dibujo.Escena(r, e, 0.5f, -1, 0, 0); return; }
        UI.Caja(r, UI.Borde);
        UI.Icono("cine", r.x + r.width / 2, r.y + r.height / 2, UI.Sol, UI.Borde);
    }

    void PantallaSala()
    {
        if (!local && (sala == null || !sala.Conectada || estado.jugadores.Count == 0))
        {
            float sube = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4)) * 30;
            GUI.DrawTexture(R(540, 210 - sube, 200, 200), imgMascota, ScaleMode.ScaleToFit);
            UI.Rotulo(R(0, 430, 1280, 60), anfitrion ? "Creando sala..." : "Buscando la sala...", 40, UI.Blanco);
            return;
        }
        // Jugadores
        UI.Panel(R(30, 90, 360, 605));
        if (local)
        {
            UI.Texto(R(30, 102, 360, 40), "Jugadores", 30, UI.Tinta, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < estado.jugadores.Count; i++)
            {
                UI.Avatar(72, 174 + i * 56, 21, estado.jugadores[i].nombre, i);
                estado.jugadores[i].nombre = UI.Entrada(R(108, 152 + i * 56, 262, 44), estado.jugadores[i].nombre, 14, 22);
            }
            if (estado.jugadores.Count < 8 && UI.Boton(R(52, 628, 150, 48), "+ Jugador", UI.Menta, 20))
                estado.jugadores.Add(new Jugador { id = estado.jugadores.Max(j => j.id) + 1, nombre = "Jugador " + (estado.jugadores.Count + 1) });
            if (estado.jugadores.Count > 1 && UI.Boton(R(218, 628, 150, 48), "Quitar", null, 20)) estado.jugadores.RemoveAt(estado.jugadores.Count - 1);
        }
        else
        {
            BotonesCodigo(30, 100, 360);
            for (int i = 0; i < estado.jugadores.Count; i++)
            {
                var j = estado.jugadores[i];
                float y = 290 + i * 49;
                UI.Avatar(74, y + 22, 20, j.nombre, i);
                UI.Texto(R(106, y, 190, 44), j.nombre, 22, j.tieneEscena ? UI.Tinta : UI.Coral, TextAnchor.MiddleLeft, true);
                UI.Texto(R(240, y, 128, 44), !j.tieneEscena ? "sin paquete" : i == 0 ? "anfitrión" : "", 17, UI.Suave, TextAnchor.MiddleRight);
            }
        }

        if (!anfitrion)
        {
            var e = Actual();
            UI.Rotulo(R(420, 84, 830, 50), estado.titulo, 34, UI.Sol);
            if (e == null) { UI.Panel(R(460, 260, 750, 150)); UI.Texto(R(490, 260, 690, 150), estado.escena == "" ? "El anfitrión todavía no elige un video." : "Te falta este paquete. Pídele el .zip al anfitrión e impórtalo en Mis videos.", 26, UI.Coral); }
            else
            {
                var marco = R(450, 150, 790, 444);
                UI.Panel(marco, UI.Borde, 8);
                float ciclo = Time.unscaledTime % e.Duracion;
                var l = e.lineas.FirstOrDefault(x => ciclo >= x.inicio && ciclo < x.inicio + x.dur);
                if (!e.EsVideo) Dibujo.Escena(marco, e, Time.unscaledTime, l?.quien ?? -1, l?.gesto ?? 0, Mathf.Abs(Mathf.Sin(ciclo * 13)));
                else Miniatura(marco, e);
            }
            UI.Rotulo(R(420, 625, 830, 40), "Esperando que el anfitrión empiece...", 26, UI.Blanco, TextAnchor.MiddleCenter, 2);
            return;
        }

        // Elegir escena
        UI.Rotulo(R(420, 82, 830, 48), "Elige la escena", 36, UI.Sol);
        var todas = TodasLasEscenas();
        if (todas.Count == 0)
        {
            UI.Panel(R(460, 230, 750, 260));
            UI.Texto(R(490, 250, 690, 130), "Todavía no hay videos. Importa un .zip o agrega un video para empezar.", 28, UI.Tinta);
            if (UI.Boton(R(635, 390, 400, 66), "Mis videos", UI.Coral, 34)) { SalirSala(); pantalla = Pantalla.Paquetes; }
            return;
        }
        if (estado.escena == "") { estado.escena = todas[0].id; estado.titulo = todas[0].titulo; ultimoEnvio = 0; }
        int paginas = (todas.Count + 5) / 6;
        pagina = Mathf.Clamp(pagina, 0, paginas - 1);
        for (int k = 0; k < 6 && pagina * 6 + k < todas.Count; k++)
        {
            var e = todas[pagina * 6 + k];
            var r = R(420 + (k % 3) * 282, 143 + (k / 3) * 232, 266, 212);
            bool elegida = estado.escena == e.id;
            UI.Panel(r, elegida ? UI.Sol : UI.Tarjeta, 18);
            var foto = R(r.x + 9, r.y + 9, 248, 140);
            UI.Caja(UI.Crecer(foto, 3), UI.Borde, 6);
            Miniatura(foto, e);
            var tinta = elegida ? UI.Borde : UI.Tinta;
            UI.Texto(R(r.x + 6, r.y + 152, r.width - 12, 34), e.titulo, e.titulo.Length > 24 ? 17 : 20, tinta, TextAnchor.MiddleCenter, true);
            UI.Texto(R(r.x + 6, r.y + 184, r.width - 12, 22), e.personajes.Count + " voces · " + e.lineas.Count + " líneas" + (e.EsVideo ? " · video" : ""), 15, elegida ? UI.Borde : UI.Suave);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { estado.escena = e.id; estado.titulo = e.titulo; ultimoEnvio = 0; }
        }
        GUI.enabled = pagina > 0;
        if (UI.Boton(R(424, 624, 70, 56), "<", null, 30)) pagina--;
        GUI.enabled = pagina + 1 < paginas;
        if (UI.Boton(R(600, 624, 70, 56), ">", null, 30)) pagina++;
        GUI.enabled = true;
        UI.Rotulo(R(494, 624, 106, 56), (pagina + 1) + " / " + paginas, 24, UI.Blanco, TextAnchor.MiddleCenter, 2);
        GUI.enabled = Actual() != null && estado.jugadores.All(j => j.tieneEscena);
        if (UI.Boton(R(860, 618, 386, 66), "Repartir", UI.Coral, 38)) Repartir();
        GUI.enabled = true;
    }

    void PantallaPartida()
    {
        var e = Actual();
        if (e == null) { UI.Rotulo(R(0, 300, 1280, 80), "Te falta el paquete de esta escena. Espera la siguiente ronda.", 30, UI.Blanco); return; }
        if (estado.fase == Reparto) FaseReparto(e);
        else if (estado.fase == Grabando) FaseGrabar(e);
        else FaseEstreno(e);
    }

    // Cada quien elige su personaje
    void FaseReparto(Escena e)
    {
        preparado = "";
        UI.Rotulo(R(0, 84, 1280, 54), local ? "Toca un personaje para cambiar quién lo hace" : "Elige tu personaje", 38, UI.Sol);
        UI.Texto(R(0, 140, 1280, 30), e.titulo, 22, UI.Oscuro ? UI.Suave : UI.Tinta);
        int n = Mathf.Min(e.personajes.Count, estado.reparto.Count);
        int columnas = Mathf.Min(4, n);
        for (int c = 0; c < n; c++)
        {
            int enFila = Mathf.Min(columnas, n - c / columnas * columnas);
            float alto = n > 4 ? 210 : 360;
            var r = R(640 - enFila * 150 + c % columnas * 300 + 12, 190 + c / columnas * (alto + 20), 276, alto);
            int id = estado.reparto[c];
            int k = estado.jugadores.FindIndex(j => j.id == id);
            bool mio = !local && (miEleccion & 1 << c) != 0;
            UI.Panel(r, mio ? UI.Menta : UI.Tarjeta);
            var tinta = mio ? UI.Borde : UI.Tinta;
            UI.Texto(R(r.x + 8, r.y + 10, r.width - 16, 38), e.personajes[c], 28, tinta, TextAnchor.MiddleCenter, true);
            UI.Texto(R(r.x + 8, r.y + 48, r.width - 16, 24), e.lineas.Count(l => l.quien == c) + " líneas", 17, mio ? UI.Borde : UI.Suave);
            if (k >= 0)
            {
                UI.Avatar(r.x + r.width / 2, r.y + alto * 0.57f, alto * 0.14f, estado.jugadores[k].nombre, k);
                UI.Texto(R(r.x + 8, r.y + alto - 52, r.width - 16, 40), estado.jugadores[k].nombre, 26, tinta, TextAnchor.MiddleCenter, true);
            }
            else
            {
                UI.Bola(r.x + r.width / 2, r.y + alto * 0.57f, alto * 0.14f, UI.Campo, 3);
                UI.Texto(R(r.x + 8, r.y + alto - 52, r.width - 16, 40), "Libre", 24, UI.Suave, TextAnchor.MiddleCenter, true);
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                if (local) estado.reparto[c] = k + 1 < estado.jugadores.Count ? estado.jugadores[k + 1].id : 0;
                else if (id == 0 || id == MiId || mio) { miEleccion ^= 1 << c; ultimoEnvio = 0; }
                else Avisar("Ese personaje ya está tomado");
            }
        }
        if (anfitrion)
        {
            if (UI.Boton(R(440, 628, 400, 66), "¡A grabar!", UI.Coral, 36, "mic")) EmpezarGrabacion();
        }
        else UI.Rotulo(R(0, 636, 1280, 50), "El anfitrión empieza cuando estén listos", 26, UI.Blanco, TextAnchor.MiddleCenter, 2);
    }

    // Onda de la linea: el original detras, tu voz encima y una aguja con el avance
    void Onda(Rect r, Escena e, Linea l, float[] toma, float avance)
    {
        UI.Forma(r, UI.Borde, 14, 3);
        const int barras = 100;
        float ancho = (r.width - 20) / barras;
        for (int i = 0; i < barras; i++)
        {
            float x = r.x + 10 + i * ancho, f = i / (float)barras;
            int o = (int)((l.inicio - e.desde + f * l.dur) * 20);
            float original = o >= 0 && o < e.onda.Count ? e.onda[o] : 0;
            float mio = 0;
            if (toma != null) mio = Sonido.Volumen(toma, (int)(f * l.dur * Sonido.Hz), (int)(l.dur * Sonido.Hz / barras) + 1);
            else if (paso == Paso.Grabando && f <= avance)
            {
                int atras = (int)((avance - f) * l.dur / 0.05f);
                if (atras < onda.Length) mio = onda[onda.Length - 1 - atras];
            }
            float a = 4 + Mathf.Clamp01(original * 5) * (r.height - 14);
            UI.Caja(R(x, r.y + r.height / 2 - a / 2, ancho * 0.7f, a), UI.C(0x6b5fa8), 2);
            if (mio > 0.005f)
            {
                float b = 4 + Mathf.Clamp01(mio * 6) * (r.height - 14);
                UI.Caja(R(x + ancho * 0.1f, r.y + r.height / 2 - b / 2, ancho * 0.5f, b), paso == Paso.Grabando ? UI.Coral : UI.Menta, 2);
            }
        }
        if (avance >= 0 && avance <= 1) UI.Caja(R(r.x + 10 + (r.width - 20) * avance - 2, r.y + 3, 4, r.height - 6), UI.Sol, 2);
    }

    void FaseGrabar(Escena e)
    {
        var escenario = R(232, 82, 640, 360);
        // Mi siguiente linea pendiente
        if (miLinea < 0)
            for (int i = 0; i < estado.duenos.Count && i < e.lineas.Count; i++)
                if (!tomas.ContainsKey(i) && (local || estado.duenos[i] == MiId)) { miLinea = i; break; }

        Panel(e);
        UI.Panel(escenario, UI.Borde, 8);
        if (miLinea < 0 || miLinea >= e.lineas.Count)
        {
            Escenario(escenario, e, e.desde, false);
            UI.Rotulo(R(40, 520, 1200, 70), "¡Listo! Esperando a los demás...", 38, UI.Sol);
            return;
        }
        var l = e.lineas[miLinea];
        float t = sonando != null ? reloj : l.inicio + 0.05f;
        Escenario(escenario, e, t, false);
        // deja el video listo en el primer cuadro de la linea
        string cual = e.id + "/" + miLinea;
        if (e.EsVideo && sonando == null && paso == Paso.Esperando && preparado != cual)
        {
            preparado = cual;
            StartCoroutine(AbrirVideo(e, l.inicio, false));
        }

        int indice = estado.jugadores.FindIndex(j => j.id == estado.duenos[miLinea]);
        if (indice >= 0) UI.Avatar(122, 140, 34, estado.jugadores[indice].nombre, indice);
        UI.Rotulo(R(20, 182, 204, 34), local && indice >= 0 ? estado.jugadores[indice].nombre : "Te toca", 26, UI.Blanco, TextAnchor.MiddleCenter, 2);
        UI.Rotulo(R(20, 222, 204, 34), e.personajes[l.quien], 22, UI.Sol, TextAnchor.MiddleCenter, 2);
        UI.Rotulo(R(20, 256, 204, 30), l.dur.ToString("0.#") + " s", 20, UI.Blanco, TextAnchor.MiddleCenter, 2);

        // la letra, sobre la onda
        var letra = R(40, 456, 1200, 72);
        UI.Panel(letra, UI.Blanco, 20);
        UI.Texto(R(60, 456, 1160, 72), l.texto == "" ? "(improvisa)" : l.texto, l.texto.Length > 80 ? 24 : 32, UI.Borde);

        float avance = paso == Paso.Grabando || (paso == Paso.Guia || paso == Paso.Revisando) && sonando != null
            ? Mathf.Clamp01((reloj - l.inicio) / l.dur) : -1;
        Onda(R(40, 540, 1200, 78), e, l, paso == Paso.Revisando ? crudo : null, avance);

        if (paso == Paso.Cuenta)
        {
            float salto = cuenta - Mathf.Floor(cuenta);
            UI.Bola(552, 262, 60 + salto * 16, UI.Coral, 7);
            UI.Rotulo(R(452, 192, 200, 140), Mathf.CeilToInt(cuenta).ToString(), 80, UI.Blanco, TextAnchor.MiddleCenter, 5);
        }
        if (paso == Paso.Grabando)
        {
            UI.Forma(R(455, 644, 370, 56), UI.Coral, 28);
            UI.Circulo(488, 672, 10, Mathf.Repeat(Time.unscaledTime, 1) < 0.6f ? Color.white : UI.Borde);
            UI.Texto(R(505, 644, 310, 56), "GRABANDO... ¡habla!", 28, Color.white, TextAnchor.MiddleCenter, true);
            return;
        }
        GUI.enabled = paso != Paso.Cuenta;
        if (paso == Paso.Revisando)
        {
            for (int i = 0; i < Sonido.Efectos.Length; i++)
                if (UI.Boton(R(40 + i * 104, 642, 96, 52), Sonido.Efectos[i], efecto == i ? UI.Menta : (Color?)null, 17))
                {
                    efecto = i;
                    Escuchar();
                }
            if (UI.Boton(R(680, 640, 180, 58), "Escuchar", UI.Violeta, 24)) Escuchar();
            if (UI.Boton(R(875, 640, 165, 58), "Repetir", null, 24)) Grabar();
            if (UI.Boton(R(1055, 640, 185, 58), "¡Enviar!", UI.Coral, 28)) Entregar();
        }
        else
        {
            if (UI.Boton(R(340, 640, 270, 62), "Ver original", UI.Violeta, 28)) { Reproducir(e, l.inicio, l.inicio + l.dur, false); paso = Paso.Guia; }
            if (UI.Boton(R(670, 640, 270, 62), "GRABAR", UI.Coral, 34, "mic")) Grabar();
        }
        GUI.enabled = true;
    }

    void Panel(Escena e)
    {
        UI.Panel(R(892, 82, 358, 360));
        UI.Texto(R(900, 90, 342, 40), e.titulo, e.titulo.Length > 22 ? 19 : 24, UI.Tinta, TextAnchor.MiddleCenter, true);
        for (int i = 0; i < estado.jugadores.Count; i++)
        {
            var j = estado.jugadores[i];
            int total = estado.duenos.Count(d => d == j.id);
            int hechas = Enumerable.Range(0, estado.duenos.Count).Count(k => estado.duenos[k] == j.id && tomas.ContainsKey(k));
            float y = 136 + i * 31;
            UI.Avatar(924, y + 13, 12, j.nombre, i);
            UI.Texto(R(944, y, 150, 26), j.nombre, 18, UI.Tinta, TextAnchor.MiddleLeft, true);
            UI.Forma(R(1098, y + 8, 90, 10), UI.Campo, 5, 2);
            if (hechas > 0) UI.Caja(R(1098, y + 8, 90f * hechas / Mathf.Max(1, total), 10), UI.Menta, 5);
            UI.Texto(R(1192, y, 46, 26), hechas + "/" + total, 15, UI.Suave, TextAnchor.MiddleRight);
        }
        if (anfitrion && !local && UI.Boton(R(920, 390, 302, 40), "Estrenar ya", null, 20)) Fase(Estreno);
    }

    void Cortinas()
    {
        for (int lado = 0; lado < 2; lado++)
            for (int i = 0; i < 4; i++)
            {
                float x = lado == 0 ? i * 30 - 20 : 1270 - i * 30;
                UI.Caja(R(x, 66, 34, 670 - i * 14), i % 2 == 0 ? UI.C(0xc4213f) : UI.C(0x9c1631), 16);
            }
    }

    void FaseEstreno(Escena e)
    {
        var grande = R(144, 76, 992, 558);
        if (!exportando) Cortinas();
        UI.Panel(grande, UI.Borde, 8);
        Escenario(grande, e, sonando != null ? reloj : e.Duracion - 0.01f);
        if (exportando) return; // los botones quedan fuera del video
        GUI.enabled = sonando == null;
        if (UI.Boton(R(150, 652, 260, 52), "Ver de nuevo", UI.Violeta, 25)) Reproducir(e, e.desde, e.Duracion, true);
        if (UI.Boton(R(440, 652, 330, 52), "Guardar como video", UI.Sol, 25, "cine")) StartCoroutine(Exportar(e, grande));
        GUI.enabled = true;
        if (anfitrion)
        {
            if (UI.Boton(R(870, 652, 260, 52), "Otra escena", UI.Coral, 28)) Fase(Lobby);
        }
        else UI.Rotulo(R(790, 652, 340, 52), "El anfitrión elige la siguiente", 20, UI.Blanco, TextAnchor.MiddleCenter, 2);
    }
}
