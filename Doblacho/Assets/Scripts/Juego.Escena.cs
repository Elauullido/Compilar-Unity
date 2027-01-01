using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Reproducir, grabar y exportar a video
public partial class Juego
{
    enum Paso { Esperando, Guia, Cuenta, Grabando, Revisando }

    Escena sonando;
    float reloj, hasta, desde;
    bool conTomas, preparando;
    int siguienteFuente;
    readonly HashSet<int> lanzadas = new HashSet<int>();
    readonly Dictionary<int, float[]> ruidos = new Dictionary<int, float[]>();

    Paso paso;
    float cuenta;
    float[] crudo, prueba; // prueba: toma que aun no se envia
    int pruebaLinea;
    int efecto;

    bool exportando, midiendo;

    // Anota el volumen del video original mientras suena (para dibujar la onda)
    void Medir(Escena e)
    {
        var a = captura.Sacar();
        int i = (int)(((float)video.time - e.desde) * 20);
        if (a.Length == 0 || i < 0 || i > 12000) return;
        while (e.onda.Count <= i) e.onda.Add(e.onda.Count > 0 && i - e.onda.Count < 4 ? Sonido.Volumen(a, 0, a.Length) : 0);
        e.onda[i] = Sonido.Volumen(a, 0, a.Length);
    }

    bool Toma(int i, out float[] a)
    {
        if (prueba != null && i == pruebaLinea) { a = prueba; return true; }
        return tomas.TryGetValue(i, out a);
    }

    void Reproducir(Escena e, float inicio, float fin, bool voces)
    {
        DetenerEscena();
        sonando = e; desde = reloj = inicio; hasta = fin; conTomas = voces;
        lanzadas.Clear();
        if (e.EsVideo)
        {
            preparando = true;
            StartCoroutine(AbrirVideo(e, inicio, true));
        }
    }

    IEnumerator AbrirVideo(Escena e, float inicio, bool tocar)
    {
        var ruta = Path.Combine(e.carpeta, e.video);
        if (video.url != ruta) { video.Stop(); video.url = ruta; }
        if (!video.isPrepared)
        {
            video.Prepare();
            float limite = Time.unscaledTime + 10;
            while (!video.isPrepared && Time.unscaledTime < limite) yield return null;
        }
        if (sonando != e && tocar) yield break;
        video.time = inicio;
        if (tocar) video.Play();
        else { video.Play(); yield return null; video.Pause(); }
        preparando = false;
    }

    void DetenerEscena()
    {
        if (paso == Paso.Grabando) micro.Terminar(0);
        if (paso != Paso.Esperando && paso != Paso.Revisando) paso = Paso.Esperando;
        sonando = null; preparando = false; prueba = null;
        if (video != null && video.isPlaying) video.Pause();
        if (fuentes != null) foreach (var f in fuentes) f.Stop();
    }

    void Sonar(float[] a)
    {
        if (a == null || a.Length == 0) return;
        var f = fuentes[siguienteFuente++ % fuentes.Length];
        if (f.clip != null) Destroy(f.clip);
        var c = AudioClip.Create("toma", a.Length, 1, Sonido.Hz, false);
        c.SetData(a, 0);
        f.clip = c;
        f.Play();
    }

    void ActualizarEscena()
    {
        bool medir = !exportando && sonando != null && sonando.EsVideo && !preparando && paso == Paso.Guia;
        if (medir && !midiendo) captura.Empezar();
        if (medir) Medir(sonando);
        else if (midiendo) captura.Parar();
        midiendo = medir;

        if (sonando == null || preparando) { audioVideo.mute = false; return; }
        reloj += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        bool callar = paso == Paso.Grabando;
        for (int i = 0; i < sonando.lineas.Count; i++)
        {
            var l = sonando.lineas[i];
            bool dentro = reloj >= l.inicio && reloj < l.inicio + l.dur;
            if (dentro && conTomas && Toma(i, out _)) callar = true; // tapa la voz original del video
            if (reloj < l.inicio || l.inicio < desde - 0.05f || !lanzadas.Add(i)) continue;
            if (conTomas && Toma(i, out var a)) Sonar(a);
            if (l.ruido > 0 && !sonando.EsVideo && paso != Paso.Grabando)
            {
                if (!ruidos.ContainsKey(l.ruido)) ruidos[l.ruido] = Sonido.Ruido(l.ruido);
                Sonar(ruidos[l.ruido]);
            }
        }
        audioVideo.mute = callar;
        if (reloj >= hasta && paso != Paso.Grabando)
        {
            sonando = null;
            if (video.isPlaying) video.Pause();
            if (paso == Paso.Guia) paso = Paso.Esperando;
        }
    }

