using System;
using System.Collections.Generic;
using System.Text;

// Reglas puras de Cerrojo (sin Unity): celdas en fila, objetos, aparatos y niveles.
// Solo el anfitrion cambia el estado; los invitados reciben una copia (Guardar / Leer).
public enum Tipo { Llave, Trapo, Vidrio, Alambre, Fusible, Volante, Manija, Pesa }
public enum Lugar { Nada, Suelo, Mano, Trampilla, Banco, Puesto }
public enum Clase { Cerradura, Mugre, Teclado, Caja, Banco, Valvula, Boton, Palancas, Balanza, Cartel }

public class Objeto
{
    public int id; public Tipo tipo; public int dato;   // dato: color de la llave o kilos de la pesa
    public Lugar lugar; public int arg, orden;          // arg: celda, trampilla o aparato
}

public class Aparato
{
    public int id; public Clase clase; public int celda;
    public int dato;            // color, celda destino o kilos
    public string solucion = "";
    public string entrada = "";
    public bool listo;
    public float reloj;         // presion disponible en una valvula
}

public class Sala
{
    public const int Niveles = 6, MaxMano = 6, MaxTrampilla = 3;
    public const float SegundosPresion = 10;
    public static readonly string[] Titulos = { "LAS LLAVES", "LA MUGRE", "LOS FUSIBLES", "LA CALDERA", "LAS PALANCAS", "LA BALANZA" };
    public static readonly string[] Pistas = {
        "Cada puerta tiene un color. Tu llave la tiene otro.",
        "El codigo de tu vecino esta bajo la mugre de tu pared. Hay un solo trapo.",
        "Vidrio + alambre = fusible. Solo hay un banco de trabajo.",
        "Un solo volante. Tu valvula gira cuando tu vecino pulsa su boton.",
        "A tu pared le falta una manija. El orden de tu vecino esta en tu pizarra.",
        "Cada balanza pide un peso exacto. Las pesas estan repartidas." };
    public static readonly string[] Colores = { "roja", "azul", "amarilla", "verde" };

    public int nivel, celdas, semilla;
    public float tiempo;
    public bool abierta;
    public readonly List<Objeto> objetos = new List<Objeto>();
    public readonly List<Aparato> aparatos = new List<Aparato>();
    int contador;
    uint azar;

    int Azar(int n)
    {
        azar = azar * 1664525u + 1013904223u;
        return (int)((azar >> 8) % (uint)n);
    }

    public static Sala Crear(int nivel, int celdas, int semilla)
    {
        var s = new Sala { nivel = nivel, celdas = celdas, semilla = semilla, azar = (uint)semilla * 2654435761u + (uint)nivel };
        s.tiempo = nivel == 3 ? 300 : 420;
        s.Armar();
        return s;
    }

    Objeto Nuevo(Tipo t, int celda, int dato = 0)
    {
        var o = new Objeto { id = objetos.Count, tipo = t, dato = dato, lugar = Lugar.Suelo, arg = celda, orden = contador++ };
        objetos.Add(o);
        return o;
    }

    Aparato Poner(Clase c, int celda, int dato = 0, string solucion = "")
    {
        var a = new Aparato { id = aparatos.Count, clase = c, celda = celda, dato = dato, solucion = solucion };
        aparatos.Add(a);
        return a;
    }

