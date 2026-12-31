using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// Historial de montajes y exportacion a video AVI (MJPEG + sonido)
public partial class Juego
{
    [Serializable] class Guardado
    {
        public string id = "", autor = "", fecha = "";
        public Proyecto proyecto; public List<Jugador> jugadores; public List<string> fotos = new List<string>(); public List<Recurso> recursos = new List<Recurso>();
    }

    string Carpeta => Path.Combine(Application.persistentDataPath, "historial");
    readonly List<Guardado> historial = new List<Guardado>();
    int pagina; Proyecto viendo; P antesHistorial;

    void GuardarHistorial(Proyecto p)
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            var ids = new HashSet<string>(p.escenas.Select(e => e.rec).Concat(p.sonidos.Select(s => s.rec)).Concat(p.piezas.Select(q => q.rec)));
            var g = new Guardado { id = E.partida + "-" + E.ronda + "-" + E.idx, autor = Quien(p.autor).nombre, fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), proyecto = p, jugadores = E.jugadores };
            g.fotos = E.jugadores.Select(j => j.foto == null ? "" : Convert.ToBase64String(j.foto.EncodeToPNG())).ToList();
            g.recursos = recursos.Values.Where(r => ids.Contains(r.id)).ToList();
            File.WriteAllText(Path.Combine(Carpeta, g.id + ".json"), JsonUtility.ToJson(g));
        }
        catch (Exception ex) { Debug.LogWarning(ex.Message); }
    }

    void AbrirHistorial()
    {
        historial.Clear();
        if (Directory.Exists(Carpeta))
            foreach (var f in new DirectoryInfo(Carpeta).GetFiles("*.json").OrderByDescending(f => f.LastWriteTime).Take(40))
                try { historial.Add(JsonUtility.FromJson<Guardado>(File.ReadAllText(f.FullName))); } catch (Exception) { }
        pagina = 0; viendo = null; antesHistorial = pantalla; pantalla = P.Historial;
        var a = RenderTexture.active; RenderTexture.active = visor; GL.Clear(true, true, Color.black); RenderTexture.active = a;
    }

    void Cargar(Guardado g)
    {
        PararTodo();
        foreach (var r in g.recursos) recursos[r.id] = r;
        for (int i = 0; i < g.jugadores.Count && i < g.fotos.Count; i++)
        {
            GuardarFoto(g.jugadores[i].id, g.fotos[i]);
            Texture2D t; if (fotos.TryGetValue(g.jugadores[i].id, out t)) g.jugadores[i].foto = t;
        }
        reparto = g.jugadores; viendo = g.proyecto;
    }

    void PantallaHistorial()
    {
        FondoTeatro(); Cortinas(34);
        Titulo(new Rect(60, 52, 400, 50), "Historial", 40, Amarillo, TextAnchor.MiddleLeft);
        Panel(new Rect(60, 112, 440, 530));
        if (historial.Count == 0) Escribir(new Rect(80, 200, 400, 100), "Todavía no hay videos. Juega una partida.", 20);
        for (int k = 0; k < 6 && pagina * 6 + k < historial.Count; k++)
        {
            var g = historial[pagina * 6 + k];
            var r = new Rect(76, 128 + k * 76, 408, 66);
            Plano(r, viendo == g.proyecto ? Amarillo : Blanco, 12, 3);
            Escribir(new Rect(r.x + 12, r.y + 6, 300, 30), "“" + g.proyecto.frase + "”", 17, Tinta, TextAnchor.MiddleLeft, true, false);
            Escribir(new Rect(r.x + 12, r.y + 36, 300, 22), "por " + g.autor + " · " + g.fecha, 13, Morado, TextAnchor.MiddleLeft);
            if (Boton(new Rect(r.xMax - 80, r.y + 14, 68, 36), "Ver", Turquesa, 17)) { Cargar(g); Reproducir(viendo); }
        }
        int paginas = Mathf.Max(1, (historial.Count + 5) / 6);
        if (paginas > 1 && Boton(new Rect(180, 596, 200, 34), "Página " + (pagina + 1) + "/" + paginas, Amarillo, 15)) pagina = (pagina + 1) % paginas;
        VisorCon(new Rect(530, 112, 700, 394));
        if (viendo != null) BotonExportar(new Rect(730, 540, 300, 52), viendo);
        if (Boton(new Rect(980, 640, 220, 48), "Volver", Blanco, 22)) { PararTodo(); pantalla = antesHistorial == P.Final && E != null ? P.Final : P.Menu; }
    }

    // ---------- exportar ----------
    IEnumerator exportando; float avanceExp; string ultimoVideo = "";

    void BotonExportar(Rect r, Proyecto p)
    {
        if (exportando != null) { Panel(r, Tinta, 12); Escribir(r, "Guardando video… " + (int)(avanceExp * 100) + "%", 18, Blanco, TextAnchor.MiddleCenter, true); return; }
        if (Boton(r, "Guardar video (.avi)", Amarillo, 20)) { PararTodo(); exportando = Exportar(p); }
        if (ultimoVideo != "" && Boton(new Rect(r.xMax + 10, r.y + 8, 130, r.height - 16), "Abrir carpeta", Blanco, 14)) Application.OpenURL(new Uri(Path.GetDirectoryName(ultimoVideo)).AbsoluteUri);
    }

    void ActualizarExportacion()
    {
        if (exportando == null) return;
        try { if (!exportando.MoveNext()) exportando = null; }
        catch (Exception ex) { Debug.LogException(ex); exportando = null; Aviso("No se pudo guardar el video."); }
    }

    float[] Mezclar(Proyecto p, int hz)
    {
        var sal = new float[(int)(Mathf.Max(.2f, p.Largo) * hz)];
        ArmarPistas(p);
        foreach (var q in pistas)
        {
            if (q.c == null) continue;
            var d = new float[q.c.samples * q.c.channels]; q.c.GetData(d, 0);
            float paso = q.c.frequency * q.tono / hz;
            for (int i = (int)(q.t * hz), k = 0; i < sal.Length; i++, k++)
            {
                int m = (int)(k * paso) * q.c.channels;
                if (m >= d.Length) break;
                if (i >= 0) sal[i] += d[m] * Mathf.Clamp01(q.vol);
            }
        }
        return sal;
    }

    IEnumerator Exportar(Proyecto p)
    {
        const int W = 640, H = 360, FPS = 20, HZ = 22050;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "CortaYPega");
        if (string.IsNullOrEmpty(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos))) dir = Path.Combine(Application.persistentDataPath, "videos");
        Directory.CreateDirectory(dir);
        var ruta = Path.Combine(dir, "corta-y-pega-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".avi");
        var lienzo = Lienzo(W, H);
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var audio = Mezclar(p, HZ);
        int total = Mathf.Max(1, (int)(p.Largo * FPS));
        var jpgs = new List<byte[]>();
        for (int i = 0; i < total; i++)
        {
            Renderizar(p, i / (float)FPS, lienzo);
            var a = RenderTexture.active; RenderTexture.active = lienzo;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = a;
            jpgs.Add(tex.EncodeToJPG(82));
            avanceExp = i / (float)total;
            yield return null;
        }
        EscribirAvi(ruta, jpgs, audio, W, H, FPS, HZ);
        Destroy(tex); lienzo.Release();
        ultimoVideo = ruta;
        Aviso("Video guardado en " + dir);
        Debug.Log("VIDEO " + ruta + " " + new FileInfo(ruta).Length);
    }

    static void EscribirAvi(string ruta, List<byte[]> jpgs, float[] audio, int w, int h, int fps, int hz)
    {
        using (var f = new BinaryWriter(File.Create(ruta)))
        {
            void Id(string s) => f.Write(Encoding.ASCII.GetBytes(s));
            long Abre(string id) { Id(id); f.Write(0); return f.BaseStream.Position; }
            void Cierra(long ini)
            {
                long fin = f.BaseStream.Position;
                f.BaseStream.Position = ini - 4; f.Write((int)(fin - ini)); f.BaseStream.Position = fin;
                if (((fin - ini) & 1) == 1) f.Write((byte)0);
            }
            void W32(params int[] v) { foreach (var x in v) f.Write(x); }
            void W16(params int[] v) { foreach (var x in v) f.Write((short)x); }

            int porCuadro = hz / fps, mayor = jpgs.Max(j => j.Length);
            var riff = Abre("RIFF"); Id("AVI ");
            var hdrl = Abre("LIST"); Id("hdrl");
            var avih = Abre("avih"); W32(1000000 / fps, mayor * fps, 0, 0x10, jpgs.Count, 0, 2, mayor, w, h, 0, 0, 0, 0); Cierra(avih);
            var sv = Abre("LIST"); Id("strl");
            var sh = Abre("strh"); Id("vids"); Id("MJPG"); W32(0); W16(0, 0); W32(0, 1, fps, 0, jpgs.Count, mayor, -1, 0); W16(0, 0, w, h); Cierra(sh);
            var sf = Abre("strf"); W32(40, w, h); W16(1, 24); Id("MJPG"); W32(w * h * 3, 0, 0, 0, 0); Cierra(sf);
            Cierra(sv);
            var sa = Abre("LIST"); Id("strl");
            var ah = Abre("strh"); Id("auds"); W32(0, 0); W16(0, 0); W32(0, 1, hz, 0, audio.Length, porCuadro * 2, -1, 2); W16(0, 0, 0, 0); Cierra(ah);
            var af = Abre("strf"); W16(1, 1); W32(hz, hz * 2); W16(2, 16); Cierra(af);
            Cierra(sa);
            Cierra(hdrl);
            var movi = Abre("LIST"); Id("movi");
            var indice = new List<(string, int, int)>();
            int m = 0;
            for (int i = 0; i < jpgs.Count; i++)
            {
                indice.Add(("00dc", (int)(f.BaseStream.Position - movi + 4), jpgs[i].Length));
                var c = Abre("00dc"); f.Write(jpgs[i]); Cierra(c);
                int n = i == jpgs.Count - 1 ? audio.Length - m : Mathf.Min(porCuadro, audio.Length - m);
                if (n <= 0) continue;
                indice.Add(("01wb", (int)(f.BaseStream.Position - movi + 4), n * 2));
                var a = Abre("01wb");
                for (int k = 0; k < n; k++) f.Write((short)(Mathf.Clamp(audio[m++], -1, 1) * 32767));
                Cierra(a);
            }
            Cierra(movi);
            var idx = Abre("idx1");
            foreach (var (id, pos, largo) in indice) { Id(id); W32(0x10, pos, largo); }
            Cierra(idx);
            Cierra(riff);
        }
    }
}
