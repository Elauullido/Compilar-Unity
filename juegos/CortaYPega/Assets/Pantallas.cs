using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

public partial class Juego
{
    string frase = "", codigoTexto = "", rutaFoto = "", votoQuien = "";
    int votoEstrellas; bool yaVio;

    void OnGUI()
    {
        if (fTitulo == null) return;
        escala = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        margen = new Vector2((Screen.width - 1280 * escala) / 2, (Screen.height - 720 * escala) / 2);
        GUI.matrix = Matrix4x4.TRS(new Vector3(margen.x, margen.y, 0), Quaternion.identity, new Vector3(escala, escala, 1));
        switch (pantalla)
        {
            case P.Menu: Menu(); break;
            case P.Personaje: PantallaPersonaje(); break;
            case P.Local: PantallaLocal(); break;
            case P.Conectando: Conectando(); break;
            case P.Lobby: Sala(); break;
            case P.Turno: PantallaTurno(); break;
            case P.Frase: PantallaFrase(); break;
            case P.Grabar: HudGrabar(); break;
            case P.Editar: PantallaEditor(); break;
            case P.Espera: Espera(); break;
            case P.Funcion: PantallaFuncion(); break;
            case P.Revelado: PantallaRevelado(); break;
            case P.Final: PantallaFinal(); break;
            case P.Historial: PantallaHistorial(); break;
        }
        if (Time.realtimeSinceStartup < avisoHasta && !Limpio)
        {
            var r = new Rect(340, 650, 600, 48);
            Panel(r, Tinta); Escribir(r, aviso, 18, Blanco);
        }
    }

    void Logo(float x, float y, int tam)
    {
        var m = GUI.matrix;
        var centro = new Vector2(x, y);
        GUIUtility.RotateAroundPivot(-3 + Mathf.Sin(Time.unscaledTime * 2) * 1.2f, new Vector2(centro.x * escala + margen.x, centro.y * escala + margen.y));
        Titulo(new Rect(x - 300, y - tam, 600, tam * 1.2f), "CORTA", tam, Amarillo);
        Titulo(new Rect(x - 300, y + tam * .02f, 600, tam * 1.2f), "Y PEGA", tam, Forma.Hex(0xff5d73));
        GUI.matrix = m;
    }

    void Menu()
    {
        Cortinas();
        Logo(330, 190, 92);
        Panel(new Rect(130, 320, 400, 340));
        if (Boton(new Rect(160, 342, 340, 62), "CREAR SALA", Rojo, 30)) CrearSala(true);
        codigoTexto = Campo(new Rect(160, 424, 210, 52), codigoTexto.ToUpper(), 6, 26, "CÓDIGO");
        if (Boton(new Rect(386, 424, 114, 50), "UNIRME", Turquesa, 22))
        {
            if (codigoTexto.Trim().Length == 6) Unirse(codigoTexto); else Aviso("El código tiene 6 letras.");
        }
        if (Boton(new Rect(160, 496, 340, 46), "Un solo PC (por turnos)", Azul, 20)) pantalla = P.Local;
        if (Boton(new Rect(160, 556, 165, 46), "Mi personaje", Amarillo, 19)) pantalla = P.Personaje;
        if (Boton(new Rect(335, 556, 165, 46), "Historial", Blanco, 19)) AbrirHistorial();
        if (Boton(new Rect(160, 612, 340, 34), "Salir del juego", Gris, 15)) Application.Quit();
        Panel(new Rect(930, 590, 250, 70));
        Avatar(new Rect(946, 602, 46, 46), new Jugador { nombre = miNombre, color = miColor, foto = miFoto });
        Escribir(new Rect(1004, 602, 170, 46), miNombre, 22, Tinta, TextAnchor.MiddleLeft, true);
    }

#if UNITY_STANDALONE_WIN
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class Abrir
    {
        public int tam; public IntPtr duenno, instancia; public string filtro, filtroPropio; public int maxPropio, indice;
        public IntPtr archivo; public int maxArchivo; public string titulo; public int maxTitulo; public string carpeta, encabezado;
        public int flags; public short inicioNombre, inicioExt; public string extension; public IntPtr dato, gancho; public string plantilla;
        public IntPtr r1; public int r2, r3;
    }
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")] static extern bool Dialogo([In, Out] Abrir a);

