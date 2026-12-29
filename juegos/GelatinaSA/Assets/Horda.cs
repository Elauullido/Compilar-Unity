using System;
using System.Collections.Generic;
using UnityEngine;

// Hordas cada 5 dias, vida de los jugadores, vendas, caras de las gelatinas y fusiones
public partial class Juego
{
    const int CadaHorda = 5;
    const float AvisoHorda = 5;
    // Tiempo restante con el que empiezan a atacar; -1 mientras espera a que salgan de la puerta
    float hordaDesde = -1;
    bool patioVisitado;
    bool DiaDeHorda => fase == Jugando_ && ronda % CadaHorda == 0;
    bool EnHorda => DiaDeHorda && hordaDesde >= 0 && resta <= hordaDesde;

    void PrepararHorda()
    {
        patioVisitado = false;
        int puerta = PuertaActiva;
        bool seAbreHoy = puerta >= 0 && ronda == 10 * (puerta + 1);
        hordaDesde = ronda % CadaHorda != 0 || seAbreHoy ? -1 : resta - AvisoHorda;
    }

    // Anfitrion: el dia que se abre una puerta, la horda espera a que vuelvan del patio
    void VigilarHorda()
    {
        if (!DiaDeHorda || hordaDesde >= 0) return;
        bool alguienDentro = false;
        foreach (var j in Todos()) if (j.pos.x < -300) alguienDentro = true;
        if (alguienDentro) patioVisitado = true;
        // Si nadie entra, igual llega en el ultimo tramo del dia
        else if (patioVisitado || resta < 45) hordaDesde = resta - AvisoHorda;
    }
    float VidaMax => 100 + 25 * N("salud");
    float golpeado = -10;

    float VidaMaxDe(Jugador j) => 100 + 25 * (j == yo ? porId["salud"].nivel : j.Nivel("salud"));

    void CurarATodos()
    {
        yo.vida = VidaMaxDe(yo);
        foreach (var j in otros.Values) j.vida = VidaMaxDe(j);
    }

    void Salud(float dt)
    {
        if (EnHorda) return;
        yo.vida = Mathf.Min(VidaMaxDe(yo), yo.vida + 2 * dt);
        foreach (var j in otros.Values) j.vida = Mathf.Min(VidaMaxDe(j), j.vida + 2 * dt);
    }

    // El jugador de la nave mas cercano a una gelatina
    Jugador Cercano(Vector3 p, float alcance)
    {
        Jugador mejor = null;
        foreach (var j in Todos())
        {
            if (j.pos.x < -100 || j.pos.x > 100) continue;
            float d = Plano(j.pos, p);
            if (d < alcance) { alcance = d; mejor = j; }
        }
        return mejor;
    }

    IEnumerable<Jugador> Todos()
    {
        yield return yo;
        foreach (var j in otros.Values) yield return j;
    }

    void Morder(Jugador j)
    {
        // Por muchas que sean, solo una muerde a la vez
        if (Time.time < j.tDano) return;
        j.tDano = Time.time + 0.8f;
        float dano = 5 + ronda * 0.2f;
        if ((j == yo ? porId["escudo"].nivel : j.Nivel("escudo")) > 0) dano *= 0.5f;
        j.vida -= dano;
        if (j == yo) Ay();
        if (j.vida > 0) return;
        // Te desmayas: se te cae la mochila y vuelves a la entrada
        SoltarCarga(j);
        j.vida = VidaMaxDe(j);
        Evento("k " + j.id);
        if (j == yo) Desmayo();
        Anunciar("¡" + (red == null ? "Las gelatinas te tumbaron" : j.nombre + " se desmayó") + "! Se cayó la mochila");
    }

    void Ay()
    {
        golpeado = Time.time;
        temblor = Mathf.Max(temblor, 0.25f);
        Sonar(sZap, 0.5f, 0.6f);
    }

    void Desmayo()
    {
        yo.pos = new Vector3(0, 0, 2.2f);
        yo.giro = 0;
        golpeado = Time.time + 0.6f;
    }

