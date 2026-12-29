using System;
using System.Collections.Generic;
using UnityEngine;

// Cada 10 dias se abre una puerta lateral a un patio con una mision.
// Hay 5 dias para cumplirla; si no, cada jugador pierde la mitad de su plata.
public partial class Juego
{
    static readonly Vector3 PatioCentro = new Vector3(-400, 0, 0);
    const float Celda = 1.7f;
    static readonly string[] NombrePatio = { "El laberinto", "Las 8 estrellas", "La secuencia de colores", "El laberinto gigante" };
    static readonly string[] Encargo = { "Cruza el laberinto y abre el cofre", "Junta las 8 estrellas", "Mira la secuencia y repítela en los pedestales", "Cruza el laberinto gigante y abre el cofre" };
    static readonly string[] ColorNombre = { "ROJO", "AZUL", "VERDE", "AMARILLO" };
    static readonly int[] ColorPedestal = { 0xff3b3b, 0x2f8bff, 0x35d13a, 0xffd21f };

    int patiosHechos, patiosFallados;
    bool enPatio;
    int patioAbierto = -1, puertaDibujada = -1;
    Vector3 posAntesPatio;
    float giroAntesPatio;
    Transform patioRaiz, cofre;
    bool[,] muro;
    int anchoM, altoM;
    readonly List<Transform> estrellas = new List<Transform>();
    readonly Transform[] pedestales = new Transform[4];
    Transform botonSecuencia, luzSecuencia;
    readonly int[] secuencia = new int[5];
    int pasoSecuencia, ayudaEstrellas;
    float mostrandoDesde = -100;

    // La puerta activa: la mas antigua que no se haya cumplido ni fallado
    int PuertaActiva
    {
        get
        {
            for (int k = 0; k < 4; k++)
                if (ronda >= 10 * (k + 1) && ((patiosHechos | patiosFallados) & (1 << k)) == 0) return k;
            return -1;
        }
    }
    int PlazoPatio(int k) => 10 * (k + 1) + 4;

    float LadoPuerta(int k) => k % 2 == 0 ? 1 : -1;
    float ZLado(int k)
    {
        if (k == 0) return Mathf.Min(14, Largo - 3);
        if (k % 2 == 1) return Largo >= 36 ? 32 : Mathf.Min(17.5f, Largo - 2);
        return Largo >= 36 ? 31.5f : 14;
    }
    Vector3 PosPuertaPatio(int k) => new Vector3(LadoPuerta(k) * (Ancho / 2 - 0.7f), 0, ZLado(k));
    bool JuntoAPuerta(float s, float z)
    {
        int k = PuertaActiva;
        return k >= 0 && s * LadoPuerta(k) > 0 && Mathf.Abs(z - ZLado(k)) < 3;
    }

    // Al terminar el dia: si vencio el plazo, se paga la multa
    string avisoPatio = "";
    void RevisarPatios(int rondaTerminada)
    {
        avisoPatio = "";
        for (int k = 0; k < 4; k++)
        {
            if (((patiosHechos | patiosFallados) & (1 << k)) != 0 || rondaTerminada != PlazoPatio(k)) continue;
            patiosFallados |= 1 << k;
            foreach (var j in Todos()) j.dinero = Math.Floor(j.dinero / 2);
            avisoPatio = "No cumpliste la misión de la puerta: se llevaron la mitad del dinero";
            Anunciar(avisoPatio);
        }
    }

    double PremioPatio(int k) => Math.Round(Cuota * 0.6);

    // Anfitrion: alguien cumplio la mision
    void CumplirPatio(int k)
    {
        if (k != PuertaActiva || fase != Jugando_) return;
        patiosHechos |= 1 << k;
        double premio = PremioPatio(k);
        foreach (var j in Todos()) j.dinero += premio;
        Sonar(sExito, 1, 1);
        Anunciar("¡Misión cumplida! +$" + Num(premio) + " para cada uno");
    }

    void TerminarMision()
    {
        int k = patioAbierto;
        if (esInvitado) red.Todos("M " + k);
        else CumplirPatio(k);
        Transicion("¡Misión cumplida!", SalirPatio);
    }

