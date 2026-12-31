using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// El editor de video: material, vista previa, propiedades y linea de tiempo con 4 pistas
public partial class Juego
{
    Proyecto proy;
    readonly List<Recurso> bolsa = new List<Recurso>();
    int selPista = -1, selI = -1, pestana, arrastre, paginaBolsa;
    string quienEdit = "", textoNuevo = "";
    int animEdit = 4, lugarEdit;
    float cursorT, agarreX, origInicio, origDur, pps = 30;
    bool refrescar;
    static readonly string[] Pistas = { "Escenas", "Personajes", "Sonido", "Texto", "Recortes" };
    static readonly int[] OrdenPistas = { 0, 4, 1, 2, 3 };
    int alTocar; // que hace tocar una miniatura: escena, recortar o imagen suelta
    static readonly Color[] ColorPista = { Forma.Hex(0x4f7cff), Forma.Hex(0x1fc8b4), Forma.Hex(0xffc93c), Forma.Hex(0xff7ac8), Forma.Hex(0xb68cff) };
    const float Maximo = 90;

    void EmpezarEdicion()
    {
        pantalla = P.Editar;
        var tarea = E.tareas.Find(x => x.jugador == Turno.id) ?? new Tarea();
        proy = new Proyecto { autor = Turno.id, frase = tarea.frase };
        bolsa.Clear();
        foreach (var id in tarea.recursos) { Recurso r; if (recursos.TryGetValue(id, out r)) bolsa.Add(r); }
        bolsa.Sort((a, b) => a.tipo - b.tipo);
        reparto = E.jugadores;
        selPista = -1; recortando = null; piezaArrastrada = -1; alTocar = 0; pestana = 0; paginaBolsa = 0; cursorT = 0; arrastre = 0;
        quienEdit = Turno.id; refrescar = true;
        foreach (var r in bolsa)
        {
            if (r.tipo == 2) continue;
            var m = Lienzo(240, 135);
            var p = new Proyecto(); p.escenas.Add(new Escena { rec = r.id, desde = r.tipo == 0 ? r.dur * .4f : 0, dur = 1 });
            Renderizar(p, 0, m);
            miniaturas[r.id] = m;
        }
    }

    void FinEdicion()
    {
        if (proy.escenas.Count == 0)
        {
            proy.escenas.Add(new Escena { tipo = 2, quien = proy.autor, anim = 8, color = 1, dur = 4 });
            proy.textos.Add(new Letrero { texto = "No alcancé a editar", dur = 4 });
        }
        Entregar(Turno.id, "", null, proy);
    }

    int Cantidad(int pista) => pista == 0 ? proy.escenas.Count : pista == 1 ? proy.capas.Count : pista == 2 ? proy.sonidos.Count : pista == 4 ? proy.piezas.Count : proy.textos.Count;

    (float, float) Tramo(int pista, int i)
    {
        if (pista == 0) { float a = 0; for (int k = 0; k < i; k++) a += proy.escenas[k].dur; return (a, proy.escenas[i].dur); }
        if (pista == 1) return (proy.capas[i].inicio, proy.capas[i].dur);
        if (pista == 3) return (proy.textos[i].inicio, proy.textos[i].dur);
        if (pista == 4) return (proy.piezas[i].inicio, proy.piezas[i].dur);
        var s = proy.sonidos[i];
        return (s.inicio, LargoSonido(s) / s.tono);
    }

    string Nombre(int pista, int i)
    {
        if (pista == 1) return Quien(proy.capas[i].quien).nombre + " · " + Animaciones[proy.capas[i].anim];
        if (pista == 3) return proy.textos[i].texto;
        if (pista == 4) return proy.piezas[i].puntos.Count < 6 ? "Imagen" : "Recorte";
        if (pista == 2) return proy.sonidos[i].sfx >= 0 ? Efectos[proy.sonidos[i].sfx] : "Audio " + (bolsa.FindAll(r => r.tipo == 2).FindIndex(r => r.id == proy.sonidos[i].rec) + 1);
        var e = proy.escenas[i];
        if (e.tipo == 3) return "Lienzo";
        if (e.tipo != 0) return Quien(e.quien).nombre + " · " + Animaciones[e.anim];
        var x = bolsa.Find(r => r.id == e.rec);
        return x != null && x.tipo == 1 ? "Foto" : "Video";
    }

