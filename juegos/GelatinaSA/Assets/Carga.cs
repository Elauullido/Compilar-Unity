using System;
using System.Collections;
using UnityEngine;

// Arranque por etapas con pantalla de carga, y cortinas entre pantallas
public partial class Juego
{
    bool listo;
    float avance, avanceVisto;
    string etapa = "";
    float cortina = -1;
    string cortinaTexto = "";
    Action cortinaAccion;

    static readonly string[] Consejos = {
        "Las gelatinas doradas valen diez veces más.",
        "Si no llegas a la cuota, vuelves a la ronda 1.",
        "Tu ciudad se conserva aunque pierdas.",
        "La cinta lleva los cubos al agujero por ti.",
        "Mejora tus manos para echar las cosas más rápido.",
        "Juega con hasta tres amigos con un código de sala.",
        "Don Chancho no perdona una cuota a medias." };
    int consejo;

    IEnumerator Arrancar()
    {
        consejo = UnityEngine.Random.Range(0, Consejos.Length);
        float desde = Time.realtimeSinceStartup;
        Paso(0.05f, "Encendiendo la fábrica");
        yield return null;
        yield return null;
        CrearSonidos();
        Cargar();
        Paso(0.12f, "Pintando paredes y máquinas");
        yield return null;
        for (var t = CrearTexturas(); t.MoveNext();) { Paso(Mathf.Min(0.6f, avance + 0.07f), etapa); yield return null; }
        Paso(0.66f, "Armando la nave");
        yield return null;
        CrearMundo();
        CargarAjustes();
        Paso(0.8f, "Puliendo las herramientas");
        yield return null;
        CrearIconos();
        Paso(0.92f, "Soltando las gelatinas");
        yield return null;
        CrearEscaparate();
        Paso(1, "¡Listo!");
        // Que la barra llegue al final antes de entrar
        while (avanceVisto < 0.99f || Time.realtimeSinceStartup - desde < 1.4f) yield return null;
        yield return Resources.UnloadUnusedAssets();
        listo = true;
        cortina = 0.45f;
        cortinaAccion = null;
        cortinaTexto = "";
        EmpezarPrueba();
    }

    void Paso(float k, string s) { avance = k; etapa = s; }

    void PantallaCarga()
    {
        float t = Time.realtimeSinceStartup;
        if (Event.current.type == EventType.Repaint) avanceVisto = Mathf.MoveTowards(avanceVisto, avance, Time.unscaledDeltaTime * 1.4f + 0.002f);
        Fondo(new Rect(0, 0, W, 720), Tinta);
        Imagen(new Rect(W / 2 - 560, -200, 1120, 1000), tSuave, Alfa(Uva, 0.95f));
        for (int i = 0; i < 14; i++)
        {
            float x = Mathf.Repeat(i * 197.3f, W), y = 760 - Mathf.Repeat(t * (22 + i % 5 * 9) + i * 131, 820), lado = 20 + i % 4 * 14;
            Dib(Ico.Gota, new Rect(x, y, lado, lado), Alfa(i % 2 == 0 ? Lima : Rosa, 0.14f));
        }
        // El logo late suave mientras carga
        float late = 1 + Mathf.Sin(t * 3.4f) * 0.015f;
        Logo(new Rect(W / 2 - 320 * late, 260 - 220 * late, 640 * late, 440 * late));
        var barra = new Rect(W / 2 - 320, 530, 640, 38);
        Barra(barra, avanceVisto, Lima, true);
        Titular(barra, Mathf.RoundToInt(avanceVisto * 100) + "%", 22, Crema);
        Texto(new Rect(0, 578, W, 30), etapa, 22, Crema);
        Texto(new Rect(0, 660, W, 30), "Consejo: " + Consejos[consejo], 18, Apagado);
    }

    // La gelatina que salta mientras se carga
    void Mascota(Vector2 pie, float r, float t)
    {
        float salto = Mathf.Abs(Mathf.Sin(t * 3.4f)), aplasta = Mathf.Max(0, 0.3f - salto) * 0.9f;
        float w = r * (1 + aplasta), h = r * (0.92f - aplasta * 0.7f), y = pie.y - salto * 55;
        Imagen(new Rect(pie.x - r * (1.2f - salto * 0.5f), pie.y - 10, r * (2.4f - salto), 22), tSuave, new Color(0, 0, 0, 0.6f));
        Redondo(new Rect(pie.x - w - 4, y - h * 2 - 4, w * 2 + 8, h * 2 + 8), Tinta, h + 4);
        Redondo(new Rect(pie.x - w, y - h * 2, w * 2, h * 2), Lima, h);
        Redondo(new Rect(pie.x - w * 0.7f, y - h * 1.85f, w * 0.55f, h * 0.45f), new Color(1, 1, 1, 0.45f), h * 0.22f);
        foreach (float s in new[] { -1f, 1f })
        {
            var o = new Vector2(pie.x + s * w * 0.36f, y - h * 1.05f);
            Circulo(o, r * 0.23f, Color.white);
            Circulo(o + new Vector2(0, 2), r * 0.11f, Tinta);
        }
        Redondo(new Rect(pie.x - 9, y - h * 0.62f, 18, 15), Tinta, 8);
    }

    // ---------- Cortina ----------
    bool EnCortina => cortina >= 0 && cortina < 0.45f && cortinaAccion != null;

    void Transicion(string texto, Action accion)
    {
        if (cortinaAccion != null) return;
        cortina = 0;
        cortinaTexto = texto;
        cortinaAccion = accion;
    }

    void AvanzarCortina()
    {
        if (cortina < 0) return;
        cortina += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (cortina >= 0.45f && cortinaAccion != null) { var a = cortinaAccion; cortinaAccion = null; a(); }
        if (cortina > 0.95f) cortina = -1;
    }

    void DibujarCortina()
    {
        if (cortina < 0) return;
        float a = cortina < 0.45f ? cortina / 0.35f : (0.95f - cortina) / 0.4f;
        a = Mathf.Clamp01(a);
        Fondo(new Rect(0, 0, W, 720), Alfa(Tinta, a));
        if (cortinaTexto == "") return;
        var antes = GUI.color;
        GUI.color = new Color(1, 1, 1, a);
        Mascota(new Vector2(W / 2, 390), 46, Time.realtimeSinceStartup);
        Titular(new Rect(0, 420, W, 60), cortinaTexto, 40, Crema);
        GUI.color = antes;
    }
}