    void ElegirFoto()
    {
        var buffer = Marshal.AllocHGlobal(2048);
        Marshal.WriteInt16(buffer, 0);
        var a = new Abrir { filtro = "Imágenes\0*.png;*.jpg;*.jpeg\0", archivo = buffer, maxArchivo = 1024, titulo = "Elige tu foto", flags = 0x00001000 | 0x00000008 | 0x00080000 };
        a.tam = Marshal.SizeOf(a);
        if (Dialogo(a)) CargarFoto(Marshal.PtrToStringUni(buffer));
        Marshal.FreeHGlobal(buffer);
    }
#else
    void ElegirFoto() => Aviso("Escribe la ruta de la imagen y pulsa Cargar.");
#endif

    void PantallaPersonaje()
    {
        Cortinas();
        Panel(new Rect(660, 60, 520, 610));
        Titulo(new Rect(660, 72, 520, 50), "Tu personaje", 36, Amarillo);
        Escribir(new Rect(690, 130, 200, 22), "Nombre", 15, Morado, TextAnchor.MiddleLeft, true);
        miNombre = Campo(new Rect(690, 154, 460, 46), miNombre, 14);
        miFigura = Selector(new Rect(690, 214, 225, 66), "Forma", Figuras, miFigura);
        miGorro = Selector(new Rect(925, 214, 225, 66), "Accesorio", Gorros, miGorro);
        Escribir(new Rect(690, 294, 200, 22), "Color", 15, Morado, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < 8; i++)
            if (Boton(new Rect(690 + i * 58, 320, 46, 44), "", Colores[i], 10, true, miColor == i)) miColor = i;
        Escribir(new Rect(690, 386, 300, 22), "Foto de perfil (opcional)", 15, Morado, TextAnchor.MiddleLeft, true);
        Avatar(new Rect(694, 418, 84, 84), new Jugador { nombre = miNombre, color = miColor, foto = miFoto });
        if (Boton(new Rect(800, 418, 200, 40), "Elegir imagen", Turquesa, 18)) ElegirFoto();
        if (Boton(new Rect(1012, 418, 138, 40), "Quitar", Blanco, 18)) miFoto = null;
        rutaFoto = Campo(new Rect(800, 470, 244, 36), rutaFoto, 260, 14, "o pega la ruta del archivo");
        if (Boton(new Rect(1052, 470, 98, 34), "Cargar", Amarillo, 16)) CargarFoto(rutaFoto);
        if (Boton(new Rect(760, 580, 320, 60), "¡LISTO!", Rojo, 30)) { GuardarPerfil(); pantalla = P.Menu; }
    }

    void PantallaLocal()
    {
        Cortinas();
        Panel(new Rect(390, 70, 500, 590));
        Titulo(new Rect(390, 84, 500, 50), "Jugadores", 36, Amarillo);
        Escribir(new Rect(420, 138, 440, 30), "Se turnan en este PC. No miren la pantalla del otro.", 16);
        for (int i = 0; i < nombresLocales.Count; i++)
        {
            nombresLocales[i] = Campo(new Rect(430, 176 + i * 46, 370, 40), nombresLocales[i], 14, 19);
            if (nombresLocales.Count > 2 && Boton(new Rect(810, 178 + i * 46, 40, 34), "X", Rojo, 16)) { nombresLocales.RemoveAt(i); break; }
        }
        if (nombresLocales.Count < 8 && Boton(new Rect(540, 182 + nombresLocales.Count * 46, 200, 34), "+ Agregar", Turquesa, 17)) nombresLocales.Add("Jugador " + (nombresLocales.Count + 1));
        if (Boton(new Rect(420, 590, 200, 50), "Volver", Blanco, 22)) pantalla = P.Menu;
        if (Boton(new Rect(640, 590, 220, 50), "SEGUIR", Rojo, 26)) CrearSala(false);
    }