    void Elegir(int pista, int i) { selPista = pista; selI = i; refrescar = true; }

    void AgregarEscena(Escena e)
    {
        if (proy.Largo + e.dur > Maximo) { Aviso("El video puede durar hasta " + Maximo + " s."); return; }
        cursorT = proy.Largo; PararTodo();
        proy.escenas.Add(e); Elegir(0, proy.escenas.Count - 1);
    }

    float DondeAgregar() => Mathf.Clamp(cursorT, 0, Mathf.Max(0, proy.Largo - .5f));

    void Borrar()
    {
        if (selPista < 0 || selI >= Cantidad(selPista)) return;
        PararTodo();
        if (selPista == 0) proy.escenas.RemoveAt(selI); else if (selPista == 1) proy.capas.RemoveAt(selI); else if (selPista == 2) proy.sonidos.RemoveAt(selI); else if (selPista == 4) proy.piezas.RemoveAt(selI); else proy.textos.RemoveAt(selI);
        selPista = -1; cursorT = Mathf.Min(cursorT, proy.Largo); refrescar = true;
    }

    void Duplicar()
    {
        if (selPista == 0) AgregarEscena(JsonUtility.FromJson<Escena>(JsonUtility.ToJson(proy.escenas[selI])));
        else if (selPista == 1) { proy.capas.Add(JsonUtility.FromJson<Capa>(JsonUtility.ToJson(proy.capas[selI]))); Elegir(1, proy.capas.Count - 1); }
        else if (selPista == 2) { var s = JsonUtility.FromJson<Sonido>(JsonUtility.ToJson(proy.sonidos[selI])); s.inicio = DondeAgregar(); proy.sonidos.Add(s); Elegir(2, proy.sonidos.Count - 1); }
        else if (selPista == 4) { proy.piezas.Add(JsonUtility.FromJson<Pieza>(JsonUtility.ToJson(proy.piezas[selI]))); Elegir(4, proy.piezas.Count - 1); }
        else { proy.textos.Add(JsonUtility.FromJson<Letrero>(JsonUtility.ToJson(proy.textos[selI]))); Elegir(3, proy.textos.Count - 1); }
    }

    void DarPlay()
    {
        if (repAndando) { repAndando = false; Callar(); return; }
        if (proy.escenas.Count == 0) { Aviso("Primero agrega un video, una foto o una animación."); return; }
        Reproducir(proy, cursorT >= proy.Largo - .1f ? 0 : cursorT);
    }

    float Fila(ref float y, string etiqueta, float v, float min, float max, string fmt = "0.0")
    {
        Escribir(new Rect(910, y, 200, 20), etiqueta, 14, Morado, TextAnchor.MiddleLeft, true);
        Escribir(new Rect(1150, y, 100, 20), v.ToString(fmt), 14, Tinta, TextAnchor.MiddleRight);
        float n = Deslizar(new Rect(920, y + 22, 320, 20), v, min, max);
        y += 48;
        if (Mathf.Abs(n - v) > .001f) refrescar = true;
        return n;
    }

    int Opciones(ref float y, string etiqueta, string[] ops, int v)
    {
        int n = Selector(new Rect(910, y, 340, 58), etiqueta, ops, v);
        y += 62;
        if (n != v) refrescar = true;
        return n;
    }