    // Dibuja la escena en el momento actual
    void Escenario(Rect r, Escena e, float t, bool conTexto = true)
    {
        int linea = e.lineas.FindIndex(l => t >= l.inicio && t < l.inicio + l.dur);
        if (e.EsVideo)
        {
            UI.Caja(r, Color.black);
            if (video.isPrepared) GUI.DrawTexture(r, lienzo, ScaleMode.ScaleToFit, false);
            else UI.Texto(r, "Cargando video...", 24, Color.white);
        }
        else
        {
            float boca = 0;
            if (linea >= 0 && sonando != null)
            {
                if (conTomas && Toma(linea, out var a))
                    boca = Sonido.Volumen(a, (int)((t - e.lineas[linea].inicio) * Sonido.Hz), 600) * 7;
                else if (paso == Paso.Grabando) boca = micro.Nivel * 7;
                else boca = Mathf.Abs(Mathf.Sin(t * 13));
            }
            var l = linea >= 0 ? e.lineas[linea] : null;
            Dibujo.Escena(r, e, t, l?.quien ?? -1, l?.gesto ?? 0, boca);
        }
        if (linea >= 0 && conTexto)
        {
            var l = e.lineas[linea];
            var g = new Rect(r.x + r.width * 0.07f, r.y + 14, r.width * 0.86f, r.height * 0.15f);
            UI.Forma(g, UI.Blanco, 22);
            UI.Texto(new Rect(g.x + 14, g.y, g.width - 28, g.height), l.texto == "" ? "(improvisa)" : l.texto, Mathf.RoundToInt(r.height / 19), UI.Borde, TextAnchor.MiddleCenter);
            var quien = new Rect(g.x + 20, g.yMax - 8, 190, 30);
            UI.Forma(quien, UI.Sol, 14, 3);
            UI.Texto(quien, e.personajes[l.quien], 19, UI.Borde, TextAnchor.MiddleCenter, true);
        }
    }

    void Grabar()
    {
        if (!micro.Encender()) { Avisar("No hay micrófono o falta el permiso"); return; }
        DetenerEscena();
        paso = Paso.Cuenta;
        cuenta = 3;
        var e = Actual();
        if (e != null && e.EsVideo) StartCoroutine(AbrirVideo(e, e.lineas[miLinea].inicio, false));
    }

    void ActualizarGrabacion()
    {
        if (paso != Paso.Cuenta && paso != Paso.Grabando) return;
        var e = Actual();
        if (e == null || miLinea < 0 || miLinea >= e.lineas.Count) { paso = Paso.Esperando; return; }
        var l = e.lineas[miLinea];
        if (paso == Paso.Cuenta)
        {
            cuenta -= Time.unscaledDeltaTime;
            if (cuenta > 0) return;
            Reproducir(e, l.inicio, l.inicio + l.dur, false);
            paso = Paso.Grabando;
            micro.Empezar();
        }
        else if (sonando != null && reloj >= l.inicio + l.dur)
        {
            crudo = micro.Terminar(l.dur);
            paso = Paso.Revisando;
            sonando = null;
            if (video.isPlaying) video.Pause();
        }
    }

    void Escuchar()
    {
        var e = Actual();
        var l = e.lineas[miLinea];
        Reproducir(e, l.inicio, l.inicio + l.dur, true);
        prueba = Sonido.Efecto(crudo, efecto); pruebaLinea = miLinea;
    }

    void Entregar()
    {
        DetenerEscena();
        tomas[miLinea] = Sonido.Efecto(crudo, efecto);
        MandarLinea(miLinea);
        crudo = null; miLinea = -1; paso = Paso.Esperando;
    }

    // Graba el estreno en un AVI (imagen + todo lo que suena)
    IEnumerator Exportar(Escena e, Rect r)
    {
        exportando = true;
        foreach (var a in altavoces.Values) a.Volumen = 0;
        var ruta = Path.Combine(carpetaExportados, "doblaje-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".avi");
        const int fps = 15;
        Avi avi = null;
        Texture2D foto = null;
        Reproducir(e, e.desde, e.Duracion, true);
        while (preparando) yield return null;
        captura.Empezar();
        while (sonando == e)
        {
            yield return new WaitForEndOfFrame();
            var px = APantalla(r);
            int w = (int)px.width & ~1, h = (int)px.height & ~1;
            if (avi == null)
            {
                foto = new Texture2D(w, h, TextureFormat.RGB24, false);
                avi = new Avi(ruta, w, h, fps, AudioSettings.outputSampleRate);
            }
            if (w != foto.width || h != foto.height) break; // cambio el tamaño de la ventana
            int toca = (int)((reloj - e.desde) * fps);
            if (toca > avi.Cuadros)
            {
                foto.ReadPixels(new Rect(px.x, Screen.height - px.y - h, w, h), 0, 0);
                var jpg = foto.EncodeToJPG(80);
                while (avi.Cuadros < toca) avi.Imagen(jpg);
            }
            avi.Audio(captura.Sacar());
        }
        captura.Parar();
        bool completo = reloj >= e.Duracion;
        if (avi != null) { avi.Dispose(); Destroy(foto); }
        foreach (var a in altavoces.Values) a.Volumen = 1;
        exportando = false;
        if (completo) Archivos.Guardar(this, ruta, ok => Avisar(ok ? "Video guardado" : "Video en: " + ruta));
        else { if (File.Exists(ruta)) File.Delete(ruta); Avisar("Exportación cancelada"); }
    }
}