    void Conectando()
    {
        Panel(new Rect(440, 270, 400, 180));
        Titulo(new Rect(440, 290, 400, 60), "Conectando" + new string('.', (int)(Time.unscaledTime * 3) % 4), 34, Amarillo);
        if (Boton(new Rect(540, 370, 200, 48), "Cancelar", Blanco)) Salir();
    }

    void Sala()
    {
        if (E == null) return;
        Cortinas(34);
        Panel(new Rect(50, 56, 370, 604));
        if (E.codigo != "")
        {
            Escribir(new Rect(50, 66, 370, 24), "Código para tus amigos", 16, Morado, TextAnchor.MiddleCenter, true);
            Titulo(new Rect(50, 90, 370, 62), E.codigo, 52, Amarillo);
            if (Boton(new Rect(150, 160, 170, 34), "Copiar código", Blanco, 15)) { GUIUtility.systemCopyBuffer = E.codigo; Aviso("Código copiado"); }
        }
        else Titulo(new Rect(50, 90, 370, 62), "Un solo PC", 40, Amarillo);
        Escribir(new Rect(70, 204, 300, 30), "Jugadores (" + E.jugadores.Count + "/8)", 22, Tinta, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < E.jugadores.Count; i++)
        {
            var j = E.jugadores[i];
            var r = new Rect(70, 240 + i * 50, 330, 42);
            Plano(r, Blanco, 14, 3);
            Avatar(new Rect(r.x + 8, r.y + 6, 30, 30), j);
            Escribir(new Rect(r.x + 50, r.y, 260, 42), j.nombre + (i == 0 ? "  (anfitrión)" : ""), 19, Tinta, TextAnchor.MiddleLeft, true);
        }

        Panel(new Rect(790, 56, 440, 604));
        Titulo(new Rect(790, 64, 440, 44), "Modo de juego", 30, Amarillo);
        var c = E.cfg;
        if (Boton(new Rect(812, 118, 190, 52), "CLÁSICO", Blanco, 24, anfitrion || E.modo == 0, E.modo == 0) && anfitrion) { E.modo = 0; Sincronizar(); }
        if (Boton(new Rect(1018, 118, 190, 52), "REVOLTIJO", Blanco, 24, anfitrion || E.modo == 1, E.modo == 1) && anfitrion) { E.modo = 1; Sincronizar(); }
        Escribir(new Rect(812, 178, 396, 40), E.modo == 0 ? "Cada uno edita con lo que grabó, para la frase de otro." : "Videos, fotos y audios se reparten al azar entre todos.", 15);

        bool cambio = false;
        int Num(Rect r, string etq, int[] vals, int v, Func<int, string> txt)
        {
            int i = Mathf.Max(0, Array.IndexOf(vals, v));
            int n = Selector(r, etq, vals.Select(txt).ToArray(), i, anfitrion);
            if (n != i) cambio = true;
            return vals[n];
        }
        int[] cant = { 0, 1, 2, 3, 4, 5 };
        c.videos = Num(new Rect(812, 224, 125, 66), "Videos", cant, c.videos, v => v.ToString());
        c.fotos = Num(new Rect(947, 224, 125, 66), "Fotos", cant, c.fotos, v => v.ToString());
        c.audios = Num(new Rect(1083, 224, 125, 66), "Audios", cant, c.audios, v => v.ToString());
        c.segundos = Num(new Rect(812, 300, 190, 66), "Máx. por video/audio", new[] { 5, 10, 15, 20 }, c.segundos, v => v + " s");
        c.rondas = Num(new Rect(1018, 300, 190, 66), "Rondas", new[] { 1, 2, 3, 4, 5 }, c.rondas, v => v.ToString());
        c.tGrabar = Num(new Rect(812, 376, 190, 66), "Tiempo para grabar", new[] { 120, 180, 300, 480, 720 }, c.tGrabar, v => v / 60 + " min");
        c.tEditar = Num(new Rect(1018, 376, 190, 66), "Tiempo para editar", new[] { 180, 300, 420, 600, 900 }, c.tEditar, v => v / 60 + " min");
        c.hora = Num(new Rect(812, 452, 396, 66), "Mapa: Isla Jalea", new[] { 0, 1, 2 }, c.hora, v => Horas[v]);
        if (c.videos + c.fotos == 0) c.fotos = 1;
        if (cambio) Sincronizar();

        if (anfitrion)
        {
            if (Boton(new Rect(852, 548, 320, 64), "¡EMPEZAR!", Rojo, 34, E.jugadores.Count >= 2)) { E.ronda = 0; EmpezarRonda(); return; }
            if (E.jugadores.Count < 2) Escribir(new Rect(812, 620, 396, 24), "Faltan jugadores (mínimo 2)", 15, Morado);
        }
        else Titulo(new Rect(812, 552, 396, 50), "Esperando al anfitrión…", 24, Blanco);
        if (Boton(new Rect(560, 650, 160, 40), "Salir", Blanco, 18)) Salir();
    }