    void PantallaEditor()
    {
        FondoTeatro();
        var ev = Event.current;
        if (recortando != null) { PantallaRecorte(); return; }
        if (ev.type == EventType.KeyDown && GUIUtility.keyboardControl == 0)
        {
            if (ev.keyCode == KeyCode.Space) { DarPlay(); ev.Use(); }
            else if (ev.keyCode == KeyCode.Delete || ev.keyCode == KeyCode.Backspace) { Borrar(); ev.Use(); }
        }
        Panel(new Rect(16, 10, 1010, 44));
        Escribir(new Rect(30, 10, 990, 44), "Crea: “" + proy.frase + "”", 24, Tinta, TextAnchor.MiddleLeft, true, false);
        Reloj(new Rect(1036, 10, 104, 42));
        if (Boton(new Rect(1152, 10, 112, 42), "ENTREGAR", Rojo, 19))
        {
            if (proy.escenas.Count == 0) Aviso("Agrega al menos una escena."); else { FinEdicion(); return; }
        }
        PanelMaterial();
        // vista previa
        var vr = new Rect(352, 72, 528, 297);
        VisorCon(vr);
        ArrastrarPieza(vr);
        if (recortando != null) return;
        if (repAndando) cursorT = repT;
        if (Boton(new Rect(352, 388, 96, 34), repAndando ? "Pausa" : "Play", Turquesa, 18)) DarPlay();
        float largo = Mathf.Max(.1f, proy.Largo);
        float nuevo = Deslizar(new Rect(464, 395, 300, 20), Mathf.Min(cursorT, largo), 0, largo, Turquesa);
        if (Mathf.Abs(nuevo - cursorT) > .01f && GUIUtility.hotControl != 0) { PararTodo(); cursorT = nuevo; refrescar = true; }
        Escribir(new Rect(774, 388, 110, 34), cursorT.ToString("0.0") + " / " + proy.Largo.ToString("0.0") + " s", 15, Blanco, TextAnchor.MiddleRight, true);
        Propiedades();
        LineaDeTiempo();
        if (refrescar && !repAndando && ev.type == EventType.Repaint) { Renderizar(proy, Mathf.Min(cursorT, largo - .01f), visor, selPista == 4 ? selI : -1); refrescar = false; }
    }

    void PanelMaterial()
    {
        Panel(new Rect(16, 70, 320, 352));
        string[] tabs = { "Material", "Jugadores", "Texto", "Sonidos" };
        for (int i = 0; i < 4; i++) if (Boton(new Rect(24 + i * 77, 78, 73, 28), tabs[i], pestana == i ? Azul : Blanco, 13)) pestana = i;
        if (pestana == 0)
        {
            var visuales = bolsa.Where(r => r.tipo < 2).ToList(); var audios = bolsa.Where(r => r.tipo == 2).ToList();
            if (bolsa.Count == 0) Escribir(new Rect(32, 150, 290, 100), "No te tocó material. Usa Jugadores y Sonidos para armar tu video.", 16);
            string[] usos = { "Escena", "Recortar", "Animar" };
            for (int i = 0; i < 3; i++) if (Boton(new Rect(26 + i * 101, 112, 96, 26), usos[i], alTocar == i ? Turquesa : Blanco, 13)) alTocar = i;
            int paginas = Mathf.Max(1, (visuales.Count + 5) / 6);
            paginaBolsa = Mathf.Min(paginaBolsa, paginas - 1);
            for (int k = 0; k < 6 && paginaBolsa * 6 + k < visuales.Count; k++)
            {
                var x = visuales[paginaBolsa * 6 + k];
                var r = new Rect(26 + (k % 2) * 152, 142 + (k / 2) * 70, 146, 66);
                bool pulsa = Boton(r, "", Blanco, 10);
                if (miniaturas.ContainsKey(x.id)) GUI.DrawTexture(new Rect(r.x + 18, r.y + 3, 110, 60), miniaturas[x.id]);
                Plano(new Rect(r.x + 4, r.y + 41, 62, 21), Tinta, 8);
                Escribir(new Rect(r.x + 4, r.y + 41, 62, 21), x.tipo == 1 ? "Foto" : x.dur.ToString("0.0") + " s", 12, Blanco, TextAnchor.MiddleCenter, true);
                if (pulsa)
                {
                    if (alTocar == 0) AgregarEscena(new Escena { rec = x.id, dur = x.tipo == 1 ? 3 : x.dur });
                    else if (alTocar == 1) EmpezarRecorte(x);
                    else AgregarPieza(x, new List<float>(), 0, false);
                }
            }
            if (Boton(new Rect(178, 354, 146, 24), "+ Lienzo liso", Turquesa, 13)) AgregarEscena(new Escena { tipo = 3, color = UnityEngine.Random.Range(0, 8), dur = 4 });
            if (paginas > 1 && Boton(new Rect(26, 354, 146, 24), "Más (" + (paginaBolsa + 1) + "/" + paginas + ")", Amarillo, 13)) paginaBolsa = (paginaBolsa + 1) % paginas;
            for (int k = 0; k < audios.Count && k < 6; k++)
            {
                var x = audios[k];
                float aw = 298f / Mathf.Min(6, audios.Count);
                if (Boton(new Rect(26 + k * aw, 382, aw - 4, 30), (audios.Count <= 3 ? "+ Audio " : "A") + (k + 1), Amarillo, 13))
                { proy.sonidos.Add(new Sonido { rec = x.id, inicio = DondeAgregar() }); Elegir(2, proy.sonidos.Count - 1); if (x.toques.Count == 0) Sonar(Voz(x)); }
            }
        }
        else if (pestana == 1)
        {
            for (int i = 0; i < E.jugadores.Count; i++)
            {
                var j = E.jugadores[i];
                var r = new Rect(26 + (i % 2) * 152, 114 + (i / 2) * 36, 146, 30);
                if (Boton(r, "     " + j.nombre, Blanco, 13, true, quienEdit == j.id)) quienEdit = j.id;
                Avatar(new Rect(r.x + 6, r.y + 5, 20, 20), j);
            }
            animEdit = Selector(new Rect(26, 260, 146, 56), "Animación", Animaciones, animEdit);
            lugarEdit = Selector(new Rect(178, 260, 146, 56), "Lugar", Lugares, lugarEdit);
            if (Boton(new Rect(26, 328, 298, 26), "+ Escena en el mapa", Turquesa, 15)) AgregarEscena(new Escena { tipo = 1, quien = quienEdit, anim = animEdit, lugar = lugarEdit });
            if (Boton(new Rect(26, 360, 298, 26), "+ Encima del video", Azul, 15)) { proy.capas.Add(new Capa { quien = quienEdit, anim = animEdit, inicio = DondeAgregar() }); Elegir(1, proy.capas.Count - 1); }
            if (Boton(new Rect(26, 392, 298, 26), "+ Escena con fondo de color", Amarillo, 15)) AgregarEscena(new Escena { tipo = 2, quien = quienEdit, anim = animEdit, color = UnityEngine.Random.Range(0, 8) });
        }
        else if (pestana == 2)
        {
            Escribir(new Rect(26, 120, 298, 24), "Escribe y agrégalo donde está el cursor", 14, Morado);
            textoNuevo = Campo(new Rect(30, 152, 292, 46), textoNuevo, 50, 18, "Tu texto");
            if (Boton(new Rect(76, 216, 200, 44), "+ Agregar texto", Turquesa, 19, textoNuevo.Trim() != ""))
            { proy.textos.Add(new Letrero { texto = textoNuevo.Trim(), inicio = DondeAgregar() }); Elegir(3, proy.textos.Count - 1); textoNuevo = ""; GUIUtility.keyboardControl = 0; }
        }
        else
        {
            for (int i = 0; i < Efectos.Length; i++)
                if (Boton(new Rect(26 + (i % 2) * 152, 116 + (i / 2) * 48, 146, 38), Efectos[i], Blanco, 15))
                { Sonar(efectos[i], .7f); proy.sonidos.Add(new Sonido { sfx = i, inicio = DondeAgregar() }); Elegir(2, proy.sonidos.Count - 1); }
        }
    }

