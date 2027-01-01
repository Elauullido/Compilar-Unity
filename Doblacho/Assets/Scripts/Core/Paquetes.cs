using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

// Un paquete es una carpeta con pack.json y sus videos. Se comparte como .zip.
public static class PaqueteZip
{
    public const long Maximo = 600L * 1024 * 1024;
    static readonly string[] Videos = { ".mp4", ".webm", ".mov", ".m4v" };

    public static string Limpio(string s)
    {
        var r = new string((s ?? "").Select(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' ? c : '_').ToArray()).Trim();
        return r.Length == 0 ? "paquete" : r.Substring(0, Math.Min(40, r.Length));
    }

    public static bool EsVideo(string ruta) => Videos.Contains(Path.GetExtension(ruta).ToLowerInvariant());

    public static bool EsTexto(string ruta) => Path.GetExtension(ruta).ToLowerInvariant() == ".srt";

    // Devuelve la carpeta creada. Solo saca pack.json y videos, sin subcarpetas.
    public static string Importar(string zip, string carpetaPaquetes)
    {
        using (var f = File.OpenRead(zip))
        using (var z = new ZipArchive(f, ZipArchiveMode.Read))
        {
            if (!z.Entries.Any(e => e.Name == "pack.json" || EsVideo(e.Name))) throw new IOException("El zip no trae videos ni pack.json");
            if (z.Entries.Sum(e => e.Length) > Maximo) throw new IOException("El paquete es demasiado grande");
            string nombre = Limpio(Path.GetFileNameWithoutExtension(zip)), destino = Path.Combine(carpetaPaquetes, nombre);
            for (int i = 2; Directory.Exists(destino); i++) destino = Path.Combine(carpetaPaquetes, nombre + " " + i);
            Directory.CreateDirectory(destino);
            foreach (var e in z.Entries)
            {
                if (e.Name != "pack.json" && !EsVideo(e.Name) && !EsTexto(e.Name)) continue;
                using (var origen = e.Open())
                using (var salida = File.Create(Path.Combine(destino, Path.GetFileName(e.Name))))
                    origen.CopyTo(salida);
            }
            return destino;
        }
    }

    public static void Exportar(string carpeta, string zip)
    {
        if (File.Exists(zip)) File.Delete(zip);
        using (var f = File.Create(zip))
        using (var z = new ZipArchive(f, ZipArchiveMode.Create))
            foreach (var ruta in Directory.GetFiles(carpeta))
            {
                if (Path.GetFileName(ruta) != "pack.json" && !EsVideo(ruta) && !EsTexto(ruta)) continue;
                using (var destino = z.CreateEntry(Path.GetFileName(ruta), CompressionLevel.Fastest).Open())
                using (var origen = File.OpenRead(ruta))
                    origen.CopyTo(destino);
            }
    }
}
