using System.Collections.Generic;
using UnityEngine;

// Construye las celdas del nivel y pone cada cosa donde dice el estado
public partial class Juego
{
    const float Ancho = 5, Fondo = 3, Alto = 3.2f;

    class Visor
    {
        public Transform puerta, rueda, mugre;
        public Renderer piloto, pantalla;
        public TextMesh texto;
        public readonly Transform[] palancas = new Transform[4], mangos = new Transform[4];
        public Light luzEstado;
    }

    Transform mundo, raizCosas;
    readonly List<Visor> vistas = new List<Visor>();                       // una por aparato
    readonly List<Transform> puertas = new List<Transform>();
    readonly List<Renderer> pilotos = new List<Renderer>();
    readonly List<Light> luces = new List<Light>(), lucesPuerta = new List<Light>();
    readonly Dictionary<int, Transform> cosas = new Dictionary<int, Transform>();
    readonly List<TextMesh> relojes = new List<TextMesh>();
    readonly List<Transform> cadenas = new List<Transform>();
    Material rojoVivo, verdeVivo, rojoApagado, ambarVivo;

    float CentroX(int celda) => celda * Ancho;

    Light Foco(Transform padre, Vector3 pos, Color c, float alcance, float fuerza, bool sombras)
    {
        var l = Grupo(padre, pos, "luz").gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c; l.range = alcance; l.intensity = fuerza;
        l.shadows = sombras && !tactil ? LightShadows.Soft : LightShadows.None;
        l.shadowStrength = 0.85f;
        return l;
    }

    void Construir()
    {
        if (mundo != null) { mundo.gameObject.SetActive(false); Destroy(mundo.gameObject); }
        mundo = new GameObject("Mundo").transform;
        raizCosas = Grupo(mundo, Vector3.zero, "cosas");
        vistas.Clear(); puertas.Clear(); pilotos.Clear(); luces.Clear(); lucesPuerta.Clear(); cosas.Clear(); relojes.Clear(); cadenas.Clear();
        rojoVivo = Brillante(new Color(1, 0.08f, 0.05f), 1.4f);
        verdeVivo = Brillante(new Color(0.15f, 1, 0.3f), 1.3f);
        rojoApagado = Mat(new Color(0.25f, 0.03f, 0.03f));
        ambarVivo = Brillante(new Color(1, 0.65f, 0.15f), 1.2f);

        for (int i = 0; i < sala.celdas; i++) Celda(i);
        for (int i = 0; i <= sala.celdas; i++) Divisor(i);
        foreach (var a in sala.aparatos) vistas.Add(CrearAparato(a));
        Sincronizar();
    }

