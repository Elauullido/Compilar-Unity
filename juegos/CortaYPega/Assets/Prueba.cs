using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Prueba automatica: -prueba carpeta [-crear | -unirse CODIGO]
public partial class Juego
{
    string carpeta;

    static string Argumento(string n)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, n);
        return i < 0 ? null : i + 1 < a.Length ? a[i + 1] : "";
    }

    void PrepararPrueba()
    {
        carpeta = Argumento("-prueba");
        if (carpeta == null) return;
        Directory.CreateDirectory(carpeta);
        Application.logMessageReceived += (m, pila, tipo) => { if (tipo == LogType.Exception) Debug.Log("PRUEBA ERROR " + m + " " + pila.Replace("\n", " | ")); };
        if (Argumento("-crear") != null) StartCoroutine(PruebaRed(null));
        else if (Argumento("-unirse") != null) StartCoroutine(PruebaRed(Argumento("-unirse")));
        else StartCoroutine(PruebaSolo());
    }

    IEnumerator Foto(string nombre)
    {
        yield return new WaitForSecondsRealtime(.8f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, nombre + ".png"));
        yield return new WaitForSecondsRealtime(.8f);
        Debug.Log("PRUEBA foto " + nombre + " pantalla=" + pantalla);
    }

    void GrabarAlgo()
    {
        BotonFoto(); BotonFoto();
        var l = new List<short>();
        for (int i = 0; i < 45; i++) { yoVivo.pos.x += .12f; yoVivo.anim = 2; yoVivo.ry = 90; yoVivo.m.raiz.transform.position = yoVivo.pos; camMira = yoVivo.pos + Vector3.up * 1.8f; Cuadro(l); }
        Guardar(NuevoCon(0, 3, l));
        var voz = new float[Hz * 3];
        for (int i = 0; i < voz.Length; i++) voz[i] = Mathf.Sin(i * .3f + Mathf.Sin(i * .002f) * 8) * .4f;
        Guardar(new Recurso { id = NuevoId(), tipo = 2, dur = 3, datos = Comprimir(voz) });
        mezcla = new Recurso { id = NuevoId(), tipo = 2 }; mezclaInicio = Time.time; TocarEfecto(0); CortarMezcla();
    }

    void EditarAlgo()
    {
        foreach (var r in bolsa.Where(r => r.tipo < 2).Take(3)) AgregarEscena(new Escena { rec = r.id, dur = r.tipo == 1 ? 2 : r.dur });
        AgregarEscena(new Escena { tipo = 1, quien = E.jugadores.Last().id, anim = 2, lugar = 2, dur = 3 });
        AgregarEscena(new Escena { tipo = 2, quien = E.jugadores[0].id, anim = 4, color = 4, dur = 3 });
        proy.capas.Add(new Capa { quien = E.jugadores[0].id, anim = 5, inicio = 0, dur = 4, x = .2f });
        var a = bolsa.Find(r => r.tipo == 2);
        if (a != null) proy.sonidos.Add(new Sonido { rec = a.id, inicio = 1 });
        proy.sonidos.Add(new Sonido { sfx = 4, inicio = 3 });
        proy.textos.Add(new Letrero { texto = "¡La peor fiesta del año!", inicio = 0, dur = 6 });
        cursorT = 1; refrescar = true; Elegir(1, 0);
    }

    IEnumerator PruebaSolo()
    {
        miNombre = "Ana"; miFigura = 0; miColor = 0; miGorro = 3;
        yield return new WaitForSecondsRealtime(3);
        yield return Foto("01-menu");
        pantalla = P.Personaje; yield return Foto("02-personaje");
        nombresLocales.Clear(); nombresLocales.AddRange(new[] { "Ana", "Beto", "Caro" });
        CrearSala(false);
        yield return Foto("03-sala");
        E.modo = 1; E.cfg.videos = 1; E.cfg.fotos = 1; E.cfg.audios = 2; EmpezarRonda();
        yield return Foto("04-turno");
        for (int i = 0; i < 3; i++) { EmpezarTurno(); if (i == 0) { frase = "Una dona huye de su cumpleaños"; yield return Foto("05-frase"); } Entregar(Turno.id, "Frase número " + (i + 1)); }
        for (int i = 0; i < 3; i++)
        {
            EmpezarTurno();
            yield return new WaitForSecondsRealtime(1);
            if (i == 0)
            {
                yield return Foto("06-grabar");
                for (int k = 0; k < Lugares.Length; k++) { Teletransportar(Puntos[k]); yaw = k == 3 ? 180 : k == 1 ? -90 : k == 2 ? 90 : k == 4 ? 225 : k == 6 ? 45 : k == 7 ? -45 : 0; pitch = 22; dist = 16; camPos = yoVivo.pos + Quaternion.Euler(pitch, yaw, 0) * new Vector3(0, 0, -dist); yield return Foto("07-lugar-" + k + "-" + Lugares[k]); }
                Teletransportar(Puntos[0]); yaw = 0; modoCam = 1; dist = 8; yield return Foto("08-personajes-cerca"); modoCam = 0; dist = 9;
                PonerCamara(CamDron); dron += new Vector3(9, 4, 6); yaw = -30; yield return new WaitForSecondsRealtime(1); yield return Foto("09-dron"); yaw = 0; PonerCamara(0);
                PonerCamara(CamPrimera); yield return Foto("09b-primera");
                BotonFoto(); yield return Foto("09c-encuadre"); BotonFoto(); PonerCamara(0); yield return new WaitForSecondsRealtime(1); yield return Foto("09d-miniatura");
                BotonVideo(); yield return Foto("09e-grabando"); yield return new WaitForSecondsRealtime(3); yield return Foto("09f-grabando-limpio"); CortarVideo(); mios.Clear();
                E.cfg.hora = 2; Teletransportar(Puntos[2]); yield return Foto("10-noche"); E.cfg.hora = 0;
            }
            GrabarAlgo();
            if (i == 0) yield return Foto("11-grabado");
            FinGrabacion();
        }
        for (int i = 0; i < 3; i++)
        {
            EmpezarTurno();
            yield return new WaitForSecondsRealtime(.5f);
            EditarAlgo();
            if (i == 0) { yield return Foto("12-editor"); pestana = 1; yield return Foto("13-editor-jugadores"); Elegir(0, 0); cursorT = 8.5f; refrescar = true; yield return Foto("14-editor-escena"); }
            FinEdicion();
        }
        yield return new WaitForSecondsRealtime(3);
        yield return Foto("15-funcion");
        repT = 999; repTerminado = true; yield return Foto("16-votar");
        Avanzar(true);
        yield return Foto("17-revelado");
        exportando = Exportar(E.entregas.Find(x => x.autor == E.autor));
        float t0 = Time.realtimeSinceStartup;
        while (exportando != null && Time.realtimeSinceStartup - t0 < 300) yield return null;
        Debug.Log("PRUEBA video exportado=" + (ultimoVideo != "" && File.Exists(ultimoVideo)));
        if (ultimoVideo != "") File.Copy(ultimoVideo, Path.Combine(carpeta, "muestra.avi"), true);
        for (int i = 0; i < 3; i++) { Siguiente(); if (E.fase == "funcion") Avanzar(true); yield return null; }
        yield return Foto("18-final");
        AbrirHistorial(); if (historial.Count > 0) { Cargar(historial[0]); Reproducir(viendo); }
        yield return new WaitForSecondsRealtime(2);
        yield return Foto("19-historial");
        Debug.Log("PRUEBA fin solo");
        Application.Quit();
    }

    IEnumerator Hasta(Func<bool> c, float max)
    {
        float t0 = Time.realtimeSinceStartup;
        while (!c() && Time.realtimeSinceStartup - t0 < max) yield return null;
        if (!c()) Debug.Log("PRUEBA ERROR se agoto la espera en pantalla=" + pantalla + " fase=" + (E == null ? "-" : E.fase) + " aviso=" + aviso);
    }

    IEnumerator PruebaRed(string codigo)
    {
        Application.targetFrameRate = 20;
        miNombre = codigo == null ? "Ana" : "Beto"; miFoto = null;
        yield return new WaitForSecondsRealtime(2);
        if (codigo == null)
        {
            CrearSala(true);
            yield return Hasta(() => pantalla == P.Lobby, 25);
            File.WriteAllText(Path.Combine(carpeta, "codigo.txt"), E.codigo);
            yield return Hasta(() => E.jugadores.Count == 2, 60);
            E.modo = 1; E.cfg.videos = 1; E.cfg.fotos = 1; E.cfg.audios = 2; EmpezarRonda();
        }
        else Unirse(codigo);
        yield return Hasta(() => pantalla == P.Frase, 60);
        Debug.Log("PRUEBA red frase"); Entregar(Turno.id, "Frase de " + miNombre);
        yield return Hasta(() => pantalla == P.Grabar, 40);
        yield return new WaitForSecondsRealtime(3);
        GrabarAlgo(); yield return new WaitForSecondsRealtime(1); FinGrabacion();
        yield return Hasta(() => pantalla == P.Editar, 60);
        Debug.Log("PRUEBA red editar material=" + bolsa.Count + " propios=" + bolsa.Count(r => r.dueno == Turno.id));
        EditarAlgo(); yield return Foto("red-" + miNombre + "-editor"); FinEdicion();
        yield return Hasta(() => pantalla == P.Funcion, 60);
        for (int k = 0; k < 2; k++)
        {
            yield return Hasta(() => pantalla == P.Funcion, 60);
            yield return new WaitForSecondsRealtime(3);
            if (!Mia(E.autor)) Votar(Turno.id, E.jugadores[0].id, 4);
            yield return Hasta(() => pantalla == P.Revelado, 60);
            yield return Foto("red-" + miNombre + "-revelado" + k);
            if (codigo == null) { yield return new WaitForSecondsRealtime(3); Siguiente(); }
            else yield return Hasta(() => pantalla != P.Revelado, 40);
        }
        yield return Hasta(() => pantalla == P.Final, 40);
        Debug.Log("PRUEBA red fin " + miNombre + " " + string.Join(",", E.jugadores.Select(j => j.nombre + "=" + j.puntos)));
        yield return new WaitForSecondsRealtime(4);
        Application.Quit();
    }
}
