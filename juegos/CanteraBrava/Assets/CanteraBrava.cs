using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Cantera Brava - todo el mundo se construye por codigo, no hace falta armar nada en el editor.
public class CanteraBrava : MonoBehaviour
{
    class Roca { public GameObject go; public float vida, vidaMax, reaparece, tam; public int piedras, valor; }
    class Chispa { public Transform t; public Vector3 v; public float muere; }

    static readonly string[] Nombres = { "Pico (fuerza)", "Brazos (velocidad)", "Mochila (+8)", "Botas", "Comprador (precio +25%)", "Ayudante (plata sola)" };
    static readonly int[] Base = { 25, 40, 30, 35, 80, 150 };
    int[] nivel = new int[6];
    double plata;
    int enMochila, combo;
    double valorMochila;

    Camera cam;
    Transform pico;
    Vector3 puesto = new Vector3(0, 0, -9);
    List<Roca> rocas = new List<Roca>();
    List<Chispa> chispas = new List<Chispa>();
    List<Transform> ayudantes = new List<Transform>();
    float yaw, pitch, proximoGolpe, anim, avisoHasta, guardarEn;
    string aviso = "";
    bool tienda, golpeTactil;
    bool tactil;
    int dedoMover = -1, dedoMirar = -1;
    Vector2 origenMover, joystick;
    Shader shader;
    AudioSource audioSrc;
    AudioClip sGolpe, sPerfecto, sPlata;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { new GameObject("CanteraBrava").AddComponent<CanteraBrava>(); }

    int Fuerza { get { return 1 + nivel[0]; } }
    float Cadencia { get { return Mathf.Max(0.2f, 0.75f * Mathf.Pow(0.9f, nivel[1])); } }
    int Capacidad { get { return 12 + 8 * nivel[2]; } }
    float Velocidad { get { return 4.5f + 0.5f * nivel[3]; } }
    float Precio { get { return 1f + 0.25f * nivel[4]; } }
    int Costo(int i) { return Mathf.RoundToInt(Base[i] * Mathf.Pow(1.7f, nivel[i])); }
    // La marca de la barra va y viene; la zona verde es el centro.
    float Marca { get { return Mathf.PingPong(Time.time * 1.4f, 1f); } }

    void Start()
    {
        Application.targetFrameRate = 60;
        shader = Resources.Load<Shader>("Solido");
        Cargar();

        cam = Camera.main;
        if (cam == null) { cam = new GameObject("Camara").AddComponent<Camera>(); cam.tag = "MainCamera"; }
        if (FindCamaraSinOido()) cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
        cam.nearClipPlane = 0.05f;
        cam.transform.position = new Vector3(0, 1.7f, -5);

        audioSrc = gameObject.AddComponent<AudioSource>();
        sGolpe = Tono(130, 0.08f);
        sPerfecto = Tono(520, 0.12f);
        sPlata = Tono(880, 0.2f);

        Cubo("Suelo", new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), new Color(0.55f, 0.42f, 0.28f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 dir = Quaternion.Euler(0, i * 90, 0) * Vector3.forward;
            Cubo("Pared", dir * 15.5f + Vector3.up * 2, i % 2 == 0 ? new Vector3(32, 4, 1) : new Vector3(1, 4, 32), new Color(0.4f, 0.32f, 0.25f));
        }
        Cubo("Puesto de venta", puesto + Vector3.up * 0.05f, new Vector3(4, 0.1f, 4), new Color(0.2f, 0.75f, 0.3f));
        Cubo("Mostrador", puesto + new Vector3(0, 0.6f, -1.8f), new Vector3(3, 1.2f, 0.5f), new Color(0.8f, 0.2f, 0.2f));

        for (int i = 0; i < 18; i++)
        {
            Roca r = new Roca();
            r.go = Cubo("Roca", Vector3.zero, Vector3.one, Color.gray);
            rocas.Add(r);
            Regenerar(r);
        }

        pico = new GameObject("Pico").transform;
        pico.SetParent(cam.transform, false);
        pico.localPosition = new Vector3(0.45f, -0.45f, 0.8f);
        Cubo("Mango", Vector3.zero, new Vector3(0.06f, 0.6f, 0.06f), new Color(0.45f, 0.28f, 0.12f), pico);
        Cubo("Cabeza", new Vector3(0, 0.3f, 0), new Vector3(0.08f, 0.09f, 0.45f), new Color(0.75f, 0.77f, 0.8f), pico);

        for (int i = 0; i < nivel[5]; i++) CrearAyudante(i);
        tactil = Application.isMobilePlatform;
        if (tactil) Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Cursor(true);
        string[] args = System.Environment.GetCommandLineArgs();
        int a = System.Array.IndexOf(args, "-prueba");
        if (a >= 0 && a + 1 < args.Length) StartCoroutine(Prueba(args[a + 1]));
    }

