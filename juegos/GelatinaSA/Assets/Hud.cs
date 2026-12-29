using System;
using System.Collections.Generic;
using UnityEngine;

// Lo que se ve mientras juegas, y la tienda
public partial class Juego
{
    double dineroVisto = -1;
    float latido, rondaDesde = -10;

    void Pildora(float cx, float y, string s, int talla, Color c)
    {
        float ancho = Mathf.Min(W - 20, Letra(talla, TextAnchor.MiddleCenter, false, false).CalcSize(new GUIContent(s)).x + 36);
        var r = new Rect(cx - ancho / 2, y, ancho, talla + 18);
        Redondo(r, Alfa(Tinta, 0.82f), r.height / 2);
        Texto(r, s, talla, c);
    }

    // Cartel de accion con la tecla a la izquierda
    void Aviso(float y, string s, Color c, string tecla)
    {
        float ancho = Letra(22, TextAnchor.MiddleCenter, true, false).CalcSize(new GUIContent(s)).x + 80;
        var r = new Rect(W / 2 - ancho / 2, y, ancho, 52);
        Carta(r, Noche, 26);
        if (tecla != "") Tecla(r.x + 12, r.y + 11, tecla);
        Texto(new Rect(r.x + (tecla != "" ? 24 : 0), r.y, r.width, r.height), s, 22, c, TextAnchor.MiddleCenter, true);
    }

    void ChipDinero()
    {
        if (Event.current.type == EventType.Repaint)
        {
            if (dinero > dineroVisto && dineroVisto >= 0) latido = 1;
            dineroVisto = dinero;
            latido = Mathf.MoveTowards(latido, 0, Time.unscaledDeltaTime * 4);
        }
        var r = new Rect(16, 14, 262, 62);
        Carta(r, Noche, 31);
        float g = 27 + latido * 5;
        Circulo(new Vector2(r.x + 33, r.center.y), g + 3, Tinta);
        Circulo(new Vector2(r.x + 33, r.center.y), g, Dorado);
        Dib(Ico.Moneda, new Rect(r.x + 33 - g, r.center.y - g, g * 2, g * 2), Hex(0x9a6200));
        Titular(new Rect(r.x + 70, r.y - 1, r.width - 82, r.height), "$" + Num(dinero), 34 + (int)(latido * 4), Claro(Lima, 0.35f));
    }

    void Mundo(Vector3 p, string s, Color c)
    {
        var v = cam.WorldToScreenPoint(p);
        if (v.z <= 0.3f || v.z > 30) return;
        // No tapar el dinero, la mochila ni la cuota
        float x = v.x / Escala, y = 720 - v.y / Escala;
        if (x < 340 && y < 260 || x > W - 120 && y < 100 || y < 120) return;
        Pildora(x, y - 17, s, 16, c);
    }

    void Carteles()
    {
        foreach (var t in trits) if (Activa(t)) Mundo(t.pos + Vector3.up * 2.8f, "TRITURADORA" + (t.enCola > 0 ? " · " + t.enCola : ""), Crema);
        foreach (var h in huecos) if (Activo(h)) Mundo(h.pos + Vector3.up * 2.85f, "VENTA $", Claro(Lima, 0.3f));
        Mundo(PosVestuario + new Vector3(1.6f, 2.7f, 0), "VESTUARIOS", Rosa);
        Mundo(PosChancho + Vector3.up * 3.1f, "DON CHANCHO quiere $" + Num(Cuota), Dorado);
        foreach (var j in otros.Values) Mundo(j.avatar.position + Vector3.up * 2.15f, j.nombre, Cielo);
        foreach (var b in bichos)
        {
            if (b.hp >= b.max) continue;
            var v = cam.WorldToScreenPoint(b.t.position + Vector3.up * 1.6f);
            if (v.z <= 0.3f || v.z > 14) continue;
            v /= Escala;
            Barra(new Rect(v.x - 40, 720 - v.y, 80, 14), (float)(b.hp / b.max), Rojo);
        }
        foreach (var t in carteles) Mundo(t.p, t.s, t.c);
    }