    void Propiedades()
    {
        Panel(new Rect(896, 70, 368, 352));
        if (selPista < 0 || selI >= Cantidad(selPista))
        {
            Escribir(new Rect(910, 90, 340, 300), "Toca un bloque de la línea de tiempo para ajustarlo.\n\nArrastra para moverlo y tira de su borde derecho para alargarlo.\n\nPara quitar un pedazo de video o audio: pon la línea roja, usa Cortar aquí y borra lo que sobre.\n\nEspacio: play · Supr: borrar", 17);
            return;
        }
        float y = 76, fin = Mathf.Max(1, proy.Largo);
        if (selPista == 0)
        {
            var e = proy.escenas[selI];
            var r = e.tipo == 0 ? bolsa.Find(x => x.id == e.rec) : null;
            if (r != null && r.tipo == 0)
            {
                e.desde = Fila(ref y, "Recorte: empieza en", e.desde, 0, Mathf.Max(0, r.dur - .5f));
                int v = e.vel < .9f ? 0 : e.vel > 1.1f ? 2 : 1;
                v = Opciones(ref y, "Velocidad", new[] { "Cámara lenta", "Normal", "Rápida" }, v);
                e.vel = v == 0 ? .5f : v == 2 ? 2 : 1;
                float maximo = Mathf.Max(.2f, (r.dur - e.desde) / e.vel);
                e.dur = Mathf.Min(e.dur, maximo);
                float hasta = Fila(ref y, "Recorte: termina en", e.desde + e.dur * e.vel, e.desde, r.dur);
                e.dur = Mathf.Clamp((hasta - e.desde) / e.vel, .2f, maximo);
            }
            else if (e.tipo != 0)
            {
                e.anim = Opciones(ref y, "Animación", Animaciones, e.anim);
                if (e.tipo == 1) e.lugar = Opciones(ref y, "Lugar", Lugares, e.lugar);
            }
            else y += 4;
            e.zoom = Opciones(ref y, "Movimiento de cámara", Zooms, e.zoom);
            e.filtro = Opciones(ref y, "Filtro", Filtros, e.filtro);
        }
        else if (selPista == 1)
        {
            var c = proy.capas[selI];
            c.anim = Opciones(ref y, "Animación", Animaciones, c.anim);
            c.x = Fila(ref y, "Posición horizontal", c.x, 0, 1, "0.00");
            c.y = Fila(ref y, "Altura", c.y, -.5f, .8f, "0.00");
            c.escala = Fila(ref y, "Tamaño", c.escala, .3f, 2.2f, "0.00");
        }
        else if (selPista == 2) PropiedadesSonido(proy.sonidos[selI], fin);
        else if (selPista == 4) PropiedadesPieza(proy.piezas[selI]);
        else
        {
            var t = proy.textos[selI];
            t.texto = Campo(new Rect(910, y + 4, 340, 40), t.texto, 50, 17); y += 54; refrescar = true;
            t.y = Fila(ref y, "Altura en pantalla", t.y, .08f, .92f, "0.00");
            t.tam = Fila(ref y, "Tamaño", t.tam, .5f, 2.2f, "0.00");
            t.color = Opciones(ref y, "Color", new[] { "Blanco", "Amarillo", "Rosado", "Turquesa" }, t.color);
        }
        if (selPista == 0)
        {
            if (Boton(new Rect(908, 386, 56, 28), "< Mover", Blanco, 11, selI > 0)) Intercambiar(selI - 1);
            if (Boton(new Rect(968, 386, 56, 28), "Mover >", Blanco, 11, selI < proy.escenas.Count - 1)) Intercambiar(selI + 1);
        }
        if ((selPista == 0 || selPista == 2) && Boton(new Rect(1030, 386, 80, 28), "Cortar aquí", Turquesa, 12)) Cortar();
        if (Boton(new Rect(1116, 386, 68, 28), "Duplicar", Amarillo, 12)) Duplicar();
        if (selPista >= 0 && Boton(new Rect(1190, 386, 62, 28), "Borrar", Rojo, 12)) Borrar();
    }

