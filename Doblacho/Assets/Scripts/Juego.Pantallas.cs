using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Interfaz
public partial class Juego
{
    float escala = 1;
    Vector2 margen;
    int pagina, votante;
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
                if (!chatActivo && !micro.Encender()) Avisar("No hay microfono o falta el permiso");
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
        string[] titulos = { "Junta gente", "Elige escena", "Graba", "Estreno", "Voten" };
        string[] textos =
        {
            "Crea una sala y pasa el código, o jueguen todos en un mismo aparato.",
            "Hay escenas incluidas. También puedes usar tus propios videos.",
            "Mira la guía, di tu línea y ponle un efecto a la voz.",
            "Se ve la escena completa con sus voces. Se puede guardar como video.",
            "Gana puntos la actuación que más guste."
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
                UI.Texto(R(240, y, 128, 44), !j.tieneEscena ? "sin paquete" : j.puntos > 0 ? j.puntos + " pts" : i == 0 ? "anfitrión" : "", 17, UI.Suave, TextAnchor.MiddleRight);
            }
        }

        if (!anfitrion)
        {
            var e = Actual();
            UI.Rotulo(R(420, 84, 830, 50), estado.titulo, 34, UI.Sol);
            if (e == null) { UI.Panel(R(460, 260, 750, 150)); UI.Texto(R(490, 260, 690, 150), "Te falta este paquete. Pídele el .zip al anfitrión e impórtalo en Mis videos.", 26, UI.Coral); }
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
        if (UI.Boton(R(860, 618, 386, 66), "¡EMPEZAR!", UI.Coral, 38)) Empezar();
        GUI.enabled = true;
    }

    void PantallaPartida()
    {
        var e = Actual();
        if (e == null) { UI.Rotulo(R(0, 300, 1280, 80), "Te falta el paquete de esta escena. Espera la siguiente ronda.", 30, UI.Blanco); return; }
        if (estado.fase == Grabando) FaseGrabar(e);
        else if (estado.fase == Estreno) FaseEstreno(e);
        else FaseVotos(e);
    }

    void FaseGrabar(Escena e)
    {
        var escenario = R(40, 90, 800, 450);
        // Mi siguiente linea pendiente
        if (miLinea < 0)
            for (int i = 0; i < estado.duenos.Count && i < e.lineas.Count; i++)
                if (!tomas.ContainsKey(i) && (local || estado.duenos[i] == MiId)) { miLinea = i; break; }

        Panel(e);
        UI.Panel(escenario, UI.Borde, 10);
        if (miLinea < 0 || miLinea >= e.lineas.Count)
        {
            Escenario(escenario, e, 0.1f);
            UI.Rotulo(R(40, 570, 800, 70), "¡Listo! Esperando a los demás...", 38, UI.Sol);
            return;
        }
        var l = e.lineas[miLinea];
        float t = sonando != null ? reloj : l.inicio + 0.05f;
        Escenario(escenario, e, t);

        int indice = estado.jugadores.FindIndex(j => j.id == estado.duenos[miLinea]);
        if (indice >= 0) UI.Avatar(66, 570, 19, estado.jugadores[indice].nombre, indice);
        string turno = local && indice >= 0 ? "Le toca a " + estado.jugadores[indice].nombre : "Te toca";
        UI.Rotulo(R(96, 551, 740, 38), turno + ": " + e.personajes[l.quien] + "  (" + l.dur.ToString("0.#") + " s)", 25, UI.Blanco, TextAnchor.MiddleLeft, 2);

        if (paso == Paso.Cuenta)
        {
            float salto = cuenta - Mathf.Floor(cuenta);
            UI.Bola(440, 315, 70 + salto * 18, UI.Coral, 7);
            UI.Rotulo(R(340, 245, 200, 140), Mathf.CeilToInt(cuenta).ToString(), 90, UI.Blanco, TextAnchor.MiddleCenter, 5);
        }
        if (paso == Paso.Grabando)
        {
            UI.Forma(R(44, 598, 792, 58), UI.Tarjeta, 18);
            for (int i = 0; i < onda.Length; i++)
            {
                float alto = 5 + Mathf.Clamp01(onda[i] * 6) * 46;
                UI.Caja(R(60 + i * 16, 627 - alto / 2, 10, alto), UI.Menta, 5);
            }
            UI.Forma(R(44, 668, 792, 20), UI.Campo, 10, 3);
            UI.Caja(R(44, 668, 792 * Mathf.Clamp01((reloj - l.inicio) / l.dur), 20), UI.Coral, 10);
            UI.Forma(R(60, 104, 170, 40), UI.Coral, 20);
            UI.Circulo(84, 124, 9, Mathf.Repeat(Time.unscaledTime, 1) < 0.6f ? Color.white : UI.Borde);
            UI.Texto(R(98, 104, 124, 40), "GRABANDO", 22, Color.white, TextAnchor.MiddleLeft, true);
            return;
        }
        GUI.enabled = paso != Paso.Cuenta;
        if (paso == Paso.Revisando)
        {
            for (int i = 0; i < Sonido.Efectos.Length; i++)
                if (UI.Boton(R(44 + i * 134, 596, 122, 38), Sonido.Efectos[i], efecto == i ? UI.Menta : (Color?)null, 18))
                {
                    efecto = i;
                    Escuchar();
                }
            if (UI.Boton(R(44, 650, 250, 52), "Escuchar", UI.Violeta, 26)) Escuchar();
            if (UI.Boton(R(315, 650, 250, 52), "Repetir", null, 26)) Grabar();
            if (UI.Boton(R(586, 650, 250, 52), "¡Enviar!", UI.Coral, 28)) Entregar();
        }
        else
        {
            if (UI.Boton(R(140, 610, 270, 72), "Ver guía", UI.Violeta, 30)) { Reproducir(e, l.inicio, l.inicio + l.dur, false); paso = Paso.Guia; }
            if (UI.Boton(R(470, 610, 270, 72), "GRABAR", UI.Coral, 36, "mic")) Grabar();
        }
        GUI.enabled = true;
    }

    void Panel(Escena e)
    {
        UI.Panel(R(875, 90, 375, 600));
        UI.Texto(R(885, 102, 355, 56), e.titulo, 26, UI.Tinta, TextAnchor.MiddleCenter, true);
        for (int i = 0; i < estado.jugadores.Count; i++)
        {
            var j = estado.jugadores[i];
            int total = estado.duenos.Count(d => d == j.id);
            int hechas = Enumerable.Range(0, estado.duenos.Count).Count(k => estado.duenos[k] == j.id && tomas.ContainsKey(k));
            float y = 168 + i * 54;
            UI.Avatar(918, y + 22, 19, j.nombre, i);
            UI.Texto(R(948, y, 200, 24), j.nombre, 20, UI.Tinta, TextAnchor.MiddleLeft, true);
            UI.Texto(R(1140, y, 85, 24), hechas + "/" + total, 18, UI.Suave, TextAnchor.MiddleRight);
            UI.Forma(R(950, y + 30, 274, 11), UI.Campo, 6, 2);
            if (hechas > 0) UI.Caja(R(950, y + 30, 274f * hechas / Mathf.Max(1, total), 11), UI.Menta, 6);
        }
        if (anfitrion && !local && UI.Boton(R(900, 622, 325, 48), "Estrenar ya", null, 22)) Fase(Estreno);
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
        if (UI.Boton(R(150, 652, 260, 52), "Ver de nuevo", UI.Violeta, 25)) Reproducir(e, 0, e.Duracion, true);
        if (UI.Boton(R(440, 652, 330, 52), "Guardar como video", UI.Sol, 25, "cine")) StartCoroutine(Exportar(e, grande));
        GUI.enabled = true;
        if (anfitrion)
        {
            if (UI.Boton(R(870, 652, 260, 52), estado.jugadores.Count > 1 ? "¡A votar!" : "Terminar", UI.Coral, 28))
            {
                if (estado.jugadores.Count > 1) { votante = 0; Fase(Votando); }
                else Fase(Lobby);
            }
        }
        else UI.Rotulo(R(790, 652, 340, 52), "El anfitrión abre la votación", 20, UI.Blanco, TextAnchor.MiddleCenter, 2);
    }

    void FaseVotos(Escena e)
    {
        if (estado.fase == Votando)
        {
            var yo = local ? estado.jugadores[Mathf.Clamp(votante, 0, estado.jugadores.Count - 1)]
                : estado.jugadores.FirstOrDefault(j => j.id == MiId);
            if (yo == null) return;
            UI.Rotulo(R(0, 90, 1280, 60), (local ? yo.nombre + ", ¿quién" : "¿Quién") + " actuó mejor?", 46, UI.Sol);
            var otros = estado.jugadores.Where(j => j.id != yo.id).ToList();
            int columnas = Mathf.Min(4, Mathf.Max(1, otros.Count));
            for (int n = 0; n < otros.Count; n++)
            {
                var j = otros[n];
                int enFila = Mathf.Min(columnas, otros.Count - n / columnas * columnas);
                var r = R(640 - enFila * 125 + n % columnas * 250 + 10, 190 + n / columnas * 210, 230, 185);
                bool elegido = !local && miVoto == j.id;
                UI.Panel(r, elegido ? UI.Menta : UI.Tarjeta);
                UI.Avatar(r.x + 115, r.y + 70, 46, j.nombre, estado.jugadores.IndexOf(j));
                UI.Texto(R(r.x + 8, r.y + 128, 214, 44), j.nombre, 28, elegido ? UI.Borde : UI.Tinta, TextAnchor.MiddleCenter, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (!local) miVoto = j.id;
                    else
                    {
                        yo.voto = j.id;
                        if (++votante >= estado.jugadores.Count) Contar();
                        return;
                    }
                }
            }
            if (anfitrion && !local && UI.Boton(R(440, 628, 400, 52), "Cerrar votación", null, 24)) Contar();
        }
        else
        {
            float t = Time.unscaledTime;
            Color[] cs = { UI.Coral, UI.Menta, UI.Sol, UI.Violeta, UI.Cielo };
            for (int i = 0; i < 90; i++)
                UI.Caja(R(Mathf.Repeat(i * 0.618f, 1) * 1280 + Mathf.Sin(t * 2 + i) * 18, Mathf.Repeat(i * 0.137f + t * (0.12f + i % 5 * 0.025f), 1) * 720, 9, 15), cs[i % 5], 3);
            UI.Rotulo(R(0, 80, 1280, 70), "¡Resultados!", 58, UI.Sol);
            var orden = estado.jugadores.OrderByDescending(x => x.puntos).ToList();
            float[] px = { 530, 300, 760 }; float[] alto = { 230, 165, 125 };
            for (int n = 0; n < Mathf.Min(3, orden.Count); n++)
            {
                var j = orden[n];
                float top = 590 - alto[n];
                UI.Panel(R(px[n], top, 220, alto[n]), cs[n == 0 ? 2 : n == 1 ? 1 : 0], 14);
                UI.Rotulo(R(px[n], top + 12, 220, 70), (n + 1).ToString(), 56, UI.Blanco);
                UI.Texto(R(px[n], top + alto[n] - 46, 220, 36), j.puntos + " pts", 26, UI.Borde, TextAnchor.MiddleCenter, true);
                UI.Avatar(px[n] + 110, top - 82, 42, j.nombre, estado.jugadores.IndexOf(j));
                UI.Rotulo(R(px[n] - 10, top - 38, 240, 34), j.nombre, 28, UI.Blanco, TextAnchor.MiddleCenter, 2);
            }
            if (orden.Count > 3) UI.Rotulo(R(0, 594, 1280, 30), string.Join("   ", orden.Skip(3).Select(j => j.nombre + " " + j.puntos).ToArray()), 20, UI.Blanco, TextAnchor.MiddleCenter, 2);
            if (anfitrion && UI.Boton(R(440, 634, 400, 56), "Otra ronda", UI.Coral, 32)) Fase(Lobby);
        }
    }
}
