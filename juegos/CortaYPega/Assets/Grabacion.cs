using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Fase de grabar: paseas por la isla y sacas videos, fotos y audios
public partial class Juego
{
    class Andante { public Jugador j; public Muneco m; public Vector3 pos; public float ry, hasta; public int anim; }
    Andante yoVivo; readonly List<Andante> otros = new List<Andante>();
    readonly List<Recurso> mios = new List<Recurso>();
    readonly Dictionary<string, RenderTexture> miniaturas = new Dictionary<string, RenderTexture>();
    List<short> video; float videoInicio; Recurso mezcla; float mezclaInicio;
    float yaw, pitch = 18, dist = 9, salto, envioPos; int modoCam, emote;
    Vector3 camPos, camMira; bool arrastrando; float destello;
    Texture2D mapaTex;
    Vector3 dron; bool modoFoto; float limpioDesde;
    const int CamDron = 3, CamTripode = 4, CamPrimera = 5;
    static readonly int[] OrdenCamaras = { 0, CamPrimera, 1, 2, CamDron, CamTripode };
    // mientras se graba video o se encuadra una foto, en pantalla solo quedan los emotes
    bool Limpio => pantalla == P.Grabar && (video != null || modoFoto);
    // un muneco pegado a la lente (la primera persona) no se dibuja
    static bool TapaLente(Vector3 lente, Vector3 pies) => lente.y > .8f && lente.y < 3.2f && new Vector2(lente.x - pies.x, lente.z - pies.z).magnitude < .9f;
    static readonly string[] Camaras = { "Detrás", "Selfie", "Primer plano", "Dron", "Trípode", "1ª persona" };

    int Cuantos(int tipo) => mios.Count(r => r.tipo == tipo);
    int Meta(int tipo) => tipo == 0 ? E.cfg.videos : tipo == 1 ? E.cfg.fotos : E.cfg.audios;

    void EmpezarGrabacion()
    {
        pantalla = P.Grabar;
        mios.Clear(); video = null; mezcla = null; emote = 0; modoCam = 0; dist = 9; pitch = 18; yaw = 0; modoFoto = false;
        foreach (Transform h in vivosRaiz) h.gameObject.SetActive(false);
        vivosRaiz.gameObject.SetActive(true);
        otros.Clear(); remotos.Clear();
        int n = E.jugadores.Count;
        for (int i = 0; i < n; i++)
        {
            var j = E.jugadores[i];
            var a = new Andante { j = j, m = CrearMuneco(j, vivosRaiz, 0), pos = new Vector3((i - (n - 1) / 2f) * 2.2f, 0, 9), ry = 180 };
            if (j.id == Turno.id) yoVivo = a; else otros.Add(a);
        }
        camPos = yoVivo.pos + new Vector3(0, 4, -9); camMira = yoVivo.pos;
        if (mapaTex == null) CrearMapaAereo();
    }

    void TerminarGrabacion()
    {
        if (yoVivo == null) return;
        Destroy(yoVivo.m.raiz);
        foreach (var o in otros) Destroy(o.m.raiz);
        yoVivo = null; otros.Clear(); video = null; mezcla = null; modoFoto = false;
    }

    void FinGrabacion()
    {
        CortarVideo(); CortarMezcla();
        if (Grabando) Guardar(PararMic());
        Entregar(Turno.id, "", new List<Recurso>(mios));
    }

    // mapa dibujado: mar, arena, pasto, caminos y construcciones
    void CrearMapaAereo()
    {
        const int N = 256;
        float total = Radio + 6;
        mapaTex = Pintar(N, N, (px, py) =>
        {
            var p = new Vector2((px + .5f) / N * 2 - 1, (py + .5f) / N * 2 - 1) * total;
            float r = p.magnitude;
            if (r > 79) return Forma.Hex(r < 81 ? 0xbdefff : 0x2fb2e8);
            var c = Forma.Hex(r > 57.5f ? 0xffe29a : 0x8fdc62);
            if (r < 15) c = Forma.Hex(r > 13.6f ? 0xe4b87f : 0xf6d7a8);
            for (int i = 1; i < Puntos.Length; i++)
            {
                var q = new Vector2(Puntos[i].x, Puntos[i].z);
                float k = Mathf.Clamp01(Vector2.Dot(p, q) / q.sqrMagnitude);
                if ((p - q * k).magnitude < 2) c = Forma.Hex(0xf6d7a8);
            }
            foreach (var s in solidos)
            {
                float d = Vector2.Distance(p, new Vector2(s.x, s.y));
                if (s.z >= 1.5f && d < s.z) c = Forma.Hex(d > s.z - 1 ? 0x2a1433 : s.z > 5 ? 0xc98ad8 : s.z > 4 ? 0x58d6f7 : 0xff8a7a);
                else if (s.z < 1.5f && s.z > .5f && d < s.z + .7f) c = Forma.Hex(0x3f9b4f);
            }
            return c;
        });
    }

