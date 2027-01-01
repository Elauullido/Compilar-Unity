using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// Lee subtitulos .srt: cada bloque es una linea de doblaje
public static class Subtitulos
{
    public class Bloque { public float inicio, fin; public string quien = "", texto = ""; }

    static readonly Regex Tiempo = new Regex(@"(\d+):(\d\d):(\d\d)[,.](\d{1,3})\s*-->\s*(\d+):(\d\d):(\d\d)[,.](\d{1,3})");
    static readonly Regex Nombre = new Regex(@"^\s*\[?([\p{Lu}][\p{L}\p{N} ]{0,13}?)\]?\s*:\s+(.+)$");

    static float Segundos(Match m, int g) =>
        int.Parse(m.Groups[g].Value) * 3600 + int.Parse(m.Groups[g + 1].Value) * 60 + int.Parse(m.Groups[g + 2].Value) +
        float.Parse("0." + m.Groups[g + 3].Value, CultureInfo.InvariantCulture);

    public static List<Bloque> Leer(string srt)
    {
        var r = new List<Bloque>();
        Bloque actual = null;
        foreach (var cruda in (srt ?? "").Replace("\r", "").Split('\n'))
        {
            var linea = cruda.Trim().Trim('\uFEFF');
            var m = Tiempo.Match(linea);
            if (m.Success) { actual = new Bloque { inicio = Segundos(m, 1), fin = Segundos(m, 5) }; r.Add(actual); continue; }
            if (linea.Length == 0) { actual = null; continue; }
            if (actual == null) continue;
            linea = Regex.Replace(linea, @"<[^>]*>|\{[^}]*\}", "").Trim();
            var n = Nombre.Match(linea);
            if (n.Success && actual.texto == "") { actual.quien = n.Groups[1].Value.Trim(); linea = n.Groups[2].Value; }
            actual.texto = (actual.texto + " " + linea).Trim();
        }
        r.RemoveAll(b => b.fin - b.inicio < 0.2f || b.texto.Length == 0);
        r.Sort((a, b) => a.inicio.CompareTo(b.inicio));
        return r;
    }

    // Un video largo se parte en escenas cortas: hasta 8 lineas, cortando en los silencios largos
    public static List<List<Bloque>> Partir(List<Bloque> todos)
    {
        var r = new List<List<Bloque>>();
        foreach (var b in todos)
        {
            var u = r.Count > 0 ? r[r.Count - 1] : null;
            if (u == null || u.Count >= 8 || (u.Count >= 3 && b.inicio - u[u.Count - 1].fin > 5)) r.Add(u = new List<Bloque>());
            u.Add(b);
        }
        return r;
    }
}
