using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

// Salas con codigo a traves de un broker MQTT publico: nadie necesita IP ni abrir puertos
public class Red
{
    const string Servidor = "broker.hivemq.com";
    public class Conexion { public int id; public string clave; }

    public readonly ConcurrentQueue<(Conexion c, string msg)> entrada = new ConcurrentQueue<(Conexion, string)>();
    public readonly List<Conexion> conexiones = new List<Conexion>(); // solo hilo principal
    public string Codigo = "";

    readonly string yo = Guid.NewGuid().ToString("N").Substring(0, 12);
    public string miClave => yo;
    readonly Dictionary<string, Conexion> conocidos = new Dictionary<string, Conexion>(); // solo hilo lector
    readonly object candado = new object();
    TcpClient tcp;
    NetworkStream flujo;
    Timer ping;
    bool anfitrion, cerrado;
    int siguienteId = 1;

    string Base => "gelatinasa/v1/" + Codigo;

    public void Crear()
    {
        anfitrion = true;
        const string letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var azar = new Random(Guid.NewGuid().GetHashCode());
        for (int i = 0; i < 6; i++) Codigo += letras[azar.Next(letras.Length)];
        Abrir(Base + "/c", "|-");
        Suscribir(Base + "/h");
        Escuchar();
    }

    public void Unirse(string codigo)
    {
        Codigo = codigo.Trim().ToUpperInvariant();
        Abrir(Base + "/h", yo + "|-");
        Suscribir(Base + "/c");
        Suscribir(Base + "/c/" + yo);
        Publicar(Base + "/h", yo + "|J");
        var limite = DateTime.UtcNow.AddSeconds(6);
        while (true) // espera a que el anfitrion responda
        {
            if (DateTime.UtcNow > limite) throw new Exception("Sala no encontrada");
            var (tipo, cuerpo) = LeerPaquete();
            if (tipo == 3 && Mensaje(cuerpo).EndsWith("|OK")) break;
        }
        Escuchar();
    }

    void Abrir(string temaAviso, string aviso)
    {
        tcp = new TcpClient();
        if (!tcp.ConnectAsync(Servidor, 1883).Wait(5000)) throw new Exception("Sin conexion a internet o servidor caido");
        tcp.NoDelay = true;
        tcp.SendTimeout = 2000;
        flujo = tcp.GetStream();
        flujo.ReadTimeout = 6000;
        var m = new MemoryStream();
        Texto(m, "MQTT");
        m.WriteByte(4); m.WriteByte(0x06); // version 3.1.1, sesion limpia + aviso de desconexion
        m.WriteByte(0); m.WriteByte(30);
        Texto(m, "gela" + yo); Texto(m, temaAviso); Texto(m, aviso);
        Paquete(0x10, m.ToArray());
        var (tipo, cuerpo) = LeerPaquete();
        if (tipo != 2 || cuerpo[1] != 0) throw new Exception("El servidor rechazo la conexion");
        ping = new Timer(_ => Paquete(0xC0, new byte[0]), null, 10000, 10000);
    }

    void Suscribir(string tema)
    {
        var m = new MemoryStream();
        m.WriteByte(0); m.WriteByte(1);
        Texto(m, tema); m.WriteByte(0);
        Paquete(0x82, m.ToArray());
    }

    void Publicar(string tema, string msg)
    {
        var m = new MemoryStream();
        Texto(m, tema);
        var b = Encoding.UTF8.GetBytes(msg);
        m.Write(b, 0, b.Length);
        Paquete(0x30, m.ToArray());
    }

    static void Texto(MemoryStream m, string s)
    {
        var b = Encoding.UTF8.GetBytes(s);
        m.WriteByte((byte)(b.Length >> 8)); m.WriteByte((byte)b.Length);
        m.Write(b, 0, b.Length);
    }

    void Paquete(byte cabecera, byte[] cuerpo)
    {
        var m = new MemoryStream();
        m.WriteByte(cabecera);
        int n = cuerpo.Length;
        do { int d = n % 128; n /= 128; m.WriteByte((byte)(n > 0 ? d | 128 : d)); } while (n > 0);
        m.Write(cuerpo, 0, cuerpo.Length);
        var todo = m.ToArray();
        lock (candado) { try { flujo.Write(todo, 0, todo.Length); } catch (Exception) { } }
    }

    byte Byte()
    {
        int b = flujo.ReadByte();
        if (b < 0) throw new IOException("Conexion cerrada");
        return (byte)b;
    }

    (int, byte[]) LeerPaquete()
    {
        int tipo = Byte() >> 4, n = 0, factor = 1;
        byte d;
        do { d = Byte(); n += (d & 127) * factor; factor *= 128; } while ((d & 128) != 0);
        var b = new byte[n];
        for (int i = 0; i < n; ) { int leido = flujo.Read(b, i, n - i); if (leido <= 0) throw new IOException(); i += leido; }
        return (tipo, b);
    }

    static string Mensaje(byte[] b)
    {
        int inicio = 2 + (b[0] << 8 | b[1]);
        return Encoding.UTF8.GetString(b, inicio, b.Length - inicio);
    }

    void Escuchar()
    {
        flujo.ReadTimeout = 30000; // el ping cada 10 s mantiene viva la lectura
        new Thread(() =>
        {
            var host = new Conexion { id = 1 };
            try
            {
                while (!cerrado)
                {
                    var (tipo, cuerpo) = LeerPaquete();
                    if (tipo != 3) continue;
                    var partes = Mensaje(cuerpo).Split(new[] { '|' }, 2);
                    if (partes.Length != 2) continue;
                    string clave = partes[0], msg = partes[1];
                    if (!anfitrion) { if (clave != yo && msg != "OK") entrada.Enqueue((host, msg)); continue; }
                    if (msg == "J")
                    {
                        if (conocidos.ContainsKey(clave) || conocidos.Count >= 3) continue;
                        var nuevo = conocidos[clave] = new Conexion { id = ++siguienteId, clave = clave };
                        Enviar(nuevo, "OK");
                        entrada.Enqueue((nuevo, "+"));
                    }
                    else if (conocidos.TryGetValue(clave, out var c))
                    {
                        entrada.Enqueue((c, msg));
                        if (msg == "-") conocidos.Remove(clave);
                    }
                }
            }
            catch (Exception) { if (!cerrado) entrada.Enqueue((null, "-")); }
        }) { IsBackground = true }.Start();
    }

    public void Enviar(Conexion c, string msg) => Publicar(Base + "/c/" + c.clave, "|" + msg);

    // Anfitrion: a todos. Invitado: al anfitrion.
    public void Todos(string msg, Conexion menos = null)
    {
        if (anfitrion) { if (conexiones.Count > 0) Publicar(Base + "/c", (menos?.clave ?? "") + "|" + msg); }
        else Publicar(Base + "/h", yo + "|" + msg);
    }

    public void Cerrar()
    {
        if (cerrado || flujo == null) return;
        cerrado = true;
        Todos("-");
        Paquete(0xE0, new byte[0]);
        ping?.Dispose();
        tcp.Close();
    }
}
