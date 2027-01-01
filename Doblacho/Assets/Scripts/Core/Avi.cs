using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Escribe un video AVI (imagenes JPG + audio PCM mono de 16 bits)
public class Avi : IDisposable
{
    readonly BinaryWriter w;
    readonly int fps, hz;
    readonly List<(string id, int pos, int largo)> indice = new List<(string, int, int)>();
    long posCuadros, posVideoLargo, posAudioLargo, movi;
    int muestras, mayor;
    public int Cuadros { get; private set; }

    public Avi(string ruta, int ancho, int alto, int fps, int hz)
    {
        this.fps = fps; this.hz = hz;
        w = new BinaryWriter(File.Create(ruta));
        Id("RIFF"); w.Write(0); Id("AVI ");
        long hdrl = Lista("hdrl");
        Id("avih"); w.Write(56);
        w.Write(1000000 / fps); w.Write(0); w.Write(0); w.Write(0x10);
        posCuadros = w.BaseStream.Position; w.Write(0); w.Write(0); w.Write(2); w.Write(0);
        w.Write(ancho); w.Write(alto); for (int i = 0; i < 4; i++) w.Write(0);

        long v = Lista("strl");
        Id("strh"); w.Write(56); Id("vids"); Id("MJPG"); w.Write(0); w.Write(0); w.Write(0);
        w.Write(1); w.Write(fps); w.Write(0);
        posVideoLargo = w.BaseStream.Position; w.Write(0); w.Write(0); w.Write(-1); w.Write(0);
        w.Write((short)0); w.Write((short)0); w.Write((short)ancho); w.Write((short)alto);
        Id("strf"); w.Write(40); w.Write(40); w.Write(ancho); w.Write(alto); w.Write((short)1); w.Write((short)24);
        Id("MJPG"); w.Write(ancho * alto * 3); for (int i = 0; i < 4; i++) w.Write(0);
        Cerrar(v);

        long a = Lista("strl");
        Id("strh"); w.Write(56); Id("auds"); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        w.Write(1); w.Write(hz); w.Write(0);
        posAudioLargo = w.BaseStream.Position; w.Write(0); w.Write(0); w.Write(-1); w.Write(2);
        w.Write(0); w.Write(0);
        Id("strf"); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16);
        Cerrar(a);
        Cerrar(hdrl);
        movi = Lista("movi");
    }

    void Id(string s) => w.Write(Encoding.ASCII.GetBytes(s));

    long Lista(string tipo) { Id("LIST"); long p = w.BaseStream.Position; w.Write(0); Id(tipo); return p; }

    void Cerrar(long p)
    {
        long fin = w.BaseStream.Position;
        w.BaseStream.Position = p; w.Write((int)(fin - p - 4)); w.BaseStream.Position = fin;
    }

    void Bloque(string id, byte[] d)
    {
        indice.Add((id, (int)(w.BaseStream.Position - movi - 4), d.Length));
        Id(id); w.Write(d.Length); w.Write(d);
        if ((d.Length & 1) == 1) w.Write((byte)0);
    }

    public void Imagen(byte[] jpg) { Bloque("00dc", jpg); Cuadros++; mayor = Math.Max(mayor, jpg.Length); }

    public void Audio(float[] a)
    {
        if (a.Length == 0) return;
        var b = new byte[a.Length * 2];
        for (int i = 0; i < a.Length; i++)
        {
            short s = (short)(Math.Max(-1, Math.Min(1, a[i])) * 32767);
            b[i * 2] = (byte)s; b[i * 2 + 1] = (byte)(s >> 8);
        }
        Bloque("01wb", b);
        muestras += a.Length;
    }

    public void Dispose()
    {
        Cerrar(movi);
        Id("idx1"); w.Write(indice.Count * 16);
        foreach (var e in indice) { Id(e.id); w.Write(0x10); w.Write(e.pos); w.Write(e.largo); }
        long fin = w.BaseStream.Position;
        w.BaseStream.Position = 4; w.Write((int)(fin - 8));
        w.BaseStream.Position = posCuadros; w.Write(Cuadros);
        w.BaseStream.Position = posVideoLargo; w.Write(Cuadros); w.Write(mayor);
        w.BaseStream.Position = posAudioLargo; w.Write(muestras);
        w.Dispose();
    }
}
