using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Prepara los videos en segundo plano: lee el audio sin reproducirlo y separa las voces
public partial class Juego
{
    class Tarea { public string carpeta, id; public bool forzar; }

    readonly List<Tarea> tareas = new List<Tarea>();
    readonly HashSet<string> intentadas = new HashSet<string>();
    bool preparandoAudio;
    int hechas;

    bool EnCola(string id) => tareas.Any(t => t.id == id);

    void Encolar(Escena e, bool forzar)
    {
        if (!e.EsVideo || e.carpeta == null || EnCola(e.id) || (!forzar && !intentadas.Add(e.id))) return;
        tareas.Add(new Tarea { carpeta = e.carpeta, id = e.id, forzar = forzar });
        if (!preparandoAudio) StartCoroutine(Trabajar());
    }

    // Todo lo que no tenga lineas (o onda) se prepara solo
    void PrepararPendientes()
    {
        foreach (var e in paquetes.SelectMany(p => p.escenas).ToList())
            if (e.lineas.Count == 0 || e.onda.Count == 0) Encolar(e, false);
    }

    IEnumerator Trabajar()
    {
        preparandoAudio = true;
        hechas = 0;
        string ultimo = null;
        float[] audio = null;
        while (tareas.Count > 0)
        {
            var t = tareas[0];
            var e = paquetes.SelectMany(p => p.escenas).FirstOrDefault(x => x.id == t.id);
            var ruta = e == null ? null : Path.Combine(e.carpeta, e.video);
            if (ruta != null && File.Exists(ruta))
            {
                if (ruta != ultimo) // las partes de un mismo video se leen una sola vez
                {
                    audio = null;
                    yield return Extraer(ruta, a => audio = a);
                    ultimo = ruta;
                }
                if (audio != null && audio.Length > 0)
                {
                    var datos = audio;
                    var analisis = Task.Run(() => { var o = Voces.Onda(datos); return (o, Voces.Analizar(datos, o)); });
                    while (!analisis.IsCompleted) yield return null;
                    if (analisis.IsFaulted) Debug.LogWarning(analisis.Exception);
                    else Aplicar(t, analisis.Result.Item1, analisis.Result.Item2);
                }
                else Avisar("No pude leer el audio de " + e.titulo);
            }
            tareas.Remove(t);
            hechas++;
        }
        preparandoAudio = false;
    }

