using System;
using System.Collections.Generic;
using UnityEngine;

// Un solo microfono para el chat de voz y para grabar las lineas
public class Microfono
{
    AudioClip clip;
    int leido;
    readonly List<float> grabado = new List<float>();
    public bool Grabando { get; private set; }
    public float Nivel { get; private set; }
    public bool Activo => clip != null;

    public bool Encender()
    {
        if (clip != null) return true;
        if (Microphone.devices.Length == 0) return false;
        Microphone.GetDeviceCaps(null, out int min, out int max);
        int hz = max == 0 ? Sonido.Hz : Mathf.Clamp(Sonido.Hz, min, max);
        clip = Microphone.Start(null, true, 5, hz);
        leido = 0;
        return clip != null;
    }

    public void Apagar()
    {
        if (clip == null) return;
        Microphone.End(null);
        UnityEngine.Object.Destroy(clip);
        clip = null; Grabando = false; Nivel = 0;
    }

    // Devuelve lo nuevo captado desde la ultima llamada, a 16 kHz
    public float[] Leer()
    {
        if (clip == null) return null;
        int pos = Microphone.GetPosition(null);
        if (pos < 0 || pos == leido) return null;
        int n = (pos - leido + clip.samples) % clip.samples;
        var a = new float[n];
        int primero = Math.Min(n, clip.samples - leido);
        var b = new float[primero];
        clip.GetData(b, leido);
        Array.Copy(b, a, primero);
        if (n > primero) { var c = new float[n - primero]; clip.GetData(c, 0); Array.Copy(c, 0, a, primero, c.Length); }
        leido = pos;
        a = Sonido.Remuestrear(a, clip.frequency, Sonido.Hz);
        Nivel = Sonido.Volumen(a, 0, a.Length);
        if (Grabando) grabado.AddRange(a);
        return a;
    }

    public void Empezar() { Leer(); grabado.Clear(); Grabando = true; }

    public float[] Terminar(float maxSegundos)
    {
        Leer();
        Grabando = false;
        int n = Math.Min(grabado.Count, (int)(maxSegundos * Sonido.Hz));
        return grabado.GetRange(0, n).ToArray();
    }
}

// Reproduce la voz de otro jugador a medida que llega
public class Altavoz : MonoBehaviour
{
    readonly Queue<float> cola = new Queue<float>();
    double fase;
    float actual;
    int salida = 48000;
    public float UltimaVez;
    public volatile float Volumen = 1;

    public static Altavoz Crear(Transform padre)
    {
        var go = new GameObject("Altavoz");
        go.transform.SetParent(padre);
        var s = go.AddComponent<AudioSource>();
        var a = go.AddComponent<Altavoz>();
        a.salida = AudioSettings.outputSampleRate;
        s.clip = AudioClip.Create("silencio", 4800, 1, 48000, false);
        s.loop = true;
        s.Play();
        return a;
    }

    public void Agregar(float[] a)
    {
        UltimaVez = Time.unscaledTime;
        lock (cola)
        {
            if (cola.Count > Sonido.Hz) cola.Clear(); // evita que se acumule retraso
            foreach (var x in a) cola.Enqueue(x);
        }
    }

    void OnAudioFilterRead(float[] datos, int canales)
    {
        lock (cola)
        {
            for (int i = 0; i < datos.Length; i += canales)
            {
                fase += (double)Sonido.Hz / salida;
                while (fase >= 1) { fase -= 1; actual = cola.Count > 0 ? cola.Dequeue() : 0; }
                for (int c = 0; c < canales; c++) datos[i + c] = actual * Volumen;
            }
        }
    }
}

// Va en el mismo objeto que el AudioListener: copia lo que suena para el video
public class Captura : MonoBehaviour
{
    readonly List<float> datosGrabados = new List<float>();
    volatile bool activa;

    public void Empezar() { lock (datosGrabados) datosGrabados.Clear(); activa = true; }
    public void Parar() => activa = false;

    public float[] Sacar()
    {
        lock (datosGrabados) { var a = datosGrabados.ToArray(); datosGrabados.Clear(); return a; }
    }

    void OnAudioFilterRead(float[] datos, int canales)
    {
        if (!activa) return;
        lock (datosGrabados)
            for (int i = 0; i < datos.Length; i += canales)
            {
                float s = 0;
                for (int c = 0; c < canales; c++) s += datos[i + c];
                datosGrabados.Add(s / canales);
            }
    }
}