    void Teletransportar(Vector3 p)
    {
        if (yoVivo == null) return;
        yoVivo.pos = p + new Vector3(0, 0, -.5f);
        Empujar(ref yoVivo.pos);
        camPos = yoVivo.pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 4, -9); camMira = yoVivo.pos;
        dron = yoVivo.pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 9, -12);
        if (modoCam == CamDron) camPos = dron;
    }

    void PonerCamara(int modo)
    {
        if (modo == CamDron)
        {
            dron = yoVivo.pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 11, -14); pitch = 35;
        }
        else if (modo == CamPrimera) pitch = 0;
        else if (modoCam == CamDron || modoCam == CamPrimera) pitch = 18;
        modoCam = modo;
    }
    void SiguienteCamara() => PonerCamara(OrdenCamaras[(Array.IndexOf(OrdenCamaras, modoCam) + 1) % OrdenCamaras.Length]);

    void Empujar(ref Vector3 p)
    {
        foreach (var s in solidos)
        {
            var d = new Vector2(p.x - s.x, p.z - s.y);
            float min = s.z + .6f, m = d.magnitude;
            if (m < min && m > .001f) { d *= min / m; p.x = s.x + d.x; p.z = s.y + d.y; }
        }
        float r = new Vector2(p.x, p.z).magnitude;
        if (r > Radio) { p.x *= Radio / r; p.z *= Radio / r; }
    }

    // acerca la camara si se meteria dentro de una construccion o un arbol
    Vector3 SinAtravesar(Vector3 de, Vector3 a)
    {
        var bueno = de;
        for (int i = 1; i <= 24; i++)
        {
            var p = Vector3.Lerp(de, a, i / 24f);
            if (p.y < 6)
                foreach (var s in solidos)
                    if (s.z > .5f && new Vector2(p.x - s.x, p.z - s.y).magnitude < s.z) return i > 6 ? bueno : Vector3.Lerp(de, a, .25f) + Vector3.up * 1.5f;
            bueno = p;
        }
        return a;
    }

    List<short> Cuadro(List<short> l)
    {
        void S(float v) => l.Add((short)Mathf.Clamp(v * 100, -32000, 32000));
        S(camPos.x); S(camPos.y); S(camPos.z); S(camMira.x); S(camMira.y); S(camMira.z);
        foreach (var a in Todos()) { S(a.pos.x); S(a.pos.z); l.Add((short)Mathf.Repeat(a.ry, 360)); l.Add((short)a.anim); }
        return l;
    }
    IEnumerable<Andante> Todos() { yield return yoVivo; foreach (var o in otros) yield return o; }

    Recurso NuevoCon(int tipo, float dur, List<short> l) => new Recurso { id = NuevoId(), dueno = yoVivo.j.id, tipo = tipo, dur = dur, hora = E.cfg.hora, datos = Empaquetar(l), actores = Todos().Select(a => a.j.id).ToList() };

    bool Lleno(int tipo)
    {
        if (Cuantos(tipo) < Meta(tipo)) return false;
        Aviso("Ya tienes todos. Borra uno si quieres repetirlo."); return true;
    }

    void Guardar(Recurso r)
    {
        if (r == null) return;
        r.dueno = Turno.id;
        mios.Add(r); recursos[r.id] = r;
        if (r.tipo < 2)
        {
            var t = Lienzo(240, 135);
            reparto = E.jugadores;
            var p = new Proyecto(); p.escenas.Add(new Escena { rec = r.id, desde = r.tipo == 0 ? r.dur * .4f : 0, dur = 1 });
            Renderizar(p, 0, t);
            miniaturas[r.id] = t;
        }
    }

    void BotonVideo()
    {
        if (video != null) { CortarVideo(); return; }
        if (Lleno(0)) return;
        modoFoto = false; limpioDesde = Time.time;
        video = new List<short>(); videoInicio = Time.time; Sonar(efectos[1], .5f);
    }

    void CortarVideo()
    {
        if (video == null) return;
        int ancho = 6 + 4 * (1 + otros.Count), cuadros = video.Count / ancho;
        var l = video; video = null;
        if (cuadros > 5) Guardar(NuevoCon(0, cuadros / 15f, l));
    }

    void BotonFoto()
    {
        if (Lleno(1)) return;
        // el primer toque encuadra sin interfaz, el segundo saca la foto
        if (!modoFoto && video == null) { modoFoto = true; limpioDesde = Time.time; return; }
        modoFoto = false;
        Guardar(NuevoCon(1, Time.time % 100, Cuadro(new List<short>())));
        destello = 1; Sonar(efectos[5], .5f, 1.8f);
    }

    void BotonAudio()
    {
        if (Grabando) { Guardar(PararMic()); return; }
        if (mezcla != null) { Aviso("Termina primero la mezcla de efectos."); return; }
        if (Lleno(2)) return;
        if (!EmpezarMic(E.cfg.segundos)) Aviso("No encontré micrófono. Usa la mezcla de efectos.");
    }

    void BotonMezcla()
    {
        if (mezcla != null) { CortarMezcla(); return; }
        if (Grabando || Lleno(2)) return;
        mezcla = new Recurso { id = NuevoId(), tipo = 2 }; mezclaInicio = Time.time;
    }

    void TocarEfecto(int k)
    {
        Sonar(efectos[k]);
        if (mezcla != null) mezcla.toques.Add(new Toque { s = k, t = Time.time - mezclaInicio });
    }

    void CortarMezcla()
    {
        if (mezcla == null) return;
        var m = mezcla; mezcla = null;
        if (m.toques.Count == 0) return;
        m.dur = Mathf.Min(E.cfg.segundos, m.toques.Max(q => q.t + DurEfecto[q.s]));
        Guardar(m);
    }

    bool Tecla(KeyCode k) => GUIUtility.keyboardControl == 0 && Input.GetKey(k);

    void ActualizarGrabacion()
    {
        if (yoVivo == null) return;
        float dt = Mathf.Min(.05f, Time.deltaTime), t = Time.time;
        AplicarHora(E.cfg.hora); MoverIsla(t);
        vivosRaiz.gameObject.SetActive(true);

        if (Input.GetKeyDown(KeyCode.R)) BotonVideo();
        if (Input.GetKeyDown(KeyCode.F)) BotonFoto();
        if (Input.GetKeyDown(KeyCode.V)) BotonAudio();
        if (Input.GetKeyDown(KeyCode.C)) SiguienteCamara();
        if (Input.GetKeyDown(KeyCode.Escape)) modoFoto = false;
        if (modoFoto && Input.GetKeyDown(KeyCode.Return)) BotonFoto();
        bool vuela = modoCam == CamDron, primera = modoCam == CamPrimera;
        if (!vuela && Input.GetKeyDown(KeyCode.Space) && salto <= 0) salto = .7f;
        for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) emote = emote == i + 3 ? 0 : i + 3;

        if (Input.GetMouseButton(1) || arrastrando) { yaw += Input.GetAxisRaw("Mouse X") * 3.5f; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.5f, vuela || primera ? -60 : -5, vuela ? 89 : 75); }
        if (!vuela)
        {
            if (Tecla(KeyCode.Q)) yaw -= 90 * dt;
            if (Tecla(KeyCode.E)) yaw += 90 * dt;
            dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * .8f, 3.5f, 28);
        }

        var dir = Vector3.zero;
        if (Tecla(KeyCode.W) || Tecla(KeyCode.UpArrow)) dir.z++;
        if (Tecla(KeyCode.S) || Tecla(KeyCode.DownArrow)) dir.z--;
        if (Tecla(KeyCode.D) || Tecla(KeyCode.RightArrow)) dir.x++;
        if (Tecla(KeyCode.A) || Tecla(KeyCode.LeftArrow)) dir.x--;
        bool camina = Input.GetKey(KeyCode.LeftShift);
        if (vuela)
        {
            // con el dron las teclas mueven la camara y el personaje se queda donde esta
            var paso = Quaternion.Euler(0, yaw, 0) * dir.normalized;
            if (Tecla(KeyCode.Space) || Tecla(KeyCode.E)) paso.y += 1;
            if (Tecla(KeyCode.LeftControl) || Tecla(KeyCode.Q)) paso.y -= 1;
            dron += paso * (camina ? 28 : 12) * dt + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * Input.mouseScrollDelta.y * 1.5f;
            dron.y = Mathf.Clamp(dron.y, .8f, 45);
            float lejos = new Vector2(dron.x, dron.z).magnitude;
            if (lejos > Radio + 15) { dron.x *= (Radio + 15) / lejos; dron.z *= (Radio + 15) / lejos; }
            dir = Vector3.zero;
        }
        if (dir != Vector3.zero)
        {
            var mov = Quaternion.Euler(0, yaw, 0) * dir.normalized;
            yoVivo.pos += mov * (camina ? 4 : 9) * dt;
            yoVivo.ry = Mathf.MoveTowardsAngle(yoVivo.ry, Mathf.Atan2(mov.x, mov.z) * Mathf.Rad2Deg, 720 * dt);
            yoVivo.anim = camina ? 1 : 2; emote = 0;
        }
        else yoVivo.anim = emote;
        if (salto > 0) { salto -= dt; yoVivo.anim = 3; }
        if (primera) yoVivo.ry = yaw;
        Empujar(ref yoVivo.pos);

        foreach (var o in otros)
        {
            MsgPos r;
            if (EnLinea) { if (remotos.TryGetValue(o.j.id, out r)) { o.pos = Vector3.Lerp(o.pos, new Vector3(r.x, 0, r.z), 10 * dt); o.ry = r.ry; o.anim = r.anim; } }
            else
            {
                if (t > o.hasta) { o.hasta = t + UnityEngine.Random.Range(2f, 6f); o.anim = new[] { 0, 1, 1, 4, 5, 9 }[UnityEngine.Random.Range(0, 6)]; o.ry = UnityEngine.Random.Range(0, 360); }
                if (o.anim == 1) { o.pos += Quaternion.Euler(0, o.ry, 0) * Vector3.forward * 2 * dt; Empujar(ref o.pos); }
            }
        }
        if (EnLinea && t - envioPos > .12f)
        {
            envioPos = t;
            var msg = "P|" + JsonUtility.ToJson(new MsgPos { id = yoVivo.j.id, x = yoVivo.pos.x, z = yoVivo.pos.z, ry = yoVivo.ry, anim = yoVivo.anim });
            Mandar(msg);
        }
        foreach (var a in Todos())
        {
            a.m.raiz.SetActive(true);
            a.m.raiz.transform.position = a.pos; a.m.raiz.transform.rotation = Quaternion.Euler(0, a.ry, 0);
            Posar(a.m, a.anim, t);
        }

        var cabeza = yoVivo.pos + Vector3.up * 1.8f;
        if (primera)
        {
            camPos = yoVivo.pos + Vector3.up * 1.9f;
            camMira = camPos + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * 6;
        }
        else if (vuela)
        {
            camPos = Vector3.Lerp(camPos, dron, 1 - Mathf.Exp(-10 * dt));
            camMira = camPos + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * 8;
        }
        else if (modoCam != CamTripode)
        {
            Vector3 desde;
            if (modoCam == 1) desde = cabeza + Quaternion.Euler(-pitch * .3f, yoVivo.ry, 0) * new Vector3(0, .2f, dist * .65f);
            else if (modoCam == 2) desde = cabeza + Quaternion.Euler(pitch * .5f, yaw, 0) * new Vector3(0, 0, -4);
            else desde = cabeza + Quaternion.Euler(pitch, yaw, 0) * new Vector3(0, 0, -dist);
            if (desde.y < .4f) desde.y = .4f;
            desde = SinAtravesar(cabeza, desde);
            float k = 1 - Mathf.Exp(-12 * dt);
            camPos = Vector3.Lerp(camPos, desde, k); camMira = Vector3.Lerp(camMira, cabeza, k);
        }
        else camMira = Vector3.Lerp(camMira, cabeza, 1 - Mathf.Exp(-8 * dt));
        principal.transform.position = camPos; principal.transform.LookAt(camMira);
        foreach (var a in Todos()) a.m.raiz.SetActive(!TapaLente(camPos, a.pos));

        if (video != null)
        {
            int ancho = 6 + 4 * (1 + otros.Count);
            while (video.Count / ancho < (t - videoInicio) * 15 && video.Count / ancho < E.cfg.segundos * 15) Cuadro(video);
            if (t - videoInicio >= E.cfg.segundos) CortarVideo();
        }
        if (Grabando && Time.realtimeSinceStartup - micInicio >= E.cfg.segundos) Guardar(PararMic());
        if (mezcla != null && t - mezclaInicio >= E.cfg.segundos) CortarMezcla();
        destello = Mathf.Max(0, destello - dt * 4);
    }
}
