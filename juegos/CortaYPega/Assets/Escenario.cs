using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Dibuja un montaje en una textura: material grabado, animaciones, personajes encima y textos
public partial class Juego
{
    public static readonly string[] Zooms = { "Sin efecto", "Acercar", "Alejar", "Primer plano", "Temblor", "Paneo" };
    public static readonly string[] Filtros = { "Normal", "Blanco y negro", "Antiguo", "Chillón", "Invertido", "Borroso", "Alienígena" };
    static readonly Color[] ColoresTexto = { Color.white, Forma.Hex(0xffc93c), Forma.Hex(0xff5d73), Forma.Hex(0x1fc8b4) };

    Camera filmadora, estudio;
    RenderTexture crudo;
    Material matFiltro;
    Transform escenaRaiz, estudioRaiz;
    readonly Dictionary<string, Muneco> actoresEscena = new Dictionary<string, Muneco>(), actoresEstudio = new Dictionary<string, Muneco>();
    readonly List<TextMesh> letras = new List<TextMesh>();
    List<Jugador> reparto = new List<Jugador>(); // quienes aparecen en el montaje que se mira

    Jugador Quien(string id) => reparto.Find(j => j.id == id) ?? new Jugador { id = id, nombre = "?" };

    void PrepararEscenario()
    {
        filmadora = new GameObject("Filmadora").AddComponent<Camera>();
        filmadora.enabled = false; filmadora.fieldOfView = 55; filmadora.nearClipPlane = .2f; filmadora.farClipPlane = 600;
        filmadora.clearFlags = CameraClearFlags.SolidColor; filmadora.cullingMask = ~(1 << 8);
        estudio = new GameObject("Estudio").AddComponent<Camera>();
        estudio.enabled = false; estudio.fieldOfView = 35; estudio.cullingMask = 1 << 8; estudio.nearClipPlane = .2f; estudio.farClipPlane = 40;
        estudio.transform.position = new Vector3(0, 1.7f, 9); estudio.transform.rotation = Quaternion.Euler(0, 180, 0);
        crudo = new RenderTexture(960, 540, 24) { antiAliasing = 4 };
        matFiltro = new Material(Resources.Load<Shader>("Filtro"));
        escenaRaiz = new GameObject("Escena").transform;
        estudioRaiz = new GameObject("Plato").transform;
    }

    static RenderTexture Lienzo(int w, int h) { var r = new RenderTexture(w, h, 24); r.Create(); return r; }

    Muneco Actor(Dictionary<string, Muneco> d, Transform raiz, Jugador j, int capa)
    {
        var k = j.id + j.color + j.figura + j.gorro + (j.foto != null ? "f" : "");
        Muneco m;
        if (!d.TryGetValue(k, out m)) d[k] = m = CrearMuneco(j, raiz, capa);
        m.raiz.SetActive(true);
        return m;
    }

    static void Ocultar(Dictionary<string, Muneco> d) { foreach (var m in d.Values) m.raiz.SetActive(false); }

    // dibuja el material grabado (video o foto) en el segundo dado
    bool Filmar(Recurso r, float seg, RenderTexture rt)
    {
        var d = Cuadros(r);
        int n = r.actores.Count, ancho = 6 + 4 * n, total = d.Length / ancho;
        if (total == 0) return false;
        bool vivosAntes = vivosRaiz.gameObject.activeSelf;
        vivosRaiz.gameObject.SetActive(false);
        Ocultar(actoresEscena);
        float pos = r.tipo == 1 ? 0 : Mathf.Clamp(seg * 15, 0, total - 1);
        int i = (int)pos, sig = Mathf.Min(total - 1, i + 1); float k = pos - i;
        float L(int c) => Mathf.Lerp(d[i * ancho + c], d[sig * ancho + c], k) / 100f;
        float tiempo = r.tipo == 1 ? r.dur : seg;
        for (int a = 0; a < n; a++)
        {
            var m = Actor(actoresEscena, escenaRaiz, Quien(r.actores[a]), 0);
            int b = 6 + a * 4;
            m.raiz.transform.position = new Vector3(L(b), 0, L(b + 1)); m.raiz.transform.localScale = Vector3.one;
            m.raiz.transform.rotation = Quaternion.Euler(0, d[i * ancho + b + 2], 0);
            Posar(m, d[i * ancho + b + 3], tiempo);
            if (TapaLente(new Vector3(L(0), L(1), L(2)), m.raiz.transform.position)) m.raiz.SetActive(false);
        }
        filmadora.targetTexture = rt; filmadora.fieldOfView = 55;
        filmadora.transform.position = new Vector3(L(0), L(1), L(2)); filmadora.transform.LookAt(new Vector3(L(3), L(4), L(5)));
        AplicarHora(r.hora); MoverIsla(tiempo); filmadora.Render();
        Ocultar(actoresEscena);
        vivosRaiz.gameObject.SetActive(vivosAntes);
        AplicarHora(E != null ? E.cfg.hora : 0);
        return true;
    }

