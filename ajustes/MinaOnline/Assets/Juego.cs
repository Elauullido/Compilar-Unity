using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using UnityEngine;

public class Juego : MonoBehaviour
{
    class Roca { public Transform t; public double hp, max; }

    readonly string[] nombres = { "Fuerza del pico", "Velocidad de golpe", "Velocidad al correr", "Valor de monedas", "Mas rocas" };
    readonly double[] costes = { 10, 20, 15, 30, 50 };
    int[] niv = new int[5];
    double monedas;

    Red red;
    bool anfitrion, jugando;
    string codigo = "", estado = "", nombre = "";
    readonly Dictionary<int, string> apodos = new Dictionary<int, string>();
    int menu;
    bool pausa;
    float sens = 2;
    readonly Dictionary<int, Vector3> destinos = new Dictionary<int, Vector3>();
    Camera cam;
    Transform pico;
    Material baseMat;
    float giroX, giroY, espera, golpe, envio, reaparecer, guardado;
    int idRoca, nivelRocas;
    readonly Dictionary<int, Roca> rocas = new Dictionary<int, Roca>();
    readonly Dictionary<int, Transform> otros = new Dictionary<int, Transform>();

    // Controles tactiles (celular)
    bool tactil;
    int dedoMover = -1, dedoMirar = -1;
    Vector2 origenMover, movimiento;
    float Escala => tactil ? Screen.height / 540f : 1f;
    float W => Screen.width / Escala;
    float H => Screen.height / Escala;

    double Dano => 1 + niv[0];
    float Intervalo => Mathf.Max(0.12f, 0.8f * Mathf.Pow(0.9f, niv[1]));
    float Velocidad => 5 + niv[2] * 0.6f;
    double Coste(int i) => Math.Floor(costes[i] * Math.Pow(1.5, niv[i]));

    void Start()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Application.runInBackground = true;
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        sens = PlayerPrefs.GetFloat("sens", 2);
        nombre = PlayerPrefs.GetString("nombre", "Jugador" + UnityEngine.Random.Range(100, 1000));
        baseMat = Resources.Load<Material>("Base");