    void Armar()
    {
        int n = celdas;
        switch (nivel)
        {
            case 0:
                for (int i = 0; i < n; i++) { Poner(Clase.Cerradura, i, i); Nuevo(Tipo.Llave, i, (i + 1) % n); }
                break;
            case 1:
                var codigos = new string[n];
                for (int i = 0; i < n; i++) codigos[i] = "" + Azar(10) + Azar(10) + Azar(10);
                for (int i = 0; i < n; i++) Poner(Clase.Teclado, i, 0, codigos[i]);
                for (int i = 0; i < n; i++) Poner(Clase.Mugre, i, (i + 1) % n, codigos[(i + 1) % n]);
                Nuevo(Tipo.Trapo, Azar(n));
                break;
            case 2:
                for (int i = 0; i < n; i++) Poner(Clase.Caja, i);
                int banco = Azar(n);
                Poner(Clase.Banco, banco);
                for (int i = 0; i < n; i++) Nuevo(Tipo.Vidrio, (banco + 1 + i) % n);
                for (int i = 0; i < n; i++) Nuevo(Tipo.Alambre, (banco + i + n - 1) % n);
                break;
            case 3:
                for (int i = 0; i < n; i++) Poner(Clase.Valvula, i);
                // El boton de la celda i da presion a la valvula del vecino
                for (int i = 0; i < n; i++) Poner(Clase.Boton, i, (i + n - 1) % n);
                Nuevo(Tipo.Volante, Azar(n));
                break;
            case 4:
                var ordenes = new string[n];
                for (int i = 0; i < n; i++)
                {
                    var p = new List<char> { '0', '1', '2', '3' };
                    var sb = new StringBuilder();
                    while (p.Count > 0) { int k = Azar(p.Count); sb.Append(p[k]); p.RemoveAt(k); }
                    ordenes[i] = sb.ToString();
                }
                // dato = palanca a la que le falta la manija
                for (int i = 0; i < n; i++) Poner(Clase.Palancas, i, Azar(4), ordenes[i]);
                for (int i = 0; i < n; i++) Poner(Clase.Cartel, i, (i + 1) % n, ordenes[(i + 1) % n]);
                int duena = Azar(n);
                for (int i = 0; i < n; i++) Nuevo(Tipo.Manija, duena);
                break;
            default:
                var pesas = new List<(int kilos, int celda)>();
                for (int i = 0; i < n; i++)
                {
                    int objetivo = 0, piezas = n == 4 ? 2 : 3;
                    for (int k = 0; k < piezas; k++)
                    {
                        int kg = 1 + Azar(5);
                        objetivo += kg;
                        pesas.Add((kg, (i + 1 + k % (n - 1)) % n));
                    }
                    Poner(Clase.Balanza, i, objetivo);
                }
                foreach (var p in pesas) Nuevo(Tipo.Pesa, p.celda, p.kilos);
                break;
        }
    }

    public List<Objeto> En(Lugar l, int arg)
    {
        var r = objetos.FindAll(o => o.lugar == l && o.arg == arg);
        r.Sort((a, b) => a.orden - b.orden);
        return r;
    }

    public Objeto Obj(int id) => id >= 0 && id < objetos.Count ? objetos[id] : null;
    public Aparato Buscar(Clase c, int celda) => aparatos.Find(a => a.clase == c && a.celda == celda);
    public int Kilos(Aparato a) { int t = 0; foreach (var o in En(Lugar.Puesto, a.id)) t += o.dato; return t; }

    void Mover(Objeto o, Lugar l, int arg) { o.lugar = l; o.arg = arg; o.orden = contador++; }
    bool Vecina(int trampilla, int celda) => trampilla >= 0 && trampilla < celdas - 1 && (trampilla == celda || trampilla == celda - 1);

    // Devuelve el sonido o aviso que corresponde, o null si la accion no vale
    public string Coger(int celda, int id)
    {
        var o = Obj(id);
        if (o == null || En(Lugar.Mano, celda).Count >= MaxMano) return null;
        bool puede = false;
        if (o.lugar == Lugar.Suelo || o.lugar == Lugar.Banco) puede = o.arg == celda;
        else if (o.lugar == Lugar.Trampilla) puede = Vecina(o.arg, celda);
        else if (o.lugar == Lugar.Puesto)
        {
            var a = aparatos[o.arg];
            puede = a.celda == celda && (a.clase == Clase.Balanza || a.clase == Clase.Valvula);
        }
        if (!puede) return null;
        Mover(o, Lugar.Mano, celda);
        Revisar();
        return "coger";
    }

    bool Tiene(int celda, int id) { var o = Obj(id); return o != null && o.lugar == Lugar.Mano && o.arg == celda; }

    public string Soltar(int celda, int id)
    {
        if (!Tiene(celda, id)) return null;
        Mover(Obj(id), Lugar.Suelo, celda);
        return "soltar";
    }