    void Renderizar(Proyecto p, float t, RenderTexture destino, int cebolla = -1)
    {
        bool vivosAntes = vivosRaiz.gameObject.activeSelf;
        vivosRaiz.gameObject.SetActive(false);
        Escena e = null; float acum = 0, lt = 0;
        foreach (var x in p.escenas) { if (t < acum + x.dur) { e = x; lt = t - acum; break; } acum += x.dur; }
        if (e == null && p.escenas.Count > 0) { e = p.escenas[p.escenas.Count - 1]; lt = e.dur - .01f; }
        Ocultar(actoresEscena); Ocultar(actoresEstudio);
        foreach (var l in letras) l.gameObject.SetActive(false);
        filmadora.targetTexture = crudo; filmadora.fieldOfView = 55;
        bool hay = false;
        int hora = E != null ? E.cfg.hora : 0;
        if (e != null && e.tipo == 2)
        {
            var m = Actor(actoresEstudio, estudioRaiz, Quien(e.quien), 8);
            m.raiz.transform.position = Vector3.zero; m.raiz.transform.rotation = Quaternion.identity; m.raiz.transform.localScale = Vector3.one;
            Posar(m, e.anim, lt);
            estudio.targetTexture = crudo; estudio.clearFlags = CameraClearFlags.SolidColor; estudio.backgroundColor = Colores[e.color % 8];
            estudio.Render(); m.raiz.SetActive(false); hay = true;
        }
        else if (e != null && e.tipo == 1)
        {
            var sp = Puntos[e.lugar % Puntos.Length];
            var m = Actor(actoresEscena, escenaRaiz, Quien(e.quien), 0);
            bool anda = e.anim == 1 || e.anim == 2;
            float x = anda ? Mathf.Repeat(lt * (e.anim == 2 ? 7 : 3), 14) - 7 : 0;
            m.raiz.transform.position = sp + new Vector3(x, 0, 0); m.raiz.transform.rotation = Quaternion.Euler(0, anda ? 90 : 180, 0); m.raiz.transform.localScale = Vector3.one;
            Posar(m, e.anim, lt);
            filmadora.transform.position = sp + new Vector3(0, 3.2f, -8.5f); filmadora.transform.LookAt(sp + Vector3.up * 1.6f);
            AplicarHora(hora); MoverIsla(t); filmadora.Render(); hay = true;
        }
        else if (e != null && e.tipo == 3)
        {
            var antes = RenderTexture.active; RenderTexture.active = crudo; GL.Clear(true, true, Colores[e.color % 8]); RenderTexture.active = antes; hay = true;
        }
        else if (e != null)
        {
            Recurso r;
            if (recursos.TryGetValue(e.rec, out r) && r.tipo < 2) hay = Filmar(r, e.desde + lt * e.vel, crudo);
        }
        Ocultar(actoresEscena); Ocultar(actoresEstudio);
        if (!hay) { var antes = RenderTexture.active; RenderTexture.active = crudo; GL.Clear(true, true, new Color(.08f, .04f, .1f)); RenderTexture.active = antes; }

        float zoom = 1, mover = 0; int filtro = 0;
        if (e != null)
        {
            float k = lt / Mathf.Max(.1f, e.dur);
            if (e.zoom == 1) zoom = 1 + .6f * k; else if (e.zoom == 2) zoom = 1.6f - .6f * k; else if (e.zoom == 3) zoom = 1.7f;
            else if (e.zoom == 4) { zoom = 1.08f; mover = Mathf.Sin(lt * 60) * .012f; } else if (e.zoom == 5) { zoom = 1.3f; mover = Mathf.Lerp(-.11f, .11f, k); }
            filtro = e.filtro;
        }
        matFiltro.SetFloat("_Modo", filtro); matFiltro.SetFloat("_Zoom", zoom); matFiltro.SetFloat("_Mover", mover);
        Graphics.Blit(crudo, destino, matFiltro);

        DibujarPiezas(p, t, destino, cebolla);
        filmadora.targetTexture = crudo;

        // personajes encima del video
        estudio.targetTexture = destino; estudio.clearFlags = CameraClearFlags.Depth;
        bool algo = false;
        foreach (var c in p.capas)
        {
            if (t < c.inicio || t >= c.inicio + c.dur) continue;
            var m = Actor(actoresEstudio, estudioRaiz, Quien(c.quien), 8);
            m.raiz.transform.position = new Vector3((.5f - c.x) * 10, c.y * 4 - .6f, 0); m.raiz.transform.localScale = Vector3.one * c.escala;
            m.raiz.transform.rotation = Quaternion.Euler(0, c.anim == 1 || c.anim == 2 ? -55 : 0, 0);
            Posar(m, c.anim, t - c.inicio);
            algo = true;
        }
        if (algo) estudio.Render();
        Ocultar(actoresEstudio);

        // textos con borde
        int usados = 0;
        foreach (var x in p.textos)
        {
            if (t < x.inicio || t >= x.inicio + x.dur || x.texto == "") continue;
            var pos = new Vector3(0, 1.7f + (.5f - x.y) * 3.15f, 4);
            float tam = .042f * x.tam;
            var principalT = Letra(usados++);
            Poner(principalT, x.texto, pos, tam, ColoresTexto[x.color % 4], 2);
            float ancho = principalT.GetComponent<MeshRenderer>().bounds.size.x;
            if (ancho > 5.3f) { tam *= 5.3f / ancho; principalT.characterSize = tam; }
            for (int k = 0; k < 8; k++)
                Poner(Letra(usados++), x.texto, pos + new Vector3(Mathf.Cos(k * .785f), Mathf.Sin(k * .785f), 0) * tam * .55f, tam, Forma.Hex(0x2a1433), 1);
        }
        if (usados > 0) { estudio.Render(); foreach (var l in letras) l.gameObject.SetActive(false); }
        vivosRaiz.gameObject.SetActive(vivosAntes);
        AplicarHora(hora);
    }

