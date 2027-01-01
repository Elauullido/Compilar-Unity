using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Video;

// Estado general, sala en linea y reproduccion de escenas
public partial class Juego : MonoBehaviour
{
    const byte MHola = 1, MEstado = 2, MLinea = 3, MVoz = 4, MChao = 5;
    const int Trozo = 30000;
    public const int Lobby = 0, Grabando = 1, Estreno = 2, Votando = 3, Resultados = 4;

    [Serializable] class Jugador
    {
        public int id, puntos, voto, tengo; public string nombre = ""; public bool tieneEscena = true;
        [NonSerialized] public float visto;
    }
    [Serializable] class Ficha // lo que cada jugador le cuenta al anfitrion
    {
        public string nombre = ""; public int ronda, voto, tengo; public bool tieneEscena;
    }
    [Serializable] class Estado // lo que el anfitrion le cuenta a todos
    {
        public int fase, ronda; public string escena = "", titulo = "";
        public List<Jugador> jugadores = new List<Jugador>();
        public List<int> duenos = new List<int>();
    }

    enum Pantalla { Menu, Unirse, Sala, Partida, Paquetes, Editor, Ajustes }

    Pantalla pantalla = Pantalla.Menu;
    Estado estado = new Estado();
    Sala sala;
    bool anfitrion, local;
    string nombre = "", codigo = "", aviso = "";
    float avisoHasta, ultimoEstado, ultimoEnvio, limiteConexion;

    readonly List<Paquete> paquetes = new List<Paquete>();
    string carpetaPaquetes, carpetaExportados, carpetaTemporal;

    readonly Microfono micro = new Microfono();
    bool chatActivo;
    readonly List<float> porMandar = new List<float>();
    readonly Dictionary<int, Altavoz> altavoces = new Dictionary<int, Altavoz>();

    readonly Dictionary<int, float[]> tomas = new Dictionary<int, float[]>();
    readonly Dictionary<int, byte[][]> partes = new Dictionary<int, byte[][]>();
    readonly List<int> porReenviar = new List<int>();

    AudioSource[] fuentes;
    Captura captura;
    VideoPlayer video;
    AudioSource audioVideo;
    RenderTexture lienzo;

    void Start()
    {
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        UI.Oscuro = PlayerPrefs.GetInt("oscuro", 1) == 1;
        nombre = PlayerPrefs.GetString("nombre", "Jugador" + UnityEngine.Random.Range(10, 100));

        carpetaPaquetes = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "paquetes"));
        carpetaExportados = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "exportados"));
        carpetaTemporal = Path.Combine(Application.temporaryCachePath, "entrada");
        Directory.CreateDirectory(carpetaPaquetes);
        Directory.CreateDirectory(carpetaExportados);

        var cam = new GameObject("Camara").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.gameObject.AddComponent<AudioListener>();
        captura = cam.gameObject.AddComponent<Captura>();

        fuentes = new AudioSource[4];
        for (int i = 0; i < fuentes.Length; i++) fuentes[i] = gameObject.AddComponent<AudioSource>();

        lienzo = new RenderTexture(1280, 720, 0);
        var go = new GameObject("Video");
        audioVideo = go.AddComponent<AudioSource>();
        video = go.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = lienzo;
        video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        video.SetTargetAudioSource(0, audioVideo);
        video.errorReceived += (v, m) => { Debug.LogWarning(m); Avisar("No se pudo abrir ese video. Prueba con un mp4."); };