    public string Pasar(int celda, int trampilla, int id)
    {
        if (!Tiene(celda, id) || !Vecina(trampilla, celda) || En(Lugar.Trampilla, trampilla).Count >= MaxTrampilla) return null;
        Mover(Obj(id), Lugar.Trampilla, trampilla);
        return "trampilla";
    }

    public string Usar(int celda, int aparato, int id)
    {
        if (aparato < 0 || aparato >= aparatos.Count) return null;
        var a = aparatos[aparato];
        if (a.celda != celda || !Tiene(celda, id)) return null;
        var o = Obj(id);
        switch (a.clase)
        {
            case Clase.Cerradura:
                if (a.listo || o.tipo != Tipo.Llave) return null;
                if (o.dato != a.dato) return "error";
                Mover(o, Lugar.Puesto, a.id); a.listo = true; break;
            case Clase.Mugre:
                if (a.listo || o.tipo != Tipo.Trapo) return null;
                a.listo = true; Revisar(); return "trapo";
            case Clase.Caja:
                if (a.listo || o.tipo != Tipo.Fusible) return null;
                Mover(o, Lugar.Puesto, a.id); a.listo = true; break;
            case Clase.Valvula:
                if (a.listo || o.tipo != Tipo.Volante || En(Lugar.Puesto, a.id).Count > 0) return null;
                Mover(o, Lugar.Puesto, a.id); Revisar(); return "metal";
            case Clase.Palancas:
                if (o.tipo != Tipo.Manija || a.entrada == "M" || a.dato < 0) return null;
                Mover(o, Lugar.Puesto, a.id); a.dato = -1; return "metal";
            case Clase.Balanza:
                if (o.tipo != Tipo.Pesa) return null;
                Mover(o, Lugar.Puesto, a.id); Revisar(); return a.listo ? "listo" : "metal";
            case Clase.Banco:
                if (o.tipo != Tipo.Vidrio && o.tipo != Tipo.Alambre && o.tipo != Tipo.Fusible) return null;
                if (En(Lugar.Banco, celda).Count >= 2) return null;
                Mover(o, Lugar.Banco, celda);
                var puestos = En(Lugar.Banco, celda);
                var v = puestos.Find(x => x.tipo == Tipo.Vidrio);
                var al = puestos.Find(x => x.tipo == Tipo.Alambre);
                if (v == null || al == null) return "metal";
                v.lugar = al.lugar = Lugar.Nada;
                var f = Nuevo(Tipo.Fusible, celda); f.lugar = Lugar.Banco;
                return "crear";
            default: return null;
        }
        Revisar();
        return "listo";
    }

    public string Tecla(int celda, int aparato, int digito)
    {
        if (aparato < 0 || aparato >= aparatos.Count) return null;
        var a = aparatos[aparato];
        if (a.celda != celda || a.clase != Clase.Teclado || a.listo || digito < 0 || digito > 9) return null;
        a.entrada += digito;
        if (a.entrada.Length < a.solucion.Length) return "tecla";
        if (a.entrada != a.solucion) { a.entrada = ""; return "error"; }
        a.listo = true; Revisar();
        return "listo";
    }

    public string Palanca(int celda, int aparato, int cual)
    {
        if (aparato < 0 || aparato >= aparatos.Count) return null;
        var a = aparatos[aparato];
        if (a.celda != celda || a.clase != Clase.Palancas || a.listo || cual < 0 || cual > 3 || cual == a.dato) return null;
        var c = (char)('0' + cual);
        if (a.entrada.IndexOf(c) >= 0) return null;
        if (a.solucion[a.entrada.Length] != c) { a.entrada = ""; return "error"; }
        a.entrada += c;
        if (a.entrada.Length < 4) return "palanca";
        a.listo = true; Revisar();
        return "listo";
    }

    public string Pulsar(int celda, int aparato)
    {
        if (aparato < 0 || aparato >= aparatos.Count) return null;
        var a = aparatos[aparato];
        if (a.celda != celda || a.clase != Clase.Boton) return null;
        var v = Buscar(Clase.Valvula, a.dato);
        v.reloj = SegundosPresion;
        return "vapor";
    }

