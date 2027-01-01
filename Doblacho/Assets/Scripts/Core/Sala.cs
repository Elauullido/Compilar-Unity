using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

// Sala por internet usando un servidor MQTT publico como repetidor.
// Todo va cifrado con una clave que sale del codigo de sala.
public class Sala
{
    public static string[] Servidores = { "broker.emqx.io:1883", "broker.hivemq.com:1883", "test.mosquitto.org:1883" };
    const string Letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public class Mensaje { public int de; public byte tipo; public byte[] datos; }

    public readonly ConcurrentQueue<Mensaje> Entrada = new ConcurrentQueue<Mensaje>();
    public string Codigo { get; private set; }
    public int MiId { get; private set; }
    public volatile bool Conectada;
    public volatile string Error;

    readonly BlockingCollection<byte[]> salida = new BlockingCollection<byte[]>(600);
    TcpClient tcp;
    NetworkStream flujo;
    volatile bool cerrada;
    byte[] clave, claveMac;
    string tema;

    public Sala()
    {
        var b = new byte[4];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        MiId = (BitConverter.ToInt32(b, 0) & 0x7fffffff) | 1;
    }

    // codigo vacio = crear sala nueva. La primera letra indica el servidor.
    public void Conectar(string codigo)
    {
        new Thread(() =>
        {
            try
            {
                if (string.IsNullOrEmpty(codigo))
                {
                    for (int i = 0; i < Servidores.Length && !cerrada; i++)
                    {
                        try { Abrir(Letras[i] + Azar(5)); return; }
                        catch (Exception e) { Error = e.Message; tcp?.Close(); }
                    }
                }
                else
                {
                    codigo = codigo.Trim().ToUpperInvariant();
                    int i = codigo.Length == 6 ? Letras.IndexOf(codigo[0]) : -1;
                    if (i < 0 || i >= Servidores.Length) { Error = "Codigo invalido"; return; }
                    Abrir(codigo);
                }
            }
            catch (Exception e) { Error = e.Message; tcp?.Close(); }
        }) { IsBackground = true }.Start();
    }

    static string Azar(int n)
    {
        var b = new byte[n];
        using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
        return new string(b.Select(x => Letras[x % Letras.Length]).ToArray());
    }

    static byte[] Hash(string s) { using (var h = SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes(s)); }

    void Abrir(string codigo)
    {
        var partes = Servidores[Letras.IndexOf(codigo[0])].Split(':');
        tcp = new TcpClient { NoDelay = true };
        if (!tcp.ConnectAsync(partes[0], int.Parse(partes[1])).Wait(6000)) throw new IOException("El servidor no responde");
        flujo = tcp.GetStream();
        flujo.ReadTimeout = 15000;
        clave = Hash("doblacho-k" + codigo);
        claveMac = Hash("doblacho-m" + codigo);
        tema = "doblacho1/" + BitConverter.ToString(Hash("doblacho-t" + codigo), 0, 12).Replace("-", "");

        var c = new MemoryStream();
        Texto(c, "MQTT"); c.WriteByte(4); c.WriteByte(2); c.WriteByte(0); c.WriteByte(60);
        Texto(c, "dbl" + MiId.ToString("x") + Azar(4));
        Escribir(0x10, c.ToArray());
        if (LeerPaquete(out var cuerpo) >> 4 != 2 || cuerpo.Length < 2 || cuerpo[1] != 0) throw new IOException("Servidor rechazo la conexion");

        var s = new MemoryStream();
        s.WriteByte(0); s.WriteByte(1); Texto(s, tema); s.WriteByte(0);
        Escribir(0x82, s.ToArray());
        if (LeerPaquete(out cuerpo) >> 4 != 9) throw new IOException("No se pudo entrar a la sala");

        flujo.ReadTimeout = Timeout.Infinite;
        Codigo = codigo;
        Error = null;
        Conectada = true;
        new Thread(Leer) { IsBackground = true }.Start();
        new Thread(Escritor) { IsBackground = true }.Start();
        if (cerrada) tcp.Close();
    }

    static void Texto(Stream s, string t)
    {
        var b = Encoding.UTF8.GetBytes(t);
        s.WriteByte((byte)(b.Length >> 8)); s.WriteByte((byte)b.Length); s.Write(b, 0, b.Length);
    }