#if UNITY_ANDROID
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
        CargarArte();
        CargarPaquetes();
        IniciarCapturas();
    }

    void Avisar(string t) { aviso = t; avisoHasta = Time.unscaledTime + 5; }

    // ---------- Paquetes y escenas ----------
    void CargarPaquetes()
    {
        paquetes.Clear();
        foreach (var d in Directory.GetDirectories(carpetaPaquetes).OrderBy(x => x))
        {
            var ruta = Path.Combine(d, "pack.json");
            if (!File.Exists(ruta)) continue;
            try
            {
                var p = JsonUtility.FromJson<Paquete>(File.ReadAllText(ruta));
                if (p == null || p.escenas == null) continue;
                p.nombre = Path.GetFileName(d);
                p.escenas.RemoveAll(e => e.lineas.Count == 0 || e.personajes.Count == 0 ||
                    e.lineas.Any(l => l.quien < 0 || l.quien >= e.personajes.Count || l.dur <= 0 || l.dur > 30));
                foreach (var e in p.escenas)
                {
                    e.carpeta = d;
                    e.video = Path.GetFileName(e.video ?? "");
                    e.lineas = e.lineas.OrderBy(l => l.inicio).Take(200).ToList();
                }
                paquetes.Add(p);
            }
            catch (Exception ex) { Debug.LogWarning("Paquete malo " + d + ": " + ex.Message); }
        }
    }

    List<Escena> TodasLasEscenas() => Escenas.Incluidas.Concat(paquetes.SelectMany(p => p.escenas)).ToList();

    Escena Actual() => TodasLasEscenas().FirstOrDefault(e => e.id == estado.escena &&
        (!e.EsVideo || File.Exists(Path.Combine(e.carpeta, e.video))));

    // ---------- Sala ----------
    int MiId => local ? 1 : sala.MiId;

    void CrearLocal()
    {
        SalirSala();
        local = anfitrion = true;
        estado = new Estado { escena = Escenas.Incluidas[0].id, titulo = Escenas.Incluidas[0].titulo };
        estado.jugadores.Add(new Jugador { id = 1, nombre = nombre });
        pantalla = Pantalla.Sala;
    }

    void Conectar(bool crear)
    {
        SalirSala();
        verCodigo = false;
        nombre = nombre.Trim() == "" ? "Jugador" : nombre.Trim();
        PlayerPrefs.SetString("nombre", nombre);
        anfitrion = crear;
        sala = new Sala();
        estado = new Estado();
        if (crear) { estado.escena = Escenas.Incluidas[0].id; estado.titulo = Escenas.Incluidas[0].titulo; }
        sala.Conectar(crear ? "" : codigo);
        limiteConexion = Time.unscaledTime + 25;
        ultimoEstado = 0;
        pantalla = Pantalla.Sala;
    }

    void SalirSala()
    {
        DetenerEscena();
        if (sala != null) { sala.Enviar(MChao, new byte[0]); sala.Cerrar(); sala = null; }
        micro.Apagar(); chatActivo = false;
        foreach (var a in altavoces.Values) Destroy(a.gameObject);
        altavoces.Clear(); tomas.Clear(); partes.Clear(); porReenviar.Clear(); porMandar.Clear();
        local = anfitrion = false;
        estado = new Estado();
        pantalla = Pantalla.Menu;
    }

    void Update()
    {
        var voz = micro.Leer();
        if (Time.unscaledTime - ultimaOnda > 0.05f)
        {
            ultimaOnda = Time.unscaledTime;
            Array.Copy(onda, 1, onda, 0, onda.Length - 1);
            onda[onda.Length - 1] = micro.Nivel;
        }
        if (voz != null && chatActivo && !micro.Grabando && sala != null && !exportando)
        {
            porMandar.AddRange(voz);
            if (porMandar.Count >= Sonido.Hz / 8)
            {
                var a = porMandar.ToArray();
                porMandar.Clear();
                // no gasta internet si hay silencio
                if (Sonido.Volumen(a, 0, a.Length) > 0.008f) sala.Enviar(MVoz, Sonido.Comprimir(a, 0, a.Length));
            }
        }

        // que las voces del chat no se cuelen en la grabacion
        if (!exportando)
            foreach (var a in altavoces.Values) a.Volumen = paso == Paso.Cuenta || paso == Paso.Grabando ? 0 : 1;

        ActualizarEscena();
        ActualizarGrabacion();
        if (sala != null) ActualizarSala();
        if (anfitrion) Arbitrar();
    }

    void ActualizarSala()
    {
        if (sala.Error != null && !sala.Conectada) { var e = sala.Error; SalirSala(); Avisar("Sin conexión: " + e); return; }
        if (!sala.Conectada)
        {
            if (Time.unscaledTime > limiteConexion) { SalirSala(); Avisar("No se pudo conectar"); }
            return;
        }
        if (anfitrion && estado.jugadores.Count == 0) estado.jugadores.Add(new Jugador { id = MiId, nombre = nombre });
        if (ultimoEstado == 0) ultimoEstado = Time.unscaledTime;

        while (sala != null && sala.Entrada.TryDequeue(out var m))
        {
            try { Recibir(m); }
            catch (ArgumentException e) { Debug.LogWarning("Mensaje malo: " + e.Message); }
        }
        if (sala == null) return;

        if (Time.unscaledTime - ultimoEnvio > 1.5f)
        {
            ultimoEnvio = Time.unscaledTime;
            if (anfitrion) MandarEstado();
            else
            {
                var yo = estado.jugadores.FirstOrDefault(j => j.id == MiId);
                var f = new Ficha
                {
                    nombre = nombre, ronda = estado.ronda, tengo = tomas.Count, voto = miVoto,
                    tieneEscena = estado.escena == "" || Actual() != null
                };
                sala.Enviar(MHola, Encoding.UTF8.GetBytes(JsonUtility.ToJson(f)));
                if (yo == null && estado.jugadores.Count >= 8) { SalirSala(); Avisar("La sala está llena"); return; }
            }
            // reenvia lo mio por si a alguien no le llego
            if (estado.fase == Grabando && estado.jugadores.Any(j => j.tengo < estado.duenos.Count) && Time.unscaledTime - ultimoReenvio > 8)
            {
                ultimoReenvio = Time.unscaledTime;
                for (int i = 0; i < estado.duenos.Count; i++)
                    if (estado.duenos[i] == MiId && tomas.ContainsKey(i) && !porReenviar.Contains(i)) porReenviar.Add(i);
            }
        }
        if (porReenviar.Count > 0) { MandarLinea(porReenviar[0]); porReenviar.RemoveAt(0); }
        if (!anfitrion && Time.unscaledTime - ultimoEstado > 15) { SalirSala(); Avisar("No se encontró la sala o el anfitrión se fue"); }
    }
    float ultimoReenvio;

    void Recibir(Sala.Mensaje m)
    {
        if (m.tipo == MVoz)
        {
            if (!estado.jugadores.Any(j => j.id == m.de) || exportando) return;
            if (!altavoces.TryGetValue(m.de, out var a)) altavoces[m.de] = a = Altavoz.Crear(transform);
            a.Agregar(Sonido.Descomprimir(m.datos, 0, m.datos.Length));
        }
        else if (m.tipo == MLinea) RecibirLinea(m);
        else if (m.tipo == MHola && anfitrion)
        {
            var f = JsonUtility.FromJson<Ficha>(Encoding.UTF8.GetString(m.datos));
            if (f == null) return;
            var j = estado.jugadores.FirstOrDefault(x => x.id == m.de);
            if (j == null)
            {
                if (estado.jugadores.Count >= 8) return;
                j = new Jugador { id = m.de };
                estado.jugadores.Add(j);
                ultimoEnvio = 0;
            }
            j.nombre = (f.nombre ?? "").Length > 14 ? f.nombre.Substring(0, 14) : f.nombre ?? "";
            j.visto = Time.unscaledTime;
            j.tieneEscena = f.tieneEscena;
            if (f.ronda == estado.ronda) { j.voto = f.voto; j.tengo = f.tengo; }
        }
        else if (m.tipo == MEstado && !anfitrion)
        {
            var nuevo = JsonUtility.FromJson<Estado>(Encoding.UTF8.GetString(m.datos));
            if (nuevo == null) return;
            ultimoEstado = Time.unscaledTime;
            var antes = estado;
            estado = nuevo;
            if (nuevo.ronda != antes.ronda) NuevaRonda();
            if (nuevo.fase != antes.fase) CambioDeFase();
        }
        else if (m.tipo == MChao)
        {
            if (anfitrion) estado.jugadores.RemoveAll(j => j.id == m.de);
            else if (estado.jugadores.Count > 0 && estado.jugadores[0].id == m.de) { SalirSala(); Avisar("El anfitrión cerró la sala"); }
        }
    }

    void MandarEstado() => sala.Enviar(MEstado, Encoding.UTF8.GetBytes(JsonUtility.ToJson(estado)));

    void MandarLinea(int i)
    {
        if (sala == null || !tomas.TryGetValue(i, out var a)) return;
        int total = Math.Max(1, (a.Length + Trozo - 1) / Trozo);
        for (int k = 0; k < total; k++)
        {
            int n = Math.Min(Trozo, a.Length - k * Trozo);
            var d = new byte[10 + n];
            BitConverter.GetBytes(estado.ronda).CopyTo(d, 0);
            BitConverter.GetBytes(i).CopyTo(d, 4);
            d[8] = (byte)k; d[9] = (byte)total;
            Sonido.Comprimir(a, k * Trozo, n).CopyTo(d, 10);
            sala.Enviar(MLinea, d);
        }
    }

    void RecibirLinea(Sala.Mensaje m)
    {
        var d = m.datos;
        if (d.Length < 10 || BitConverter.ToInt32(d, 0) != estado.ronda) return;
        int i = BitConverter.ToInt32(d, 4), k = d[8], total = d[9];
        if (i < 0 || i >= estado.duenos.Count || estado.duenos[i] != m.de || tomas.ContainsKey(i) || total < 1 || total > 20 || k >= total) return;
        if (!partes.TryGetValue(i, out var p) || p.Length != total) partes[i] = p = new byte[total][];
        p[k] = d;
        if (p.Any(x => x == null)) return;
        tomas[i] = p.SelectMany(x => Sonido.Descomprimir(x, 10, x.Length - 10)).ToArray();
        partes.Remove(i);
    }

    // ---------- Reglas (solo anfitrion) ----------
    void Empezar()
    {
        var e = Actual();
        if (e == null) return;
        estado.ronda++;
        estado.duenos.Clear();
        int n = estado.jugadores.Count, corre = (estado.ronda - 1) % n;
        // Con mas personajes que jugadores, uno hace varios. Si sobran jugadores, se turnan las lineas.
        var usadas = new int[e.personajes.Count];
        foreach (var l in e.lineas)
        {
            int c = l.quien, j = c % n;
            if (n > e.personajes.Count)
            {
                int comparten = (n - c + e.personajes.Count - 1) / e.personajes.Count;
                j = c + e.personajes.Count * (usadas[c]++ % comparten);
            }
            estado.duenos.Add(estado.jugadores[(j + corre) % n].id);
        }
        foreach (var j in estado.jugadores) { j.voto = 0; j.tengo = 0; }
        NuevaRonda();
        Fase(Grabando);
    }

    void Fase(int f)
    {
        estado.fase = f;
        CambioDeFase();
        ultimoEnvio = 0;
    }

    void Arbitrar()
    {
        if (!local && sala != null)
        {
            estado.jugadores.RemoveAll(j => j.id != MiId && Time.unscaledTime - j.visto > 10);
            var yo = estado.jugadores.FirstOrDefault(j => j.id == MiId);
            if (yo != null) { yo.tengo = tomas.Count; yo.voto = miVoto; yo.tieneEscena = Actual() != null; yo.nombre = nombre; }
        }
        if (estado.fase == Grabando)
        {
            var presentes = new HashSet<int>(estado.jugadores.Select(j => j.id));
            int necesarias = estado.duenos.Count(presentes.Contains);
            bool listas = Enumerable.Range(0, estado.duenos.Count).All(i => tomas.ContainsKey(i) || !presentes.Contains(estado.duenos[i]));
            if (listas && (local || estado.jugadores.All(j => j.tengo >= necesarias))) Fase(Estreno);
        }
        else if (estado.fase == Votando && !local && estado.jugadores.Count > 1 && estado.jugadores.All(j => j.voto != 0)) Contar();
    }

    void Contar()
    {
        foreach (var v in estado.jugadores)
        {
            var elegido = estado.jugadores.FirstOrDefault(j => j.id == v.voto);
            if (elegido != null && elegido.id != v.id) elegido.puntos += 100;
        }
        Fase(Resultados);
    }

    // ---------- Comun a todos ----------
    int miVoto, miLinea = -1;

    void NuevaRonda()
    {
        tomas.Clear(); partes.Clear(); porReenviar.Clear();
        miVoto = 0; miLinea = -1; crudo = null; paso = Paso.Esperando;
        DetenerEscena();
        ultimoReenvio = Time.unscaledTime;
    }

    void CambioDeFase()
    {
        DetenerEscena();
        if (estado.fase == Lobby) pantalla = Pantalla.Sala;
        else pantalla = Pantalla.Partida;
        if (estado.fase == Estreno) { var e = Actual(); if (e != null) Reproducir(e, 0, e.Duracion, true); }
    }
}