    public string Girar(int celda, int aparato)
    {
        if (aparato < 0 || aparato >= aparatos.Count) return null;
        var a = aparatos[aparato];
        if (a.celda != celda || a.clase != Clase.Valvula || a.listo || En(Lugar.Puesto, a.id).Count == 0) return null;
        if (a.reloj <= 0) return "error";
        a.listo = true; Revisar();
        return "listo";
    }

    public void Avanzar(float dt)
    {
        if (!abierta) tiempo -= dt;
        foreach (var a in aparatos) if (a.reloj > 0) a.reloj = Math.Max(0, a.reloj - dt);
    }

    static bool Cuenta(Clase c) => c == Clase.Cerradura || c == Clase.Teclado || c == Clase.Caja || c == Clase.Valvula || c == Clase.Palancas || c == Clase.Balanza;

    public bool CeldaLista(int celda)
    {
        foreach (var a in aparatos) if (a.celda == celda && Cuenta(a.clase) && !a.listo) return false;
        return true;
    }

    void Revisar()
    {
        if (abierta) return;
        foreach (var a in aparatos) if (a.clase == Clase.Balanza) a.listo = Kilos(a) == a.dato;
        for (int i = 0; i < celdas; i++) if (!CeldaLista(i)) return;
        abierta = true;
    }