    // Prueba automatica: juega un momento, saca capturas y se cierra.
    IEnumerator Prueba(string carpeta)
    {
        yield return new WaitForSeconds(3);
        ScreenCapture.CaptureScreenshot(carpeta + "/1-inicio.png");
        yield return new WaitForSeconds(1);
        Roca r = rocas[0];
        r.go.transform.position = new Vector3(0, r.tam / 2, -2.8f);
        cam.transform.position = new Vector3(0, 1.7f, -5);
        yaw = 0; pitch = 25;
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        yield return new WaitForSeconds(0.5f);
        ScreenCapture.CaptureScreenshot(carpeta + "/2-roca.png");
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < 40 && r.go.activeSelf; i++) { Golpear(); yield return new WaitForSeconds(0.8f); }
        Debug.Log("PRUEBA piedras en mochila: " + enMochila);
        cam.transform.position = puesto + Vector3.up * 1.7f;
        yield return new WaitForSeconds(0.5f);
        Debug.Log("PRUEBA plata tras vender: " + plata);
        plata += 100;
        Comprar(0);
        Debug.Log("PRUEBA nivel pico: " + nivel[0]);
        tienda = true;
        yield return new WaitForSeconds(0.5f);
        ScreenCapture.CaptureScreenshot(carpeta + "/3-tienda.png");
        yield return new WaitForSeconds(1);
        Application.Quit();
    }

    void Tactil()
    {
        float alto = Screen.height;
        foreach (Touch t in Input.touches)
        {
            bool fin = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (t.phase == TouchPhase.Began)
            {
                // Boton PICAR: esquina inferior derecha
                if (t.position.x > Screen.width - alto * 0.3f && t.position.y < alto * 0.3f) golpeTactil = true;
                else if (t.position.x < Screen.width * 0.4f && dedoMover < 0) { dedoMover = t.fingerId; origenMover = t.position; }
                else if (dedoMirar < 0 && t.position.y < alto * 0.85f) dedoMirar = t.fingerId;
            }
            if (t.fingerId == dedoMover) joystick = fin ? Vector2.zero : Vector2.ClampMagnitude((t.position - origenMover) / (alto * 0.12f), 1);
            if (t.fingerId == dedoMirar)
            {
                yaw += t.deltaPosition.x / alto * 160;
                pitch = Mathf.Clamp(pitch - t.deltaPosition.y / alto * 160, -75, 75);
            }
            if (fin && t.fingerId == dedoMover) dedoMover = -1;
            if (fin && t.fingerId == dedoMirar) dedoMirar = -1;
        }
    }

    bool FindCamaraSinOido() { return cam.GetComponent<AudioListener>() == null; }

    GameObject Cubo(string nombre, Vector3 pos, Vector3 escala, Color color, Transform padre = null)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nombre;
        if (padre != null) { g.transform.SetParent(padre, false); Destroy(g.GetComponent<Collider>()); }
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        Material m = new Material(shader);
        m.color = color;
        g.GetComponent<Renderer>().material = m;
        return g;
    }

    void Regenerar(Roca r)
    {
        float suerte = Random.value;
        Color c = new Color(0.55f, 0.55f, 0.58f);
        r.vidaMax = 4; r.piedras = 3; r.valor = 1; r.tam = 1.2f;
        if (suerte > 0.97f) { c = new Color(1f, 0.8f, 0.1f); r.vidaMax = 30; r.piedras = 6; r.valor = 12; r.tam = 1.7f; }
        else if (suerte > 0.82f) { c = new Color(0.85f, 0.45f, 0.25f); r.vidaMax = 12; r.piedras = 4; r.valor = 4; r.tam = 1.45f; }
        r.vida = r.vidaMax;
        Vector3 p;
        do { p = new Vector3(Random.Range(-13f, 13f), r.tam / 2, Random.Range(-3f, 13f)); }
        while (Vector3.Distance(p, cam.transform.position) < 3f);
        r.go.transform.position = p;
        r.go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
        r.go.transform.localScale = Vector3.one * r.tam;
        r.go.GetComponent<Renderer>().material.color = c;
        r.go.SetActive(true);
    }

    void CrearAyudante(int i)
    {
        if (i >= 10) return;
        Transform a = new GameObject("Ayudante").transform;
        a.position = new Vector3(-13 + i * 2.8f, 0, 14);
        Cubo("Cuerpo", new Vector3(0, 0.7f, 0), new Vector3(0.6f, 1.4f, 0.4f), new Color(0.2f, 0.35f, 0.8f), a);
        Cubo("Cabeza", new Vector3(0, 1.65f, 0), Vector3.one * 0.45f, new Color(0.95f, 0.75f, 0.6f), a);
        ayudantes.Add(a);
    }

    void Cursor(bool bloquear)
    {
        if (Application.isMobilePlatform) return;
        UnityEngine.Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        UnityEngine.Cursor.visible = !bloquear;
    }

    void Update()
    {
        plata += nivel[5] * 1.5 * Precio * Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.T)) { tienda = !tienda; Cursor(!tienda); }
        if (tienda) for (int i = 0; i < 6; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Comprar(i);

        if (!tienda)
        {
            if (tactil) Tactil();
            else
            {
                yaw += Input.GetAxis("Mouse X") * 2.5f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.5f, -75, 75);
            }
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 mov = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;
            if (tactil) mov = new Vector3(joystick.x, 0, joystick.y);
            Vector3 p = cam.transform.position + Quaternion.Euler(0, yaw, 0) * mov * Velocidad * Time.deltaTime;
            p.x = Mathf.Clamp(p.x, -14, 14); p.z = Mathf.Clamp(p.z, -14, 14); p.y = 1.7f;
            cam.transform.position = p;
            bool pica = tactil ? golpeTactil : Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
            if (pica && Time.time >= proximoGolpe) Golpear();
        }

        golpeTactil = false;
        if (tienda) { dedoMover = dedoMirar = -1; joystick = Vector2.zero; }

        anim = Mathf.MoveTowards(anim, 0, Time.deltaTime * 4);
        pico.localRotation = Quaternion.Euler(20 + anim * 70, -15, 0);

        Vector3 plano = cam.transform.position - puesto; plano.y = 0;
        if (enMochila > 0 && plano.magnitude < 2.5f) Vender();

        foreach (Roca r in rocas) if (!r.go.activeSelf && Time.time >= r.reaparece) Regenerar(r);
        for (int i = 0; i < ayudantes.Count; i++)
            ayudantes[i].rotation = Quaternion.Euler(Mathf.Abs(Mathf.Sin(Time.time * 4 + i)) * 25, 180, 0);
        for (int i = chispas.Count - 1; i >= 0; i--)
        {
            Chispa c = chispas[i];
            c.v += Vector3.down * 9.8f * Time.deltaTime;
            c.t.position += c.v * Time.deltaTime;
            if (Time.time > c.muere) { Destroy(c.t.GetComponent<Renderer>().material); Destroy(c.t.gameObject); chispas.RemoveAt(i); }
        }
        if (Time.time > guardarEn) { Guardar(); guardarEn = Time.time + 5; }
    }

    void Golpear()
    {
        proximoGolpe = Time.time + Cadencia;
        anim = 1;
        RaycastHit hit;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 3.2f)) return;
        Roca r = rocas.Find(x => x.go == hit.collider.gameObject);
        if (r == null) return;
        if (enMochila >= Capacidad) { Avisar("Mochila llena! Lleva todo a la zona verde"); return; }

        bool perfecto = Mathf.Abs(Marca - 0.5f) < 0.12f;
        combo = perfecto ? combo + 1 : 0;
        float dano = Fuerza * (perfecto ? 2f + Mathf.Min(combo, 10) * 0.2f : 1f);
        r.vida -= dano;
        audioSrc.PlayOneShot(perfecto ? sPerfecto : sGolpe);
        for (int i = 0; i < (perfecto ? 10 : 4); i++)
        {
            GameObject g = Cubo("Chispa", hit.point, Vector3.one * 0.09f, r.go.GetComponent<Renderer>().material.color);
            g.GetComponent<Collider>().enabled = false;
            chispas.Add(new Chispa { t = g.transform, v = Random.insideUnitSphere * 3 + Vector3.up * 2, muere = Time.time + 0.6f });
        }
        if (perfecto) Avisar("PERFECTO x" + combo);
        r.go.transform.localScale = Vector3.one * r.tam * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(r.vida / r.vidaMax));
        if (r.vida <= 0)
        {
            int n = Mathf.Min(r.piedras + (combo >= 5 ? 1 : 0), Capacidad - enMochila);
            enMochila += n;
            valorMochila += n * r.valor;
            r.go.SetActive(false);
            r.reaparece = Time.time + 3;
            Avisar("+" + n + " piedras");
        }
    }

    void Vender()
    {
        double total = valorMochila * Precio;
        plata += total;
        enMochila = 0; valorMochila = 0;
        audioSrc.PlayOneShot(sPlata);
        Avisar("Vendido por $" + total.ToString("0"));
        Guardar();
    }

    void Comprar(int i)
    {
        if (plata < Costo(i)) { Avisar("No te alcanza"); return; }
        plata -= Costo(i);
        nivel[i]++;
        if (i == 5) CrearAyudante(nivel[5] - 1);
        audioSrc.PlayOneShot(sPlata);
        Guardar();
    }

    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 1.5f; }

    AudioClip Tono(float hz, float dur)
    {
        int n = (int)(44100 * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2 * Mathf.PI * hz * i / 44100f) * (1f - (float)i / n) * 0.4f;
        AudioClip c = AudioClip.Create("tono", n, 1, 44100, false);
        c.SetData(d, 0);
        return c;
    }

    void Guardar()
    {
        PlayerPrefs.SetString("plata", plata.ToString(System.Globalization.CultureInfo.InvariantCulture));
        for (int i = 0; i < 6; i++) PlayerPrefs.SetInt("nivel" + i, nivel[i]);
        PlayerPrefs.Save();
    }

    void Cargar()
    {
        double.TryParse(PlayerPrefs.GetString("plata", "0"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out plata);
        for (int i = 0; i < 6; i++) nivel[i] = PlayerPrefs.GetInt("nivel" + i, 0);
    }

    void OnApplicationPause(bool pausa) { if (pausa) Guardar(); }
    void OnApplicationQuit() { Guardar(); }

    void Caja(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }

    void OnGUI()
    {
        float s = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float w = Screen.width / s;
        GUI.skin.label.fontSize = 24;
        GUI.skin.button.fontSize = 22;

        Caja(new Rect(10, 10, 330, 80), new Color(0, 0, 0, 0.5f));
        GUI.Label(new Rect(20, 15, 320, 35), "$ " + plata.ToString("0"));
        GUI.Label(new Rect(20, 50, 320, 35), "Mochila: " + enMochila + " / " + Capacidad);
        if (GUI.Button(new Rect(w - 210, 10, 200, 50), tienda ? "Cerrar (T)" : "Tienda (T)")) { tienda = !tienda; Cursor(!tienda); }

        GUI.Label(new Rect(w / 2 - 8, 343, 30, 35), "+");
        Caja(new Rect(w / 2 - 200, 630, 400, 24), new Color(0, 0, 0, 0.6f));
        Caja(new Rect(w / 2 - 48, 630, 96, 24), new Color(0.2f, 0.85f, 0.3f));
        Caja(new Rect(w / 2 - 204 + Marca * 400, 622, 8, 40), Color.white);
        GUI.Label(new Rect(w / 2 - 250, 670, 600, 35), tactil ? "Toca PICAR cuando la marca este en lo verde" : "Golpea (clic) cuando la marca este en lo verde");
        if (Time.time < avisoHasta) GUI.Label(new Rect(w / 2 - 150, 250, 600, 40), aviso);

        if (!tienda)
        {
            if (tactil) GUI.Box(new Rect(w - 190, 530, 160, 160), "\nPICAR");
            return;
        }
        Caja(new Rect(w / 2 - 260, 90, 520, 420), new Color(0, 0, 0, 0.8f));
        for (int i = 0; i < 6; i++)
            if (GUI.Button(new Rect(w / 2 - 240, 110 + i * 65, 480, 55), (i + 1) + ". " + Nombres[i] + "  Nv " + nivel[i] + "  -  $" + Costo(i))) Comprar(i);
    }
}