    void Celda(int i)
    {
        var c = Grupo(mundo, new Vector3(CentroX(i), 0, 0), "celda" + i);
        var muro = Mat(new Color(0.62f, 0.62f, 0.64f), texMuro, 1.6f, 1.6f);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, -0.25f, 1.25f), new Vector3(Ancho, 0.5f, Fondo * 2 + 2.5f), Mat(new Color(0.6f, 0.6f, 0.62f), texSuelo, 2, 3, 0.25f), true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, Alto + 0.25f, 0), new Vector3(Ancho, 0.5f, Fondo * 2), Mat(new Color(0.3f, 0.3f, 0.32f), texSuelo, 2, 2), true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, Alto / 2, -Fondo - 0.15f), new Vector3(Ancho, Alto, 0.3f), muro, true);
        // Pared del fondo con hueco para la puerta
        var lado = Mat(new Color(0.62f, 0.62f, 0.64f), texMuro, 0.6f, 1.6f);
        float a = (Ancho - 1.4f) / 2;
        Pieza(c, PrimitiveType.Cube, new Vector3(-0.7f - a / 2, Alto / 2, Fondo + 0.15f), new Vector3(a, Alto, 0.3f), lado, true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0.7f + a / 2, Alto / 2, Fondo + 0.15f), new Vector3(a, Alto, 0.3f), lado, true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, 2.85f, Fondo + 0.15f), new Vector3(1.4f, 0.7f, 0.3f), Mat(new Color(0.5f, 0.5f, 0.52f), texMuro, 0.6f, 0.4f), true);
        var marco = Mat(new Color(0.35f, 0.33f, 0.3f), texOxido, 1, 2, 0.35f, 0.6f);
        Pieza(c, PrimitiveType.Cube, new Vector3(-0.74f, 1.25f, Fondo - 0.02f), new Vector3(0.1f, 2.5f, 0.1f), marco);
        Pieza(c, PrimitiveType.Cube, new Vector3(0.74f, 1.25f, Fondo - 0.02f), new Vector3(0.1f, 2.5f, 0.1f), marco);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, 2.53f, Fondo - 0.02f), new Vector3(1.58f, 0.1f, 0.1f), marco);
        var puerta = Grupo(c, new Vector3(0, 0, Fondo + 0.12f), "puerta");
        Pieza(puerta, PrimitiveType.Cube, new Vector3(0, 1.25f, 0), new Vector3(1.4f, 2.5f, 0.12f), Mat(new Color(0.42f, 0.4f, 0.38f), texOxido, 1, 2, 0.4f, 0.7f), true);
        for (int k = 0; k < 3; k++) Pieza(puerta, PrimitiveType.Cube, new Vector3(0, 0.35f + k * 0.9f, -0.08f), new Vector3(1.3f, 0.09f, 0.05f), marco);
        Letrero(puerta, new Vector3(0, 1.75f, -0.11f), 0, (i + 1).ToString("00"), 0.45f, new Color(0.75f, 0.72f, 0.65f, 0.8f), true);
        puertas.Add(puerta);
        // Pasillo de salida
        Pieza(c, PrimitiveType.Cube, new Vector3(-0.85f, 1.25f, Fondo + 1.3f), new Vector3(0.2f, 2.5f, 2), lado, true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0.85f, 1.25f, Fondo + 1.3f), new Vector3(0.2f, 2.5f, 2), lado, true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, 2.6f, Fondo + 1.3f), new Vector3(1.9f, 0.2f, 2), lado, true);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, 1.25f, Fondo + 2.4f), new Vector3(1.9f, 2.5f, 0.2f), Mat(new Color(0.06f, 0.06f, 0.07f)), true);
        Letrero(c, new Vector3(0, 1.5f, Fondo + 2.28f), 0, "SIGUE", 0.3f, new Color(0.5f, 0.9f, 0.55f), true);
        // Piloto de estado sobre la puerta
        pilotos.Add(Pieza(c, PrimitiveType.Sphere, new Vector3(0, 2.8f, Fondo - 0.05f), Vector3.one * 0.16f, rojoVivo).GetComponent<Renderer>());
        lucesPuerta.Add(Foco(c, new Vector3(0, 2.7f, Fondo - 0.45f), Color.red, 2.6f, 1.1f, false));
        // Lampara colgante
        Pieza(c, PrimitiveType.Cylinder, new Vector3(0, 3.0f, -0.2f), new Vector3(0.03f, 0.2f, 0.03f), Mat(Color.black));
        Pieza(c, PrimitiveType.Cylinder, new Vector3(0, 2.8f, -0.2f), new Vector3(0.5f, 0.06f, 0.5f), Mat(new Color(0.15f, 0.16f, 0.15f), texOxido, 1, 1, 0.3f, 0.5f));
        Pieza(c, PrimitiveType.Sphere, new Vector3(0, 2.72f, -0.2f), new Vector3(0.18f, 0.12f, 0.18f), Brillante(new Color(1, 0.9f, 0.7f), 1.3f));
        luces.Add(Foco(c, new Vector3(0, 2.45f, -0.2f), new Color(1, 0.88f, 0.68f), 6.8f, 1.5f, true));
        // Mesa de la celda
        var madera = Mat(new Color(0.42f, 0.3f, 0.2f), texMadera, 1, 1);
        Pieza(c, PrimitiveType.Cube, new Vector3(-1.5f, 0.82f, -2.55f), new Vector3(1.3f, 0.08f, 0.7f), madera, true);
        foreach (var p in new[] { new Vector2(-2.08f, -2.83f), new Vector2(-0.92f, -2.83f), new Vector2(-2.08f, -2.27f), new Vector2(-0.92f, -2.27f) })
            Pieza(c, PrimitiveType.Cube, new Vector3(p.x, 0.4f, p.y), new Vector3(0.08f, 0.8f, 0.08f), madera);
        // Azulejos sucios en la parte baja
        var azulejo = Mat(Color.white, texAzulejo, 1.5f, 1, 0.5f);
        var azulejoLado = Mat(Color.white, texAzulejo, 1.5f, 1, 0.501f);
        foreach (var x in new[] { -1.65f, 1.65f }) Pieza(c, PrimitiveType.Cube, new Vector3(x, 0.6f, Fondo - 0.004f), new Vector3(1.7f, 1.2f, 0.01f), azulejoLado);
        Pieza(c, PrimitiveType.Cube, new Vector3(0, 0.6f, -Fondo + 0.004f), new Vector3(Ancho, 1.2f, 0.01f), azulejo);
        // Reloj de cuenta regresiva
        Pieza(c, PrimitiveType.Cube, new Vector3(-1.55f, 2.55f, Fondo - 0.05f), new Vector3(0.95f, 0.36f, 0.1f), Mat(new Color(0.03f, 0.02f, 0.02f), null, 1, 1, 0.5f));
        relojes.Add(Letrero(c, new Vector3(-1.55f, 2.55f, Fondo - 0.11f), 0, "00:00", 0.25f, new Color(1, 0.12f, 0.08f), true));
        // Televisor viejo con el Cerrajero
        var carcasa = Mat(new Color(0.24f, 0.21f, 0.17f), texOxido, 1, 1, 0.3f, 0.2f);
        var tv = Pieza(c, PrimitiveType.Cube, new Vector3(1.45f, 2.55f, Fondo - 0.14f), new Vector3(0.94f, 0.62f, 0.28f), carcasa);
        Tocable(tv, "tv", i, 0, new Vector3(0.96f, 0.64f, 0.34f));
        Pieza(c, PrimitiveType.Quad, new Vector3(1.4f, 2.55f, Fondo - 0.285f), new Vector3(0.74f, 0.47f, 1), matPantalla);
        foreach (var y in new[] { 2.66f, 2.5f }) Pieza(c, PrimitiveType.Sphere, new Vector3(1.85f, y, Fondo - 0.28f), Vector3.one * 0.055f, Mat(new Color(0.08f, 0.07f, 0.06f)));
        // Cadenas colgando
        var eslabon = Mat(new Color(0.4f, 0.36f, 0.32f), texOxido, 1, 1, 0.45f, 0.75f);
        foreach (var p in new[] { new Vector3(-1.95f, Alto, 1.9f), new Vector3(1.9f, Alto, -1.2f) })
        {
            var cadena = Grupo(c, p, "cadena");
            int largo = p.x < 0 ? 9 : 13;
            for (int k = 0; k < largo; k++)
                CrearAro(cadena, new Vector3(0, -0.05f - k * 0.085f, 0), 0.1f, eslabon).localRotation = Quaternion.Euler(0, k % 2 * 90, 0);
            CrearAro(cadena, new Vector3(0, -0.1f - largo * 0.085f, 0), 0.19f, eslabon);
            cadenas.Add(cadena);
        }
        // Detalles: rejilla, tubo y manchas
        var tubo = Mat(new Color(0.3f, 0.28f, 0.25f), texOxido, 1, 4, 0.3f, 0.5f);
        var t = Pieza(c, PrimitiveType.Cylinder, new Vector3(0, 3.05f, -2.85f), new Vector3(0.14f, Ancho / 2, 0.14f), tubo);
        t.localRotation = Quaternion.Euler(0, 0, 90);
        Pieza(c, PrimitiveType.Cylinder, new Vector3(0.3f, 0.005f, 0.4f), new Vector3(0.5f, 0.004f, 0.5f), Mat(new Color(0.08f, 0.08f, 0.08f), null, 1, 1, 0.5f));
        Letrero(c, new Vector3(1.7f, 2.45f, -Fondo + 0.01f), 180, "CELDA " + (i + 1), 0.22f, new Color(0.55f, 0.12f, 0.1f, 0.85f), true);
    }

    // Reja entre celdas, con la trampilla en el medio. Los extremos son pared.
    void Divisor(int i)
    {
        var d = Grupo(mundo, new Vector3(CentroX(i) - Ancho / 2, 0, 0), "divisor" + i);
        if (i == 0 || i == sala.celdas)
        {
            Pieza(d, PrimitiveType.Cube, new Vector3(i == 0 ? -0.15f : 0.15f, Alto / 2, 0), new Vector3(0.3f, Alto, Fondo * 2), Mat(new Color(0.58f, 0.58f, 0.6f), texMuro, 1.8f, 1.6f), true);
            return;
        }
        var hierro = Mat(new Color(0.45f, 0.42f, 0.4f), texOxido, 1, 3, 0.45f, 0.75f);
        for (float z = -Fondo + 0.1f; z < Fondo; z += 0.2f)
        {
            if (Mathf.Abs(z) < 0.46f)
            {
                Pieza(d, PrimitiveType.Cylinder, new Vector3(0, 0.45f, z), new Vector3(0.045f, 0.45f, 0.045f), hierro);
                Pieza(d, PrimitiveType.Cylinder, new Vector3(0, (1.55f + Alto) / 2, z), new Vector3(0.045f, (Alto - 1.55f) / 2, 0.045f), hierro);
            }
            else Pieza(d, PrimitiveType.Cylinder, new Vector3(0, Alto / 2, z), new Vector3(0.045f, Alto / 2, 0.045f), hierro);
        }
        foreach (var y in new[] { 0.12f, 2.35f, 3.1f }) Pieza(d, PrimitiveType.Cube, new Vector3(0, y, 0), new Vector3(0.08f, 0.08f, Fondo * 2), hierro);
        // Trampilla: bandeja y marco
        var chapa = Mat(new Color(0.55f, 0.5f, 0.35f), texOxido, 1, 1, 0.45f, 0.6f);
        var bandeja = Pieza(d, PrimitiveType.Cube, new Vector3(0, 0.92f, 0), new Vector3(0.8f, 0.06f, 0.98f), chapa);
        Tocable(bandeja, "trampilla", i - 1, 0, new Vector3(0.82f, 0.1f, 1));
        Pieza(d, PrimitiveType.Cube, new Vector3(0, 1.57f, 0), new Vector3(0.12f, 0.08f, 1.02f), chapa);
        foreach (var z in new[] { -0.5f, 0.5f }) Pieza(d, PrimitiveType.Cube, new Vector3(0, 1.25f, z), new Vector3(0.12f, 0.66f, 0.07f), chapa);
        foreach (var x in new[] { -0.39f, 0.39f }) Pieza(d, PrimitiveType.Cube, new Vector3(x, 0.96f, 0), new Vector3(0.03f, 0.04f, 0.98f), Mat(new Color(0.85f, 0.65f, 0.1f)));
    }

    // Las pizarras y cerraduras van en la pared del fondo; bancos, palancas y balanzas en la de atras
    Visor CrearAparato(Aparato a)
    {
        var v = new Visor();
        var c = Grupo(mundo, new Vector3(CentroX(a.celda), 0, 0), "aparato" + a.clase);
        var caja = Mat(new Color(0.3f, 0.34f, 0.33f), texOxido, 1, 1, 0.35f, 0.55f);
        var negro = Mat(new Color(0.05f, 0.05f, 0.06f));
        var claro = new Color(0.85f, 0.83f, 0.76f);
        const float fz = Fondo - 0.09f, az = -Fondo + 0.09f;
        switch (a.clase)
        {
            case Clase.Cerradura:
            {
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.3f, fz), new Vector3(0.5f, 0.65f, 0.14f), caja);
                Tocable(p, "dev", a.id, 0, new Vector3(0.55f, 0.7f, 0.22f));
                Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.48f, fz - 0.09f), new Vector3(0.36f, 0.14f, 0.03f), Mat(TonoLlave[a.dato], null, 1, 1, 0.5f));
                Pieza(c, PrimitiveType.Sphere, new Vector3(1.35f, 1.22f, fz - 0.07f), new Vector3(0.11f, 0.11f, 0.05f), negro);
                Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.13f, fz - 0.075f), new Vector3(0.045f, 0.14f, 0.04f), negro);
                v.pantalla = Pieza(c, PrimitiveType.Sphere, new Vector3(1.53f, 1.08f, fz - 0.08f), Vector3.one * 0.06f, rojoVivo).GetComponent<Renderer>();
                Letrero(c, new Vector3(1.35f, 1.83f, Fondo - 0.01f), 0, "LLAVE " + Sala.Colores[a.dato].ToUpper(), 0.13f, TonoLlave[a.dato], true);
                break;
            }
            case Clase.Teclado:
            {
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.35f, fz), new Vector3(0.55f, 0.75f, 0.14f), caja);
                Tocable(p, "teclado", a.id, 0, new Vector3(0.6f, 0.8f, 0.22f));
                Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.58f, fz - 0.08f), new Vector3(0.42f, 0.17f, 0.02f), negro);
                v.texto = Letrero(c, new Vector3(1.35f, 1.58f, fz - 0.1f), 0, "- - -", 0.11f, new Color(1, 0.35f, 0.2f), true);
                for (int k = 0; k < 9; k++)
                    Pieza(c, PrimitiveType.Cube, new Vector3(1.22f + k % 3 * 0.13f, 1.37f - k / 3 * 0.12f, fz - 0.085f), new Vector3(0.09f, 0.08f, 0.04f), Mat(new Color(0.6f, 0.6f, 0.58f), texMetal));
                v.pantalla = Pieza(c, PrimitiveType.Sphere, new Vector3(1.55f, 1.0f, fz - 0.08f), Vector3.one * 0.06f, rojoVivo).GetComponent<Renderer>();
                break;
            }
            case Clase.Mugre:
            {
                Pizarra(c, out _);
                Letrero(c, new Vector3(-1.55f, 1.98f, fz - 0.06f), 0, "CÓDIGO CELDA " + (a.dato + 1), 0.11f, new Color(0.25f, 0.05f, 0.03f), true);
                v.texto = Letrero(c, new Vector3(-1.55f, 1.6f, fz - 0.06f), 0, a.solucion, 0.33f, new Color(0.08f, 0.06f, 0.05f), true);
                v.mugre = Grupo(c, new Vector3(-1.55f, 1.6f, fz - 0.09f), "mugre");
                var barro = Mat(new Color(0.16f, 0.12f, 0.07f), texSuelo, 1, 1, 0.3f);
                var m = Pieza(v.mugre, PrimitiveType.Cube, Vector3.zero, new Vector3(1.18f, 0.55f, 0.02f), barro);
                Tocable(m, "dev", a.id, 0, new Vector3(1.2f, 0.7f, 0.08f));
                for (int k = 0; k < 7; k++)
                    Pieza(v.mugre, PrimitiveType.Sphere, new Vector3(-0.5f + k * 0.17f, (k * 37 % 5 - 2) * 0.1f, -0.01f), new Vector3(0.3f, 0.22f, 0.04f), barro);
                break;
            }
            case Clase.Cartel:
            {
                Pizarra(c, out _);
                Letrero(c, new Vector3(-1.55f, 1.98f, fz - 0.06f), 0, "ORDEN CELDA " + (a.dato + 1), 0.11f, new Color(0.25f, 0.05f, 0.03f), true);
                for (int k = 0; k < 4; k++)
                {
                    int s = a.solucion[k] - '0';
                    Pieza(c, PrimitiveType.Quad, new Vector3(-1.98f + k * 0.29f, 1.58f, fz - 0.06f), Vector3.one * 0.25f, Mat(Color.white, texSimbolos[s]));
                    Letrero(c, new Vector3(-1.98f + k * 0.29f, 1.33f, fz - 0.06f), 0, (k + 1).ToString(), 0.1f, new Color(0.1f, 0.08f, 0.06f), true);
                }
                break;
            }
            case Clase.Caja:
            {
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.35f, fz), new Vector3(0.7f, 0.8f, 0.14f), caja);
                Tocable(p, "dev", a.id, 0, new Vector3(0.75f, 0.85f, 0.22f));
                Pieza(c, PrimitiveType.Cube, new Vector3(1.35f, 1.35f, fz - 0.08f), new Vector3(0.48f, 0.22f, 0.02f), negro);
                foreach (var x in new[] { 1.17f, 1.53f }) Pieza(c, PrimitiveType.Cube, new Vector3(x, 1.35f, fz - 0.11f), new Vector3(0.07f, 0.13f, 0.05f), Mat(new Color(0.8f, 0.55f, 0.2f), texMetal, 1, 1, 0.6f, 0.8f));
                v.mugre = Grupo(c, new Vector3(1.35f, 1.35f, fz - 0.12f), "fusible");
                Modelo(v.mugre, Tipo.Fusible, 0);
                v.mugre.localScale = Vector3.one * 1.25f;
                v.pantalla = Pieza(c, PrimitiveType.Sphere, new Vector3(1.35f, 1.65f, fz - 0.08f), Vector3.one * 0.07f, rojoVivo).GetComponent<Renderer>();
                Letrero(c, new Vector3(1.35f, 1.9f, Fondo - 0.01f), 0, "FUSIBLE", 0.13f, claro, true);
                break;
            }
            case Clase.Banco:
            {
                var madera = Mat(new Color(0.35f, 0.24f, 0.16f), texMadera, 1, 1);
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(0.45f, 0.86f, -2.6f), new Vector3(1.2f, 0.1f, 0.65f), madera);
                Tocable(p, "dev", a.id, 0, new Vector3(1.2f, 0.14f, 0.66f));
                Pieza(c, PrimitiveType.Cube, new Vector3(0.45f, 0.4f, -2.65f), new Vector3(1.05f, 0.8f, 0.45f), madera);
                foreach (var x in new[] { 0.2f, 0.7f }) Pieza(c, PrimitiveType.Cube, new Vector3(x, 0.915f, -2.6f), new Vector3(0.36f, 0.012f, 0.36f), Mat(new Color(0.55f, 0.52f, 0.45f), texMetal, 1, 1, 0.4f, 0.5f));
                Letrero(c, new Vector3(0.45f, 1.6f, az), 180, "BANCO DE TRABAJO\nvidrio + alambre", 0.12f, claro, true);
                break;
            }
            case Clase.Valvula:
            {
                var tubo = Mat(new Color(0.55f, 0.25f, 0.18f), texOxido, 1, 2, 0.4f, 0.6f);
                Pieza(c, PrimitiveType.Cylinder, new Vector3(1.0f, 1.6f, az + 0.03f), new Vector3(0.16f, 1.55f, 0.16f), tubo);
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(1.0f, 1.25f, az + 0.1f), new Vector3(0.3f, 0.3f, 0.2f), tubo);
                Tocable(p, "dev", a.id, 0, new Vector3(0.5f, 0.5f, 0.3f));
                v.rueda = Grupo(c, new Vector3(1.0f, 1.25f, az + 0.27f), "rueda");
                v.pantalla = Pieza(c, PrimitiveType.Sphere, new Vector3(1.0f, 1.75f, az + 0.12f), Vector3.one * 0.09f, rojoApagado).GetComponent<Renderer>();
                v.texto = Letrero(c, new Vector3(1.0f, 2.02f, az + 0.14f), 180, "SIN PRESIÓN", 0.11f, claro, true);
                break;
            }
            case Clase.Boton:
            {
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(-0.35f, 1.25f, az), new Vector3(0.36f, 0.36f, 0.12f), caja);
                Tocable(p, "boton", a.id, 0, new Vector3(0.42f, 0.42f, 0.34f));
                var b = Pieza(c, PrimitiveType.Cylinder, new Vector3(-0.35f, 1.25f, az + 0.1f), new Vector3(0.22f, 0.05f, 0.22f), Brillante(new Color(0.8f, 0.06f, 0.04f), 0.7f));
                b.localRotation = Quaternion.Euler(90, 0, 0);
                Letrero(c, new Vector3(-0.35f, 1.62f, az), 180, "PRESIÓN\nCELDA " + (a.dato + 1), 0.1f, claro, true);
                break;
            }
            case Clase.Palancas:
            {
                Pieza(c, PrimitiveType.Cube, new Vector3(0.75f, 1.2f, az), new Vector3(1.7f, 0.8f, 0.1f), caja);
                for (int k = 0; k < 4; k++)
                {
                    float x = 1.36f - k * 0.41f;
                    Pieza(c, PrimitiveType.Quad, new Vector3(x, 1.48f, az + 0.06f), Vector3.one * 0.18f, Mat(Color.white, texSimbolos[k])).localRotation = Quaternion.Euler(0, 180, 0);
                    Pieza(c, PrimitiveType.Cube, new Vector3(x, 1.08f, az + 0.055f), new Vector3(0.07f, 0.34f, 0.02f), negro);
                    var eje = Grupo(c, new Vector3(x, 1.08f, az + 0.06f), "palanca");
                    Pieza(eje, PrimitiveType.Cube, new Vector3(0, 0, 0.04f), new Vector3(0.09f, 0.08f, 0.08f), Mat(new Color(0.2f, 0.2f, 0.2f), texMetal));
                    var mango = Grupo(eje, Vector3.zero, "mango");
                    var barra = Pieza(mango, PrimitiveType.Cylinder, new Vector3(0, 0, 0.17f), new Vector3(0.04f, 0.13f, 0.04f), Mat(new Color(0.75f, 0.75f, 0.72f), texMetal, 1, 1, 0.6f, 0.8f));
                    barra.localRotation = Quaternion.Euler(90, 0, 0);
                    Pieza(mango, PrimitiveType.Sphere, new Vector3(0, 0, 0.3f), Vector3.one * 0.11f, Mat(new Color(0.7f, 0.1f, 0.08f), null, 1, 1, 0.6f));
                    var zona = Grupo(c, new Vector3(x, 1.12f, az + 0.18f), "zona");
                    Tocable(zona, "palanca", a.id, k, new Vector3(0.34f, 0.55f, 0.34f));
                    v.palancas[k] = eje; v.mangos[k] = mango;
                }
                break;
            }
            case Clase.Balanza:
            {
                var metal = Mat(new Color(0.55f, 0.52f, 0.45f), texOxido, 1, 1, 0.45f, 0.6f);
                Pieza(c, PrimitiveType.Cylinder, new Vector3(0.8f, 0.4f, -2.4f), new Vector3(0.14f, 0.4f, 0.14f), metal);
                Pieza(c, PrimitiveType.Cylinder, new Vector3(0.8f, 0.02f, -2.4f), new Vector3(0.6f, 0.02f, 0.6f), metal);
                var p = Pieza(c, PrimitiveType.Cube, new Vector3(0.8f, 0.83f, -2.4f), new Vector3(0.9f, 0.07f, 0.8f), metal);
                Tocable(p, "dev", a.id, 0, new Vector3(0.92f, 0.1f, 0.82f));
                Pieza(c, PrimitiveType.Cube, new Vector3(0.8f, 1.75f, az), new Vector3(0.9f, 0.55f, 0.08f), negro);
                v.texto = Letrero(c, new Vector3(0.8f, 1.75f, az + 0.06f), 180, "", 0.16f, claro, true);
                break;
            }
        }
        return v;
    }

    void Pizarra(Transform c, out Transform t)
    {
        const float fz = Fondo - 0.09f;
        Pieza(c, PrimitiveType.Cube, new Vector3(-1.55f, 1.65f, fz + 0.05f), new Vector3(1.38f, 1.0f, 0.06f), Mat(new Color(0.3f, 0.2f, 0.12f), texMadera));
        t = Pieza(c, PrimitiveType.Cube, new Vector3(-1.55f, 1.65f, fz + 0.01f), new Vector3(1.24f, 0.86f, 0.04f), Mat(new Color(0.8f, 0.77f, 0.66f), texPapel), true);
    }

    // Forma 3D de cada objeto
    void Modelo(Transform t, Tipo tipo, int dato)
    {
        var metal = Mat(new Color(0.7f, 0.7f, 0.68f), texMetal, 1, 1, 0.6f, 0.8f);
        switch (tipo)
        {
            case Tipo.Llave:
            {
                var m = Brillante(TonoLlave[dato] * 0.8f, 0.6f);
                var aro = CrearAro(t, new Vector3(-0.09f, 0.02f, 0), 0.11f, m);
                aro.localRotation = Quaternion.Euler(90, 0, 0);
                Pieza(t, PrimitiveType.Cube, new Vector3(0.04f, 0.02f, 0), new Vector3(0.18f, 0.025f, 0.028f), m);
                foreach (var x in new[] { 0.08f, 0.12f }) Pieza(t, PrimitiveType.Cube, new Vector3(x, 0.02f, -0.035f), new Vector3(0.022f, 0.025f, 0.05f), m);
                break;
            }
            case Tipo.Trapo:
            {
                var tela = Mat(new Color(0.6f, 0.5f, 0.38f), texPapel);
                Pieza(t, PrimitiveType.Cube, new Vector3(0, 0.025f, 0), new Vector3(0.26f, 0.035f, 0.2f), tela).localRotation = Quaternion.Euler(0, 20, 4);
                Pieza(t, PrimitiveType.Cube, new Vector3(0.03f, 0.055f, 0.02f), new Vector3(0.18f, 0.03f, 0.14f), tela).localRotation = Quaternion.Euler(0, -25, -5);
                break;
            }
            case Tipo.Vidrio:
            {
                var v = Pieza(t, PrimitiveType.Capsule, new Vector3(0, 0.05f, 0), new Vector3(0.09f, 0.12f, 0.09f), Brillante(new Color(0.45f, 0.75f, 0.85f), 0.5f));
                v.localRotation = Quaternion.Euler(0, 0, 90);
                break;
            }
            case Tipo.Alambre:
            {
                var cobre = Mat(new Color(0.9f, 0.45f, 0.2f), texMetal, 1, 1, 0.6f, 0.8f);
                for (int k = 0; k < 3; k++) CrearAro(t, new Vector3(0, 0.025f + k * 0.022f, 0), 0.19f - k * 0.02f, cobre).localRotation = Quaternion.Euler(90 + k * 5, 0, 0);
                break;
            }
            case Tipo.Fusible:
            {
                var v = Pieza(t, PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(0.085f, 0.11f, 0.085f), Brillante(new Color(0.95f, 0.7f, 0.25f), 0.8f));
                v.localRotation = Quaternion.Euler(0, 0, 90);
                foreach (var x in new[] { -0.12f, 0.12f }) Pieza(t, PrimitiveType.Cylinder, new Vector3(x, 0.05f, 0), new Vector3(0.1f, 0.025f, 0.1f), metal).localRotation = Quaternion.Euler(0, 0, 90);
                break;
            }
            case Tipo.Volante:
            {
                var m = Mat(new Color(0.85f, 0.15f, 0.1f), texOxido, 1, 1, 0.5f, 0.5f);
                var g = Grupo(t, new Vector3(0, 0.02f, 0), "v");
                CrearAro(g, Vector3.zero, 0.3f, m);
                Pieza(g, PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.028f, 0.028f), m);
                Pieza(g, PrimitiveType.Cube, Vector3.zero, new Vector3(0.028f, 0.3f, 0.028f), m);
                Pieza(g, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.07f, metal);
                break;
            }
            case Tipo.Manija:
            {
                var b = Pieza(t, PrimitiveType.Cylinder, new Vector3(-0.03f, 0.03f, 0), new Vector3(0.045f, 0.13f, 0.045f), metal);
                b.localRotation = Quaternion.Euler(0, 0, 90);
                Pieza(t, PrimitiveType.Sphere, new Vector3(0.12f, 0.04f, 0), Vector3.one * 0.11f, Mat(new Color(0.7f, 0.1f, 0.08f), null, 1, 1, 0.6f));
                break;
            }
            case Tipo.Pesa:
            {
                float d = 0.11f + dato * 0.018f, h = 0.05f + dato * 0.01f;
                Pieza(t, PrimitiveType.Cylinder, new Vector3(0, h, 0), new Vector3(d, h, d), Mat(new Color(0.28f, 0.28f, 0.3f), texOxido, 1, 1, 0.5f, 0.7f));
                Pieza(t, PrimitiveType.Sphere, new Vector3(0, h * 2 + 0.02f, 0), Vector3.one * 0.06f, metal);
                Letrero(t, new Vector3(0, h, -d / 2 - 0.004f), 0, dato + "kg", 0.065f, Color.white);
                Letrero(t, new Vector3(0, h, d / 2 + 0.004f), 180, dato + "kg", 0.065f, Color.white);
                break;
            }
        }
    }

    // Posicion de cada objeto segun donde esta
    bool Sitio(Objeto o, out Vector3 p)
    {
        p = Vector3.zero;
        int i = 0;
        foreach (var x in sala.objetos) if (x.lugar == o.lugar && x.arg == o.arg && x.orden < o.orden) i++;
        switch (o.lugar)
        {
            case Lugar.Suelo:
                if (i < 6) p = new Vector3(CentroX(o.arg) - 1.95f + i % 3 * 0.42f, 0.86f, -2.38f - i / 3 * 0.32f);
                else p = new Vector3(CentroX(o.arg) - 1.9f + (i - 6) % 4 * 0.42f, 0.01f, -1.6f + (i - 6) / 4 * 0.4f);
                return true;
            case Lugar.Trampilla: p = new Vector3(CentroX(o.arg) + Ancho / 2, 0.955f, -0.3f + i * 0.3f); return true;
            case Lugar.Banco: p = new Vector3(CentroX(o.arg) + 0.2f + i * 0.5f, 0.925f, -2.6f); return true;
            case Lugar.Puesto:
                var a = sala.aparatos[o.arg];
                if (a.clase == Clase.Balanza) { p = new Vector3(CentroX(a.celda) + 0.54f + i % 3 * 0.26f, 0.87f, -2.22f - i / 3 * 0.25f); return true; }
                if (a.clase == Clase.Valvula) { p = new Vector3(CentroX(a.celda) + 1.0f, 1.23f, -Fondo + 0.36f); return true; }
                return false;
            default: return false;
        }
    }

    void Sincronizar()
    {
        if (sala == null || mundo == null) return;
        foreach (var o in sala.objetos)
        {
            if (!cosas.TryGetValue(o.id, out var t))
            {
                t = Grupo(raizCosas, Vector3.zero, "cosa" + o.tipo);
                Modelo(t, o.tipo, o.dato);
                var tam = o.tipo == Tipo.Volante ? new Vector3(0.36f, 0.36f, 0.16f) : new Vector3(0.3f, 0.26f, 0.27f);
                Tocable(t, "obj", o.id, 0, tam, new Vector3(0, o.tipo == Tipo.Volante ? 0 : 0.1f, 0));
                cosas[o.id] = t;
            }
            bool visible = Sitio(o, out var p);
            t.gameObject.SetActive(visible);
            t.localPosition = p;
            // El volante se ve de pie en la valvula y acostado en otros sitios
            if (o.tipo == Tipo.Volante)
            {
                var g = t.GetChild(0);
                g.localRotation = o.lugar == Lugar.Puesto ? Quaternion.identity : Quaternion.Euler(90, 0, 0);
                t.GetComponent<BoxCollider>().size = o.lugar == Lugar.Puesto ? new Vector3(0.36f, 0.36f, 0.16f) : new Vector3(0.34f, 0.16f, 0.34f);
            }
        }
        foreach (var a in sala.aparatos)
        {
            var v = vistas[a.id];
            if (v.pantalla != null && a.clase != Clase.Valvula) v.pantalla.sharedMaterial = a.listo ? verdeVivo : rojoVivo;
            switch (a.clase)
            {
                case Clase.Teclado:
                    var s = a.listo ? a.solucion : a.entrada.PadRight(3, '-');
                    v.texto.text = s[0] + " " + s[1] + " " + s[2];
                    v.texto.color = a.listo ? new Color(0.3f, 1, 0.4f) : new Color(1, 0.35f, 0.2f);
                    break;
                case Clase.Mugre:
                    v.mugre.gameObject.SetActive(!a.listo);
                    v.texto.gameObject.SetActive(a.listo);
                    break;
                case Clase.Caja: v.mugre.gameObject.SetActive(a.listo); break;
                case Clase.Palancas:
                    for (int k = 0; k < 4; k++)
                    {
                        v.mangos[k].gameObject.SetActive(a.dato != k);
                        v.palancas[k].localRotation = Quaternion.Euler(a.entrada.IndexOf((char)('0' + k)) >= 0 ? 38 : -38, 0, 0);
                    }
                    break;
                case Clase.Balanza:
                    int kg = sala.Kilos(a);
                    v.texto.text = "PIDE " + a.dato + " kg\nHAY " + kg + " kg";
                    v.texto.color = a.listo ? new Color(0.3f, 1, 0.4f) : kg > a.dato ? new Color(1, 0.35f, 0.25f) : new Color(0.9f, 0.85f, 0.7f);
                    break;
            }
        }
        for (int i = 0; i < pilotos.Count; i++)
        {
            bool ok = sala.abierta || sala.CeldaLista(i);
            pilotos[i].sharedMaterial = ok ? verdeVivo : rojoVivo;
            lucesPuerta[i].color = ok ? new Color(0.2f, 1, 0.35f) : new Color(1, 0.1f, 0.05f);
        }
    }

    void AnimarMundo(float dt)
    {
        if (sala == null || mundo == null) return;
        for (int i = 0; i < puertas.Count; i++)
        {
            var p = puertas[i].localPosition;
            p.y = Mathf.MoveTowards(p.y, sala.abierta ? 2.45f : 0, dt * 1.4f);
            puertas[i].localPosition = p;
        }
        float t = Time.time;
        int seg = Mathf.Max(0, Mathf.CeilToInt(sala.tiempo));
        foreach (var r in relojes) r.text = (seg / 60).ToString("00") + ":" + (seg % 60).ToString("00");
        for (int i = 0; i < cadenas.Count; i++) cadenas[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f + i) * 2.5f, 0, Mathf.Cos(t * 0.7f + i * 2) * 2.5f);
        for (int i = 0; i < luces.Count; i++)
        {
            float n = Mathf.PerlinNoise(t * 9, i * 7.3f);
            float fallo = Mathf.PerlinNoise(t * 0.7f, i * 3.1f + 5) > 0.72f && n < 0.45f ? 0.35f : 1;
            luces[i].intensity = (1.42f + n * 0.16f) * fallo;
        }
        foreach (var a in sala.aparatos)
        {
            if (a.clase != Clase.Valvula) continue;
            var v = vistas[a.id];
            bool presion = a.reloj > 0 && !a.listo;
            v.pantalla.sharedMaterial = a.listo ? verdeVivo : presion ? ambarVivo : rojoApagado;
            v.texto.text = a.listo ? "CERRADA" : presion ? "PRESIÓN " + Mathf.CeilToInt(a.reloj) : "SIN PRESIÓN";
        }
    }
}
