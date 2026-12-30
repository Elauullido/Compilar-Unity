using System.Collections.Generic;
using UnityEngine;

// El Cerrajero (titere propio), su voz, los televisores y la animacion del comienzo
public partial class Juego
{
    // ---------- Prisioneros articulados ----------
    class Muneco
    {
        public Transform raiz, cadera, torso, cabeza, brazoI, brazoD, piernaI, piernaD, rodillaI, rodillaD;
        public float fase; public Vector3 antes;
    }

    Muneco CrearMuneco(int indice)
    {
        var m = new Muneco { raiz = new GameObject("Preso").transform };
        var ropa = Mat(Color.Lerp(TonoLlave[indice % 4], new Color(0.34f, 0.31f, 0.26f), 0.68f), texPapel);
        var piel = Mat(new Color(0.72f, 0.52f, 0.4f));
        var oscuro = Mat(new Color(0.13f, 0.12f, 0.11f));
        m.cadera = Grupo(m.raiz, new Vector3(0, 0.9f, 0), "cadera");
        m.torso = Grupo(m.cadera, Vector3.zero, "torso");
        Pieza(m.torso, PrimitiveType.Capsule, new Vector3(0, 0.3f, 0), new Vector3(0.4f, 0.33f, 0.27f), ropa);
        Letrero(m.torso, new Vector3(0, 0.36f, -0.142f), 0, "0" + (indice + 1), 0.14f, new Color(0.08f, 0.07f, 0.06f), true);
        m.cabeza = Grupo(m.torso, new Vector3(0, 0.6f, 0), "cabeza");
        Pieza(m.cabeza, PrimitiveType.Sphere, new Vector3(0, 0.16f, 0), new Vector3(0.27f, 0.3f, 0.27f), piel);
        Pieza(m.cabeza, PrimitiveType.Sphere, new Vector3(0, 0.23f, -0.025f), new Vector3(0.29f, 0.2f, 0.28f), oscuro);
        foreach (var x in new[] { -0.055f, 0.055f }) Pieza(m.cabeza, PrimitiveType.Sphere, new Vector3(x, 0.17f, 0.127f), Vector3.one * 0.035f, oscuro);
        Transform Miembro(Transform padre, Vector3 pos, float largo, float grueso, Material mat)
        {
            var g = Grupo(padre, pos, "miembro");
            Pieza(g, PrimitiveType.Capsule, new Vector3(0, -largo / 2, 0), new Vector3(grueso, largo / 2 + 0.02f, grueso), mat);
            return g;
        }
        m.brazoI = Miembro(m.torso, new Vector3(-0.26f, 0.52f, 0), 0.58f, 0.11f, ropa);
        m.brazoD = Miembro(m.torso, new Vector3(0.26f, 0.52f, 0), 0.58f, 0.11f, ropa);
        foreach (var b in new[] { m.brazoI, m.brazoD }) Pieza(b, PrimitiveType.Sphere, new Vector3(0, -0.6f, 0), Vector3.one * 0.1f, piel);
        m.piernaI = Miembro(m.cadera, new Vector3(-0.11f, 0, 0), 0.45f, 0.16f, ropa);
        m.piernaD = Miembro(m.cadera, new Vector3(0.11f, 0, 0), 0.45f, 0.16f, ropa);
        m.rodillaI = Miembro(m.piernaI, new Vector3(0, -0.45f, 0), 0.43f, 0.13f, ropa);
        m.rodillaD = Miembro(m.piernaD, new Vector3(0, -0.45f, 0), 0.43f, 0.13f, ropa);
        foreach (var r in new[] { m.rodillaI, m.rodillaD }) Pieza(r, PrimitiveType.Cube, new Vector3(0, -0.42f, 0.05f), new Vector3(0.13f, 0.07f, 0.22f), oscuro);
        return m;
    }

    static Quaternion X(float g) => Quaternion.Euler(g, 0, 0);

