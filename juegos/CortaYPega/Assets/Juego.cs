using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Juego : MonoBehaviour
{
    enum P { Menu, Personaje, Local, Conectando, Lobby, Turno, Frase, Grabar, Editar, Espera, Funcion, Revelado, Final, Historial }
    P pantalla = P.Menu;
    Camera principal;
    Transform vivosRaiz;
    string clave = "", aviso = "";
    float avisoHasta;
    int turno;
    readonly List<string> nombresLocales = new List<string> { "Jugador 1", "Jugador 2" };

    // perfil
    string miNombre; int miFigura, miColor, miGorro; Texture2D miFoto;

    void Start()
    {
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 75;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = 4;
        QualitySettings.pixelLightCount = 3;

        var toon = Resources.Load<Shader>("Toon");
        matToon = new Material(toon);
        matFino = new Material(toon); matFino.SetFloat("_Borde", 0);
        matLuz = new Material(toon); matLuz.SetFloat("_Borde", 0); matLuz.SetFloat("_Brillo", .35f);

        principal = new GameObject("Camara").AddComponent<Camera>();
        principal.gameObject.AddComponent<AudioListener>();
        principal.fieldOfView = 55; principal.nearClipPlane = .2f; principal.farClipPlane = 600;
        principal.clearFlags = CameraClearFlags.SolidColor; principal.cullingMask = ~(1 << 8);

        CrearEstilo();
        CrearSonidos();
        PrepararEscenario();
        CrearIsla();
        AplicarHora(0);
        vivosRaiz = new GameObject("Vivos").transform;
        visor = Lienzo(960, 540);

        miNombre = PlayerPrefs.GetString("nombre", "Jugador" + UnityEngine.Random.Range(10, 99));
        miFigura = PlayerPrefs.GetInt("figura", UnityEngine.Random.Range(0, Figuras.Length));
        miColor = PlayerPrefs.GetInt("color", UnityEngine.Random.Range(0, 8));
        miGorro = PlayerPrefs.GetInt("gorro", 0);
        var f = PlayerPrefs.GetString("foto", "");
        if (f != "") { miFoto = new Texture2D(2, 2); miFoto.LoadImage(Convert.FromBase64String(f)); }
        musica.Play();
        PrepararPrueba();
    }

    Jugador Yo() => new Jugador { id = NuevoId(), nombre = string.IsNullOrWhiteSpace(miNombre) ? "Jugador" : miNombre.Trim(), figura = miFigura, color = miColor, gorro = miGorro };
    string FotoPropia() => miFoto == null ? "" : Convert.ToBase64String(miFoto.EncodeToPNG());

    void GuardarPerfil()
    {
        PlayerPrefs.SetString("nombre", miNombre); PlayerPrefs.SetInt("figura", miFigura); PlayerPrefs.SetInt("color", miColor); PlayerPrefs.SetInt("gorro", miGorro);
        PlayerPrefs.SetString("foto", FotoPropia()); PlayerPrefs.Save();
    }

    void CargarFoto(string ruta)
    {
        try
        {
            var t = new Texture2D(2, 2);
            if (!t.LoadImage(File.ReadAllBytes(ruta.Trim().Trim('"')))) { Aviso("Esa imagen no se pudo abrir (usa PNG o JPG)."); return; }
            int m = Mathf.Min(t.width, t.height);
            var r = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    r.SetPixel(x, y, t.GetPixelBilinear(((t.width - m) / 2f + (x + .5f) * m / 128f) / t.width, ((t.height - m) / 2f + (y + .5f) * m / 128f) / t.height));
            r.Apply(); miFoto = r; GuardarPerfil();
        }
        catch (Exception) { Aviso("No encontré ese archivo."); }
    }

    void Aviso(string s) { aviso = s; avisoHasta = Time.realtimeSinceStartup + 4; }

    Jugador Jug(string id) => E == null ? null : E.jugadores.Find(j => j.id == id);
    Jugador Turno => Jug(turno < locales.Count ? locales[turno] : locales.FirstOrDefault()) ?? new Jugador();
    float Resta => Mathf.Max(0, limite - Time.realtimeSinceStartup);

    // cada vez que llega un estado nuevo
    void AlEstado()
    {
        if (E == null) return;
        PonerFotos();
        var k = E.partida + E.fase + E.ronda + (E.fase == "funcion" ? E.idx + "-" + E.etapa : "");
        if (E.fase == "lobby") { if (clave != k) PararTodo(); clave = k; pantalla = P.Lobby; return; }
        if (k == clave) return;
        clave = k;
        PararTodo(); TerminarTurnoActual(); turno = 0; reparto = E.jugadores;
        if (E.fase == "funcion")
        {
            var pr = E.entregas.Find(x => x.autor == E.autor);
            if (E.etapa == 0) { pantalla = P.Funcion; votoQuien = ""; votoEstrellas = 0; yaVio = false; Reproducir(pr); }
            else { pantalla = P.Revelado; Renderizar(pr, 0, visor); GuardarHistorial(pr); }
        }
        else if (E.fase == "final") pantalla = P.Final;
        else if (locales.Count > 1) pantalla = P.Turno;
        else EmpezarTurno();
    }

    void EmpezarTurno()
    {
        // si es un turno local, cada persona tiene su tiempo completo
        if (locales.Count > 1) limite = Time.realtimeSinceStartup + (E.fase == "frase" ? 90 : E.fase == "grabar" ? E.cfg.tGrabar : E.cfg.tEditar);
        if (E.fase == "frase") { frase = ""; pantalla = P.Frase; }
        else if (E.fase == "grabar") EmpezarGrabacion();
        else if (E.fase == "editar") EmpezarEdicion();
    }

    void TerminarTurnoActual()
    {
        if (Grabando) PararMic();
        TerminarGrabacion();
    }

    void TurnoTerminado()
    {
        PararTodo(); TerminarTurnoActual();
        turno++;
        pantalla = turno < locales.Count ? P.Turno : P.Espera;
    }

    void Update()
    {
        RevisarConexion();
        BombearRed();
        if (anfitrion && E != null && E.fase != "lobby" && E.fase != "funcion" && E.fase != "final" && locales.Count == 1 && Time.realtimeSinceStartup > limite + 12) Avanzar(true);
        // se acabo el tiempo: se entrega lo que haya
        if (E != null && Resta <= 0 && limite > 0)
        {
            if (pantalla == P.Frase) Entregar(Turno.id, frase);
            else if (pantalla == P.Grabar) FinGrabacion();
            else if (pantalla == P.Editar) FinEdicion();
        }
        float t = Time.time;
        bool menu = pantalla == P.Menu || pantalla == P.Personaje || pantalla == P.Local || pantalla == P.Lobby || pantalla == P.Conectando || pantalla == P.Final;
        principal.enabled = true;
        principal.cullingMask = menu || pantalla == P.Grabar ? ~(1 << 8) : 0;
        if (menu && !repAndando)
        {
            VistaDeMenu(t);
            if (musica.volume < .25f) musica.volume = .25f;
        }
        else musica.volume = 0;
        if (pantalla == P.Grabar) ActualizarGrabacion();
        AvanzarReproductor();
        ActualizarExportacion();
    }

    // personajes bailando en la plaza mientras estas en el menu
    readonly Dictionary<string, Muneco> actoresMenu = new Dictionary<string, Muneco>();
    void VistaDeMenu(float t)
    {
        vivosRaiz.gameObject.SetActive(true);
        AplicarHora(E != null ? E.cfg.hora : 0);
        MoverIsla(t);
        foreach (var m in actoresMenu.Values) m.raiz.SetActive(false);
        var lista = E != null && E.jugadores.Count > 0 ? E.jugadores : null;
        if (pantalla == P.Personaje)
        {
            var yo = new Jugador { id = "yo", figura = miFigura, color = miColor, gorro = miGorro, foto = miFoto };
            var m = Actor(actoresMenu, vivosRaiz, yo, 0);
            if (miFoto != null) { var q = m.cuerpo.Find("foto/cara-foto"); if (q != null) q.GetComponent<Renderer>().material.mainTexture = miFoto; }
            m.raiz.transform.position = new Vector3(0, 0, -9); m.raiz.transform.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(t * .8f) * 30, 0);
            Posar(m, ((int)(t / 3)) % 2 == 0 ? 0 : 4, t);
            principal.transform.position = new Vector3(1.9f, 2.5f, -15.5f); principal.transform.LookAt(new Vector3(1.9f, 1.8f, -9));
            return;
        }
        int n = lista != null ? lista.Count : 5;
        for (int i = 0; i < n; i++)
        {
            var j = lista != null ? lista[i] : new Jugador { id = "demo" + i, figura = i, color = i, gorro = i + 1 };
            var m = Actor(actoresMenu, vivosRaiz, j, 0);
            float x = (i - (n - 1) / 2f) * 2.3f;
            m.raiz.transform.position = new Vector3(x, 0, -9 - Mathf.Cos(x * .25f)); m.raiz.transform.rotation = Quaternion.Euler(0, 180 - x * 3, 0);
            Posar(m, new[] { 4, 5, 9, 0, 3 }[(i + (int)(t / 5)) % 5], t + i);
        }
        float a = Mathf.Sin(t * .12f) * .35f;
        principal.transform.position = new Vector3(Mathf.Sin(a) * 17, 6.2f, -9 - Mathf.Cos(a) * 15);
        principal.transform.LookAt(new Vector3(0, 2.6f, -4));
    }

    void OnApplicationQuit() { if (red != null) red.Cerrar(); }
}