    void AnimarPuertas(float dt)
    {
        int k = PuertaActiva;
        if (k != puertaDibujada && sala != null)
        {
            puertaDibujada = k;
            ConstruirSala();
            if (k >= 0 && fase == Jugando_) Avisar("¡Se abrió una puerta " + (LadoPuerta(k) > 0 ? "a la derecha" : "a la izquierda") + "! Tienes hasta el día " + PlazoPatio(k));
        }
        if (!enPatio) return;
        if (k != patioAbierto) { SalirPatio(); return; }
        for (int i = estrellas.Count - 1; i >= 0; i--)
        {
            var e = estrellas[i];
            e.Rotate(0, 120 * dt, 0);
            if (Plano(e.position, yo.pos) > 1.1f) continue;
            estrellas.RemoveAt(i);
            Destroy(e.gameObject);
            ayudaEstrellas++;
            Sonar(sMoneda, 0.6f, 1 + ayudaEstrellas * 0.06f);
            if (estrellas.Count == 0) { TerminarMision(); return; }
        }
        if (luzSecuencia != null)
        {
            float t = Time.time - mostrandoDesde;
            int i = (int)(t / 0.8f);
            bool prendida = t >= 0 && i < secuencia.Length && t % 0.8f < 0.55f;
            luzSecuencia.gameObject.SetActive(prendida);
            if (prendida) luzSecuencia.GetComponent<Renderer>().sharedMaterial = Brillante(Hex(ColorPedestal[secuencia[i]]), 1.4f);
        }
    }

    // ---------- El patio ----------
    Vector3 PosCelda(int x, int z) => PatioCentro + new Vector3((x - anchoM / 2) * Celda, 0, z * Celda);

    // Laberinto con un solo camino (mas algunas aberturas); la misma semilla da el mismo en todas las pantallas
    void GenerarMuros(int cx, int cz, int semilla, int aberturas)
    {
        anchoM = cx * 2 + 1;
        altoM = cz * 2 + 1;
        muro = new bool[anchoM, altoM];
        for (int x = 0; x < anchoM; x++) for (int z = 0; z < altoM; z++) muro[x, z] = true;
        var azar = new System.Random(semilla);
        var pila = new Stack<(int x, int z)>();
        pila.Push((cx | 1, 1));
        muro[cx | 1, 1] = false;
        int[] dx = { 2, -2, 0, 0 }, dz = { 0, 0, 2, -2 };
        while (pila.Count > 0)
        {
            var p = pila.Peek();
            var libres = new List<int>();
            for (int d = 0; d < 4; d++)
            {
                int x = p.x + dx[d], z = p.z + dz[d];
                if (x > 0 && z > 0 && x < anchoM - 1 && z < altoM - 1 && muro[x, z]) libres.Add(d);
            }
            if (libres.Count == 0) { pila.Pop(); continue; }
            int r = libres[azar.Next(libres.Count)];
            muro[p.x + dx[r] / 2, p.z + dz[r] / 2] = false;
            muro[p.x + dx[r], p.z + dz[r]] = false;
            pila.Push((p.x + dx[r], p.z + dz[r]));
        }
        for (int i = 0; i < aberturas; i++) muro[1 + azar.Next(anchoM - 2), 1 + azar.Next(altoM - 2)] = false;
    }

