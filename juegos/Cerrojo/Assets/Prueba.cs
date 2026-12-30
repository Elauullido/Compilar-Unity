using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Prueba automatica: -prueba carpeta (resuelve todo solo) y -crear / -unirse CODIGO (prueba en linea)
public partial class Juego
{
    bool prueba, vista;
    string carpeta;
    Vector3 camPos, camMira;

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
        prueba = true;
        Directory.CreateDirectory(carpeta);
        Application.logMessageReceived += (s, pila, tipo) => { if (tipo == LogType.Exception) Debug.LogWarning("PRUEBA excepcion " + s + " " + pila.Replace('\n', ' ')); };
    }

    void EmpezarPrueba()
    {
        if (!prueba) return;
        if (Argumento("-crear") != null) StartCoroutine(PruebaAnfitrion());
        else if (Argumento("-unirse") != null) StartCoroutine(PruebaInvitado(Argumento("-unirse")));
        else StartCoroutine(PruebaSola());
    }

    IEnumerator Foto(string n)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, n + ".png"));
        yield return new WaitForSecondsRealtime(0.6f);
        Debug.Log("PRUEBA foto " + n);
    }

    void Vista(Vector3 desde, Vector3 hacia) { vista = true; camPos = desde; camMira = hacia; }

    IEnumerator PruebaSola()
    {
        yield return Foto("00-menu");
        pantalla = Pantalla.Opciones;
        yield return Foto("01-opciones");
        // Capturas de la animacion del comienzo
        Practicar(3);
        foreach (var toma in new[] { (0, 4.5f), (1, 3f), (2, 3f), (3, 2.5f), (4, 3.5f) })
        {
            float tope = Time.realtimeSinceStartup + 90;
            while (intro && (parte < toma.Item1 || tParte < toma.Item2) && Time.realtimeSinceStartup < tope) yield return null;
            yield return Foto("02-intro" + toma.Item1);
        }
        float limiteIntro = Time.realtimeSinceStartup + 60;
        while (intro && Time.realtimeSinceStartup < limiteIntro) yield return null;
        Debug.Log("PRUEBA intro termina=" + !intro);
        foreach (int n in new[] { 3, 2, 4 })
        {
            Practicar(n);
            SaltarIntro();
            for (int l = 0; l < Sala.Niveles; l++)
            {
                Debug.Log("PRUEBA nivel " + sala.nivel + " celdas " + n);
                tTitulo = 0;
                float cx = CentroX(1);
                if (n == 3)
                {
                    vista = false; celda = 1; giroY = 0; giroX = 8;
                    yield return Foto("n" + l + "-a-fondo");
                    giroY = 180; giroX = 18;
                    yield return Foto("n" + l + "-b-atras");
                    giroY = -75; giroX = 14;
                    yield return Foto("n" + l + "-c-reja");
                }
                // Resuelve con las mismas acciones que un jugador
                var pasos = sala.Solucion();
                for (int i = 0; i < pasos.Count; i++)
                {
                    pasos[i]();
                    Sincronizar();
                    if (n == 3 && i == pasos.Count / 2) { Vista(new Vector3(cx + 1.8f, 2.6f, -2.6f), new Vector3(cx - 1.2f, 0.7f, 0.6f)); yield return Foto("n" + l + "-d-medio"); vista = false; }
                    yield return null;
                }
                Debug.Log("PRUEBA resuelto=" + sala.abierta);
                if (n == 3)
                {
                    celda = 1; giroY = 0; giroX = 6;
                    yield return new WaitForSecondsRealtime(2);
                    yield return Foto("n" + l + "-e-abierta");
                }
                if (l + 1 < Sala.Niveles)
                {
                    int antes = sala.nivel;
                    sitios[celda].z = Fondo + 1;
                    float limite = Time.realtimeSinceStartup + 20;
                    while (sala.nivel == antes && Time.realtimeSinceStartup < limite) yield return null;
                    Debug.Log("PRUEBA avanzo=" + (sala.nivel != antes));
                }
            }
            sitios[celda].z = Fondo + 1;
            float fin = Time.realtimeSinceStartup + 20;
            while (pantalla != Pantalla.Final && Time.realtimeSinceStartup < fin) yield return null;
            Debug.Log("PRUEBA final=" + (pantalla == Pantalla.Final));
            if (n == 3) yield return Foto("90-final");
        }
        Practicar(3);
        SaltarIntro();
        pausa = true;
        yield return Foto("91-pausa");
        pausa = false; teclado = true;
        sala = Sala.Crear(1, 3, 5); NuevoMundo(); teclado = true; tecladoDe = 0; tTitulo = 0;
        yield return Foto("92-teclado");
        // Vista con los botones del celular
        teclado = false; tactil = true; Practicar(2); SaltarIntro(); tTitulo = 0; vista = true;
        camPos = new Vector3(0, 1.6f, -0.9f); camMira = new Vector3(1.5f, 1, 1);
        yield return Foto("93-celular");
        Debug.Log("PRUEBA terminada");
        Application.Quit();
    }

    IEnumerator PruebaAnfitrion()
    {
        nombre = "Ana";
        bool ok = CrearSala();
        Debug.Log("PRUEBA sala creada=" + ok + " " + aviso);
        if (!ok) { Application.Quit(); yield break; }
        File.WriteAllText(Path.Combine(carpeta, "codigo.txt"), red.Codigo);
        float limite = Time.realtimeSinceStartup + 90;
        while (otros.Count == 0 && Time.realtimeSinceStartup < limite) yield return null;
        Debug.Log("PRUEBA invitados=" + otros.Count);
        yield return Foto("red-1-lobby-oculto");
        if (otros.Count == 0) { Application.Quit(); yield break; }
        Empezar(2); MandarEstado();
        SaltarIntro();
        yield return new WaitForSecondsRealtime(7);
        Debug.Log("PRUEBA en trampilla=" + sala.En(Lugar.Trampilla, 0).Count);
        yield return Foto("red-2-anfitrion");
        foreach (var p in sala.Solucion()) { p(); Sincronizar(); MandarEstado(); yield return new WaitForSecondsRealtime(0.3f); }
        Debug.Log("PRUEBA abierta=" + sala.abierta);
        sitios[0].z = Fondo + 1;
        limite = Time.realtimeSinceStartup + 40;
        while (sala.nivel == 0 && Time.realtimeSinceStartup < limite) yield return null;
        Debug.Log("PRUEBA nivel anfitrion=" + sala.nivel);
        yield return new WaitForSecondsRealtime(6);
        Salir("");
        yield return new WaitForSecondsRealtime(2);
        Application.Quit();
    }

    IEnumerator PruebaInvitado(string cod)
    {
        nombre = "Beto";
        bool ok = Entrar(cod);
        Debug.Log("PRUEBA entro=" + ok + " " + aviso);
        if (!ok) { Application.Quit(); yield break; }
        float limite = Time.realtimeSinceStartup + 60;
        while (pantalla != Pantalla.Juego && Time.realtimeSinceStartup < limite) yield return null;
        Debug.Log("PRUEBA celda invitado=" + celda + " en juego=" + (pantalla == Pantalla.Juego));
        if (pantalla != Pantalla.Juego) { Application.Quit(); yield break; }
        SaltarIntro();
        yield return new WaitForSecondsRealtime(1.5f);
        var mia = sala.En(Lugar.Suelo, celda).FirstOrDefault();
        if (mia != null) { Accion("C " + mia.id); yield return new WaitForSecondsRealtime(1.5f); }
        Debug.Log("PRUEBA cogio=" + Manos.Count);
        giroY = -60;
        yield return Foto("red-3-invitado");
        if (Manos.Count > 0) { Accion("T " + (celda - 1) + " " + Manos[0].id); yield return new WaitForSecondsRealtime(1.5f); }
        Debug.Log("PRUEBA paso por la trampilla=" + sala.En(Lugar.Trampilla, 0).Count);
        limite = Time.realtimeSinceStartup + 40;
        while (sala != null && !sala.abierta && sala.nivel == 0 && Time.realtimeSinceStartup < limite) yield return null;
        sitios[celda].z = Fondo + 1;
        while (sala != null && sala.nivel == 0 && Time.realtimeSinceStartup < limite) yield return null;
        Debug.Log("PRUEBA nivel invitado=" + (sala == null ? -1 : sala.nivel));
        yield return Foto("red-4-nivel2");
        limite = Time.realtimeSinceStartup + 30;
        while (pantalla == Pantalla.Juego && Time.realtimeSinceStartup < limite) yield return null;
        Debug.Log("PRUEBA volvio al menu=" + (pantalla == Pantalla.Inicio) + " " + aviso);
        Application.Quit();
    }
}
