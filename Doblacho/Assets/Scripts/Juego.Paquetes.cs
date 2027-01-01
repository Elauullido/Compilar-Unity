using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Importar / exportar paquetes y crear escenas con tus videos
public partial class Juego
{
    Escena borrador;
    string nombrePaquete = "Mis videos", textoLinea = "", rutaVideo = "", borrarPendiente = "";
    float marcaInicio = -1, marcaFin = -1;
    int personaje, paginaLineas;

    void PantallaPaquetes()
    {
        if (UI.Boton(R(30, 85, 390, 60), "Nueva escena con video", UI.Coral)) ElegirVideo();
        if (UI.Boton(R(445, 85, 390, 60), "Importar paquete .zip", UI.Menta)) ImportarPaquete();
        UI.Rotulo(R(860, 85, 390, 60), Escenas.Incluidas.Count + " escenas incluidas", 24, UI.Blanco, TextAnchor.MiddleCenter, 2);

        if (paquetes.Count == 0)
        {
            UI.Panel(R(240, 230, 800, 360));
            GUI.DrawTexture(R(540, 245, 200, 200), imgMascota, ScaleMode.ScaleToFit);
            UI.Texto(R(270, 450, 740, 120), "Todavía no tienes paquetes. Crea una escena con un video tuyo (mp4) o importa un .zip que te pasen.", 26, UI.Tinta);
        }
        pagina = Mathf.Clamp(pagina, 0, Math.Max(0, (paquetes.Count - 1) / 5));
        for (int k = 0; k < 5 && pagina * 5 + k < paquetes.Count; k++)
        {
            var p = paquetes[pagina * 5 + k];
            float y = 165 + k * 90;
            var carpeta = Path.Combine(carpetaPaquetes, p.nombre);
            UI.Panel(R(30, y, 1220, 74), null, 18);
            UI.Texto(R(60, y, 620, 78), p.nombre + "  -  " + p.escenas.Count + " video(s)", 26, UI.Tinta, TextAnchor.MiddleLeft, true);
            if (UI.Boton(R(700, y + 13, 170, 52), "Agregar video", null, 18)) { nombrePaquete = p.nombre; ElegirVideo(); }
            if (UI.Boton(R(885, y + 13, 170, 52), "Compartir .zip", null, 18)) CompartirPaquete(p);
            if (UI.Boton(R(1070, y + 13, 160, 52), borrarPendiente == p.nombre ? "Seguro?" : "Borrar", borrarPendiente == p.nombre ? UI.Coral : (Color?)null, 18))
            {
                if (borrarPendiente != p.nombre) { borrarPendiente = p.nombre; continue; }
                borrarPendiente = "";
                video.Stop(); video.url = "";
                Directory.Delete(carpeta, true);
                CargarPaquetes();
                return;
            }
        }
        GUI.enabled = pagina > 0;
        if (UI.Boton(R(30, 625, 90, 55), "<")) pagina--;
        GUI.enabled = (pagina + 1) * 5 < paquetes.Count;
        if (UI.Boton(R(130, 625, 90, 55), ">")) pagina++;
        GUI.enabled = true;
    }