        cam = new GameObject("Camara").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 1.7f, -8);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
        cam.nearClipPlane = 0.1f;

        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.transform.rotation = Quaternion.Euler(50, -30, 0);

        Crear(PrimitiveType.Cube, new Color(0.35f, 0.25f, 0.15f), new Vector3(0, -0.5f, 0), new Vector3(42, 1, 42));

        pico = new GameObject("Pico").transform;
        pico.SetParent(cam.transform, false);
        pico.localPosition = new Vector3(0.45f, -0.4f, 0.8f);
        var mango = Crear(PrimitiveType.Cube, new Color(0.5f, 0.3f, 0.1f), Vector3.zero, new Vector3(0.07f, 0.6f, 0.07f));
        var punta = Crear(PrimitiveType.Cube, Color.gray, Vector3.zero, new Vector3(0.08f, 0.09f, 0.45f));
        foreach (var p in new[] { mango, punta }) { DestroyImmediate(p.GetComponent<Collider>()); p.SetParent(pico, false); }
        punta.localPosition = new Vector3(0, 0.3f, 0);

        monedas = double.Parse(PlayerPrefs.GetString("monedas", "0"));
        for (int i = 0; i < 5; i++) niv[i] = PlayerPrefs.GetInt("niv" + i);
    }

    Transform Crear(PrimitiveType tipo, Color color, Vector3 pos, Vector3 escala)
    {
        var go = GameObject.CreatePrimitive(tipo);
        var r = go.GetComponent<Renderer>();
        r.material = baseMat;
        r.material.color = color;
        go.transform.position = pos;
        go.transform.localScale = escala;
        return go.transform;
    }

    void Conectar(bool crear)
    {
        try
        {
            red = new Red();
            nombre = nombre.Trim().Replace(' ', '_').Replace('|', '_');
            if (nombre == "") nombre = "Jugador";
            PlayerPrefs.SetString("nombre", nombre);
            if (crear) red.Crear(); else red.Unirse(codigo);
            anfitrion = crear; jugando = true; pausa = false; nivelRocas = niv[4]; estado = "";
            idRoca = 0;
            if (!crear) red.Todos("M " + niv[4]);
            Cursor.lockState = CursorLockMode.Locked;
        }
        catch (Exception e) { estado = "No se pudo conectar: " + e.Message; red?.Cerrar(); }
    }

    void Update()
    {
        if (!jugando) return;
        Recibir();
        if (!jugando) return;
        Mover();
        Picar();
        Comprar();

        if (anfitrion)
        {
            reaparecer -= Time.deltaTime;
            if (rocas.Count < 10 + nivelRocas * 3 && reaparecer <= 0) { NuevaRoca(); reaparecer = 0.5f; }
        }

        envio += Time.deltaTime;
        if (envio > 0.1f)
        {
            envio = 0;
            var p = cam.transform.position;
            string datos = p.x + " " + p.z + " " + giroY + " " + nombre;
            red.Todos(anfitrion ? "P 1 " + datos : "P " + datos);
        }

        foreach (var o in otros) o.Value.position = Vector3.Lerp(o.Value.position, destinos[o.Key], 12 * Time.deltaTime);

        guardado += Time.deltaTime;
        if (guardado > 3) { guardado = 0; Guardar(); }
    }

    void Mover()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            pausa = !pausa; menu = 0;
            Cursor.lockState = pausa ? CursorLockMode.None : CursorLockMode.Locked;
        }
        if (pausa) { dedoMover = dedoMirar = -1; movimiento = Vector2.zero; return; }
        if (tactil) Tocar();
        else if (Cursor.lockState == CursorLockMode.Locked)
        {
            giroY += Input.GetAxisRaw("Mouse X") * sens;
            giroX = Mathf.Clamp(giroX - Input.GetAxisRaw("Mouse Y") * sens, -80, 80);
        }
        cam.transform.rotation = Quaternion.Euler(giroX, giroY, 0);
        var dir = Quaternion.Euler(0, giroY, 0) * (tactil ? new Vector3(movimiento.x, 0, movimiento.y)
            : new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized);
        var p = cam.transform.position + dir * Velocidad * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, -20, 20); p.z = Mathf.Clamp(p.z, -20, 20);
        cam.transform.position = p;
    }

    // Mitad izquierda: arrastrar para moverse. Mitad derecha: arrastrar para mirar.
    void Tocar()
    {
        foreach (var t in Input.touches)
        {
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (t.phase == TouchPhase.Began)
            {
                // No usar los toques sobre los botones de mejora y menu
                float x = t.position.x / Escala, y = (Screen.height - t.position.y) / Escala;
                if ((x < 440 && y < 300) || (x > W - 150 && y > H - 90)) continue;
                if (t.position.x < Screen.width / 2f) { dedoMover = t.fingerId; origenMover = t.position; }
                else dedoMirar = t.fingerId;
            }
            if (t.fingerId == dedoMover)
            {
                movimiento = Vector2.ClampMagnitude((t.position - origenMover) / (Screen.height * 0.15f), 1);
                if (fin) { dedoMover = -1; movimiento = Vector2.zero; }
            }
            else if (t.fingerId == dedoMirar)
            {
                giroY += t.deltaPosition.x / Screen.height * 90 * sens;
                giroX = Mathf.Clamp(giroX - t.deltaPosition.y / Screen.height * 90 * sens, -80, 80);
                if (fin) dedoMirar = -1;
            }
        }
    }

    // El pico golpea solo al mirar una roca cercana
    void Picar()
    {
        espera -= Time.deltaTime;
        golpe = Mathf.MoveTowards(golpe, 0, Time.deltaTime / Intervalo);
        pico.localRotation = Quaternion.Euler(20 + Mathf.Sin(golpe * Mathf.PI) * 70, -10, 0);
        if (pausa || espera > 0 || !Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 3.5f)) return;
        var par = rocas.FirstOrDefault(r => r.Value.t == hit.transform);
        if (par.Value == null) return;
        espera = Intervalo; golpe = 1;
        if (anfitrion) Golpear(par.Key, Dano, null, niv[3]);
        else red.Todos("H " + par.Key + " " + Dano + " " + niv[3]);
    }

    void Comprar()
    {
        for (int i = 0; i < 5; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Mejorar(i);
        }
    }

    void Mejorar(int i)
    {
        if (monedas < Coste(i)) return;
        monedas -= Coste(i); niv[i]++;
        if (i == 4) { if (anfitrion) nivelRocas = Math.Max(nivelRocas, niv[4]); else red.Todos("M " + niv[4]); }
        Guardar();
    }

    // ---------- Solo el anfitrion decide sobre las rocas ----------
    void NuevaRoca()
    {
        int id = ++idRoca;
        double vida = UnityEngine.Random.Range(3, 8) + nivelRocas * 2;
        float x = UnityEngine.Random.Range(-18f, 18f), z = UnityEngine.Random.Range(-18f, 18f);
        PonerRoca(id, x, z, vida, vida);
        red.Todos(DatosRoca(id));
    }

    string DatosRoca(int id)
    {
        var r = rocas[id];
        return "R " + id + " " + r.t.position.x + " " + r.t.position.z + " " + r.hp + " " + r.max;
    }

    void Golpear(int id, double dano, Red.Conexion quien, int nivelValor)
    {
        if (!rocas.TryGetValue(id, out var r)) return;
        r.hp -= dano;
        if (r.hp > 0) { PonerRoca(id, 0, 0, r.hp, r.max); red.Todos(DatosRoca(id)); return; }
        double premio = r.max * (1 + nivelValor * 0.5);
        if (quien == null) monedas += premio; else red.Enviar(quien, "C " + premio);
        QuitarRoca(id);
        red.Todos("D " + id);
    }

    // ---------- Comun ----------
    void PonerRoca(int id, float x, float z, double hp, double max)
    {
        if (!rocas.TryGetValue(id, out var r))
        {
            r = new Roca { t = Crear(PrimitiveType.Cube, Color.gray, new Vector3(x, 0.6f, z), Vector3.one) };
            r.t.rotation = Quaternion.Euler(0, id * 37, 0);
            rocas[id] = r;
        }
        r.hp = hp; r.max = max;
        r.t.localScale = Vector3.one * (0.6f + 0.8f * (float)(hp / max));
    }

    void QuitarRoca(int id)
    {
        if (rocas.TryGetValue(id, out var r)) { Destroy(r.t.gameObject); rocas.Remove(id); }
    }

    void Recibir()
    {
        while (red.entrada.TryDequeue(out var m))
        {
            var c = m.c;
            if (m.msg == "+")
            {
                red.conexiones.Add(c);
                if (anfitrion) foreach (var id in rocas.Keys) red.Enviar(c, DatosRoca(id));
                continue;
            }
            if (m.msg == "-")
            {
                if (c == null) { Salir("Se perdio la conexion"); return; }
                red.conexiones.Remove(c);
                if (!anfitrion) { Salir("El anfitrion cerro la sala"); return; }
                QuitarJugador(c.id); red.Todos("Q " + c.id);
                continue;
            }
            try
            {
                var a = m.msg.Split(' ');
                if (anfitrion)
                {
                    if (a[0] == "P")
                    {
                        Jugador(c.id, float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]), a[4]);
                        red.Todos("P " + c.id + " " + a[1] + " " + a[2] + " " + a[3] + " " + a[4], c);
                    }
                    else if (a[0] == "H") Golpear(int.Parse(a[1]), double.Parse(a[2]), c, int.Parse(a[3]));
                    else if (a[0] == "M") nivelRocas = Math.Max(nivelRocas, int.Parse(a[1]));
                }
                else if (a[0] == "P") Jugador(int.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]), float.Parse(a[4]), a[5]);
                else if (a[0] == "R") PonerRoca(int.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]), double.Parse(a[4]), double.Parse(a[5]));
                else if (a[0] == "D") QuitarRoca(int.Parse(a[1]));
                else if (a[0] == "C") monedas += double.Parse(a[1]);
                else if (a[0] == "Q") QuitarJugador(int.Parse(a[1]));
            }
            catch (FormatException) { }
            catch (IndexOutOfRangeException) { }
        }
    }

    void Jugador(int id, float x, float z, float giro, string apodo)
    {
        apodos[id] = apodo;
        if (!otros.TryGetValue(id, out var t))
        {
            t = Crear(PrimitiveType.Capsule, Color.red, Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f));
            var visor = Crear(PrimitiveType.Cube, Color.black, new Vector3(0, 0.45f, 0.45f), new Vector3(0.6f, 0.2f, 0.2f));
            visor.SetParent(t, false);
            otros[id] = t;
        }
        destinos[id] = new Vector3(x, 0.9f, z);
        t.rotation = Quaternion.Euler(0, giro, 0);
    }

    void QuitarJugador(int id)
    {
        if (otros.TryGetValue(id, out var t)) { Destroy(t.gameObject); otros.Remove(id); }
    }

    void Salir(string motivo)
    {
        Guardar(); red.Cerrar(); jugando = false; pausa = false; menu = 0; estado = motivo;
        foreach (var id in rocas.Keys.ToList()) QuitarRoca(id);
        foreach (var id in otros.Keys.ToList()) QuitarJugador(id);
        Cursor.lockState = CursorLockMode.None;
    }

    bool Boton(int fila, string texto) =>
        GUI.Button(new Rect(W / 2f - 150, H / 2f - 100 + fila * 65, 300, 50), texto);

    void Texto(float y, string texto) =>
        GUI.Label(new Rect(W / 2f - 150, H / 2f + y, 600, 40), texto);

    // menu: 0 principal, 1 jugar, 2 unirse, 3 opciones
    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Escala, Escala, 1));
        GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.textField.fontSize = GUI.skin.toggle.fontSize = 20;
        if (jugando) Partida();
        if (jugando && !pausa) return;

        if (menu == 3)
        {
            Texto(-150, "OPCIONES");
            Texto(-90, "Sensibilidad del raton: " + sens.ToString("0.0"));
            sens = GUI.HorizontalSlider(new Rect(W / 2f - 150, H / 2f - 45, 300, 30), sens, 0.5f, 6);
            bool completa = tactil ? Screen.fullScreen : GUI.Toggle(new Rect(W / 2f - 150, H / 2f, 300, 30), Screen.fullScreen, " Pantalla completa");
            if (completa != Screen.fullScreen) Screen.fullScreen = completa;
            if (Boton(2, "Volver")) { PlayerPrefs.SetFloat("sens", sens); menu = 0; }
        }
        else if (jugando)
        {
            if (Boton(0, "Continuar")) { pausa = false; Cursor.lockState = CursorLockMode.Locked; }
            if (Boton(1, "Copiar codigo")) GUIUtility.systemCopyBuffer = red.Codigo;
            if (Boton(2, "Opciones")) menu = 3;
            if (Boton(3, "Salir de la sala")) Salir("");
        }
        else if (menu == 0)
        {
            Texto(-160, "MINA ONLINE");
            if (Boton(0, "Jugar")) { menu = 1; estado = ""; }
            if (Boton(1, "Opciones")) menu = 3;
            if (Boton(2, "Salir")) Application.Quit();
            Texto(120, estado);
        }
        else if (menu == 1)
        {
            Texto(-190, "Tu nombre:");
            nombre = GUI.TextField(new Rect(W / 2f - 150, H / 2f - 155, 300, 40), nombre, 14);
            if (Boton(0, "Crear partida")) Conectar(true);
            if (Boton(1, "Unirse a una partida")) { menu = 2; estado = ""; }
            if (Boton(2, "Volver")) menu = 0;
            Texto(120, estado);
        }
        else
        {
            Texto(-150, "Codigo de la sala:");
            codigo = GUI.TextField(new Rect(W / 2f - 150, H / 2f - 100, 300, 45), codigo, 6).ToUpperInvariant();
            if (Boton(1, "Unirse")) Conectar(false);
            if (Boton(2, "Volver")) menu = 1;
            Texto(120, estado);
        }
    }

    void Partida()
    {
        GUI.Label(new Rect(20, 15, 600, 30), "Monedas: " + Math.Floor(monedas));
        for (int i = 0; i < 5; i++)
            {
                string fila_ = nombres[i] + "  Nv " + niv[i] + "  -  " + Coste(i);
                if (!tactil) GUI.Label(new Rect(20, 55 + i * 30, 600, 30), "[" + (i + 1) + "] " + fila_);
                else if (GUI.Button(new Rect(20, 55 + i * 46, 400, 42), fila_) && !pausa) Mejorar(i);
            }
        GUI.Label(new Rect(W - 280, 15, 280, 30), "SALA: " + red.Codigo + "  (" + (otros.Count + 1) + ")");
        // Lista de la sala y nombre sobre cada jugador
        GUI.Label(new Rect(W - 280, 50, 280, 30), nombre + " (tu)");
        int fila = 1;
        foreach (var o in otros)
        {
            GUI.Label(new Rect(W - 280, 50 + fila++ * 28, 280, 30), apodos[o.Key]);
            var v = cam.WorldToScreenPoint(o.Value.position + Vector3.up * 1.3f) / Escala;
            if (v.z > 0) GUI.Label(new Rect(v.x - 60, H - v.y - 15, 200, 30), apodos[o.Key]);
        }
        if (pausa) return;
        GUI.Label(new Rect(W / 2f - 5, H / 2f - 14, 20, 30), "+");
        if (tactil)
        {
            if (GUI.Button(new Rect(W - 130, H - 70, 110, 50), "Menu")) { pausa = true; menu = 0; }
            GUI.Label(new Rect(20, H - 40, 800, 30), "Izquierda: moverte | Derecha: mirar");
        }
        else GUI.Label(new Rect(20, H - 40, 1200, 30), "WASD: moverte | Mira una roca de cerca para picar | 1-5: mejorar | Esc: menu");
    }

    void Guardar()
    {
        PlayerPrefs.SetString("monedas", monedas.ToString("R"));
        for (int i = 0; i < 5; i++) PlayerPrefs.SetInt("niv" + i, niv[i]);
        PlayerPrefs.Save();
    }

    void OnApplicationQuit() { if (jugando) { Guardar(); red.Cerrar(); } }
}