    void Marcador()
    {
        ChipDinero();
        if (fase != Jugando_) return;
        float ancho = Mathf.Min(440, W - 610);
        var cuota = new Rect(W / 2 - ancho / 2 - 50, 50, ancho, 40);
        var rotulo = new Rect(cuota.center.x - 110, 8, 220, 40);
        Carta(rotulo, Morado, 16);
        Titular(rotulo, "RONDA " + ronda + (ronda <= RondaFinal ? " / " + RondaFinal : ""), 22, Crema);
        bool logrado = vendido >= Cuota;
        Barra(cuota, (float)(vendido / Cuota), logrado ? Lima : Dorado, true);
        Texto(cuota, (logrado ? "¡CUOTA LOGRADA!  $" : "Vendido $") + Num(vendido) + " / $" + Num(Cuota), 20, Crema, TextAnchor.MiddleCenter, true, 2);
        int seg = Mathf.Max(0, Mathf.CeilToInt(resta));
        bool apuro = seg <= 20 && !logrado;
        float pulso = apuro ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5)) * 4 : 0;
        var reloj = new Rect(cuota.xMax + 10 - pulso, 44 - pulso, 112 + pulso * 2, 52 + pulso * 2);
        Carta(reloj, apuro ? Rojo : Noche, 26);
        Dib(Ico.Reloj, new Rect(reloj.x + 10, reloj.center.y - 14, 28, 28), Crema);
        Titular(new Rect(reloj.x + 36, reloj.y - 1, reloj.width - 40, reloj.height), seg / 60 + ":" + (seg % 60).ToString("00"), 26, Crema);
        if (red != null)
        {
            Pildora(cuota.center.x, 96, "Sala " + CodigoVisible + "  ·  " + Jugadores + " jugador" + (Jugadores > 1 ? "es" : "") + "  ·  " + (tactil ? "toca" : "C") + " para " + (verCodigo ? "ocultar" : "ver"), 15, Cielo);
            if (tactil && Pulsado(new Rect(cuota.center.x - 180, 80, 360, 34))) verCodigo = !verCodigo;
        }
        if (panel == Panel.Ninguno)
        {
            if (Boton(new Rect(W - 78, 14, 62, 62), "", Morado, (int)Ico.Pausa)) panel = Panel.Menu;
            if (!tactil) Tecla(W - 68, 82, "Esc");
        }

        // Mochila: que llevas y cuanto
        int total = Llevo(false) + Llevo(true);
        int tipos = 0; for (int i = 0; i < NumTipos * 2; i++) if (yo.cuenta[i] > 0) tipos++;
        bool llena = total >= Capacidad;
        var m = new Rect(16, 88, 262, 66 + 42 * ((tipos + 5) / 6));
        Carta(m, Noche, 20);
        Dib(Ico.Mochila, new Rect(m.x + 14, m.y + 10, 30, 30), llena ? Naranja : Crema);
        Texto(new Rect(m.x + 52, m.y + 10, 196, 30), (llena ? "¡LLENA!  " : "") + total + " / " + Capacidad, 22, llena ? Naranja : Crema, TextAnchor.MiddleLeft, true);
        Barra(new Rect(m.x + 14, m.y + 44, m.width - 28, 14), total / (float)Capacidad, llena ? Naranja : Cielo);
        int n = 0;
        for (int i = 0; i < NumTipos * 2; i++)
        {
            if (yo.cuenta[i] == 0) continue;
            var r = new Rect(m.x + 12 + (n % 6) * 40, m.y + 64 + (n / 6) * 42, 38, 40);
            Redondo(r, Uva, 10);
            GUI.DrawTexture(new Rect(r.x + 1, r.y - 1, 36, 36), iconos[i]);
            Texto(new Rect(r.x - 4, r.y + 22, 42, 20), yo.cuenta[i].ToString(), 15, Crema, TextAnchor.MiddleRight, true, 2);
            n++;
        }
        if (deuda > 0) Pildora(147, m.yMax + 10, "Debes $" + Num(deuda) + " a Juanito", 15, Naranja);
    }

    static int IconoArma(int h) => h < 3 ? 100 + h : 109 + h;

    void Juego2D()
    {
        // Barra de herramientas
        int fila = 0;
        for (int i = 0; i < IdArma.Length; i++)
        {
            if (!DisponibleH(i)) continue;
            bool sel = yo.herramienta == i;
            var r = Ranura(fila++);
            if (Pulsado(r)) CambiarHerramienta(i);
            if (sel) r.y -= 8;
            Sombrita(new Rect(r.x - 8, r.y, r.width + 16, r.height + 16), 0.5f);
            Redondo(r, sel ? Lima : Tinta, 20);
            Redondo(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), sel ? Uva : Noche, 16);
            if (sel) Imagen(new Rect(r.x, r.y, r.width, r.height), tSuave, Alfa(Lima, 0.3f));
            GUI.DrawTexture(new Rect(r.x + 9, r.y + 3, 68, 68), iconos[IconoArma(i)]);
            Texto(new Rect(r.x, r.y + 64, r.width, 20), NombreArma[i], 14, sel ? Crema : Apagado, TextAnchor.MiddleCenter, true);
            if (!tactil) Tecla(r.x - 4, r.y - 8, fila.ToString());
        }

        if (tactil) ControlesTactiles(true);
        BarraVida();
        // Mira y accion de la E
        Circulo(new Vector2(W / 2, 360), 6, Alfa(Tinta, 0.8f));
        Circulo(new Vector2(W / 2, 360), 3.5f, objTipo > 0 ? Dorado : Crema);
        if (objTexto != "") Aviso(392, objTexto, objTipo > 0 ? Crema : Naranja, !tactil && objTipo > 0 ? "E" : "");
        Tutorial();
        if (red != null && otros.Count > 0) Equipo();
        if (!tactil && Tiene("cebo") && !enCasino && !enPatio) Pildora(W - 150, 676, Time.time >= imanListo ? "Q · Imán listo" : "Imán en " + Mathf.CeilToInt(imanListo - Time.time) + " s", 18, Time.time >= imanListo ? Rosa : Apagado);
        if (Time.time < avisoHasta) Titular(new Rect(0, 150, W, 50), aviso, 28, Dorado);

        float t = Time.unscaledTime - rondaDesde;
        if (t < 2.4f)
        {
            float entra = Mathf.Clamp01(t / 0.3f), sale = Mathf.Clamp01((2.4f - t) / 0.4f);
            var antes = GUI.color;
            GUI.color = new Color(1, 1, 1, sale);
            Cintillo(W / 2 - (1 - entra) * (1 - entra) * W, 190, 460, "¡RONDA " + ronda + "!", Naranja, 54);
            Titular(new Rect(0, 290, W, 44), "Vende $" + Num(Cuota) + " antes de que se acabe el tiempo", 26, Crema);
            GUI.color = antes;
        }
    }

    void BarraVida()
    {
        float falta = Mathf.Clamp01(1 - (Time.time - golpeado) / 0.5f);
        if (falta > 0) Fondo(new Rect(0, 0, W, 720), Alfa(Rojo, 0.35f * falta));
        float v = Mathf.Clamp01(yo.vida / VidaMax);
        var f = new Rect(W / 2 - 150, 590, 300, 18);
        if (EnHorda || v < 0.999f)
        {
            Barra(f, v, v > 0.5f ? Lima : v > 0.25f ? Dorado : Rojo);
            Texto(new Rect(f.x, f.y - 1, f.width, 20), "Vida " + Mathf.CeilToInt(yo.vida) + " / " + Mathf.RoundToInt(VidaMax), 13, Crema, TextAnchor.MiddleCenter, true, 2);
        }
        if (EnHorda) Titular(new Rect(0, 118, W, 30), "¡HORDA! Las gelatinas atacan", 24, Rojo);
        else if (DiaDeHorda && hordaDesde >= 0) Titular(new Rect(0, 236, W, 60), "¡HORDA EN " + Mathf.CeilToInt(resta - hordaDesde) + "!", 48, Rojo);
        else if (DiaDeHorda) Titular(new Rect(0, 118, W, 30), "La horda llega cuando vuelvan de la puerta", 18, Naranja);
        int puerta = PuertaActiva;
        if (puerta >= 0 && !enPatio) Pildora(W / 2, DiaDeHorda ? 156 : 126, "Puerta " + (LadoPuerta(puerta) > 0 ? "derecha" : "izquierda") + ": " + Encargo[puerta] + " (hasta el día " + PlazoPatio(puerta) + ")", 15, Dorado);
        if (enPatio && estrellas.Count > 0) Pildora(W / 2, 126, "Estrellas: " + ayudaEstrellas + " / 8", 18, Dorado);
        int vendas = porId["vendas"].nivel;
        if (tactil)
        {
            if (vendas > 0)
            {
                var c = new Vector2(W + BotonVenda.x, BotonVenda.y);
                Circulo(c, 48, Alfa(Tinta, 0.6f));
                Circulo(c, 42, Alfa(Rojo, 0.9f));
                Titular(new Rect(c.x - 48, c.y - 18, 96, 36), "+ " + vendas, 22, Crema);
            }
            if (PuedeTerminar)
            {
                var c = new Vector2(W + BotonTerminar.x, BotonTerminar.y);
                Circulo(c, 54, Alfa(Tinta, 0.6f));
                Circulo(c, 48, Alfa(Lima, 0.95f));
                Titular(new Rect(c.x - 54, c.y - 18, 108, 36), "FIN DÍA", 17, Crema);
            }
        }
        else
        {
            if (vendas > 0) Pildora(130, 676, "V · Vendas: " + vendas, 18, Claro(Rojo, 0.4f));
            if (PuedeTerminar) Pildora(W / 2, 190, "T · Cerrar el día ya (cuota cumplida)", 17, Lima);
        }
    }

    // Cuanto lleva cada companero
    void Equipo()
    {
        float y = 128;
        foreach (var j in otros.Values)
        {
            var r = new Rect(W - 232, y, 216, 40);
            Carta(r, Noche, 20);
            Dib(Ico.Gota, new Rect(r.x + 10, r.y + 8, 24, 24), ColorBicho[Mathf.Abs(j.id) % 4]);
            Texto(new Rect(r.x + 40, r.y, 90, 40), j.nombre, 16, Crema, TextAnchor.MiddleLeft, true);
            Texto(new Rect(r.x + 100, r.y, 104, 40), "$" + Num(j.dinero), 18, Claro(Lima, 0.4f), TextAnchor.MiddleRight, true);
            y += 46;
        }
    }

    void ControlesTactiles(bool conGolpe)
    {
        if (conGolpe)
        {
            var g = new Vector2(W + BotonGolpe.x, BotonGolpe.y);
            Circulo(g, 80, Alfa(Tinta, 0.6f));
            Circulo(g, 72, dedoGolpe >= 0 ? Dorado : Alfa(Rojo, 0.92f));
            Titular(new Rect(g.x - 80, g.y - 18, 160, 36), yo.herramienta == 0 ? "GOLPEAR" : yo.herramienta == 1 ? "ASPIRAR" : yo.herramienta == 3 ? "CORTAR" : yo.herramienta == 5 ? "LANZAR" : "DISPARAR", 22, Crema);
        }
        if (Tiene("cebo") && !enCiudad && !enCasino)
        {
            var q = new Vector2(W + BotonIman.x, BotonIman.y);
            bool listoIman = Time.time >= imanListo;
            Circulo(q, 54, Alfa(Tinta, 0.6f));
            Circulo(q, 48, listoIman ? Alfa(Rosa, 0.95f) : Alfa(Gris, 0.8f));
            Titular(new Rect(q.x - 54, q.y - 18, 108, 36), listoIman ? "IMÁN" : Mathf.CeilToInt(imanListo - Time.time) + " s", 20, Crema);
        }
        var e = new Vector2(W + BotonE.x, BotonE.y);
        Circulo(e, 66, Alfa(Tinta, 0.6f));
        Circulo(e, 59, objTipo > 0 ? Alfa(Lima, 0.95f) : Alfa(Gris, 0.8f));
        Titular(new Rect(e.x - 66, e.y - 18, 132, 36), objBoton, 18, Crema);
        if (dedo >= 0)
        {
            var a = new Vector2(joyOrigen.x / Escala, 720 - joyOrigen.y / Escala);
            Circulo(a, 74, new Color(1, 1, 1, 0.18f));
            Circulo(a + new Vector2(direccion.x, -direccion.y) * 70, 32, new Color(1, 1, 1, 0.65f));
        }
    }

    // La guia del principio: cada paso sale una sola vez, al costado derecho
    int tutorial = -1;
    bool llevabaAlgo;
    static readonly string[] PasoTutorial = {
        "Acércate a una gelatina y golpéala",
        "Recoge la gelatina que quedó en el suelo",
        "Llévala a la TRITURADORA",
        "Recoge el cubo de la bandeja",
        "Vende el cubo en el AGUJERO" };

    void Tutorial()
    {
        if (tutorial < 0) tutorial = prueba ? 0 : PlayerPrefs.GetInt("tutorial", 0);
        if (tutorial >= PasoTutorial.Length || enCasino || enPatio || enCiudad) return;
        int gel = Llevo(false), cubos = Llevo(true);
        bool listo_ = tutorial == 0 ? suelo.Count > 0 || gel > 0 : tutorial == 1 ? gel > 0 : tutorial == 2 ? llevabaAlgo && gel == 0 : tutorial == 3 ? cubos > 0 || Tiene("cinta") : llevabaAlgo && cubos == 0 || Tiene("cinta");
        llevabaAlgo = tutorial == 2 ? gel > 0 : tutorial == 4 && cubos > 0;
        if (listo_ && Event.current.type == EventType.Repaint)
        {
            tutorial++;
            llevabaAlgo = false;
            if (!prueba) { PlayerPrefs.SetInt("tutorial", tutorial); PlayerPrefs.Save(); }
            if (tutorial >= PasoTutorial.Length) return;
        }
        var r = tactil ? new Rect(W - 500, 84, 280, 92) : new Rect(W - 296, 320, 280, 92);
        Carta(r, Noche, 18);
        Texto(new Rect(r.x + 14, r.y + 8, r.width - 28, 20), "PASO " + (tutorial + 1) + " DE " + PasoTutorial.Length, 14, Dorado, TextAnchor.MiddleLeft, true);
        Texto(new Rect(r.x + 14, r.y + 32, r.width - 28, 52), PasoTutorial[tutorial], 17, Crema, TextAnchor.UpperLeft, false, 0, true);
    }

    // ---------- Tienda ----------
    static Ico IconoCategoria(string c) => c == "comprar" ? Ico.Carro : c == "armas" ? Ico.Jugar : c == "reloj" ? Ico.Reloj : c == "tu" ? Ico.Mochila : c == "agujero" ? Ico.Moneda : c == "granja" || c == "pulidora" ? Ico.Gota : c == "cinta" ? Ico.Flecha : Ico.Engranaje;

    void Tienda()
    {
        Velo(0.72f);
        float ancho = Mathf.Min(1220, W - 24);
        var r = new Rect(W / 2 - ancho / 2, 82, ancho, 626);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 30, 330, "TIENDA", Cielo);

        var visibles = new List<string[]>();
        foreach (var c in Categorias) if (c[2] == "" || Tiene(c[2])) visibles.Add(c);
        if (visibles.FindIndex(c => c[0] == categoria) < 0) categoria = "comprar";
        float paso_ = Mathf.Min(58, (r.height - 40) / visibles.Count), y = r.y + 22;
        foreach (var c in visibles)
        {
            bool sel = c[0] == categoria;
            if (Boton(new Rect(r.x + 16 + (sel ? 8 : 0), y, 212, paso_ - 4), c[1], sel ? Naranja : Uva, (int)IconoCategoria(c[0]))) categoria = c[0];
            y += paso_;
        }

        var plata = new Rect(r.x + 250, r.y + 18, 230, 46);
        Carta(plata, Oscurecer(Lima, 0.65f), 23);
        Titular(plata, "$" + Num(dinero), 28, Claro(Lima, 0.4f));
        if (Boton(new Rect(r.xMax - 68, r.y + 14, 52, 52), "", Rojo, (int)Ico.Equis)) panel = fase == Victoria_ ? Panel.Victoria : Panel.Descanso;

        if (categoria == "armas") { TiendaArmas(r); return; }
        var lista = mejoras.FindAll(u => u.cat == categoria && !(u.cat == "comprar" && (u.nivel >= u.max || Array.IndexOf(Armeria, u.id) >= 0)) && (u.pide == null || Tiene(u.pide)));
        if (lista.Count == 0) Titular(new Rect(r.x + 250, r.y + 200, r.width - 266, 60), "¡Ya compraste todo!", 36, Dorado);
        int cols = r.width >= 1150 ? 3 : 2, porPagina = cols * 5;
        int paginas = Mathf.Max(1, (lista.Count + porPagina - 1) / porPagina);
        if (categoria != categoriaVista) { categoriaVista = categoria; pagina = 0; }
        pagina = Mathf.Clamp(pagina, 0, paginas - 1);
        if (paginas > 1)
        {
            int d = Selector(new Rect(r.center.x + 60, r.y + 18, 220, 44), "Página " + (pagina + 1) + " / " + paginas);
            pagina = (pagina + d + paginas) % paginas;
        }
        int en = Mathf.Min(porPagina, lista.Count - pagina * porPagina), filas = (en + cols - 1) / cols;
        float x0 = r.x + 250, w = (r.width - 266) / cols, alto = Mathf.Min(150, (r.height - 90) / Mathf.Max(1, filas));
        for (int i = 0; i < en; i++) Articulo(lista[pagina * porPagina + i], new Rect(x0 + (i % cols) * w, r.y + 76 + (i / cols) * alto, w - 10, alto - 8));
    }

    // Todas las armas en un solo lugar: se elige una arriba y abajo salen sus mejoras
    static readonly string[] Armeria = { "", "asp", "rayo", "espada", "escopeta", "bomba", "cebo" };
    static readonly string[] NombreArmeria = { "Mazo", "Aspiradora", "Rayo Tesla", "Espada", "Escopeta", "Bombas", "Imán" };
    int armaVista;

    void FotoArma(int i, Rect f)
    {
        if (i < 6) GUI.DrawTexture(f, iconos[IconoArma(i)]);
        else
        {
            // Un iman de herradura
            float u = f.width / 10;
            Redondo(new Rect(f.x + 2 * u, f.y + 4 * u, 6 * u, 4.5f * u), Rojo, Mathf.RoundToInt(2 * u));
            foreach (float x in new[] { 2f, 6f })
            {
                Fondo(new Rect(f.x + x * u, f.y + 2.5f * u, 2 * u, 3.5f * u), Rojo);
                Fondo(new Rect(f.x + x * u, f.y + 1.5f * u, 2 * u, 1.5f * u), Crema);
            }
            Fondo(new Rect(f.x + 4 * u, f.y + 4 * u, 2 * u, 2.5f * u), Tinta);
        }
    }

    void TiendaArmas(Rect r)
    {
        float x0 = r.x + 250, w = r.width - 266, cw = w / Armeria.Length;
        for (int i = 0; i < Armeria.Length; i++)
        {
            var f = new Rect(x0 + i * cw, r.y + 74, cw - 8, 104);
            bool tengo = i == 0 || Tiene(Armeria[i]);
            if (Pulsado(f)) armaVista = i;
            Carta(f, armaVista == i ? Naranja : tengo ? Uva : Tinta, 16);
            FotoArma(i, new Rect(f.center.x - 37, f.y + 4, 74, 74));
            Texto(new Rect(f.x, f.y + 76, f.width, 24), NombreArmeria[i], 15, tengo ? Crema : Apagado, TextAnchor.MiddleCenter, true);
        }
        string id = Armeria[armaVista];
        bool mia = armaVista == 0 || Tiene(id);
        var cabeza = new Rect(x0, r.y + 190, w - 8, 92);
        Carta(cabeza, Tinta, 18);
        FotoArma(armaVista, new Rect(cabeza.x + 10, cabeza.y + 4, 84, 84));
        Texto(new Rect(cabeza.x + 104, cabeza.y + 14, w - 320, 30), NombreArmeria[armaVista], 26, Crema, TextAnchor.MiddleLeft, true);
        Texto(new Rect(cabeza.x + 104, cabeza.y + 48, w - 320, 30), armaVista == 0 ? "Tu herramienta de siempre" : porId[id].desc, 16, Apagado, TextAnchor.MiddleLeft);
        if (mia) Titular(new Rect(cabeza.xMax - 190, cabeza.y + 26, 180, 40), "LA TIENES", 22, Lima);
        else
        {
            var u = porId[id];
            bool cerrada = u.sala > nivelSala;
            if (Boton(new Rect(cabeza.xMax - 190, cabeza.y + 22, 176, 50), cerrada ? "Amplía " + u.sala : "$" + Num(Coste(u)), Lima, cerrada ? (int)Ico.Candado : -1, !cerrada && dinero >= Coste(u))) PedirCompra(u);
        }
        var lista = mejoras.FindAll(u => armaVista == 0 ? u.cat == "mazo" : armaVista == 1 ? u.cat == "asp" : armaVista == 2 ? u.cat == "rayo" : armaVista == 6 ? u.cat == "cebo" : u.cat == "armas" && u.pide == id);
        int cols = r.width >= 1150 ? 3 : 2;
        float an = w / cols, alto = Mathf.Min(150, 326f / Mathf.Max(1, (lista.Count + cols - 1) / cols));
        for (int i = 0; i < lista.Count; i++)
        {
            var f = new Rect(x0 + (i % cols) * an, r.y + 292 + (i / cols) * alto, an - 10, alto - 8);
            if (mia) Articulo(lista[i], f);
            else
            {
                Carta(f, Tinta, 18);
                Texto(new Rect(f.x + 14, f.y + 10, f.width - 28, 26), lista[i].nombre, 19, Apagado, TextAnchor.MiddleLeft, true);
                Texto(new Rect(f.x + 14, f.y + 40, f.width - 28, 40), lista[i].desc, 14, Apagado, TextAnchor.UpperLeft, false, 0, true);
            }
        }
    }

    int pagina;
    string categoriaVista = "";

    void Articulo(Up u, Rect f)
    {
        bool tope = u.nivel >= u.max, cerrada = u.sala > nivelSala, pronto = !tope && ronda < Desbloqueo(u), alcanza = !tope && !cerrada && !pronto && dinero >= Coste(u);
        Carta(f, alcanza ? Claro(Uva, 0.08f) : Uva, 18);
        float lado = Mathf.Min(70, f.height - 26);
        var marco = new Rect(f.x + 10, f.y + 10, lado, lado);
        Redondo(marco, Tinta, 16);
        Redondo(new Rect(marco.x + 3, marco.y + 3, lado - 6, lado - 6), Noche, 13);
        int arma = Array.IndexOf(IdArma, u.pide ?? u.id);
        int foto = arma >= 3 ? 109 + arma : u.id == "asp" || u.cat == "asp" ? 101 : u.id == "rayo" || u.cat == "rayo" ? 102 : u.id == "robot" || u.cat == "robot" ? 103 : u.id == "cazador" || u.cat == "cazador" ? 104 : u.cat == "mazo" ? 100 : u.id == "sala" ? 105 : -1;
        if (foto >= 0) GUI.DrawTexture(new Rect(marco.x + 2, marco.y + 2, lado - 4, lado - 4), iconos[foto]);
        else
        {
            var ico = u.cat != "comprar" ? IconoCategoria(u.cat) : u.id == "reloj" ? Ico.Reloj : u.id == "cinta" ? Ico.Flecha : u.id == "hueco2" ? Ico.Moneda : u.id == "pulidora" ? Ico.Gota : Ico.Engranaje;
            Dib(ico, new Rect(marco.x + lado * 0.18f, marco.y + lado * 0.18f, lado * 0.64f, lado * 0.64f), ColorBicho[Mathf.Abs(u.cat.Length + u.id.Length) % 5]);
        }
        float x = marco.xMax + 10, an = f.xMax - x - 10;
        Texto(new Rect(x, f.y + 8, an, 26), u.nombre, 20, Crema, TextAnchor.MiddleLeft, true);
        Texto(new Rect(x, f.y + 33, an, Mathf.Max(20, f.height - 82)), u.desc, 14, Apagado, TextAnchor.UpperLeft, false, 0, true);
        var boton = new Rect(f.xMax - 138, f.yMax - 48, 128, 40);
        string etiqueta = tope ? "MÁXIMO" : cerrada ? "Amplía " + u.sala : pronto ? "Ronda " + Desbloqueo(u) : "$" + Num(Coste(u));
        if (Boton(boton, etiqueta, Lima, cerrada || pronto ? (int)Ico.Candado : -1, alcanza)) PedirCompra(u);
        if (u.max > 1)
        {
            var nivel = new Rect(f.x + 12, f.yMax - 24, f.width - 162, 12);
            Barra(nivel, u.nivel / (float)u.max, Dorado);
            Texto(new Rect(nivel.x, nivel.y - 18, nivel.width, 18), "Nivel " + u.nivel + " / " + u.max, 13, Crema, TextAnchor.MiddleRight);
        }
    }
}
