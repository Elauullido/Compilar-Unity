using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Interfaz
public partial class Juego
{
    float escala = 1;
    Vector2 margen;
    int pagina;

    Rect APantalla(Rect r) => new Rect(margen.x + r.x * escala, margen.y + r.y * escala, r.width * escala, r.height * escala);

    static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);

    void OnGUI()
    {
        UI.Caja(R(0, 0, Screen.width, Screen.height), UI.Fondo);
        escala = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        margen = new Vector2((Screen.width - 1280 * escala) / 2, (Screen.height - 720 * escala) / 2);
        GUI.matrix = Matrix4x4.TRS(margen, Quaternion.identity, new Vector3(escala, escala, 1));
        GUI.enabled = !Archivos.Ocupado;

        // Barra superior
        UI.Texto(R(30, 14, 300, 50), "DOBLACHO", 36, UI.Acento, TextAnchor.MiddleLeft, true);
        GUI.enabled = GUI.enabled && !exportando;
        if (UI.Boton(R(1070, 16, 180, 46), UI.Oscuro ? "Modo claro" : "Modo oscuro", null, 20))
        {
            UI.Oscuro = !UI.Oscuro;
            PlayerPrefs.SetInt("oscuro", UI.Oscuro ? 1 : 0);
        }
        if (pantalla != Pantalla.Menu && UI.Boton(R(950, 16, 105, 46), "Salir", null, 20))
        {
            if (pantalla == Pantalla.Sala || pantalla == Pantalla.Partida) SalirSala();
            else { DetenerEscena(); CerrarEditor(); pantalla = pantalla == Pantalla.Editor ? Pantalla.Paquetes : Pantalla.Menu; pagina = 0; }
        }
        if (sala != null && sala.Conectada) BarraDeVoz();

        switch (pantalla)
        {
            case Pantalla.Menu: PantallaMenu(); break;
            case Pantalla.Unirse: PantallaUnirse(); break;
            case Pantalla.Sala: PantallaSala(); break;
            case Pantalla.Partida: PantallaPartida(); break;
            case Pantalla.Paquetes: PantallaPaquetes(); break;
            case Pantalla.Editor: PantallaEditor(); break;
            case Pantalla.Ajustes: PantallaAjustes(); break;
        }

        GUI.enabled = true;
        if (Time.unscaledTime < avisoHasta && !exportando)
        {
            UI.Caja(R(240, 650, 800, 58), UI.Tinta, 16);
            UI.Texto(R(250, 650, 780, 58), aviso, 20, UI.Fondo);
        }
    }

    void BarraDeVoz()
    {
        if (UI.Boton(R(760, 16, 175, 46), chatActivo ? "Mic: ON" : "Mic: OFF", chatActivo ? UI.Acento2 : (Color?)null, 20))
        {
            if (!chatActivo && !micro.Encender()) Avisar("No hay microfono o falta el permiso");
            else { chatActivo = !chatActivo; porMandar.Clear(); }
        }
        var hablan = estado.jugadores.Where(j => altavoces.TryGetValue(j.id, out var a) && Time.unscaledTime - a.UltimaVez < 0.6f)
            .Select(j => j.nombre).ToArray();
        if (hablan.Length > 0) UI.Texto(R(340, 16, 400, 46), "Habla: " + string.Join(", ", hablan), 20, UI.Acento2, TextAnchor.MiddleRight);
    }

    bool verCodigo;

    // El codigo se ve solo si se pide; copiar funciona igual
    void BotonesCodigo(float x, float y, float ancho)
    {
        UI.Texto(R(x, y, ancho, 60), verCodigo ? sala.Codigo : "* * * * * *", 44, UI.Acento, TextAnchor.MiddleCenter, true);
        float medio = x + ancho / 2;
        if (UI.Boton(R(medio - 155, y + 64, 150, 40), verCodigo ? "Ocultar" : "Mostrar", null, 18)) verCodigo = !verCodigo;
        if (UI.Boton(R(medio + 5, y + 64, 150, 40), "Copiar", null, 18))
        {
            GUIUtility.systemCopyBuffer = sala.Codigo;
            Avisar("Codigo copiado");
        }
    }

    void PantallaMenu()
    {
        UI.Texto(R(0, 100, 1280, 50), "Dobla escenas con tus amigos", 30, UI.Tinta);
        UI.Caja(R(390, 165, 500, 490), UI.Tarjeta, 24);
        UI.Texto(R(390, 180, 500, 30), "Tu nombre", 20, UI.Suave);
        nombre = UI.Entrada(R(440, 212, 400, 50), nombre, 14);
        if (UI.Boton(R(440, 280, 400, 58), "Crear sala en linea", UI.Acento)) Conectar(true);
        if (UI.Boton(R(440, 352, 400, 58), "Unirse con codigo", UI.Acento2)) pantalla = Pantalla.Unirse;
        if (UI.Boton(R(440, 424, 400, 58), "Un solo celu / PC")) CrearLocal();
        if (UI.Boton(R(440, 496, 400, 58), "Paquetes y videos")) { CargarPaquetes(); pantalla = Pantalla.Paquetes; pagina = 0; }
        if (UI.Boton(R(440, 568, 400, 58), "Como se juega")) pantalla = Pantalla.Ajustes;
    }

    void PantallaUnirse()
    {
        UI.Caja(R(390, 180, 500, 330), UI.Tarjeta, 24);
        UI.Texto(R(390, 200, 500, 40), "Codigo de la sala", 26, UI.Tinta);
        codigo = UI.Entrada(R(440, 260, 400, 70), codigo, 6, 40).ToUpperInvariant();
        GUI.enabled = codigo.Trim().Length == 6;
        if (UI.Boton(R(440, 360, 400, 62), "Entrar", UI.Acento)) Conectar(false);
        GUI.enabled = true;
    }

    void PantallaAjustes()
    {
        UI.Caja(R(190, 110, 900, 520), UI.Tarjeta, 24);
        UI.Texto(R(230, 130, 820, 480),
            "1. Crea una sala y pasa el codigo, o juega en un solo aparato.\n\n" +
            "2. Elige una escena. Cada quien recibe sus lineas.\n\n" +
            "3. Mira la guia, graba con tu voz y ponle un efecto.\n\n" +
            "4. Estreno: se ve la escena con las voces de todos. Puedes guardarla como video.\n\n" +
            "5. Voten por la mejor actuacion.\n\n" +
            "Usa audifonos para que el chat de voz no haga eco.\n" +
            "Para jugar escenas con video en linea, todos deben importar el mismo paquete .zip.", 23, UI.Tinta, TextAnchor.MiddleLeft);
    }

    void PantallaSala()
    {
        if (!local && (sala == null || !sala.Conectada || estado.jugadores.Count == 0))
        {
            UI.Texto(R(0, 320, 1280, 60), anfitrion ? "Creando sala..." : "Buscando la sala...", 32, UI.Tinta);
            return;
        }
        // Jugadores
        UI.Caja(R(30, 90, 390, 610), UI.Tarjeta, 24);
        if (local)
        {
            UI.Texto(R(30, 100, 390, 40), "Jugadores", 26, UI.Tinta, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < estado.jugadores.Count; i++)
                estado.jugadores[i].nombre = UI.Entrada(R(50, 150 + i * 58, 350, 48), estado.jugadores[i].nombre, 14, 22);
            if (estado.jugadores.Count < 8 && UI.Boton(R(50, 630, 170, 50), "+ Jugador"))
                estado.jugadores.Add(new Jugador { id = estado.jugadores.Max(j => j.id) + 1, nombre = "Jugador " + (estado.jugadores.Count + 1) });
            if (estado.jugadores.Count > 1 && UI.Boton(R(230, 630, 170, 50), "- Quitar")) estado.jugadores.RemoveAt(estado.jugadores.Count - 1);
        }
        else
        {
            UI.Texto(R(30, 100, 390, 26), "Codigo de sala", 18, UI.Suave);
            BotonesCodigo(30, 124, 390);
            for (int i = 0; i < estado.jugadores.Count; i++)
            {
                var j = estado.jugadores[i];
                UI.Texto(R(60, 245 + i * 52, 340, 44), j.nombre + (i == 0 ? "  (anfitrion)" : "") + (j.tieneEscena ? "" : "  - sin paquete") +
                    (j.puntos > 0 ? "  " + j.puntos + " pts" : ""), 22, j.tieneEscena ? UI.Tinta : UI.Acento, TextAnchor.MiddleLeft);
            }
        }

        if (!anfitrion)
        {
            UI.Caja(R(450, 90, 800, 610), UI.Tarjeta, 24);
            var e = Actual();
            UI.Texto(R(450, 120, 800, 40), "Escena elegida: " + estado.titulo, 28, UI.Tinta);
            if (e == null) UI.Texto(R(500, 300, 700, 100), "Te falta este paquete. Pidele el .zip al anfitrion e importalo en Paquetes y videos.", 24, UI.Acento);
            else if (!e.EsVideo) Dibujo.Escena(R(530, 190, 640, 360), e, Time.time, -1, 0, 0);
            UI.Texto(R(450, 600, 800, 40), "Esperando que el anfitrion empiece...", 22, UI.Suave);
            return;
        }

        // Elegir escena
        var todas = TodasLasEscenas();
        pagina = Mathf.Clamp(pagina, 0, (todas.Count - 1) / 8);
        for (int k = 0; k < 8 && pagina * 8 + k < todas.Count; k++)
        {
            var e = todas[pagina * 8 + k];
            var r = R(450 + (k % 2) * 405, 90 + (k / 2) * 125, 395, 112);
            bool elegida = estado.escena == e.id;
            if (UI.Boton(r, "", elegida ? UI.Acento : (Color?)null)) { estado.escena = e.id; estado.titulo = e.titulo; ultimoEnvio = 0; }
            var tinta = elegida ? Color.white : UI.Tinta;
            UI.Texto(R(r.x + 10, r.y + 10, r.width - 20, 56), e.titulo, 24, tinta, TextAnchor.MiddleCenter, true);
            UI.Texto(R(r.x + 10, r.y + 70, r.width - 20, 30),
                e.personajes.Count + " personajes - " + e.lineas.Count + " lineas" + (e.EsVideo ? " - video" : ""), 18, tinta);
        }
        GUI.enabled = pagina > 0;
        if (UI.Boton(R(450, 610, 90, 60), "<")) pagina--;
        GUI.enabled = (pagina + 1) * 8 < todas.Count;
        if (UI.Boton(R(550, 610, 90, 60), ">")) pagina++;
        GUI.enabled = Actual() != null && estado.jugadores.All(j => j.tieneEscena);
        if (UI.Boton(R(860, 610, 390, 60), "EMPEZAR", UI.Acento2, 30)) Empezar();
        GUI.enabled = true;
    }

    void PantallaPartida()
    {
        var e = Actual();
        if (e == null) { UI.Texto(R(0, 300, 1280, 80), "Te falta el paquete de esta escena. Espera la siguiente ronda.", 26, UI.Tinta); return; }
        if (estado.fase == Grabando) FaseGrabar(e);
        else if (estado.fase == Estreno) FaseEstreno(e);
        else FaseVotos(e);
    }

    void FaseGrabar(Escena e)
    {
        var escenario = R(40, 80, 800, 450);
        // Mi siguiente linea pendiente
        if (miLinea < 0)
            for (int i = 0; i < estado.duenos.Count && i < e.lineas.Count; i++)
                if (!tomas.ContainsKey(i) && (local || estado.duenos[i] == MiId)) { miLinea = i; break; }

        Panel(e);
        if (miLinea < 0 || miLinea >= e.lineas.Count)
        {
            Escenario(escenario, e, 0.1f);
            UI.Texto(R(40, 560, 800, 60), "Listo! Esperando a los demas...", 30, UI.Tinta);
            return;
        }
        var l = e.lineas[miLinea];
        float t = sonando != null ? reloj : l.inicio + 0.05f;
        Escenario(escenario, e, t);

        var quien = estado.jugadores.FirstOrDefault(j => j.id == estado.duenos[miLinea]);
        string turno = local && quien != null ? "Le toca a " + quien.nombre + " - " : "Te toca - ";
        UI.Texto(R(40, 535, 800, 34), turno + "personaje: " + e.personajes[l.quien] + " (" + l.dur.ToString("0.#") + " s)", 22, UI.Suave);

        if (paso == Paso.Cuenta)
        {
            UI.Circulo(440, 300, 70, UI.Acento);
            UI.Texto(R(340, 230, 200, 140), Mathf.CeilToInt(cuenta).ToString(), 80, Color.white, TextAnchor.MiddleCenter, true);
        }
        if (paso == Paso.Grabando)
        {
            UI.Caja(R(40, 580, 800, 26), UI.Campo, 13);
            UI.Caja(R(40, 580, 800 * Mathf.Clamp01((reloj - l.inicio) / l.dur), 26), UI.Acento, 13);
            UI.Texto(R(40, 612, 800, 34), "GRABANDO... habla ahora", 26, UI.Acento, TextAnchor.MiddleCenter, true);
            UI.Circulo(810, 630, 8 + micro.Nivel * 80, UI.Acento2);
            return;
        }
        GUI.enabled = paso != Paso.Cuenta;
        if (paso == Paso.Revisando)
        {
            for (int i = 0; i < Sonido.Efectos.Length; i++)
                if (UI.Boton(R(40 + i * 135, 572, 125, 44), Sonido.Efectos[i], efecto == i ? UI.Acento2 : (Color?)null, 18))
                {
                    efecto = i;
                    Escuchar();
                }
            if (UI.Boton(R(40, 636, 250, 60), "Escuchar")) Escuchar();
            if (UI.Boton(R(315, 636, 250, 60), "Repetir")) Grabar();
            if (UI.Boton(R(590, 636, 250, 60), "Enviar", UI.Acento)) Entregar();
        }
        else
        {
            if (UI.Boton(R(140, 600, 270, 70), "Ver guia")) { Reproducir(e, l.inicio, l.inicio + l.dur, false); paso = Paso.Guia; }
            if (UI.Boton(R(470, 600, 270, 70), "GRABAR", UI.Acento, 30)) Grabar();
        }
        GUI.enabled = true;
    }

    void Panel(Escena e)
    {
        UI.Caja(R(870, 80, 380, 616), UI.Tarjeta, 24);
        UI.Texto(R(870, 90, 380, 60), e.titulo, 24, UI.Tinta, TextAnchor.MiddleCenter, true);
        for (int i = 0; i < estado.jugadores.Count; i++)
        {
            var j = estado.jugadores[i];
            int total = estado.duenos.Count(d => d == j.id);
            int hechas = Enumerable.Range(0, estado.duenos.Count).Count(k => estado.duenos[k] == j.id && tomas.ContainsKey(k));
            UI.Texto(R(895, 160 + i * 48, 340, 44), j.nombre + ":  " + hechas + " / " + total, 22,
                hechas >= total ? UI.Acento2 : UI.Tinta, TextAnchor.MiddleLeft);
        }
        if (anfitrion && !local && UI.Boton(R(895, 625, 330, 54), "Estrenar ya", null, 20)) Fase(Estreno);
    }

    void FaseEstreno(Escena e)
    {
        var grande = R(144, 74, 992, 558);
        Escenario(grande, e, sonando != null ? reloj : e.Duracion - 0.01f);
        if (exportando) return; // los botones quedan fuera del video
        GUI.enabled = sonando == null;
        if (UI.Boton(R(144, 646, 260, 56), "Ver de nuevo")) Reproducir(e, 0, e.Duracion, true);
        if (UI.Boton(R(430, 646, 330, 56), "Guardar como video")) StartCoroutine(Exportar(e, grande));
        GUI.enabled = true;
        if (anfitrion)
        {
            if (UI.Boton(R(876, 646, 260, 56), estado.jugadores.Count > 1 ? "Votar" : "Terminar", UI.Acento))
            {
                if (estado.jugadores.Count > 1) { votante = 0; Fase(Votando); }
                else Fase(Lobby);
            }
        }
        else UI.Texto(R(780, 646, 356, 56), "El anfitrion abre la votacion", 20, UI.Suave);
    }

    int votante;

    void FaseVotos(Escena e)
    {
        UI.Caja(R(340, 90, 600, 610), UI.Tarjeta, 24);
        if (estado.fase == Votando)
        {
            var yo = local ? estado.jugadores[Mathf.Clamp(votante, 0, estado.jugadores.Count - 1)]
                : estado.jugadores.FirstOrDefault(j => j.id == MiId);
            if (yo == null) return;
            UI.Texto(R(340, 100, 600, 50), (local ? yo.nombre + ", quien" : "Quien") + " actuo mejor?", 30, UI.Tinta, TextAnchor.MiddleCenter, true);
            int fila = 0;
            foreach (var j in estado.jugadores.ToList())
            {
                if (j.id == yo.id) continue;
                bool elegido = !local && miVoto == j.id;
                if (UI.Boton(R(440, 165 + fila++ * 62, 400, 52), j.nombre, elegido ? UI.Acento2 : (Color?)null))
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
            if (anfitrion && !local && UI.Boton(R(440, 630, 400, 50), "Cerrar votacion", null, 20)) Contar();
        }
        else
        {
            UI.Texto(R(340, 100, 600, 50), "Puntajes", 34, UI.Tinta, TextAnchor.MiddleCenter, true);
            int fila = 0;
            foreach (var j in estado.jugadores.OrderByDescending(x => x.puntos))
            {
                UI.Texto(R(440, 165 + fila * 56, 280, 50), (fila + 1) + ". " + j.nombre, 28, fila == 0 ? UI.Acento : UI.Tinta, TextAnchor.MiddleLeft);
                UI.Texto(R(720, 165 + fila * 56, 120, 50), j.puntos.ToString(), 28, UI.Tinta, TextAnchor.MiddleRight);
                fila++;
            }
            if (anfitrion && UI.Boton(R(440, 630, 400, 54), "Otra ronda", UI.Acento)) Fase(Lobby);
        }
    }
}