    void Intercambiar(int j)
    {
        var t = proy.escenas[selI]; proy.escenas[selI] = proy.escenas[j]; proy.escenas[j] = t; selI = j; refrescar = true;
    }

    void LineaDeTiempo()
    {
        Panel(new Rect(16, 436, 1248, 268));
        const float x0 = 130, ancho = 1122;
        pps = ancho / Mathf.Max(15, Mathf.Ceil(proy.Largo / 5) * 5 + 5);
        var ev = Event.current;
        int paso = pps > 40 ? 1 : pps > 15 ? 5 : 10;
        for (int s = 0; s * pps < ancho; s += paso)
        {
            Tinte(new Rect(x0 + s * pps, 460, 1, 236), new Color(.16f, .08f, .2f, .18f));
            Escribir(new Rect(x0 + s * pps - 20, 442, 40, 18), s + "s", 12, Morado);
        }
        int filaNueva = -1, nuevoI = -1, modo = 0;
        for (int fila = 0; fila < 5; fila++)
        {
            int pista = OrdenPistas[fila];
            float y = 462 + fila * 47;
            Plano(new Rect(24, y, 98, 42), ColorPista[pista], 10, 3);
            Escribir(new Rect(24, y, 98, 42), Pistas[pista], 14, pista == 0 ? Blanco : Tinta, TextAnchor.MiddleCenter, true);
            Plano(new Rect(x0, y, ancho, 42), new Color(1, 1, 1, .55f), 8);
            for (int i = 0; i < Cantidad(pista); i++)
            {
                var (ini, dur) = Tramo(pista, i);
                var r = new Rect(x0 + ini * pps, y + 2, Mathf.Max(14, Mathf.Min(dur * pps, ancho - ini * pps)), 38);
                bool sel = selPista == pista && selI == i;
                if (sel) Plano(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Rojo, 12);
                Plano(r, ColorPista[pista], 9, 3);
                var x = pista == 0 && proy.escenas[i].tipo == 0 ? proy.escenas[i].rec : "";
                if (x != "" && miniaturas.ContainsKey(x) && r.width > 50) GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, Mathf.Min(54, r.width - 16), 28), miniaturas[x], ScaleMode.ScaleAndCrop);
                Escribir(new Rect(r.x + (x != "" && r.width > 120 ? 72 : 7), r.y, Mathf.Max(0, r.width - (x != "" && r.width > 120 ? 84 : 16)), r.height), Nombre(pista, i), 13, pista == 0 ? Blanco : Tinta, TextAnchor.MiddleLeft, true, false);
                if (pista != 2) Tinte(new Rect(r.xMax - 8, r.y + 9, 3, 20), Tinta);
                if (ev.type == EventType.MouseDown && ev.button == 0 && r.Contains(ev.mousePosition)) { filaNueva = pista; nuevoI = i; modo = pista != 2 && ev.mousePosition.x > r.xMax - 14 ? 2 : 1; }
            }
        }
        if (filaNueva >= 0)
        {
            PararTodo(); Elegir(filaNueva, nuevoI); arrastre = modo; agarreX = ev.mousePosition.x;
            var (ini, dur) = Tramo(filaNueva, nuevoI); origInicio = ini; origDur = dur;
            cursorT = Mathf.Clamp(Mathf.Clamp((ev.mousePosition.x - x0) / pps, ini + .02f, ini + dur - .02f), 0, Mathf.Max(0, proy.Largo - .02f));
            GUIUtility.keyboardControl = 0; ev.Use();
        }
        else if (ev.type == EventType.MouseDown && new Rect(x0, 440, ancho, 260).Contains(ev.mousePosition)) { PararTodo(); arrastre = 3; cursorT = Mathf.Clamp((ev.mousePosition.x - x0) / pps, 0, proy.Largo); refrescar = true; ev.Use(); }
        if (ev.rawType == EventType.MouseUp) arrastre = 0;
        if (arrastre == 3 && ev.type == EventType.MouseDrag) { cursorT = Mathf.Clamp((ev.mousePosition.x - x0) / pps, 0, proy.Largo); refrescar = true; }
        else if (arrastre > 0 && ev.type == EventType.MouseDrag && selPista >= 0 && selI < Cantidad(selPista))
        {
            float d = (ev.mousePosition.x - agarreX) / pps;
            if (arrastre == 2)
            {
                float n = Mathf.Max(.5f, origDur + d);
                if (selPista == 0)
                {
                    var e = proy.escenas[selI];
                    var r = e.tipo == 0 ? bolsa.Find(q => q.id == e.rec) : null;
                    if (r != null && r.tipo == 0) n = Mathf.Min(n, Mathf.Max(.5f, (r.dur - e.desde) / e.vel));
                    e.dur = Mathf.Min(n, Maximo - (proy.Largo - e.dur));
                }
                else if (selPista == 1) proy.capas[selI].dur = n; else if (selPista == 4) proy.piezas[selI].dur = n; else proy.textos[selI].dur = n;
            }
            else
            {
                float n = Mathf.Clamp(origInicio + d, 0, Maximo);
                if (selPista == 1) proy.capas[selI].inicio = n; else if (selPista == 2) proy.sonidos[selI].inicio = n; else if (selPista == 3) proy.textos[selI].inicio = n; else if (selPista == 4) proy.piezas[selI].inicio = n;
                else
                {
                    // las escenas se reordenan al arrastrar
                    float centro = (ev.mousePosition.x - x0) / pps;
                    if (selI > 0 && centro < Tramo(0, selI - 1).Item1 + proy.escenas[selI - 1].dur / 2) Intercambiar(selI - 1);
                    else if (selI < proy.escenas.Count - 1 && centro > Tramo(0, selI + 1).Item1 + proy.escenas[selI + 1].dur / 2) Intercambiar(selI + 1);
                }
            }
            refrescar = true; ev.Use();
        }
        float cx = x0 + Mathf.Min(cursorT * pps, ancho);
        Tinte(new Rect(cx - 1, 456, 3, 240), Rojo);
        Icono(new Rect(cx - 8, 450, 17, 17), tDisco, Rojo);
    }
}