    // k: 0 acostado, 1 sentado, 2 agachado, 3 de pie; reja: brazos hacia delante
    void Pose(Muneco m, float k, float reja, float mirada)
    {
        float[] alto = { 0.17f, 0.17f, 0.55f, 0.9f }, lomo = { -90, -8, 28, 0 }, muslo = { 0, -88, -75, 0 }, rodilla = { 0, 8, 100, 0 }, brazo = { 0, -25, -55, -3 };
        k = Mathf.Clamp(k, 0, 3);
        int a = Mathf.Min((int)k, 2);
        float f = Mathf.SmoothStep(0, 1, k - a);
        float V(float[] v) => Mathf.Lerp(v[a], v[a + 1], f);
        m.cadera.localPosition = new Vector3(0, V(alto), 0);
        float inclina = V(lomo);
        m.cadera.localRotation = X(inclina);
        // Las piernas no giran con la espalda, salvo al estar acostado
        float compensa = k < 1 ? Mathf.Lerp(0, 8, f) : -inclina;
        m.piernaI.localRotation = m.piernaD.localRotation = X(V(muslo) + compensa);
        m.rodillaI.localRotation = m.rodillaD.localRotation = X(V(rodilla));
        float br = Mathf.Lerp(V(brazo), -82, reja);
        m.brazoI.localRotation = X(br);
        m.brazoD.localRotation = X(br);
        m.cabeza.localRotation = Quaternion.Euler(0, mirada, 0);
    }

    void Caminar(Muneco m)
    {
        var p = m.raiz.position;
        float v = new Vector2(p.x - m.antes.x, p.z - m.antes.z).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        m.antes = p;
        Pose(m, 3, 0, 0);
        float fuerza = Mathf.Clamp01(v / 2);
        m.fase += Time.deltaTime * 8 * fuerza;
        float s = Mathf.Sin(m.fase) * 32 * fuerza;
        m.piernaI.localRotation = X(s); m.piernaD.localRotation = X(-s);
        m.brazoI.localRotation = X(-s); m.brazoD.localRotation = X(s);
    }

    // ---------- El Cerrajero ----------
    static readonly Vector3 Estudio = new Vector3(0, -40, 0);
    Camera camTv;
    RenderTexture imagenTv;
    Material matPantalla;
    Transform titere, mandibula;