    void Reloj(Rect r)
    {
        int s = Mathf.CeilToInt(Resta);
        Panel(r, s <= 15 ? Rojo : Tinta, 20);
        Escribir(r, s / 60 + ":" + (s % 60).ToString("00"), 30, s <= 15 ? Blanco : Amarillo, TextAnchor.MiddleCenter, true);
    }

    void PantallaTurno()
    {
        FondoTeatro(); Cortinas();
        var j = Turno;
        Panel(new Rect(440, 170, 400, 380));
        Titulo(new Rect(440, 190, 400, 50), "Turno de", 30, Blanco);
        Avatar(new Rect(580, 252, 120, 120), j);
        Titulo(new Rect(440, 385, 400, 60), j.nombre, 40, Amarillo);
        if (Boton(new Rect(520, 468, 240, 58), "ESTOY LISTO", Rojo, 26)) EmpezarTurno();
    }

    void PantallaFrase()
    {
        FondoTeatro(); Cortinas();
        Reloj(new Rect(1080, 70, 120, 48));
        Titulo(new Rect(240, 120, 800, 70), "Inventa un video", 58, Amarillo);
        Escribir(new Rect(240, 205, 800, 30), Turno.nombre + ", escribe una frase. Otra persona tendrá que crearla editando.", 20, Blanco);
        Panel(new Rect(240, 270, 800, 250));
        frase = Campo(new Rect(280, 310, 720, 70), frase, 90, 30, "Una dona huye de su propio cumpleaños");
        Escribir(new Rect(280, 388, 720, 26), frase.Length + "/90", 14, Morado, TextAnchor.MiddleRight);
        if (Boton(new Rect(490, 430, 300, 60), "ENVIAR", Rojo, 30, frase.Trim().Length > 0)) Entregar(Turno.id, frase.Trim());
    }