    void Escribir(byte cabecera, byte[] cuerpo)
    {
        var m = new MemoryStream();
        m.WriteByte(cabecera);
        int n = cuerpo.Length;
        do { int d = n % 128; n /= 128; m.WriteByte((byte)(n > 0 ? d | 128 : d)); } while (n > 0);
        m.Write(cuerpo, 0, cuerpo.Length);
        var b = m.ToArray();
        flujo.Write(b, 0, b.Length);
    }

    byte[] Exacto(int n)
    {
        var b = new byte[n];
        for (int i = 0; i < n;)
        {
            int r = flujo.Read(b, i, n - i);
            if (r <= 0) throw new IOException("Conexion cerrada");
            i += r;
        }
        return b;
    }

    int LeerPaquete(out byte[] cuerpo)
    {
        int cab = Exacto(1)[0], n = 0, mult = 1, d;
        do { d = Exacto(1)[0]; n += (d & 127) * mult; mult *= 128; if (mult > 128 * 128 * 128 * 128) throw new IOException("Paquete malo"); } while ((d & 128) != 0);
        if (n > 300000) throw new IOException("Paquete demasiado grande");
        cuerpo = Exacto(n);
        return cab;
    }

    void Leer()
    {
        try
        {
            while (!cerrada)
            {
                if (LeerPaquete(out var c) >> 4 != 3 || c.Length < 2) continue;
                int desde = 2 + (c[0] << 8 | c[1]);
                if (desde > c.Length) continue;
                var m = Descifrar(c, desde);
                if (m != null && m.de != MiId) Entrada.Enqueue(m);
            }
        }
        catch (Exception e) { if (!cerrada) Error = e.Message; Conectada = false; }
    }

    void Escritor()
    {
        try
        {
            while (!cerrada)
            {
                if (salida.TryTake(out var datos, 20000))
                {
                    var m = new MemoryStream();
                    Texto(m, tema); m.Write(datos, 0, datos.Length);
                    Escribir(0x30, m.ToArray());
                }
                else Escribir(0xC0, new byte[0]); // ping
            }
        }
        catch (Exception e) { if (!cerrada) Error = e.Message; Conectada = false; }
    }

    public void Enviar(byte tipo, byte[] datos)
    {
        if (!Conectada) return;
        var claro = new byte[5 + datos.Length];
        BitConverter.GetBytes(MiId).CopyTo(claro, 0);
        claro[4] = tipo;
        datos.CopyTo(claro, 5);
        using (var aes = Aes.Create())
        using (var mac = new HMACSHA256(claveMac))
        {
            aes.Key = clave; aes.GenerateIV();
            byte[] cif;
            using (var e = aes.CreateEncryptor()) cif = e.TransformFinalBlock(claro, 0, claro.Length);
            var cuerpo = aes.IV.Concat(cif).ToArray();
            salida.TryAdd(cuerpo.Concat(mac.ComputeHash(cuerpo).Take(12)).ToArray());
        }
    }

    Mensaje Descifrar(byte[] b, int desde)
    {
        int n = b.Length - desde - 12;
        if (n < 32) return null;
        try
        {
            using (var mac = new HMACSHA256(claveMac))
            {
                var firma = mac.ComputeHash(b, desde, n);
                for (int i = 0; i < 12; i++) if (firma[i] != b[desde + n + i]) return null;
            }
            using (var aes = Aes.Create())
            {
                aes.Key = clave;
                var iv = new byte[16]; Array.Copy(b, desde, iv, 0, 16); aes.IV = iv;
                byte[] claro;
                using (var d = aes.CreateDecryptor()) claro = d.TransformFinalBlock(b, desde + 16, n - 16);
                if (claro.Length < 5) return null;
                var datos = new byte[claro.Length - 5];
                Array.Copy(claro, 5, datos, 0, datos.Length);
                return new Mensaje { de = BitConverter.ToInt32(claro, 0), tipo = claro[4], datos = datos };
            }
        }
        catch (CryptographicException) { return null; }
    }

    public void Cerrar()
    {
        // Da un momento para que salgan los ultimos mensajes (ej. "me fui")
        for (int i = 0; i < 20 && Conectada && salida.Count > 0; i++) Thread.Sleep(10);
        Thread.Sleep(Conectada ? 30 : 0);
        cerrada = true; Conectada = false;
        try { tcp?.Close(); } catch (Exception) { }
    }
}