    TextMesh Letra(int i)
    {
        while (letras.Count <= i)
        {
            var o = new GameObject("letra") { layer = 8 };
            o.transform.rotation = Quaternion.Euler(0, 180, 0);
            var m = o.AddComponent<TextMesh>();
            m.font = fTitulo; m.fontSize = 72; m.anchor = TextAnchor.MiddleCenter; m.alignment = TextAlignment.Center;
            o.GetComponent<MeshRenderer>().sharedMaterial = fTitulo.material;
            letras.Add(m);
        }
        letras[i].gameObject.SetActive(true);
        return letras[i];
    }

    static void Poner(TextMesh m, string s, Vector3 p, float tam, Color c, int orden)
    {
        m.text = s; m.transform.position = p; m.characterSize = tam; m.color = c; m.GetComponent<MeshRenderer>().sortingOrder = orden;
    }

    // ---------- reproductor ----------
    Proyecto rep; float repT; bool repAndando, repTerminado; readonly HashSet<Sonido> sonados = new HashSet<Sonido>();
    RenderTexture visor;
    readonly List<(float t, AudioClip c, float vol, float tono, Sonido s)> pistas = new List<(float, AudioClip, float, float, Sonido)>();
    readonly HashSet<int> disparadas = new HashSet<int>();

    void Reproducir(Proyecto p, float desde = 0)
    {
        Callar();
        rep = p; repT = desde; repAndando = true; repTerminado = false; disparadas.Clear();
        ArmarPistas(p);
    }

    void ArmarPistas(Proyecto p)
    {
        pistas.Clear();
        foreach (var s in p.sonidos)
        {
            Recurso r;
            if (!Plana(s)) { var c = Procesado(s); if (c != null) pistas.Add((s.inicio, c, s.vol, s.tono, s)); }
            else if (s.sfx >= 0) pistas.Add((s.inicio, efectos[s.sfx % efectos.Length], s.vol, s.tono, s));
            else if (recursos.TryGetValue(s.rec, out r))
            {
                if (r.toques.Count > 0) foreach (var q in r.toques) pistas.Add((s.inicio + q.t / s.tono, efectos[q.s % efectos.Length], s.vol, s.tono, s));
                else if (r.datos != "") pistas.Add((s.inicio, Voz(r), s.vol, s.tono, s));
            }
        }
    }

    void PararTodo() { repAndando = false; rep = null; Callar(); }

    void AvanzarReproductor()
    {
        if (!repAndando || rep == null) return;
        float fin = Mathf.Max(.2f, rep.Largo);
        repT += Mathf.Min(.1f, Time.deltaTime);
        for (int i = 0; i < pistas.Count; i++)
        {
            var q = pistas[i];
            if (disparadas.Contains(i) || q.c == null || repT < q.t) continue;
            disparadas.Add(i);
            float desde = (repT - q.t) * q.tono;
            if (desde < q.c.length) Sonar(q.c, q.vol, q.tono, desde < .15f ? 0 : desde);
        }
        if (repT >= fin) { repT = fin; repAndando = false; repTerminado = true; Callar(); }
        Renderizar(rep, Mathf.Min(repT, fin - .01f), visor);
    }
}
