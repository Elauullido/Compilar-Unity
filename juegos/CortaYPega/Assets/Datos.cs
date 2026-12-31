using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Juego
{
    [Serializable] public class Jugador
    {
        public string id = "", nombre = "Jugador"; public int figura, color, gorro, puntos; public bool fuera;
        [NonSerialized] public Texture2D foto;
    }
    [Serializable] public class Cfg { public int videos = 3, audios = 3, fotos = 3, segundos = 20, tGrabar = 300, tEditar = 420, rondas = 1, hora = 0; }
    [Serializable] public class Toque { public int s; public float t; }
    // tipo: 0 video, 1 foto, 2 audio
    [Serializable] public class Recurso
    {
        public string id = "", dueno = "", datos = ""; public int tipo, hora; public float dur;
        public List<string> actores = new List<string>(); public List<Toque> toques = new List<Toque>();
    }
    // tipo: 0 material grabado, 1 personaje en el mapa, 2 personaje con fondo de color, 3 lienzo liso
    [Serializable] public class Escena { public int tipo, anim, lugar, color, zoom, filtro; public string rec = "", quien = ""; public float desde, dur = 3, vel = 1; }
    [Serializable] public class Capa { public string quien = ""; public int anim; public float inicio, dur = 3, x = .5f, y = 0, escala = 1; }
    [Serializable] public class Sonido { public string rec = ""; public int sfx = -1; public float inicio, vol = 1, tono = 1; public bool lejos; public float desde, hasta; public List<float> curva = new List<float>(); }
    [Serializable] public class Letrero { public string texto = ""; public float inicio, dur = 3, y = .84f, tam = 1; public int color; }
    // fotograma clave: posicion del centro (0..1), tamano, giro y opacidad
    [Serializable] public class Clave { public float t, x = .5f, y = .5f, s = 1, g, a = 1; }
    // recorte (o imagen entera, sin puntos) de una foto o un video, animado sobre el montaje
    [Serializable] public class Pieza
    {
        public string rec = ""; public List<float> puntos = new List<float>(); public float inicio, dur = 3, desde;
        public bool fijo = true, suave, volteada; public List<Clave> claves = new List<Clave>();
    }
    [Serializable] public class Proyecto
    {
        public string autor = "", frase = "";
        public List<Escena> escenas = new List<Escena>(); public List<Capa> capas = new List<Capa>();
        public List<Sonido> sonidos = new List<Sonido>(); public List<Pieza> piezas = new List<Pieza>(); public List<Letrero> textos = new List<Letrero>();
        public float Largo { get { float s = 0; foreach (var e in escenas) s += e.dur; return s; } }
    }
    [Serializable] public class Tarea { public string jugador = "", frase = ""; public List<string> recursos = new List<string>(); }
    [Serializable] public class Ganancia { public string id = ""; public int adivinar, estrellas; }
    [Serializable] public class Estado
    {
        public string fase = "lobby", partida = "", codigo = "", autor = "";
        public int modo, ronda, idx, etapa; public float resta, promedio;
        public Cfg cfg = new Cfg();
        public List<Jugador> jugadores = new List<Jugador>();
        public List<Tarea> tareas = new List<Tarea>();
        public List<Proyecto> entregas = new List<Proyecto>();
        public List<string> hechos = new List<string>();
        public List<string> orden = new List<string>();
        public List<Ganancia> ganancias = new List<Ganancia>();
    }
    [Serializable] class MsgJugador { public Jugador j; public string foto = ""; }
    [Serializable] class MsgEntrega { public string id = "", fase = "", frase = ""; public int ronda; public List<Recurso> recursos = new List<Recurso>(); public Proyecto proyecto; }
    [Serializable] class MsgVoto { public string id = "", quien = ""; public int estrellas, idx; }
    [Serializable] class MsgPos { public string id = ""; public float x, z, ry; public int anim; }

    static string NuevoId() => Guid.NewGuid().ToString("N").Substring(0, 8);

    // video: por cuadro 6 numeros de camara + 4 por actor (x, z, giro, animacion)
    static string Empaquetar(List<short> l)
    {
        var b = new byte[l.Count * 2];
        Buffer.BlockCopy(l.ToArray(), 0, b, 0, b.Length);
        return Convert.ToBase64String(b);
    }
    readonly Dictionary<string, short[]> cacheCuadros = new Dictionary<string, short[]>();
    short[] Cuadros(Recurso r)
    {
        short[] s;
        if (cacheCuadros.TryGetValue(r.id, out s)) return s;
        var b = Convert.FromBase64String(r.datos);
        s = new short[b.Length / 2];
        Buffer.BlockCopy(b, 0, s, 0, b.Length);
        return cacheCuadros[r.id] = s;
    }
}
