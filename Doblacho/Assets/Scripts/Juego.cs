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
    public const int Lobby = 0, Grabando = 1, Estreno = 2, Reparto = 3;

    [Serializable] class Jugador
    {
        public int id, quiere, tengo; public string nombre = ""; public bool tieneEscena = true;
        [NonSerialized] public float visto;
    }
    [Serializable] class Ficha // lo que cada jugador le cuenta al anfitrion
    {
        public string nombre = ""; public int ronda, quiere, tengo; public bool tieneEscena;
    }
    [Serializable] class Estado // lo que el anfitrion le cuenta a todos
    {
        public int fase, ronda; public string escena = "", titulo = "";
        public List<Jugador> jugadores = new List<Jugador>();
        public List<int> duenos = new List<int>();
        public List<int> reparto = new List<int>(); // jugador de cada personaje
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
        PrepararPendientes();
        IniciarCapturas();
    }

    void Avisar(string t) { aviso = t; avisoHasta = Time.unscaledTime + 5; }

    // ---------- Paquetes y escenas ----------
    void CargarPaquetes()
    {
        paquetes.Clear();
        foreach (var d in Directory.GetDirectories(carpetaPaquetes).OrderBy(x => x))
        {
            try
            {
                var ruta = Path.Combine(d, "pack.json");
                if (!File.Exists(ruta)) ArmarPaquete(d);
                if (!File.Exists(ruta)) continue;
                var p = JsonUtility.FromJson<Paquete>(File.ReadAllText(ruta));
                if (p == null || p.escenas == null) continue;
                p.nombre = Path.GetFileName(d);
                p.escenas.RemoveAll(e => e.personajes.Count == 0 || e.personajes.Count > 8 ||
                    e.lineas.Any(l => l.quien < 0 || l.quien >= e.personajes.Count || l.dur <= 0 || l.dur > 30));
                foreach (var e in p.escenas)
                {
                    e.carpeta = d;
                    e.video = Path.GetFileName(e.video ?? "");
                    if (e.onda == null) e.onda = new List<float>();
                    e.lineas = e.lineas.OrderBy(l => l.inicio).Take(200).ToList();
                }
                paquetes.Add(p);
            }
            catch (Exception ex) { Debug.LogWarning("Paquete malo " + d + ": " + ex.Message); }
        }
    }

    static string LeerTexto(string ruta)
    {
        var t = File.ReadAllText(ruta);
        return t.IndexOf('\uFFFD') < 0 ? t : File.ReadAllText(ruta, Encoding.GetEncoding(28591));
    }

    // Cada video con su .srt del mismo nombre se convierte en una o varias escenas
    void ArmarPaquete(string carpeta)
    {
        var p = new Paquete { nombre = Path.GetFileName(carpeta) };
        foreach (var v in Directory.GetFiles(carpeta).Where(PaqueteZip.EsVideo).OrderBy(x => x))
        {
            var titulo = Path.GetFileNameWithoutExtension(v);
            var srt = Path.Combine(carpeta, titulo + ".srt");
            var partes_ = Subtitulos.Partir(File.Exists(srt) ? Subtitulos.Leer(LeerTexto(srt)) : new List<Subtitulos.Bloque>());
            if (partes_.Count == 0) partes_.Add(new List<Subtitulos.Bloque>());
            for (int n = 0; n < partes_.Count; n++)
            {
                var e = new Escena { id = p.nombre + "/" + titulo + "/" + n, titulo = partes_.Count > 1 ? titulo + " " + (n + 1) : titulo, video = Path.GetFileName(v) };
                var nombres = partes_[n].Select(b => b.quien).Where(q => q != "").Distinct().Take(8).ToList();
                bool sinNombres = nombres.Count == 0;
                e.personajes.AddRange(sinNombres ? new List<string> { "Voz 1", "Voz 2" } : nombres);
                e.desde = partes_[n].Count > 0 ? Mathf.Max(0, partes_[n][0].inicio - 1.5f) : 0;
                for (int i = 0; i < partes_[n].Count; i++)
                {
                    var b = partes_[n][i];
                    e.lineas.Add(new Linea
                    {
                        quien = sinNombres ? i % 2 : Mathf.Max(0, nombres.IndexOf(b.quien)),
                        inicio = b.inicio, dur = Mathf.Clamp(b.fin - b.inicio, 0.5f, 30), texto = b.texto
                    });
                }
                p.escenas.Add(e);
            }
        }
        if (p.escenas.Count > 0) File.WriteAllText(Path.Combine(carpeta, "pack.json"), JsonUtility.ToJson(p));
    }

    // Solo los videos del usuario (las escenas de ejemplo quedan para las pruebas automaticas)
    bool sinEjemplos;
    List<Escena> TodasLasEscenas()
    {
        var mias = paquetes.SelectMany(p => p.escenas).Where(e => e.lineas.Count > 0).ToList();
        return mias.Count > 0 || carpetaFotos == null || sinEjemplos ? mias : Escenas.Incluidas;
    }

    Escena Actual() => TodasLasEscenas().FirstOrDefault(e => e.id == estado.escena &&
        (!e.EsVideo || File.Exists(Path.Combine(e.carpeta, e.video))));

    // ---------- Sala ----------
    int MiId => local ? 1 : sala.MiId;

    void CrearLocal()
    {
        SalirSala();
        local = anfitrion = true;
        var primera = TodasLasEscenas().FirstOrDefault();
        estado = new Estado { escena = primera?.id ?? "", titulo = primera?.titulo ?? "" };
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
        var inicial = crear ? TodasLasEscenas().FirstOrDefault() : null;
        if (inicial != null) { estado.escena = inicial.id; estado.titulo = inicial.titulo; }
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
                    nombre = nombre, ronda = estado.ronda, tengo = tomas.Count, quiere = miEleccion,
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
            if (f.ronda == estado.ronda) { j.quiere = f.quiere; j.tengo = f.tengo; }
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
    void Repartir()
    {
        var e = Actual();
        if (e == null) return;
        estado.ronda++;
        estado.duenos.Clear();
        estado.reparto = e.personajes.Select(p => 0).ToList();
        foreach (var j in estado.jugadores) { j.quiere = 0; j.tengo = 0; }
        NuevaRonda();
        Fase(Reparto);
    }

    void EmpezarGrabacion()
    {
        var e = Actual();
        if (e == null || estado.jugadores.Count == 0) return;
        // los personajes libres van para quien tenga menos
        for (int c = 0; c < estado.reparto.Count; c++)
            if (!estado.jugadores.Any(j => j.id == estado.reparto[c]))
                estado.reparto[c] = estado.jugadores.OrderBy(j => estado.reparto.Count(id => id == j.id)).First().id;
        estado.duenos = e.lineas.Select(l => estado.reparto[l.quien]).ToList();
        foreach (var j in estado.jugadores) j.tengo = 0;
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
            if (yo != null) { yo.tengo = tomas.Count; yo.quiere = miEleccion; yo.tieneEscena = Actual() != null; yo.nombre = nombre; }
        }
        if (estado.fase == Reparto && !local)
        {
            for (int c = 0; c < estado.reparto.Count; c++)
            {
                var dueno = estado.jugadores.FirstOrDefault(j => j.id == estado.reparto[c]);
                if (dueno != null && (dueno.quiere & 1 << c) != 0) continue;
                var quiere = estado.jugadores.FirstOrDefault(j => (j.quiere & 1 << c) != 0);
                int nuevo = quiere == null ? 0 : quiere.id;
                if (nuevo != estado.reparto[c]) { estado.reparto[c] = nuevo; ultimoEnvio = 0; }
            }
        }
        if (estado.fase == Grabando)
        {
            var presentes = new HashSet<int>(estado.jugadores.Select(j => j.id));
            int necesarias = estado.duenos.Count(presentes.Contains);
            bool listas = Enumerable.Range(0, estado.duenos.Count).All(i => tomas.ContainsKey(i) || !presentes.Contains(estado.duenos[i]));
            if (listas && (local || estado.jugadores.All(j => j.tengo >= necesarias))) Fase(Estreno);
        }
    }

    // ---------- Comun a todos ----------
    int miEleccion, miLinea = -1;

    void NuevaRonda()
    {
        tomas.Clear(); partes.Clear(); porReenviar.Clear();
        miEleccion = 0; miLinea = -1; crudo = null; paso = Paso.Esperando;
        DetenerEscena();
        ultimoReenvio = Time.unscaledTime;
    }

    void CambioDeFase()
    {
        DetenerEscena();
        if (estado.fase == Lobby) pantalla = Pantalla.Sala;
        else pantalla = Pantalla.Partida;
        if (estado.fase == Estreno) { var e = Actual(); if (e != null) Reproducir(e, e.desde, e.Duracion, true); }
    }
}