    void CrearPatio(int k)
    {
        if (patioRaiz != null) Destroy(patioRaiz.gameObject);
        patioRaiz = Grupo("Patio", PatioCentro);
        estrellas.Clear();
        cofre = null; botonSecuencia = null; luzSecuencia = null;
        ayudaEstrellas = 0;
        pasoSecuencia = 0;
        if (k == 0) GenerarMuros(5, 6, 101, 0);
        else if (k == 1) GenerarMuros(6, 6, 202, 25);
        else if (k == 2) { GenerarMuros(4, 4, 303, 0); for (int x = 1; x < anchoM - 1; x++) for (int z = 1; z < altoM - 1; z++) muro[x, z] = false; }
        else GenerarMuros(8, 10, 404, 2);

        var pasto = Mat(Hex(0x6cbf4a), Tex.Piedra, 0.05f);
        var seto = Mat(Hex(k == 3 ? 0x7a5c48 : 0x2f7d46), k == 3 ? Tex.Ladrillo : Tex.Piedra, 0.05f);
        float w = anchoM * Celda, d = altoM * Celda;
        Caja(pasto, new Vector3(0, -0.3f, d / 2 - Celda / 2), new Vector3(w + 8, 0.6f, d + 8), patioRaiz, 0, 0.3f);
        for (int x = 0; x < anchoM; x++)
            for (int z = 0; z < altoM; z++)
                if (muro[x, z]) Caja(seto, new Vector3((x - anchoM / 2) * Celda, 1.2f, z * Celda), new Vector3(Celda, 2.4f, Celda), patioRaiz, 0.08f, 0.6f);
        for (int i = 0; i < 16; i++) Arbol(patioRaiz, new Vector3((i % 2 == 0 ? -1 : 1) * (w / 2 + 2.5f), 0, i / 2 * d / 8), 1.1f);
        StaticBatchingUtility.Combine(patioRaiz.gameObject);

        if (k == 0 || k == 3)
        {
            // El cofre va en el rincon mas lejano
            cofre = Grupo("Cofre", PosCelda(anchoM - 2, altoM - 2) - PatioCentro, patioRaiz);
            Caja(Madera, new Vector3(0, 0.35f, 0), new Vector3(1f, 0.6f, 0.65f), cofre, 0.08f, 1);
            Caja(Oro, new Vector3(0, 0.72f, 0), new Vector3(1.05f, 0.18f, 0.7f), cofre, 0.08f, 1);
            Bola(Brillante(Hex(0xffd23c), 1.5f), new Vector3(0, 2.8f, 0), Vector3.one * 0.35f, cofre);
        }
        else if (k == 1)
        {
            var azar = new System.Random(77);
            var usadas = new HashSet<int>();
            while (estrellas.Count < 8)
            {
                int x = 1 + azar.Next(anchoM - 2), z = 3 + azar.Next(altoM - 4);
                if (muro[x, z] || !usadas.Add(x * 100 + z)) continue;
                var e = Grupo("Estrella", PosCelda(x, z) - PatioCentro, patioRaiz);
                var oro = Brillante(Hex(0xffd23c), 1.3f);
                Bola(oro, new Vector3(0, 1.1f, 0), Vector3.one * 0.3f, e);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2 / 5;
                    var punta = Cono(oro, new Vector3(Mathf.Sin(a) * 0.12f, 1.1f + Mathf.Cos(a) * 0.12f, 0), 0.11f, 0.34f, e);
                    punta.localRotation = Rot(0, 0, -a * Mathf.Rad2Deg);
                }
                estrellas.Add(e);
            }
        }
        else
        {
            float fondo = d - Celda * 2.4f;
            for (int i = 0; i < 4; i++)
            {
                pedestales[i] = Grupo("Pedestal", new Vector3((i - 1.5f) * 2.4f, 0, fondo), patioRaiz);
                Cilindro(Acero, new Vector3(0, 0.45f, 0), 0.3f, 0.9f, pedestales[i]);
                Bola(Brillante(Hex(ColorPedestal[i]), 0.9f), new Vector3(0, 1.1f, 0), Vector3.one * 0.6f, pedestales[i]);
            }
            botonSecuencia = Grupo("Boton", new Vector3(0, 0, Celda * 2.5f), patioRaiz);
            Cilindro(Oscuro, new Vector3(0, 0.45f, 0), 0.25f, 0.9f, botonSecuencia);
            Cilindro(Brillante(Hex(0xff3fa4), 1.2f), new Vector3(0, 0.95f, 0), 0.22f, 0.14f, botonSecuencia);
            luzSecuencia = Bola(Brillante(Color.white), new Vector3(0, 3.4f, fondo + 1), Vector3.one * 1.3f, patioRaiz);
            luzSecuencia.gameObject.SetActive(false);
            var azar = new System.Random(ronda * 31 + 5);
            for (int i = 0; i < secuencia.Length; i++) secuencia[i] = azar.Next(4);
            mostrandoDesde = -100;
        }
        // Salida para volver
        var salida = Grupo("Salida", new Vector3(((anchoM / 2) | 1) * 0, 0, 0), patioRaiz);
        ModeloPuerta(salida, (((anchoM / 2) | 1) - anchoM / 2) * Celda, Celda * 0.55f, 0);
    }

    Vector3 PosSalidaPatio => PosCelda((anchoM / 2) | 1, 1) + new Vector3(0, 0, -Celda * 0.4f);

    bool TransitablePatio(Vector3 p)
    {
        var d = p - PatioCentro;
        foreach (var o in new[] { new Vector2(-0.3f, -0.3f), new Vector2(0.3f, -0.3f), new Vector2(-0.3f, 0.3f), new Vector2(0.3f, 0.3f) })
        {
            int x = Mathf.FloorToInt((d.x + o.x) / Celda + 0.5f) + anchoM / 2, z = Mathf.FloorToInt((d.z + o.y) / Celda + 0.5f);
            if (x < 0 || z < 0 || x >= anchoM || z >= altoM || muro[x, z]) return false;
        }
        return true;
    }

    void EntrarPatio()
    {
        int k = PuertaActiva;
        if (k < 0 || enPatio || enCasino || enCiudad) return;
        CrearPatio(k);
        patioAbierto = k;
        posAntesPatio = yo.pos;
        giroAntesPatio = yo.giro;
        enPatio = true;
        yo.pos = PosCelda((anchoM / 2) | 1, 1) + new Vector3(0, 0, 0.3f);
        yo.giro = 0;
        giroX = 8;
        cam.backgroundColor = Hex(0x8fd0ff);
        Avisar(Encargo[k]);
    }

    void SalirPatio()
    {
        if (!enPatio) return;
        enPatio = false;
        yo.pos = posAntesPatio;
        yo.giro = giroAntesPatio + 180;
        cam.backgroundColor = Color.black;
        if (patioRaiz != null) Destroy(patioRaiz.gameObject);
        patioRaiz = null;
        estrellas.Clear();
        luzSecuencia = null;
    }

    // Que puede hacer la E dentro del patio
    void ObjetivoPatio()
    {
        if (cofre != null && Plano(cofre.position, yo.pos) < 2.2f) { objTipo = 11; objId = 1; objBoton = "ABRIR"; objTexto = "Abrir el cofre"; return; }
        if (botonSecuencia != null)
        {
            if (Plano(botonSecuencia.position, yo.pos) < 2f && Angulo(yo, botonSecuencia.position) < 50) { objTipo = 11; objId = 2; objBoton = "VER"; objTexto = "Ver la secuencia"; return; }
            for (int i = 0; i < 4; i++)
                if (Plano(pedestales[i].position, yo.pos) < 2f && Angulo(yo, pedestales[i].position) < 30) { objTipo = 11; objId = 10 + i; objBoton = ColorNombre[i]; objTexto = "Tocar el " + ColorNombre[i].ToLower() + " (" + pasoSecuencia + " de " + secuencia.Length + ")"; return; }
        }
        if (Plano(PosSalidaPatio, yo.pos) < 1.9f) { objTipo = 11; objId = 0; objBoton = "SALIR"; objTexto = "Volver a la nave"; }
    }

    void UsarPatio()
    {
        if (objId == 0) Transicion("De vuelta a la nave", SalirPatio);
        else if (objId == 1) TerminarMision();
        else if (objId == 2) { mostrandoDesde = Time.time + 0.3f; pasoSecuencia = 0; }
        else
        {
            if (Time.time - mostrandoDesde < secuencia.Length * 0.8f) return;
            int i = objId - 10;
            if (i != secuencia[pasoSecuencia]) { pasoSecuencia = 0; Sonar(sZap, 0.6f, 0.5f); Avisar("Ese no era: empieza de nuevo"); return; }
            Sonar(sPop, 0.8f, 0.8f + i * 0.2f);
            if (++pasoSecuencia >= secuencia.Length) TerminarMision();
        }
    }
}