    static void Borrar(string ruta) { if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta)) File.Delete(ruta); }

    void ImportarPaquete()
    {
        Archivos.Elegir(this, "zip", carpetaTemporal, ruta =>
        {
            if (ruta == "") return;
            try
            {
                var destino = PaqueteZip.Importar(ruta, carpetaPaquetes);
                CargarPaquetes();
                var p = paquetes.FirstOrDefault(x => x.nombre == Path.GetFileName(destino));
                Avisar(p == null ? "El paquete esta dañado" : "Importado: " + p.nombre + " (" + p.escenas.Count + " videos)");
            }
            catch (Exception ex) { Avisar("No se pudo importar: " + ex.Message); }
            if (ruta.StartsWith(carpetaTemporal)) Borrar(ruta);
        });
    }

    void CompartirPaquete(Paquete p)
    {
        try
        {
            var zip = Path.Combine(carpetaExportados, p.nombre + ".zip");
            PaqueteZip.Exportar(Path.Combine(carpetaPaquetes, p.nombre), zip);
            Archivos.Guardar(this, zip, ok => Avisar(ok ? "Paquete guardado, mandaselo a tus amigos" : "Paquete en: " + zip));
        }
        catch (Exception ex) { Avisar("No se pudo crear el zip: " + ex.Message); }
    }

    void ElegirVideo()
    {
        Archivos.Elegir(this, "video", carpetaTemporal, ruta =>
        {
            if (ruta == "") return;
            if (!PaqueteZip.EsVideo(ruta)) { Avisar("Usa un video mp4, webm, mov o m4v"); return; }
            AbrirEditor(ruta);
        });
    }

    void AbrirEditor(string ruta)
    {
        rutaVideo = ruta;
        borrador = new Escena
        {
            id = Guid.NewGuid().ToString("N"), titulo = "Mi escena",
            video = Path.GetFileName(ruta), carpeta = Path.GetDirectoryName(ruta)
        };
        borrador.personajes.AddRange(new[] { "Personaje 1", "Personaje 2" });
        marcaInicio = marcaFin = -1; textoLinea = ""; personaje = 0; paginaLineas = 0;
        video.Stop(); video.url = "";
        pantalla = Pantalla.Editor;
        StartCoroutine(AbrirVideo(borrador, 0, false));
    }

    void CerrarEditor()
    {
        if (borrador == null) return;
        video.Stop(); video.url = "";
        if (rutaVideo.StartsWith(carpetaTemporal)) Borrar(rutaVideo);
        borrador = null;
    }

    void PantallaEditor()
    {
        if (borrador == null) return;
        var e = borrador;
        var pantallaVideo = R(30, 80, 640, 360);
        UI.Panel(R(20, 448, 660, 150), null, 18);
        UI.Panel(R(690, 70, 575, 485), null, 18);
        UI.Panel(R(20, 608, 1245, 102), null, 18);
        UI.Panel(pantallaVideo, Color.black, 6);
        if (video.isPrepared) GUI.DrawTexture(pantallaVideo, lienzo, ScaleMode.ScaleToFit, false);
        else UI.Texto(pantallaVideo, "Cargando video...", 24, Color.white);

        float largo = video.isPrepared ? (float)video.length : 0, ahora = video.isPrepared ? Mathf.Max(0, (float)video.time) : 0;
        UI.Rotulo(R(30, 445, 640, 30), ahora.ToString("0.0") + " / " + largo.ToString("0.0") + " s", 22, UI.Blanco);
        UI.Caja(R(30, 482, 640, 26), UI.Campo, 13);
        if (largo > 0)
        {
            foreach (var l in e.lineas) UI.Caja(R(30 + 640 * l.inicio / largo, 482, 640 * l.dur / largo, 26), UI.Menta);
            UI.Caja(R(28 + 640 * Mathf.Clamp01(ahora / largo), 476, 6, 38), UI.Coral);
            var barra = R(30, 470, 640, 50);
            if (GUI.Button(barra, GUIContent.none, GUIStyle.none)) video.time = (Event.current.mousePosition.x - 30) / 640 * largo;
        }
        GUI.enabled = largo > 0;
        if (UI.Boton(R(30, 525, 150, 52), video.isPlaying ? "Pausa" : "Play")) { if (video.isPlaying) video.Pause(); else video.Play(); }
        if (UI.Boton(R(190, 525, 100, 52), "-0.5")) video.time = Mathf.Max(0, ahora - 0.5f);
        if (UI.Boton(R(300, 525, 100, 52), "+0.5")) video.time = Mathf.Min(largo, ahora + 0.5f);
        if (UI.Boton(R(410, 525, 125, 52), "Inicio", UI.Menta)) { marcaInicio = ahora; marcaFin = -1; }
        if (UI.Boton(R(545, 525, 125, 52), "Fin", UI.Coral)) marcaFin = ahora;
        GUI.enabled = true;
        UI.Texto(R(30, 582, 640, 30), "Linea marcada: " + (marcaInicio < 0 ? "-" : marcaInicio.ToString("0.0")) + " a " +
            (marcaFin < 0 ? "-" : marcaFin.ToString("0.0")), 20, UI.Tinta);

        // Quien habla y que dice
        int n = e.personajes.Count;
        for (int i = 0; i < n; i++)
        {
            float x = 700 + i * 140;
            e.personajes[i] = UI.Entrada(R(x, 80, 132, 42), e.personajes[i], 14, 18);
            if (UI.Boton(R(x, 128, 132, 40), personaje == i ? "Habla" : "Elegir", personaje == i ? UI.Menta : (Color?)null, 18)) personaje = i;
        }
        if (n < 4 && UI.Boton(R(700, 176, 200, 36), "+ Personaje", null, 16)) e.personajes.Add("Personaje " + (n + 1));
        textoLinea = UI.Entrada(R(700, 222, 550, 50), textoLinea, 90, 20);
        GUI.enabled = marcaInicio >= 0 && marcaFin - marcaInicio >= 0.5f && marcaFin - marcaInicio <= 30;
        if (UI.Boton(R(700, 280, 550, 50), "Agregar linea (0.5 a 30 s)", UI.Menta, 20))
        {
            e.lineas.Add(new Linea { quien = personaje, inicio = marcaInicio, dur = marcaFin - marcaInicio, texto = textoLinea });
            e.lineas.Sort((a, b) => a.inicio.CompareTo(b.inicio));
            marcaInicio = marcaFin = -1; textoLinea = "";
        }
        GUI.enabled = true;

        paginaLineas = Mathf.Clamp(paginaLineas, 0, Math.Max(0, (e.lineas.Count - 1) / 4));
        for (int k = 0; k < 4 && paginaLineas * 4 + k < e.lineas.Count; k++)
        {
            int i = paginaLineas * 4 + k;
            var l = e.lineas[i];
            float y = 342 + k * 46;
            UI.Caja(R(700, y, 550, 40), UI.Tarjeta, 8);
            UI.Texto(R(710, y, 480, 40), l.inicio.ToString("0.0") + "s " + e.personajes[l.quien] + ": " + l.texto, 16, UI.Tinta, TextAnchor.MiddleLeft);
            if (UI.Boton(R(1200, y + 2, 46, 36), "X", null, 16)) { e.lineas.RemoveAt(i); return; }
        }
        if (e.lineas.Count > 4 && UI.Boton(R(1100, 528, 150, 34), "Ver mas", null, 16)) paginaLineas = (paginaLineas + 1) % ((e.lineas.Count + 3) / 4);

        UI.Texto(R(30, 625, 130, 36), "Titulo", 20, UI.Suave);
        e.titulo = UI.Entrada(R(160, 620, 340, 48), e.titulo, 40, 20);
        UI.Texto(R(520, 625, 130, 36), "Paquete", 20, UI.Suave);
        nombrePaquete = UI.Entrada(R(650, 620, 300, 48), nombrePaquete, 40, 20);
        GUI.enabled = e.lineas.Count > 0;
        if (UI.Boton(R(980, 614, 270, 60), "Guardar escena", UI.Coral)) GuardarEscena();
        GUI.enabled = true;
    }

    void GuardarEscena()
    {
        try
        {
            var nombreP = PaqueteZip.Limpio(nombrePaquete);
            var carpeta = Path.Combine(carpetaPaquetes, nombreP);
            Directory.CreateDirectory(carpeta);
            var json = Path.Combine(carpeta, "pack.json");
            var p = File.Exists(json) ? JsonUtility.FromJson<Paquete>(File.ReadAllText(json)) : new Paquete();
            p.nombre = nombreP;
            borrador.video = borrador.id + Path.GetExtension(rutaVideo).ToLowerInvariant();
            File.Copy(rutaVideo, Path.Combine(carpeta, borrador.video), true);
            p.escenas.Add(borrador);
            File.WriteAllText(json, JsonUtility.ToJson(p, true));
            CerrarEditor();
            CargarPaquetes();
            pantalla = Pantalla.Paquetes;
            Avisar("Escena guardada en " + nombreP);
        }
        catch (Exception ex) { Avisar("No se pudo guardar: " + ex.Message); }
    }

    void OnApplicationQuit() { if (sala != null) SalirSala(); }
}
