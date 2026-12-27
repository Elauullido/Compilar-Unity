using System;
using System.IO;
using UnityEngine;

// Prueba automatica (-prueba carpeta): un bot juega la partida completa y guarda capturas
public partial class Juego
{
    bool prueba;
    string carpeta;
    int foto, cuadro, enFoto;
    float proximaCompra, proximoLog;
    bool tiendaFotografiada;

    void PrepararPrueba()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-prueba");
        if (i < 0 || i + 1 >= a.Length) return;
        prueba = true;
        carpeta = a[i + 1];
        Directory.CreateDirectory(carpeta);
        Time.captureDeltaTime = 0.05f;
    }

    static readonly float[] Fotos = { 3, 25, 90, 300, 600, 900, 1200, 1800 };

    void LateUpdate()
    {
        if (!prueba) return;
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        cuadro++;
        // Solo se dibuja cuando hace falta una captura
        if (enFoto == 0)
        {
            string nombre = null;
            if (foto < Fotos.Length && tiempoJugado >= Fotos[foto]) { nombre = "t" + (int)Fotos[foto]; foto++; }
            if (nombre != null) { enFoto = 1; fotoNombre = nombre; }
            else if (!tiendaFotografiada && tiempoJugado > 120) { tiendaFotografiada = true; panel = Panel.Tienda; pestana = 2; enFoto = 1; fotoNombre = "tienda"; }
        }
        if (enFoto > 0)
        {
            enFoto++;
            if (enFoto == 5) ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, fotoNombre + ".png"));
            if (enFoto == 9) { enFoto = 0; panel = ganado ? Panel.Victoria : Panel.Ninguno; }
        }
        cam.enabled = enFoto > 0;

        if (tiempoJugado >= proximoLog)
        {
            proximoLog += 60;
            int niveles = 0; foreach (var u in mejoras) niveles += u.nivel;
            Debug.Log("PRUEBA min=" + (int)(tiempoJugado / 60) + " dinero=" + Num(dinero) + " pagado=" + Num(pagado) + " niveles=" + niveles +
                " zonas=" + (zonas[1] ? 1 : 0) + (zonas[2] ? 1 : 0) + (zonas[3] ? 1 : 0) + " suelo=" + suelo.Count + " bandeja=" + bandeja.Count);
        }
        if (ganado && enFoto == 0 && foto < 100) { foto = 100; enFoto = 1; fotoNombre = "victoria"; panel = Panel.Victoria; Debug.Log("PRUEBA GANADA en " + tiempoJugado + " s"); return; }
        if (ganado && foto == 100 && enFoto == 0) Application.Quit();
        if (tiempoJugado > 3600) { Debug.Log("PRUEBA NO TERMINA"); Application.Quit(); }
    }
    string fotoNombre;

    Vector2 Ir(Vector3 p)
    {
        var yo = jugador.position;
        // Rodea por el pasillo norte de la base para no chocar con maquinas
        if (yo.z > 7.5f && p.z < 6) p = new Vector3(Mathf.Clamp(yo.x, -5, 5), 0, 5);
        else if (yo.z < 6.5f && p.z > 7) p = Mathf.Abs(yo.x) > 6 ? new Vector3(0, 0, 4) : new Vector3(Mathf.Clamp(p.x, -6, 6), 0, 9);
        else if (yo.z > 7 && p.z > 21.5f && yo.z < 21.5f && Mathf.Abs(yo.x) > 7) p = new Vector3(0, 0, 18);
        var d = p - yo;
        return d.magnitude < 0.2f ? Vector2.zero : new Vector2(d.x, d.z).normalized;
    }

    bool vendiendo;

    Vector2 Bot()
    {
        if (ganado) return Vector2.zero;
        if (tiempoJugado >= proximaCompra)
        {
            proximaCompra = tiempoJugado + 1;
            Up barata = null;
            foreach (var u in mejoras) if (u.nivel < u.max && (barata == null || u.Coste < barata.Coste)) barata = u;
            int z = !zonas[1] ? 1 : !zonas[2] ? 2 : !zonas[3] ? 3 : 0;
            if (barata != null && (z == 0 || barata.Coste < CosteZona[z] * 0.4)) Comprar(barata);
        }
        int zona = !zonas[1] ? 1 : !zonas[2] ? 2 : !zonas[3] ? 3 : 0;
        if (zona > 0 && dinero >= CosteZona[zona] - abonado[zona]) return Ir(PadZona[zona]);
        if (zona == 0 && dinero > Math.Min(Deuda - pagado, 15000)) return Ir(PosChancho);

        bool gel = carga.Exists(c => !c.cubo), cubos = carga.Exists(c => c.cubo);
        if (cubos && !gel) return Ir(PosAgujero + new Vector3(-2.5f, 0, 1.2f));
        if (carga.Count >= Capacidad) return Ir(EntradaTrit);
        if (N("cinta") == 0 && bandeja.Count >= Math.Min(Capacidad, 6)) return Ir(SalidaTrit + new Vector3(0, 0, 1.2f));
        if (N("cinta") == 0 && bandeja.Count > 0 && colaTrit.Count == 0 && !gel) return Ir(SalidaTrit + new Vector3(0, 0, 1.2f));

        int mejorZona = zonas[3] ? 3 : zonas[2] ? 2 : zonas[1] ? 1 : 0;
        while (mejorZona > 0 && Dano * 8 < VidaBicho[mejorZona]) mejorZona--;
        Cosa cosa = null; float dc = 6;
        foreach (var c in suelo) { float d = Plano(c.t.position, jugador.position); if (d < dc) { dc = d; cosa = c; } }
        if (cosa != null) return Ir(cosa.t.position);
        Bicho bicho = null; float db = 999;
        foreach (var b in bichos) { float d = Plano(b.t.position, jugador.position); if (b.tipo == mejorZona && d < db) { db = d; bicho = b; } }
        if (bicho != null) return db < Alcance * 0.8f ? Vector2.zero : Ir(bicho.t.position);
        return gel ? Ir(EntradaTrit) : Ir(new Vector3(ZonaR[mejorZona].center.x, 0, ZonaR[mejorZona].center.y));
    }
}