    void CrearTitere()
    {
        var raiz = new GameObject("Cerrajero").transform;
        raiz.position = Estudio;
        var tela = Mat(new Color(0.2f, 0.16f, 0.11f), texPapel, 3, 3);
        var hierro = Mat(new Color(0.62f, 0.55f, 0.46f), texOxido, 1, 1, 0.45f, 0.65f);
        var viejo = Mat(new Color(0.3f, 0.24f, 0.18f), texOxido, 2, 2, 0.3f, 0.6f);
        var negro = Mat(new Color(0.015f, 0.012f, 0.01f));
        var cuero = Mat(new Color(0.16f, 0.09f, 0.05f), texMadera, 2, 2, 0.35f);
        var ambar = Brillante(new Color(1, 0.6f, 0.1f), 1.6f);
        Pieza(raiz, PrimitiveType.Cube, new Vector3(0, 0, 1.4f), new Vector3(8, 6, 0.1f), Mat(new Color(0.1f, 0.11f, 0.1f), texMuro, 4, 3));
        // Hombros y delantal
        Pieza(raiz, PrimitiveType.Capsule, new Vector3(0, -0.72f, 0.1f), new Vector3(0.62f, 0.62f, 0.34f), tela).localRotation = Quaternion.Euler(0, 0, 90);
        Pieza(raiz, PrimitiveType.Cube, new Vector3(0, -1.05f, -0.06f), new Vector3(0.62f, 0.8f, 0.1f), cuero);
        foreach (var x in new[] { -0.24f, 0.24f }) Pieza(raiz, PrimitiveType.Sphere, new Vector3(x, -0.68f, -0.12f), Vector3.one * 0.07f, hierro);
        titere = Grupo(raiz, Vector3.zero, "cabeza");
        // Capucha de saco y mascara de herrero remachada
        Pieza(titere, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0.14f), new Vector3(0.82f, 0.94f, 0.7f), tela);
        Pieza(titere, PrimitiveType.Cube, new Vector3(0, 0.03f, -0.2f), new Vector3(0.52f, 0.52f, 0.1f), hierro);
        Pieza(titere, PrimitiveType.Cube, new Vector3(0, 0.31f, -0.19f), new Vector3(0.44f, 0.07f, 0.12f), viejo);
        foreach (var x in new[] { -0.22f, 0.22f }) foreach (var y in new[] { -0.19f, 0.25f }) Pieza(titere, PrimitiveType.Sphere, new Vector3(x, y, -0.26f), Vector3.one * 0.04f, viejo);
        // Un lente encendido y el otro soldado
        CrearAro(titere, new Vector3(-0.12f, 0.1f, -0.27f), 0.15f, viejo);
        Pieza(titere, PrimitiveType.Sphere, new Vector3(-0.12f, 0.1f, -0.25f), new Vector3(0.11f, 0.11f, 0.05f), ambar);
        Pieza(titere, PrimitiveType.Sphere, new Vector3(-0.12f, 0.1f, -0.28f), Vector3.one * 0.028f, negro);
        for (int k = 0; k < 3; k++) Pieza(titere, PrimitiveType.Cube, new Vector3(0.12f, 0.1f + (k - 1) * 0.035f, -0.257f), new Vector3(0.14f, 0.016f, 0.02f), negro);
        Pieza(titere, PrimitiveType.Sphere, new Vector3(0, -0.04f, -0.255f), new Vector3(0.07f, 0.07f, 0.02f), negro);
        Pieza(titere, PrimitiveType.Cube, new Vector3(0, -0.1f, -0.255f), new Vector3(0.03f, 0.09f, 0.02f), negro);
        CrearAro(titere, new Vector3(0, 0.46f, -0.05f), 0.34f, hierro);
        Pieza(titere, PrimitiveType.Cube, new Vector3(0, -0.21f, -0.19f), new Vector3(0.34f, 0.1f, 0.06f), negro);
        mandibula = Grupo(titere, new Vector3(0, -0.17f, -0.2f), "mandibula");
        Pieza(mandibula, PrimitiveType.Cube, new Vector3(0, -0.11f, -0.04f), new Vector3(0.42f, 0.11f, 0.09f), hierro);
        for (int k = 0; k < 6; k++) Pieza(mandibula, PrimitiveType.Cube, new Vector3(-0.125f + k * 0.05f, -0.045f, -0.07f), new Vector3(0.022f, 0.045f, 0.02f), viejo);
        // Hilos de marioneta
        foreach (var x in new[] { -0.55f, -0.2f, 0.2f, 0.55f })
            Pieza(raiz, PrimitiveType.Cylinder, new Vector3(x, 0.9f, 0.1f), new Vector3(0.006f, 1.2f, 0.006f), Mat(new Color(0.5f, 0.48f, 0.4f))).localRotation = Quaternion.Euler(0, 0, -x * 10);
        Foco(raiz, new Vector3(-0.8f, 0.7f, -0.9f), new Color(0.75f, 0.95f, 0.7f), 3.2f, 1.7f, false);
        Foco(raiz, new Vector3(0.9f, -0.5f, -0.6f), new Color(1, 0.35f, 0.2f), 2.6f, 1.3f, false);