    void SoltarCarga(Jugador j)
    {
        foreach (var c in j.carga)
        {
            CancelarVuelo(c.t);
            c.t.gameObject.SetActive(true);
            c.t.localScale = Vector3.one;
            c.t.position = EnSuelo(j.pos + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0, UnityEngine.Random.Range(-1.5f, 1.5f))) + Vector3.up * (c.cubo ? 0.05f : 0);
            c.t.rotation = Quaternion.identity;
            c.reservada = false;
            suelo.Add(c);
        }
        j.carga.Clear();
    }

    // ---------- Vendas ----------
    void UsarVendas()
    {
        if (fase != Jugando_ || porId["vendas"].nivel <= 0 || yo.vida >= VidaMax - 1) return;
        Sonar(sExito, 0.5f, 1.6f);
        if (esInvitado) red.Todos("E");
        else Vendar(yo);
    }

    void Vendar(Jugador j)
    {
        var u = porId["vendas"];
        int quedan = j == yo ? u.nivel : j.Nivel("vendas");
        if (quedan <= 0) return;
        if (j == yo) u.nivel--;
        else j.niveles["vendas"] = quedan - 1;
        j.vida = Mathf.Min(VidaMaxDe(j), j.vida + 50);
    }

    // ---------- Guante magnetico (del comerciante) ----------
    float tGuante;
    void Guantes(float dt)
    {
        tGuante += dt;
        if (tGuante < 0.4f) return;
        tGuante = 0;
        foreach (var j in Todos())
        {
            if ((j == yo ? porId["guante"].nivel : j.Nivel("guante")) == 0) continue;
            actual = j;
            if (j.carga.Count < Capacidad)
                for (int i = suelo.Count - 1; i >= 0; i--)
                    if (!suelo[i].reservada && Plano(suelo[i].t.position, j.pos) < 2.4f) { AMochila(j, suelo[i]); break; }
            actual = null;
        }
    }

    // ---------- Caras ----------
    // 0 contenta, 1 triste, 2 sorprendida, 3 enojada
    void CrearCaras(Transform cuerpo, float ojoY, float ojoZ, bool boca)
    {
        float by = ojoY - 0.23f, bz = ojoZ - 0.13f;
        for (int a = 0; a < 4; a++)
        {
            var g = Grupo("Cara" + a, Vector3.zero, cuerpo);
            g.localPosition = Vector3.zero;
            if (boca && a < 2)
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * 0.033f, curva = i * i * 0.008f;
                    Bola(Negro, new Vector3(x, by + (a == 0 ? curva - 0.04f : -curva + 0.03f), bz), Vector3.one * 0.043f, g);
                }
            if (boca && a == 2) Bola(Negro, new Vector3(0, by - 0.01f, bz), new Vector3(0.13f, 0.16f, 0.07f), g);
            if (boca && a == 3)
            {
                Caja(Negro, new Vector3(0, by - 0.01f, bz), new Vector3(0.27f, 0.13f, 0.06f), g, 0.025f);
                for (int i = -1; i <= 1; i++)
                {
                    Caja(Blanco, new Vector3(i * 0.075f, by + 0.035f, bz - 0.035f), new Vector3(0.045f, 0.045f, 0.02f), g, 0);
                    Caja(Blanco, new Vector3(i * 0.075f, by - 0.052f, bz - 0.035f), new Vector3(0.045f, 0.04f, 0.02f), g, 0);
                }
            }
            if (a > 0)
                foreach (float s in new[] { -1f, 1f })
                {
                    float alto = ojoY + (a == 2 ? 0.24f : a == 3 ? 0.12f : 0.19f);
                    var ceja = Caja(a == 3 ? Mat(Hex(0x8c0d0d)) : Negro, new Vector3(s * 0.2f, alto, ojoZ - 0.12f), new Vector3(0.22f, a == 3 ? 0.075f : 0.045f, 0.06f), g, 0.015f);
                    ceja.localRotation = Rot(0, 0, a == 3 ? s * 26 : a == 1 ? -s * 20 : 0);
                }
            g.gameObject.SetActive(a == 0);
        }
    }

    void PonerCara(Bicho b, int animo)
    {
        if (b.animo == animo) return;
        b.animo = animo;
        for (int a = 0; a < 4; a++)
        {
            var g = b.cuerpo.Find("Cara" + a);
            if (g != null) g.gameObject.SetActive(a == animo);
        }
        var pupilas = b.cuerpo.Find("Pupilas");
        if (pupilas == null) return;
        foreach (Transform p in pupilas) p.localScale = animo == 2 ? new Vector3(0.085f, 0.1f, 0.07f) : new Vector3(0.14f, 0.18f, 0.07f);
    }

    // ---------- Fusion: a veces una busca a otra igual y se juntan ----------
    void Fusionar(Bicho b)
    {
        b.fusion = true;
        b.max *= 3;
        b.hp *= 3;
        b.t.localScale *= 1.45f;
    }

    void Fusiones()
    {
        for (int i = bichos.Count - 1; i >= 0; i--)
        {
            if (i >= bichos.Count) continue;
            var b = bichos[i];
            if (!b.busca) continue;
            if (b.pareja == null || !bichos.Contains(b.pareja) || b.pareja.fusion)
            {
                b.pareja = null;
                float mejor = 999;
                foreach (var o in bichos)
                {
                    float d = Plano(o.t.position, b.t.position);
                    if (o != b && o.tipo == b.tipo && !o.fusion && !o.busca && o.oro == b.oro && d < mejor) { mejor = d; b.pareja = o; }
                }
                continue;
            }
            if (Plano(b.pareja.t.position, b.t.position) > 1.3f) continue;
            var p = b.pareja;
            bichos.RemoveAt(i);
            Salpicar(b);
            Fusionar(p);
            carteles.Add(new Cartel { p = p.t.position + Vector3.up * 1.4f, s = "¡SE JUNTARON!", c = new Color(1, 0.6f, 0.9f), t = 1.2f });
        }
    }

    // ---------- Movimiento de las gelatinas ----------
    void AnimarBichos(float dt)
    {
        bool horda = EnHorda;
        foreach (var b in bichos)
        {
            float antes = b.salto;
            b.salto += dt * (horda ? 5f : 3.2f);
            if (b.salto > Mathf.PI * 2) b.salto -= Mathf.PI * 2;
            Jugador presa = horda && !esInvitado ? Cercano(b.t.position, 30) : null;
            // Al aterrizar decide a donde va y gira la cabeza antes de saltar
            if (!esInvitado && antes < Mathf.PI && b.salto >= Mathf.PI)
            {
                if (presa != null) b.meta = EnSuelo(Vector3.MoveTowards(b.t.position, presa.pos, 3));
                else if (b.pareja != null) b.meta = EnSuelo(Vector3.MoveTowards(b.t.position, b.pareja.t.position, 3));
                else b.meta = EnSuelo(Paseo(b.t.position));
            }
            float h = Mathf.Max(0, Mathf.Sin(b.salto));
            if (esInvitado) b.t.position = Vector3.Lerp(b.desde, b.meta, Tramo(b.tMeta));
            else
            {
                if (!Atraer(b, dt) && h > 0 && (presa == null || Plano(b.t.position, presa.pos) > 0.9f))
                    b.t.position = Vector3.MoveTowards(b.t.position, b.meta, dt * (presa != null ? 3.6f : b.pareja != null ? 2.4f : 1.1f));
                if (presa != null && Plano(b.t.position, presa.pos) < 1.3f && Time.time >= b.tMuerde) { b.tMuerde = Time.time + 1.4f; Morder(presa); }
                // Mira a donde va a saltar; quieta, mira al jugador
                var d = b.meta - b.t.position; d.y = 0;
                if (d.magnitude < 0.3f) { d = yo.pos - b.t.position; d.y = 0; }
                if (presa != null) { d = presa.pos - b.t.position; d.y = 0; }
                if (d.sqrMagnitude > 0.01f) b.yaw = Quaternion.LookRotation(-d).eulerAngles.y;
            }
            Nivelar(b.t);
            b.t.rotation = Quaternion.Slerp(b.t.rotation, Quaternion.Euler(0, b.yaw, 0), dt * 7);
            b.dolor = Mathf.Max(0, b.dolor - dt * 4);
            b.cuerpo.localPosition = new Vector3(0, h * 0.4f, 0);
            float k = b.dolor * 0.4f + (h > 0 ? -h * 0.12f : Mathf.Sin(b.salto * 4) * 0.035f);
            b.cuerpo.localScale = new Vector3(1 + k, 1 - k, 1 + k);
            PonerCara(b, horda ? 3 : b.dolor > 0.15f ? 2 : b.hp < b.max * 0.6 ? 1 : 0);
        }
        if (!esInvitado && fase == Jugando_) Fusiones();
    }
}