    // ---------- Copia por la red ----------
    public string Guardar()
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append(nivel).Append(',').Append(celdas).Append(',').Append(semilla).Append(',').Append(tiempo.ToString("0.0", c)).Append(',').Append(abierta ? 1 : 0).Append(';');
        foreach (var o in objetos) sb.Append((int)o.tipo).Append(',').Append(o.dato).Append(',').Append((int)o.lugar).Append(',').Append(o.arg).Append(',').Append(o.orden).Append('/');
        sb.Append(';');
        foreach (var a in aparatos) sb.Append(a.listo ? 1 : 0).Append(',').Append(a.entrada).Append(',').Append(a.dato).Append(',').Append(a.reloj.ToString("0.0", c)).Append('/');
        return sb.ToString();
    }

    public static Sala Leer(string texto)
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        var partes = texto.Split(';');
        var g = partes[0].Split(',');
        var s = Crear(int.Parse(g[0]), int.Parse(g[1]), int.Parse(g[2]));
        s.tiempo = float.Parse(g[3], c);
        s.abierta = g[4] == "1";
        s.objetos.Clear();
        foreach (var t in partes[1].Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var v = t.Split(',');
            var o = new Objeto { id = s.objetos.Count, tipo = (Tipo)int.Parse(v[0]), dato = int.Parse(v[1]), lugar = (Lugar)int.Parse(v[2]), arg = int.Parse(v[3]), orden = int.Parse(v[4]) };
            s.contador = Math.Max(s.contador, o.orden + 1);
            s.objetos.Add(o);
        }
        var d = partes[2].Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < d.Length && i < s.aparatos.Count; i++)
        {
            var v = d[i].Split(',');
            var a = s.aparatos[i];
            a.listo = v[0] == "1"; a.entrada = v[1]; a.dato = int.Parse(v[2]); a.reloj = float.Parse(v[3], c);
        }
        return s;
    }

    // ---------- Solucionador (para las pruebas automaticas) ----------
    void Traer(List<Action> pasos, int id, int destino)
    {
        pasos.Add(() =>
        {
            var o = Obj(id);
            int celda = o.lugar == Lugar.Trampilla ? (destino <= o.arg ? o.arg : o.arg + 1) : o.lugar == Lugar.Puesto ? aparatos[o.arg].celda : o.arg;
            if (o.lugar != Lugar.Mano) Exigir(Coger(celda, id));
            while (celda != destino)
            {
                int h = destino > celda ? celda : celda - 1;
                Exigir(Pasar(celda, h, id));
                celda += destino > celda ? 1 : -1;
                Exigir(Coger(celda, id));
            }
        });
    }

    static void Exigir(string r) { if (r == null || r == "error") throw new Exception("El solucionador fallo"); }

    public List<Action> Solucion()
    {
        var p = new List<Action>();
        foreach (var a0 in aparatos.ToArray())
        {
            var a = a0;
            if (a.clase == Clase.Cerradura) { var o = objetos.Find(x => x.tipo == Tipo.Llave && x.dato == a.dato); Traer(p, o.id, a.celda); p.Add(() => Exigir(Usar(a.celda, a.id, o.id))); }
            if (a.clase == Clase.Mugre) { var o = objetos.Find(x => x.tipo == Tipo.Trapo); Traer(p, o.id, a.celda); p.Add(() => Exigir(Usar(a.celda, a.id, o.id))); }
        }
        foreach (var a0 in aparatos.ToArray())
        {
            var a = a0;
            if (a.clase == Clase.Teclado) foreach (var d in a.solucion) { int k = d - '0'; p.Add(() => Exigir(Tecla(a.celda, a.id, k))); }
            if (a.clase == Clase.Caja)
            {
                var b = aparatos.Find(x => x.clase == Clase.Banco);
                var v = objetos.FindAll(x => x.tipo == Tipo.Vidrio)[a.celda];
                var al = objetos.FindAll(x => x.tipo == Tipo.Alambre)[a.celda];
                Traer(p, v.id, b.celda); p.Add(() => Exigir(Usar(b.celda, b.id, v.id)));
                Traer(p, al.id, b.celda); p.Add(() => Exigir(Usar(b.celda, b.id, al.id)));
                p.Add(() =>
                {
                    var f = En(Lugar.Banco, b.celda).Find(x => x.tipo == Tipo.Fusible);
                    var sub = new List<Action>();
                    Traer(sub, f.id, a.celda);
                    sub[0]();
                    Exigir(Usar(a.celda, a.id, f.id));
                });
            }
            if (a.clase == Clase.Valvula)
            {
                var o = objetos.Find(x => x.tipo == Tipo.Volante);
                var boton = aparatos.Find(x => x.clase == Clase.Boton && x.dato == a.celda);
                p.Add(() => { if (o.lugar == Lugar.Puesto) Exigir(Coger(aparatos[o.arg].celda, o.id)); });
                Traer(p, o.id, a.celda); p.Add(() => Exigir(Usar(a.celda, a.id, o.id)));
                p.Add(() => Exigir(Pulsar(boton.celda, boton.id)));
                p.Add(() => Exigir(Girar(a.celda, a.id)));
            }
            if (a.clase == Clase.Palancas)
            {
                var o = objetos.FindAll(x => x.tipo == Tipo.Manija)[a.celda];
                Traer(p, o.id, a.celda); p.Add(() => Exigir(Usar(a.celda, a.id, o.id)));
                foreach (var d in a.solucion) { int k = d - '0'; p.Add(() => Exigir(Palanca(a.celda, a.id, k))); }
            }
        }
        if (nivel == 5)
        {
            // Reparte las pesas para que cada balanza quede exacta
            var pesas = objetos.FindAll(x => x.tipo == Tipo.Pesa);
            var destino = new int[pesas.Count];
            var falta = new List<int>();
            foreach (var a in aparatos) falta.Add(a.dato);
            if (!Repartir(pesas, 0, destino, falta)) throw new Exception("Balanza sin solucion");
            for (int i = 0; i < pesas.Count; i++)
            {
                var o = pesas[i]; var a = aparatos[destino[i]];
                Traer(p, o.id, a.celda); p.Add(() => Exigir(Usar(a.celda, a.id, o.id)));
            }
        }
        return p;
    }

    static bool Repartir(List<Objeto> pesas, int i, int[] destino, List<int> falta)
    {
        if (i == pesas.Count) return falta.TrueForAll(x => x == 0);
        for (int k = 0; k < falta.Count; k++)
            if (falta[k] >= pesas[i].dato)
            {
                falta[k] -= pesas[i].dato; destino[i] = k;
                if (Repartir(pesas, i + 1, destino, falta)) return true;
                falta[k] += pesas[i].dato;
            }
        return false;
    }
}