    IEnumerator Extraer(string video, Action<float[]> listo)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var crudoRuta = Path.Combine(Application.temporaryCachePath, "audio.raw");
        var java = new AndroidJavaClass("com.elauullido.doblacho.Audio");
        java.CallStatic("decodificar", video, crudoRuta);
        string estadoJava = null;
        while (estadoJava == null) { yield return new WaitForSecondsRealtime(0.1f); estadoJava = java.GetStatic<string>("estado"); }
        if (estadoJava != "ok") { Debug.LogWarning(estadoJava); yield break; }
        listo(Pcm(crudoRuta));
        File.Delete(crudoRuta);
#else
        var temporal = Path.Combine(Application.temporaryCachePath, "audio.raw");
        var tarea = Task.Run(() =>
        {
#if UNITY_STANDALONE_WIN
            return AudioWindows.Leer(video);
#else
            // solo para las pruebas en Linux
            var p = System.Diagnostics.Process.Start("ffmpeg", "-loglevel error -y -i \"" + video + "\" -vn -ac 1 -ar 16000 -f s16le \"" + temporal + "\"");
            p.WaitForExit();
            return Pcm(temporal);
#endif
        });
        while (!tarea.IsCompleted) yield return null;
        if (tarea.IsFaulted) Debug.LogWarning(tarea.Exception);
        else listo(tarea.Result);
#endif
    }

    static float[] Pcm(string ruta)
    {
        var b = File.ReadAllBytes(ruta);
        var a = new float[b.Length / 2];
        for (int i = 0; i < a.Length; i++) a[i] = (short)(b[i * 2] | b[i * 2 + 1] << 8) / 32768f;
        return a;
    }

    static List<float> Recorte(List<float> onda, float desde, float hasta) =>
        onda.Skip((int)(desde * 20)).Take(Math.Max(0, (int)((hasta - desde) * 20) + 20)).ToList();

    // Pone los nombres "Voz n" segun las voces que usan las lineas
    static void NombrarVoces(Escena e)
    {
        var usadas = e.lineas.Select(l => l.quien).Distinct().OrderBy(x => x).ToList();
        var nombres = usadas.Select((v, i) =>
        {
            var anterior = v < e.personajes.Count ? e.personajes[v] : "";
            return anterior == "" || anterior.StartsWith("Voz ") || anterior.StartsWith("Personaje ") ? "Voz " + (i + 1) : anterior;
        }).ToList();
        foreach (var l in e.lineas) l.quien = usadas.IndexOf(l.quien);
        e.personajes = nombres.Count > 0 ? nombres : new List<string> { "Voz 1" };
    }

    void Aplicar(Tarea t, List<float> ondaTotal, List<Voces.Tramo> tramos)
    {
        var lineas = tramos.Take(200).Select(x => new Linea
        {
            quien = x.voz, inicio = x.inicio, dur = x.fin - x.inicio, huella = x.huella.ToList()
        }).ToList();

        // si se pidio desde el editor, el resultado va al editor (sin tocar lo guardado)
        if (t.forzar)
        {
            if (borrador == null || borrador.id != t.id) return;
            // si el video esta partido en varias escenas, solo las lineas de esta parte
            if (paquetes.SelectMany(x => x.escenas).Count(x => x.carpeta == borrador.carpeta && x.video == borrador.video) > 1)
            {
                float a = borrador.desde, b = borrador.Duracion;
                lineas = lineas.Where(l => l.inicio >= a - 0.1f && l.inicio < b).ToList();
                ondaTotal = Recorte(ondaTotal, a, b);
            }
            else borrador.desde = 0;
            borrador.onda = ondaTotal; borrador.lineas = lineas;
            NombrarVoces(borrador);
            personaje = 0; voces = 0;
            Avisar(Resumen(borrador));
            return;
        }

        var json = Path.Combine(t.carpeta, "pack.json");
        if (!File.Exists(json)) return;
        var p = JsonUtility.FromJson<Paquete>(File.ReadAllText(json));
        int i = p.escenas.FindIndex(x => x.id == t.id);
        if (i < 0) return;
        var e = p.escenas[i];
        var nuevas = new List<Escena> { e };
        if (e.lineas.Count > 0) // ya tenia subtitulos: solo falta la onda
            e.onda = Recorte(ondaTotal, e.desde, e.Duracion);
        else if (lineas.Count == 0) { Avisar("No encontré voces en " + e.titulo); return; }
        else
        {
            // los videos largos se parten en escenas de hasta 8 lineas
            nuevas.Clear();
            int porParte = lineas.Count <= 12 ? lineas.Count : 8;
            for (int n = 0; n * porParte < lineas.Count; n++)
            {
                var parte = new Escena
                {
                    id = n == 0 ? e.id : e.id + "/" + n, video = e.video,
                    titulo = lineas.Count > porParte ? e.titulo + " " + (n + 1) : e.titulo,
                    lineas = lineas.Skip(n * porParte).Take(porParte).ToList()
                };
                parte.desde = lineas.Count > porParte ? Mathf.Max(0, parte.lineas[0].inicio - 1.5f) : 0;
                parte.onda = Recorte(ondaTotal, parte.desde, parte.Duracion);
                NombrarVoces(parte);
                nuevas.Add(parte);
            }
        }
        p.escenas.RemoveAt(i);
        p.escenas.InsertRange(i, nuevas);
        File.WriteAllText(json, JsonUtility.ToJson(p));
        foreach (var n in nuevas) intentadas.Add(n.id);
        CargarPaquetes();
        if (nuevas[0] != e || nuevas.Count > 1) Avisar(e.titulo + ": " + Resumen(nuevas[0]));
    }

    static string Resumen(Escena e)
    {
        var partes_ = e.personajes.Select((n, i) => n + ": " + e.lineas.Count(l => l.quien == i)).ToArray();
        return (e.personajes.Count == 1 ? "1 voz" : e.personajes.Count + " voces") + " (" + string.Join(", ", partes_) + (e.lineas.Count == 1 ? " línea)" : " líneas)");
    }

    // Copia un video al paquete y lo deja preparandose solo
    void AgregarVideo(string ruta)
    {
        try
        {
            var nombreP = PaqueteZip.Limpio(nombrePaquete);
            var carpeta = Path.Combine(carpetaPaquetes, nombreP);
            Directory.CreateDirectory(carpeta);
            var json = Path.Combine(carpeta, "pack.json");
            var p = File.Exists(json) ? JsonUtility.FromJson<Paquete>(File.ReadAllText(json)) : new Paquete();
            p.nombre = nombreP;
            var e = new Escena { id = Guid.NewGuid().ToString("N"), titulo = Path.GetFileNameWithoutExtension(ruta) };
            e.video = e.id + Path.GetExtension(ruta).ToLowerInvariant();
            e.personajes.Add("Voz 1");
            File.Copy(ruta, Path.Combine(carpeta, e.video), true);
            p.escenas.Add(e);
            File.WriteAllText(json, JsonUtility.ToJson(p));
            if (ruta.StartsWith(carpetaTemporal)) Borrar(ruta);
            CargarPaquetes();
            PrepararPendientes();
            Avisar("Preparando voces. Puedes seguir haciendo otras cosas.");
        }
        catch (Exception ex) { Avisar("No se pudo agregar: " + ex.Message); }
    }

    void AvisoPreparando()
    {
        if (!preparandoAudio || exportando) return;
        var r = new Rect(268, 22, 265, 36);
        UI.Forma(r, UI.Violeta, 18, 3);
        for (int i = 0; i < 4; i++)
        {
            float alto = 6 + 16 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6 + i));
            UI.Caja(new Rect(r.x + 16 + i * 8, r.y + 18 - alto / 2, 5, alto), Color.white, 2);
        }
        UI.Texto(new Rect(r.x + 50, r.y, 210, 36), "Preparando voces " + (hechas + 1) + "/" + (hechas + tareas.Count), 18, Color.white, TextAnchor.MiddleLeft, true);
    }
}