    void Espera()
    {
        FondoTeatro(); Cortinas();
        Titulo(new Rect(240, 150, 800, 70), "¡Listo!", 60, Amarillo);
        Escribir(new Rect(240, 230, 800, 30), "Esperando a los demás…", 24, Blanco);
        if (E == null) return;
        for (int i = 0; i < E.jugadores.Count; i++)
        {
            var j = E.jugadores[i];
            float x = 640 + (i - (E.jugadores.Count - 1) / 2f) * 120;
            bool listo = E.hechos.Contains(j.id);
            Avatar(new Rect(x - 40, 320 - (listo ? 12 : 0), 80, 80), j);
            Escribir(new Rect(x - 60, 410, 120, 26), j.nombre, 17, Blanco, TextAnchor.MiddleCenter, true);
            Escribir(new Rect(x - 60, 436, 120, 24), j.fuera ? "se fue" : listo ? "listo" : "pensando…", 15, listo ? Turquesa : Gris);
        }
        if (anfitrion && EnLinea && Boton(new Rect(520, 540, 240, 46), "Avanzar sin esperar", Blanco, 18)) Avanzar(true);
    }

    // ---------- pantalla de grabacion ----------
    static readonly string[] NombreTipo = { "Videos", "Fotos", "Audios" };
    void HudGrabar()
    {
        if (yoVivo == null) return;
        var ev = Event.current;
        GUIUtility.keyboardControl = 0;
        if (destello > 0) Tinte(new Rect(-margen.x / escala, -margen.y / escala, Screen.width / escala, Screen.height / escala), new Color(1, 1, 1, destello));
        if (Limpio) { HudLimpio(ev); return; }
        // lista de lo grabado
        Panel(new Rect(12, 12, 260, 560));
        Escribir(new Rect(24, 20, 236, 30), Turno.nombre + ", ¡a grabar!", 20, Tinta, TextAnchor.MiddleLeft, true);
        float y = 56;
        for (int tipo = 0; tipo < 3; tipo++)
        {
            if (Meta(tipo) == 0) continue;
            int hay = Cuantos(tipo);
            Escribir(new Rect(24, y, 236, 22), NombreTipo[tipo] + "  " + hay + "/" + Meta(tipo), 16, hay >= Meta(tipo) ? Forma.Hex(0x128a6f) : Morado, TextAnchor.MiddleLeft, true);
            y += 24;
            var lista = mios.Where(r => r.tipo == tipo).ToList();
            for (int i = 0; i < Meta(tipo); i++)
            {
                var r = new Rect(24 + (i % 3) * 79, y + (i / 3) * 56, 74, 50);
                Plano(r, i < lista.Count ? Blanco : Gris, 8, 2);
                if (i >= lista.Count) continue;
                var x = lista[i];
                if (miniaturas.ContainsKey(x.id)) GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, 68, 38), miniaturas[x.id]);
                else if (Boton(new Rect(r.x + 6, r.y + 6, 40, 30), "▶", Turquesa, 16)) { if (x.toques.Count > 0) { var p = new Proyecto(); p.escenas.Add(new Escena { dur = x.dur, tipo = 2, quien = yoVivo.j.id }); Aviso("Mezcla de " + x.toques.Count + " efectos"); Sonar(efectos[x.toques[0].s]); } else Sonar(Voz(x)); }
                if (tipo != 1) Escribir(new Rect(r.x, r.y + 30, 70, 20), x.dur.ToString("0") + " s", 13, Tinta, TextAnchor.MiddleRight, true);
                if (Boton(new Rect(r.xMax - 20, r.y - 4, 22, 20), "x", Rojo, 12)) { mios.Remove(x); return; }
            }
            y += ((Meta(tipo) - 1) / 3 + 1) * 56 + 4;
        }

        // mapa
        Reloj(new Rect(1140, 12, 128, 48));
        var mapa = new Rect(1048, 76, 220, 220);
        Panel(new Rect(1040, 68, 236, 236));
        GUI.DrawTexture(mapa, mapaTex);
        Vector2 EnMapa(Vector3 p) => new Vector2(mapa.center.x + p.x / (Radio + 6) * 110, mapa.center.y - p.z / (Radio + 6) * 110);
        foreach (var a in Todos()) { var p = EnMapa(a.pos); float t = a == yoVivo ? 14 : 10; Icono(new Rect(p.x - t / 2 - 2, p.y - t / 2 - 2, t + 4, t + 4), tDisco, a == yoVivo ? Blanco : Tinta); Icono(new Rect(p.x - t / 2, p.y - t / 2, t, t), tDisco, Colores[a.j.color % 8]); }
        for (int i = 0; i < Lugares.Length; i++)
            if (Boton(new Rect(1040 + (i % 2) * 120, 318 + (i / 2) * 36, 114, 28), Lugares[i], Blanco, 14)) Teletransportar(Puntos[i]);
        if (Boton(new Rect(1040, 466, 236, 34), "Cámara: " + Camaras[modoCam] + " (C)", Amarillo, 16)) SiguienteCamara();
        for (int i = 3; i < Animaciones.Length; i++)
            if (Boton(new Rect(1040 + ((i - 3) % 2) * 120, 510 + ((i - 3) / 2) * 32, 114, 24), (i - 2) + " " + Animaciones[i], Blanco, 12, true, emote == i)) emote = emote == i ? 0 : i;

        // botones principales
        if (E.cfg.videos > 0 && Boton(new Rect(300, 634, 180, 62), "● VIDEO (R)", Rojo, 22)) BotonVideo();
        if (E.cfg.fotos > 0 && Boton(new Rect(496, 634, 160, 62), "FOTO (F)", Turquesa, 22)) BotonFoto();
        if (E.cfg.audios > 0)
        {
            if (Boton(new Rect(672, 634, 180, 62), Grabando ? "■ PARAR (V)" : "VOZ (V)", Azul, 22)) BotonAudio();
            Panel(new Rect(285, 548, 735, 66), new Color(1, .95f, .84f, 1), 12);
            if (Boton(new Rect(296, 556, 118, 50), mezcla != null ? "■ Guardar" : "● Mezcla", mezcla != null ? Rojo : Amarillo, 17)) BotonMezcla();
            for (int i = 0; i < Efectos.Length; i++)
                if (Boton(new Rect(424 + (i % 6) * 98, 554 + (i / 6) * 28, 92, 21), Efectos[i], Blanco, 11)) TocarEfecto(i);
        }
        if (Boton(new Rect(866, 634, 160, 62), "TERMINÉ", Amarillo, 24))
        {
            if (Cuantos(0) >= E.cfg.videos && Cuantos(1) >= E.cfg.fotos && Cuantos(2) >= E.cfg.audios || Time.time - confirma < 3) { FinGrabacion(); return; }
            confirma = Time.time; Aviso("Te faltan cosas. Pulsa TERMINÉ otra vez para salir igual.");
        }
        Escribir(new Rect(12, 690, 520, 24), modoCam == CamDron ? "WASD volar · Espacio sube · Ctrl baja · arrastra para mirar" : "WASD moverte · arrastra para mirar · C cámara", 13, Blanco, TextAnchor.MiddleLeft, true);
        Arrastre(ev);
    }

    // interfaz minima al grabar y al sacar fotos: solo los emotes
    void HudLimpio(Event ev)
    {
        if (Time.time - limpioDesde < 2.5f)
        {
            var r = new Rect(440, 24, 400, 38);
            Plano(r, Tinta, 18, 0);
            Escribir(r, modoFoto ? "F: sacar foto · Esc: volver" : "R: terminar el video", 18, Blanco, TextAnchor.MiddleCenter, true);
        }
        for (int i = 3; i < Animaciones.Length; i++)
            if (Boton(new Rect(40 + (i - 3) * 134, 664, 128, 40), (i - 2) + " " + Animaciones[i], Blanco, 14, true, emote == i)) emote = emote == i ? 0 : i;
        Arrastre(ev);
    }

    // arrastrar con el raton izquierdo sobre el mundo
    void Arrastre(Event ev)
    {
        if (ev.type == EventType.MouseDown && ev.button == 0) arrastrando = true;
        if (ev.rawType == EventType.MouseUp) arrastrando = false;
    }
    float confirma = -9;

    // ---------- funcion ----------
    bool Mia(string id) => EnLinea && locales.Contains(id);
    int indiceVoto;

    void VisorCon(Rect r)
    {
        Panel(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), Tinta);
        GUI.DrawTexture(r, visor);
    }

    void PantallaFuncion()
    {
        FondoTeatro(); Cortinas(40);
        var pr = rep ?? E.entregas.Find(x => x.autor == E.autor);
        Titulo(new Rect(60, 52, 500, 40), "Función " + (E.idx + 1) + " de " + E.orden.Count, 26, Blanco, TextAnchor.MiddleLeft);
        Panel(new Rect(60, 100, 768, 52));
        Escribir(new Rect(72, 100, 744, 52), "“" + pr.frase + "”", 22, Tinta, TextAnchor.MiddleCenter, true);
        VisorCon(new Rect(60, 176, 768, 432));
        if (Boton(new Rect(360, 636, 170, 44), "Ver otra vez", Turquesa, 19)) Reproducir(pr);
        if (repTerminado && !yaVio) { yaVio = true; indiceVoto = 0; }
        Panel(new Rect(860, 100, 370, 508));
        if (!yaVio) { Titulo(new Rect(860, 300, 370, 50), "Mirando…", 32, Amarillo); return; }
        // los autores en linea no votan
        while (indiceVoto < locales.Count && Mia(E.autor) ) indiceVoto = locales.Count;
        if (indiceVoto >= locales.Count)
        {
            Titulo(new Rect(860, 250, 370, 50), Mia(E.autor) ? "¡Es tu video!" : "¡Voto enviado!", 32, Amarillo);
            Escribir(new Rect(880, 310, 330, 60), Mia(E.autor) ? "Pon cara de póker mientras votan." : "Esperando a los demás…", 18);
            if (anfitrion && EnLinea && Boton(new Rect(925, 540, 240, 40), "Revelar ya", Blanco, 17)) Avanzar(true);
            return;
        }
        var votante = Jug(locales[indiceVoto]);
        Escribir(new Rect(870, 110, 350, 36), (locales.Count > 1 ? votante.nombre + ": " : "") + "¿Quién lo hizo?", 24, Tinta, TextAnchor.MiddleCenter, true);
        var lista = E.jugadores.Where(q => !EnLinea || q.id != votante.id).ToList();
        for (int i = 0; i < lista.Count; i++)
        {
            var r = new Rect(880 + (i % 2) * 170, 156 + (i / 2) * 58, 160, 46);
            if (Boton(r, "      " + lista[i].nombre, Blanco, 16, true, votoQuien == lista[i].id)) votoQuien = lista[i].id;
            Avatar(new Rect(r.x + 8, r.y + 8, 30, 30), lista[i]);
        }
        Escribir(new Rect(870, 404, 350, 28), "¿Cuántas estrellas le das?", 17, Morado, TextAnchor.MiddleCenter, true);
        for (int i = 1; i <= 5; i++)
        {
            var r = new Rect(886 + (i - 1) * 64, 440, 58, 58);
            Icono(r, tEstrella, Tinta); Icono(new Rect(r.x + 6, r.y + 7, 46, 46), tEstrella, i <= votoEstrellas ? Amarillo : Blanco);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { votoEstrellas = i; Sonar(efectos[1], .3f, .7f + i * .12f); }
        }
        if (Boton(new Rect(945, 524, 200, 54), "VOTAR", Rojo, 28, votoQuien != "" && votoEstrellas > 0))
        {
            var q = votoQuien; var n = votoEstrellas; votoQuien = ""; votoEstrellas = 0; indiceVoto++;
            Votar(votante.id, q, n);
        }
    }

    void Estrellas(float x, float y, float valor, float t)
    {
        for (int i = 0; i < 5; i++) { Icono(new Rect(x + i * (t + 4) - 3, y - 3, t + 6, t + 6), tEstrella, Tinta); Icono(new Rect(x + i * (t + 4), y, t, t), tEstrella, i < Mathf.RoundToInt(valor) ? Amarillo : Blanco); }
    }

    void PantallaRevelado()
    {
        FondoTeatro(); Cortinas(40);
        var pr = E.entregas.Find(x => x.autor == E.autor);
        var a = Jug(E.autor) ?? new Jugador();
        Avatar(new Rect(70, 58, 66, 66), a);
        Titulo(new Rect(152, 58, 500, 66), "Lo hizo " + a.nombre, 40, Amarillo, TextAnchor.MiddleLeft);
        Estrellas(620, 72, E.promedio, 36);
        VisorCon(new Rect(60, 150, 768, 432));
        if (Boton(new Rect(60, 618, 170, 52), "Ver", Turquesa, 22)) Reproducir(pr);
        BotonExportar(new Rect(250, 618, 300, 52), pr);
        Panel(new Rect(860, 100, 370, 500));
        Titulo(new Rect(860, 110, 370, 40), "Puntos", 28, Amarillo);
        var orden = E.jugadores.OrderByDescending(j => j.puntos).ToList();
        for (int i = 0; i < orden.Count; i++)
        {
            var j = orden[i]; var g = E.ganancias.Find(q => q.id == j.id);
            var r = new Rect(876, 162 + i * 52, 338, 44);
            Plano(r, Blanco, 12, 3); Avatar(new Rect(r.x + 8, r.y + 7, 30, 30), j);
            Escribir(new Rect(r.x + 48, r.y, 150, 44), j.nombre, 18, Tinta, TextAnchor.MiddleLeft, true);
            Escribir(new Rect(r.x + 190, r.y, 60, 44), g != null ? "+" + (g.adivinar + g.estrellas) : "", 16, Forma.Hex(0x128a6f), TextAnchor.MiddleRight, true);
            Escribir(new Rect(r.x + 252, r.y, 76, 44), j.puntos.ToString(), 22, Tinta, TextAnchor.MiddleRight, true);
        }
        if (anfitrion) { if (Boton(new Rect(920, 624, 260, 58), "SIGUIENTE", Rojo, 28)) { PararTodo(); Siguiente(); } }
        else Escribir(new Rect(860, 624, 370, 50), "El anfitrión pasa al siguiente.", 17, Blanco);
    }

    void PantallaFinal()
    {
        Cortinas();
        Titulo(new Rect(340, 50, 600, 80), "¡Resultados!", 62, Amarillo);
        Panel(new Rect(390, 140, 500, 430));
        var orden = E.jugadores.OrderByDescending(j => j.puntos).ToList();
        for (int i = 0; i < orden.Count; i++)
        {
            var j = orden[i];
            var r = new Rect(412, 156 + i * 50, 456, 42);
            Plano(r, i == 0 ? Amarillo : Blanco, 14, 3);
            Escribir(new Rect(r.x + 10, r.y, 40, 42), (i + 1) + "°", 22, Tinta, TextAnchor.MiddleCenter, true);
            Avatar(new Rect(r.x + 60, r.y + 6, 30, 30), j);
            Escribir(new Rect(r.x + 104, r.y, 240, 42), j.nombre, 22, Tinta, TextAnchor.MiddleLeft, true);
            Escribir(new Rect(r.x + 300, r.y, 146, 42), j.puntos + " pts", 22, Tinta, TextAnchor.MiddleRight, true);
        }
        if (Boton(new Rect(330, 604, 200, 54), "Historial", Turquesa, 22)) AbrirHistorial();
        if (anfitrion && Boton(new Rect(544, 604, 232, 54), "JUGAR OTRA VEZ", Rojo, 24)) OtraVez();
        if (Boton(new Rect(790, 604, 160, 54), "Salir", Blanco, 22)) Salir();
    }
}