        imagenTv = new RenderTexture(512, 288, 16);
        camTv = new GameObject("CamaraTv").AddComponent<Camera>();
        camTv.transform.position = Estudio + new Vector3(0, -0.06f, -1.55f);
        camTv.clearFlags = CameraClearFlags.SolidColor;
        camTv.backgroundColor = Color.black;
        camTv.fieldOfView = 42;
        camTv.farClipPlane = 6;
        camTv.targetTexture = imagenTv;
        camTv.enabled = false;
        matPantalla = new Material(Resources.Load<Shader>("Pantalla")) { mainTexture = imagenTv };
    }

    // ---------- Voz ----------
    static readonly Dictionary<string, string> Frases_ = new Dictionary<string, string> {
        { "intro1", "Despierten. Sé que les duele la cabeza. Se les va a pasar." },
        { "intro2", "Están en mis celdas. Cada uno tiene algo que otro necesita." },
        { "intro3", "Toda su vida guardaron las cosas para ustedes. Hoy eso los deja encerrados." },
        { "intro4", "Las puertas se abren para todos, o no se abren para nadie." },
        { "intro5", "El reloj ya empezó. Hablen entre ustedes. Es lo único que no les quité." },
        { "sala1", "Primera prueba. La llave de tu libertad está en las manos de otro." },
        { "sala2", "Segunda prueba. En tu pared está la salida de tu vecino. Límpiala." },
        { "sala3", "Tercera prueba. Nadie tiene la pieza completa. Constrúyanla juntos." },
        { "sala4", "Cuarta prueba. La caldera despierta. Tu válvula solo gira si alguien más se acuerda de ti." },
        { "sala5", "Quinta prueba. Tienes un orden que a ti no te sirve. Dilo." },
        { "sala6", "Última prueba. Veamos cuánto están dispuestos a soltar para que todo quede en equilibrio." },
        { "tiempo", "Se acabó su tiempo. Hoy estoy generoso. Otra vez." },
        { "final", "Salieron. Todos. No olviden lo que aprendieron aquí adentro." } };

    AudioSource voz;
    string frase = "", pendiente;
    float tFrase, largoFrase, abertura;
    float[] muestras;
    int frecuencia;

    void DecirVoz(string clave)
    {
        if (voz == null) voz = gameObject.AddComponent<AudioSource>();
        var clip = Resources.Load<AudioClip>("Voz/" + clave);
        voz.Stop();
        frase = Frases_[clave];
        tFrase = 0;
        largoFrase = clip != null ? clip.length : 4;
        muestras = null;
        if (clip == null) return;
        muestras = new float[clip.samples * clip.channels];
        clip.GetData(muestras, 0);
        frecuencia = clip.frequency;
        voz.clip = clip;
        voz.Play();
    }

    bool HablandoEl => frase != "" && tFrase < largoFrase;

    void Callar() { if (voz != null) voz.Stop(); frase = ""; pendiente = null; }

    void AnimarTitere()
    {
        if (titere == null) return;
        bool habla = HablandoEl;
        float nivel = 0;
        if (habla && muestras != null)
        {
            int i = (int)(tFrase * frecuencia);
            for (int k = i; k < i + 600 && k < muestras.Length; k += 6) nivel += Mathf.Abs(muestras[k]);
            nivel /= 100;
        }
        tFrase += Time.deltaTime;
        abertura = Mathf.Lerp(abertura, Mathf.Clamp01(nivel * 5), 18 * Time.deltaTime);
        mandibula.localPosition = new Vector3(0, -0.17f - abertura * 0.1f, -0.2f);
        float t = Time.time;
        // Movimiento a tirones, como tirado por hilos
        float tiron = Mathf.Floor(t * 1.3f);
        var meta = Quaternion.Euler((Mathf.PerlinNoise(tiron, 3) - 0.5f) * 16, (Mathf.PerlinNoise(tiron, 9) - 0.5f) * 30, (Mathf.PerlinNoise(tiron, 17) - 0.5f) * 24);
        titere.localRotation = Quaternion.Slerp(titere.localRotation, meta, 6 * Time.deltaTime);
        camTv.enabled = habla;
        matPantalla.SetFloat("_Voz", habla ? 1 : 0);
        matPantalla.SetFloat("_T", t);
    }

    // ---------- Animacion del comienzo ----------
    bool intro;
    int parte;
    float tIntro, tParte;
    readonly List<Muneco> presos = new List<Muneco>();

    void IniciarIntro()
    {
        TerminarIntro();
        intro = true; parte = -1; tIntro = 0; tParte = 0; pendiente = null;
        for (int i = 0; i < sala.celdas; i++)
        {
            var m = CrearMuneco(i);
            m.raiz.position = new Vector3(CentroX(i) + 0.15f, 0, -0.5f);
            presos.Add(m);
        }
        cam.fieldOfView = 60;
        Sonar("puerta");
    }

    void TerminarIntro()
    {
        foreach (var m in presos) if (m.raiz != null) Destroy(m.raiz.gameObject);
        presos.Clear();
        intro = false;
        if (cam != null) cam.fieldOfView = 68;
        foreach (var l in luces) if (l != null) l.enabled = true;
    }

    void SaltarIntro()
    {
        TerminarIntro();
        Callar();
        pendiente = "sala1";
        tTitulo = 4.5f;
    }

    void Cinematica()
    {
        float dt = Time.deltaTime;
        tIntro += dt; tParte += dt;
        if (parte < 0 ? tIntro > 1.8f : tParte > largoFrase + 0.45f)
        {
            if (parte == 4) { SaltarIntro(); return; }
            parte++; tParte = 0;
            DecirVoz("intro" + (parte + 1));
        }
        int n = sala.celdas;
        float ultimo = CentroX(n - 1), medio = ultimo / 2;
        // Las luces arrancan apagadas y prenden a tirones
        for (int i = 0; i < luces.Count; i++)
        {
            float desde = 0.8f + i * 0.35f;
            luces[i].enabled = tIntro > desde + 0.7f || (tIntro > desde && Mathf.Repeat(tIntro * 9, 1) > 0.5f);
        }
        for (int i = 0; i < presos.Count; i++)
        {
            float k = Mathf.Clamp(tIntro - 4.5f - i * 0.5f, 0, 1) + Mathf.Clamp01((tIntro - 8.5f - i * 0.4f) / 1.1f) + Mathf.Clamp01((tIntro - 9.8f - i * 0.4f) / 1.1f);
            float reja = parte >= 3 ? Mathf.Clamp01(parte > 3 ? 1 : tParte - i * 0.3f) : 0;
            float mirada = k < 1 || parte >= 3 ? 0 : Mathf.Sin(tIntro * 1.7f + i * 2) * 55;
            Pose(presos[i], k, reja, mirada);
            // Al final van a la reja
            if (reja > 0) presos[i].raiz.rotation = Quaternion.Slerp(presos[i].raiz.rotation, Quaternion.Euler(0, i == n - 1 ? -90 : 90, 0), 4 * dt);
            if (reja > 0) presos[i].raiz.position = Vector3.MoveTowards(presos[i].raiz.position, new Vector3(CentroX(i) + (i == n - 1 ? -1.9f : 1.9f), 0, -1.1f), 1.6f * dt);
        }
        float u = tParte / Mathf.Max(1, largoFrase);
        Vector3 desdeCam, mira;
        if (parte <= 0)
        {
            desdeCam = Vector3.Lerp(new Vector3(1.6f, 0.55f, 1.3f), new Vector3(1.1f, 1.0f, 0.9f), tIntro / 7);
            mira = new Vector3(0.1f, Mathf.Lerp(0.15f, 0.6f, Mathf.Clamp01(tIntro - 4.5f)), -0.8f);
        }
        else if (parte == 1)
        {
            float x = Mathf.Lerp(0, ultimo, u);
            desdeCam = new Vector3(x - 0.9f, 1.55f, 2.3f);
            mira = new Vector3(x + 0.4f, 0.9f, -0.8f);
        }
        else if (parte == 2 || (parte == 4 && u < 0.65f))
        {
            desdeCam = Estudio + new Vector3(0, -0.08f, Mathf.Lerp(-1.75f, -1.15f, u));
            mira = Estudio + new Vector3(0, -0.04f, 0);
        }
        else if (parte == 3)
        {
            desdeCam = new Vector3(Mathf.Lerp(-1.9f, -1.2f, u), 2.85f, -2.6f);
            mira = new Vector3(medio + 1, 0.6f, 0.6f);
        }
        else
        {
            // El reloj
            desdeCam = new Vector3(-1.0f, 2.1f, Mathf.Lerp(0.4f, 1.6f, (u - 0.65f) * 3));
            mira = new Vector3(-1.55f, 2.55f, Fondo);
        }
        cam.transform.position = desdeCam;
        cam.transform.LookAt(mira);
        filtro.material.SetFloat("_Rojo", 0);
        if (tIntro > 1.2f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return))) SaltarIntro();
    }

    void DibujarCine()
    {
        // Franjas de pelicula y subtitulos
        if (intro)
        {
            Caja(new Rect(0, 0, W, 78), Color.black);
            Caja(new Rect(0, H - 78, W, 78), Color.black);
            if (tIntro < 1.5f) Caja(new Rect(0, 0, W, H), new Color(0, 0, 0, 1 - tIntro / 1.5f));
            if (GUI.Button(new Rect(W - 190, 14, 160, 50), "SALTAR", eBoton) && tIntro > 1) SaltarIntro();
        }
        if (HablandoEl && !pausa && !teclado && !chat)
        {
            float y = intro ? H - 76 : H - 180;
            if (!intro) Caja(new Rect(W / 2 - 430, y + 6, 860, 62), new Color(0, 0, 0, 0.6f));
            var e = new GUIStyle(eTexto) { fontSize = 23 };
            e.normal.textColor = new Color(0.95f, 0.88f, 0.6f);
            GUI.Label(new Rect(W / 2 - 420, y, 840, 74), frase, e);
        }
    }
}
