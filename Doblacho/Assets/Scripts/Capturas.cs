using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// Solo para revisar el juego en GitHub: con "-capturas carpeta" recorre las pantallas,
// las fotografia y prueba una sala en linea. Sin ese argumento no hace nada.
public partial class Juego
{
    string carpetaFotos;

    static string Argumento(string nombre)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, nombre);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    void IniciarCapturas()
    {
        carpetaFotos = Argumento("-capturas");
        if (carpetaFotos == null) return;
        Directory.CreateDirectory(carpetaFotos);
        Application.logMessageReceived += (texto, pila, tipo) =>
        {
            if (tipo == LogType.Error || tipo == LogType.Exception) Anotar("ERROR " + texto + "\n" + pila);
        };
        finCarga = 5;
        StartCoroutine(Recorrido());
    }

    void Anotar(string s) => File.AppendAllText(Path.Combine(carpetaFotos, "informe.txt"), s + "\n");

    IEnumerator Foto(string nombreFoto, float espera = 0.7f)
    {
        yield return new WaitForSecondsRealtime(espera);
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(carpetaFotos, nombreFoto + ".png"), t.EncodeToPNG());
        Destroy(t);
        Anotar("foto " + nombreFoto);
    }

    static float[] Voz(float segundos)
    {
        var a = new float[(int)(segundos * Sonido.Hz)];
        for (int i = 0; i < a.Length; i++) a[i] = (float)(Math.Sin(i * 0.09) * Math.Abs(Math.Sin(i * 0.0011))) * 0.4f;
        return a;
    }

    IEnumerator Recorrido()
    {
        nombre = "Nico";
        UI.Oscuro = true;
        yield return Foto("01-carga", 2.5f);
        yield return new WaitForSecondsRealtime(3);
        yield return Foto("02-menu");
        UI.Oscuro = false;
        yield return Foto("03-menu-claro");
        UI.Oscuro = true;
        pantalla = Pantalla.Unirse; codigo = "BX7K2M";
        yield return Foto("04-unirse");
        pantalla = Pantalla.Ajustes;
        yield return Foto("05-ayuda");

        CrearLocal();
        foreach (var n in new[] { "Cata", "Beto" }) estado.jugadores.Add(new Jugador { id = estado.jugadores.Count + 1, nombre = n });
        yield return Foto("06-sala");
        pagina = 1;
        yield return Foto("07-sala-pagina2");
        pagina = 0;
        Repartir();
        yield return Foto("07b-reparto");
        EmpezarGrabacion();
        yield return Foto("08-grabar");
        paso = Paso.Cuenta; cuenta = 2.6f;
        yield return Foto("09-cuenta", 0.1f);
        yield return new WaitForSecondsRealtime(3.5f);
        yield return Foto("10-grabando", 0.1f);
        paso = Paso.Esperando; sonando = null;
        crudo = Voz(3); paso = Paso.Revisando;
        yield return Foto("11-revisar");
        var e = Actual();
        for (int i = 0; i < e.lineas.Count; i++) tomas[i] = Voz(e.lineas[i].dur * 0.8f);
        paso = Paso.Esperando;
        yield return Foto("12-estreno", 2.5f);
        DetenerEscena();

        // exportar el video completo
        var antes = Directory.GetFiles(carpetaExportados, "*.avi");
        yield return Exportar(e, new Rect(144, 76, 992, 558));
        var nuevo = Directory.GetFiles(carpetaExportados, "*.avi").Except(antes).FirstOrDefault();
        Anotar(nuevo == null ? "FALLA exportar video" : "OK exportar video " + new FileInfo(nuevo).Length);
        if (nuevo != null) File.Copy(nuevo, Path.Combine(carpetaFotos, "doblaje.avi"), true);

        SalirSala();
        CargarPaquetes(); pantalla = Pantalla.Paquetes;
        yield return Foto("15-paquetes-vacio");
        var prueba = Argumento("-video");
        if (prueba != null && File.Exists(prueba))
        {
            AbrirEditor(prueba);
            yield return new WaitForSecondsRealtime(3);
            borrador.lineas.Add(new Linea { quien = 0, inicio = 0.5f, dur = 2, texto = "Una línea de prueba" });
            borrador.lineas.Add(new Linea { quien = 1, inicio = 3, dur = 2, texto = "Y la respuesta" });
            marcaInicio = 5.2f; marcaFin = 5.9f;
            yield return Foto("16-editor");
            GuardarEscena();
            yield return Foto("17-paquetes");
            var mia = paquetes.SelectMany(p => p.escenas).FirstOrDefault();
            Anotar(mia == null ? "FALLA guardar escena" : "OK guardar escena");
            if (mia != null)
            {
                CrearLocal();
                estado.escena = mia.id; estado.titulo = mia.titulo;
                Repartir();
                EmpezarGrabacion();
                yield return Foto("17b-grabar-video");
                Reproducir(mia, mia.lineas[0].inicio, mia.lineas[0].inicio + mia.lineas[0].dur, false); paso = Paso.Guia;
                yield return Foto("17c-onda-original", 2.4f);
                paso = Paso.Esperando;
                for (int i = 0; i < mia.lineas.Count; i++) tomas[i] = Voz(1.5f);
                yield return Foto("18-estreno-video", 2.5f);
                Anotar(video.isPrepared ? "OK video reproducido" : "FALLA video");
                SalirSala();
            }
        }

        var zip = Argumento("-zip");
        if (zip != null && File.Exists(zip))
        {
            PaqueteZip.Importar(zip, carpetaPaquetes);
            CargarPaquetes();
            var todas = paquetes.SelectMany(p => p.escenas).ToList();
            var conSrt = todas.FirstOrDefault(x => x.titulo == "dialogo");
            Anotar(conSrt != null && conSrt.lineas.Count == 3 && conSrt.personajes.Count == 2 ? "OK zip con subtitulos" : "FALLA zip con subtitulos");
            var sinSrt = todas.FirstOrDefault(x => x.titulo == "voces");
            var suyo = paquetes.FirstOrDefault(p => p.escenas.Contains(sinSrt));
            if (sinSrt != null)
            {
                pantalla = Pantalla.Paquetes;
                yield return Foto("18b-paquete-importado");
                EditarEscena(suyo, sinSrt);
                yield return new WaitForSecondsRealtime(3);
                var editando = borrador;
                yield return Detectar(editando);
                Anotar(editando.lineas.Count == 3 ? "OK detectar voces" : "FALLA detectar voces: " + editando.lineas.Count);
                yield return Foto("18c-voces-detectadas");
                CerrarEditor();
            }
            else Anotar("FALLA zip sin subtitulos");
            foreach (var p in paquetes.ToList()) Directory.Delete(Path.Combine(carpetaPaquetes, p.nombre), true);
            CargarPaquetes();
        }

        yield return PruebaEnLinea();
        Anotar("FIN");
        Application.Quit();
    }

    IEnumerator PruebaEnLinea()
    {
        Conectar(true);
        for (float t = 0; t < 20 && (sala == null || !sala.Conectada); t += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
        if (sala == null || !sala.Conectada) { Anotar("FALLA crear sala en linea"); yield break; }
        Anotar("OK crear sala en linea");
        var otro = new Sala();
        otro.Conectar(sala.Codigo);
        var suyo = new Estado();
        int enviadas = 0, ronda = -1;
        bool empezado = false;
        for (float t = 0; t < 30; t += 0.25f)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            if (sala == null) break;
            Sala.Mensaje m;
            while (otro.Entrada.TryDequeue(out m))
                if (m.tipo == MEstado) suyo = JsonUtility.FromJson<Estado>(Encoding.UTF8.GetString(m.datos));
            var ficha = new Ficha { nombre = "Cata", ronda = suyo.ronda, quiere = 2, tieneEscena = true, tengo = suyo.duenos.Count > 0 ? suyo.duenos.Count : 0 };
            otro.Enviar(MHola, Encoding.UTF8.GetBytes(JsonUtility.ToJson(ficha)));
            if (!empezado && estado.jugadores.Count == 2 && suyo.jugadores.Count == 2)
            {
                Anotar("OK se unio otro jugador");
                yield return Foto("19-sala-en-linea");
                verCodigo = true;
                yield return Foto("20-codigo-visible");
                verCodigo = false;
                Repartir();
                yield return new WaitForSecondsRealtime(1);
                var elige = new Ficha { nombre = "Cata", ronda = estado.ronda, tieneEscena = true, quiere = 2 };
                for (int i = 0; i < 8; i++)
                {
                    otro.Enviar(MHola, Encoding.UTF8.GetBytes(JsonUtility.ToJson(elige)));
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                Anotar(estado.reparto.Count > 1 && estado.reparto[1] == otro.MiId ? "OK elegir personaje en linea" : "FALLA elegir personaje");
                miEleccion = 1; ultimoEnvio = 0;
                yield return Foto("20b-reparto-en-linea", 2);
                EmpezarGrabacion();
                empezado = true;
            }
            if (empezado && suyo.fase == Grabando && suyo.ronda != ronda)
            {
                ronda = suyo.ronda;
                for (int i = 0; i < suyo.duenos.Count; i++)
                {
                    if (suyo.duenos[i] != otro.MiId) { tomas[i] = Voz(1); MandarLinea(i); continue; }
                    var audio = Voz(1);
                    var d = new byte[10 + audio.Length];
                    BitConverter.GetBytes(ronda).CopyTo(d, 0);
                    BitConverter.GetBytes(i).CopyTo(d, 4);
                    d[9] = 1;
                    Sonido.Comprimir(audio, 0, audio.Length).CopyTo(d, 10);
                    otro.Enviar(MLinea, d);
                    enviadas++;
                }
            }
            if (empezado && estado.fase == Estreno) break;
        }
        Anotar(estado.fase == Estreno ? "OK ronda en linea completa, lineas recibidas: " + enviadas : "FALLA ronda en linea, fase " + estado.fase + " jugadores " + estado.jugadores.Count);
        otro.Cerrar();
        SalirSala();
    }
}
