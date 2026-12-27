using System;
using System.IO;
using UnityEngine;

// Prueba automatica (-prueba carpeta): un bot juega la partida completa y guarda capturas
public partial class Juego
{
    bool prueba, vista;
    string carpeta, fotoNombre;
    int cuadro, enFoto, paso_;
    float proximaCompra, proximoLog;
    Vector3 camPos, camMira;

    void PrepararPrueba()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-prueba");
        if (i < 0 || i + 1 >= a.Length) return;
        prueba = true;
        carpeta = a[i + 1];
        Directory.CreateDirectory(carpeta);
        Time.captureDeltaTime = 0.05f;
        UnityEngine.Random.InitState(5);
    }

    void Foto(string nombre)
    {
        fotoNombre = nombre;
        enFoto = 1;
    }

    bool hizoInicio, hizoFabrica, hizoAsp, hizoRayo, hizoMedio, hizoGrande, hizoTienda, hizoGolpe, hizoFin, hizoMovil;

    void LateUpdate()
    {
        if (!prueba) return;
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        cuadro++;
        if (enFoto == 0)
        {
            if (!hizoInicio && tiempoJugado > 4) { hizoInicio = true; Foto("01-inicio"); }
            else if (!hizoGolpe && tiempoJugado > 10 && animGolpe > 0.4f && animGolpe < 0.8f) { hizoGolpe = true; Foto("02-golpe"); }
            else if (!hizoFabrica && colaTrit.Count > 3) { hizoFabrica = true; Foto("03-fabrica"); vista = true; camPos = new Vector3(1.5f, 4.2f, 0.8f); camMira = new Vector3(-0.5f, 0.6f, 6.8f); }
            else if (!hizoTienda && tiempoJugado > 150) { hizoTienda = true; panel = Panel.Tienda; categoria = "comprar"; Foto("04-tienda"); }
            else if (!hizoMovil && tiempoJugado > 420) { hizoMovil = true; tactil = true; Foto("10-movil"); }
            else if (!hizoAsp && Tiene("asp") && herramienta == 1 && tiempoJugado > 30) { hizoAsp = true; Foto("05-aspiradora"); }
            else if (!hizoMedio && nivelSala >= 2 && bichos.Count > 12) { hizoMedio = true; Foto("06-ampliada"); vista = true; camPos = new Vector3(6, 4.1f, 4); camMira = new Vector3(-3, 0, 17); }
            else if (!hizoRayo && herramienta == 2 && rayos[0].enabled) { hizoRayo = true; Foto("07-rayo"); }
            else if (!hizoGrande && nivelSala == 3 && bichos.Count > 20) { hizoGrande = true; Foto("08-bichos"); vista = true; camPos = new Vector3(0, 1.6f, 28.5f); camMira = new Vector3(0, 0.5f, 31); Lineup(); }
            else if (!hizoFin && ganado) { hizoFin = true; panel = Panel.Victoria; Foto("09-victoria"); }
        }
        if (enFoto > 0)
        {
            if (vista) { cam.transform.position = camPos; cam.transform.LookAt(camMira); mano.gameObject.SetActive(false); }
            enFoto++;
            if (enFoto == 4) ScreenCapture.CaptureScreenshot(Path.Combine(carpeta, fotoNombre + ".png"));
            if (enFoto == 8) { enFoto = 0; tactil = false; vista = false; mano.gameObject.SetActive(true); panel = ganado ? Panel.Victoria : Panel.Ninguno; }
        }
        cam.enabled = enFoto > 0 || cuadro < 3;

        if (tiempoJugado >= proximoLog)
        {
            proximoLog += 60;
            int niveles = 0; foreach (var u in mejoras) niveles += u.nivel;
            Debug.Log("PRUEBA min=" + (int)(tiempoJugado / 60) + " dinero=" + Num(dinero) + " pagado=" + Num(pagado) + " niveles=" + niveles +
                " sala=" + nivelSala + " asp=" + N("asp") + " cinta=" + N("cinta") + " robot=" + NumRobots + " rayo=" + N("rayo") + " suelo=" + suelo.Count + " bandeja=" + bandeja.Count);
        }
        if (ganado && hizoFin && enFoto == 0) { Debug.Log("PRUEBA GANADA en " + tiempoJugado + " s"); Application.Quit(); }
        if (tiempoJugado > 3600) { Debug.Log("PRUEBA NO TERMINA"); Application.Quit(); }
    }

    // Pone un bicho de cada tipo delante de la camara para revisar los modelos
    void Lineup()
    {
        foreach (var b in bichos) Destroy(b.t.gameObject);
        bichos.Clear();
        for (int i = 0; i < 5; i++)
        {
            CrearBicho(Mathf.Min(i, 3));
            var b = bichos[bichos.Count - 1];
            if (i == 4) { Destroy(b.cuerpo.gameObject); b.cuerpo = ModeloBicho(0, true, b.t); }
            b.t.position = new Vector3((i - 2) * 1.3f, 0, 30.3f);
            b.t.rotation = Quaternion.identity;
            b.salto = 3.5f;
        }
    }

    Vector2 Ir(Vector3 p, Vector3 mirar)
    {
        var d = p - yo; d.y = 0;
        // Rodea las maquinas
        foreach (var o in new[] { PosTrit, PosAgujero, PosChancho })
        {
            var a = o - yo; a.y = 0;
            if (d.magnitude > 1 && a.magnitude < 2.6f && Vector3.Angle(a, d) < 60 && Plano(p, o) > 2.4f)
                d = Quaternion.Euler(0, Vector3.SignedAngle(a, d, Vector3.up) >= 0 ? 70 : -70, 0) * a;
        }
        var cara = d.magnitude < 0.3f ? mirar - yo : d;
        cara.y = 0;
        if (cara.sqrMagnitude > 0.01f) giroY = Quaternion.LookRotation(cara).eulerAngles.y;
        giroX = 18;
        return d.magnitude < 0.3f ? Vector2.zero : new Vector2(0, 1);
    }

    Vector2 Bot()
    {
        if (ganado) return Vector2.zero;
        if (tiempoJugado >= proximaCompra)
        {
            proximaCompra = tiempoJugado + 1;
            Up barata = null;
            foreach (var u in mejoras)
            {
                if (u.nivel >= u.max) continue;
                bool abierta = true;
                foreach (var c in Categorias) if (c[0] == u.cat && c[2] != "" && !Tiene(c[2])) abierta = false;
                // Las compras nuevas pesan menos para que el bot ahorre por ellas
                if (abierta && (barata == null || u.Coste * (u.cat == "comprar" ? 0.4 : 1) < barata.Coste * (barata.cat == "comprar" ? 0.4 : 1))) barata = u;
            }
            if (barata != null) Comprar(barata);
        }
        if (dinero > Math.Min(Deuda - pagado, 40000)) return Ir(PosChancho + new Vector3(-1.6f, 0, 0.8f), PosChancho);

        bool gel = carga.Exists(c => !c.cubo), cubos = carga.Exists(c => c.cubo);
        if (cubos && !gel) return Ir(PosAgujero + new Vector3(-2, 0, 1.5f), PosAgujero);
        if (carga.Count >= Capacidad) return Ir(PosTrit + new Vector3(0.3f, 0, 2.2f), PosTrit);
        if (!Tiene("cinta") && (bandeja.Count >= 8 || bandeja.Count > 0 && colaTrit.Count == 0 && !gel)) return Ir(SalidaTrit + new Vector3(0.2f, 0, 1.3f), SalidaTrit);

        int zona = nivelSala;
        double dps = Tiene("rayo") ? RayoDps : Dano / Intervalo;
        while (zona > 0 && dps * 4 < VidaBicho[zona]) zona--;
        // Alterna herramientas como haria una persona
        Cosa cosa = null; float dc = Tiene("asp") ? AspAlcance : 6;
        foreach (var c in suelo) { float d = Plano(c.t.position, yo); if (d < dc) { dc = d; cosa = c; } }
        if (cosa != null)
        {
            if (Tiene("asp")) { CambiarHerramienta(1); Ir(yo, cosa.t.position); return Vector2.zero; }
            return Ir(cosa.t.position, cosa.t.position);
        }
        CambiarHerramienta(Tiene("rayo") ? 2 : 0);
        Bicho bicho = null; float db = 999;
        foreach (var b in bichos) { float d = Plano(b.t.position, yo); if (b.tipo == zona && d < db) { db = d; bicho = b; } }
        if (bicho != null)
        {
            float alcance = Tiene("rayo") ? RayoAlcance : Alcance;
            if (db < alcance * 0.85f) { Ir(yo, bicho.t.position); return Vector2.zero; }
            return Ir(bicho.t.position, bicho.t.position);
        }
        var centro = new Vector3(0, 0, ZonaZ[zona].x + 2);
        return gel ? Ir(PosTrit + new Vector3(0.3f, 0, 2.2f), PosTrit) : Ir(centro, centro);
    }
}
