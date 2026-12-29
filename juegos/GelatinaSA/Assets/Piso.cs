using UnityEngine;

// Segundo piso (al fondo, subiendo la escalera) y la decoracion de la nave
public partial class Juego
{
    const float ZEscalera = 60, ZArriba = 68, AltoPiso = 4;
    const int SalaPiso2 = 6;
    bool HayPiso2 => nivelSala >= SalaPiso2;
    float Altura(float z) => HayPiso2 ? Mathf.Clamp01((z - ZEscalera) / (ZArriba - ZEscalera)) * AltoPiso : 0;
    Vector3 EnSuelo(Vector3 p) { p.y = Altura(p.z); return p; }

    void Nivelar(Transform t) { if (t.position.x > -100 && t.position.x < 100) t.position = EnSuelo(t.position); }

    void Escaleras(float w, float d)
    {
        var escalon = Mat(Hex(0x7b8296), Tex.Metal, 0.35f, 0.4f);
        const int n = 16;
        float fondo = (ZArriba - ZEscalera) / n, sube = AltoPiso / n;
        for (int i = 0; i < n; i++)
        {
            float alto = sube * (i + 1), z = ZEscalera + fondo * (i + 0.5f);
            Caja(escalon, new Vector3(0, alto / 2 - sube / 2, z), new Vector3(w, alto, fondo), sala, 0, 0.5f);
            Caja(Amarillo, new Vector3(0, alto - sube / 2 + 0.008f, z - fondo / 2 + 0.05f), new Vector3(w - 0.4f, 0.012f, 0.09f), sala, 0, 1);
        }
        Caja(Mat(Hex(0x8e86a8), Tex.Hormigon, 0.35f), new Vector3(0, AltoPiso / 2, (ZArriba + d) / 2), new Vector3(w, AltoPiso, d - ZArriba), sala, 0, 0.28f);
        foreach (float s in new[] { -1f, 1f })
        {
            // Pasamanos de la escalera
            for (int i = 0; i <= 4; i++)
                Cilindro(Acero, new Vector3(s * (w / 2 - 0.45f), i * AltoPiso / 4 + 0.55f, ZEscalera + i * 2), 0.05f, 1.1f, sala);
            Cilindro(Amarillo, new Vector3(s * (w / 2 - 0.45f), AltoPiso / 2 + 1.1f, (ZEscalera + ZArriba) / 2), 0.06f, Mathf.Sqrt(64 + AltoPiso * AltoPiso), sala)
                .localRotation = Rot(90 - Mathf.Atan2(AltoPiso, ZArriba - ZEscalera) * Mathf.Rad2Deg, 0, 0);
        }
    }

    // ---------- Decoracion ----------
    void Decorar(float w, float d, float alto)
    {
        float mx = w / 2;
        var vidrio = Gel(new Color(0.7f, 0.9f, 1f));
        // Tanques de gelatina en conserva junto a las paredes
        int n = 0;
        for (float z = 17.5f; z < d - 3; z += 10, n++)
            foreach (float s in new[] { -1f, 1f })
            {
                if (HayPiso2 && z > ZEscalera - 2 && z < ZArriba + 2) continue;
                if (Mathf.Abs(z - 23.5f) < 2.6f || Mathf.Abs(z - 39.5f) < 2.6f || JuntoAPuerta(s, z)) continue;
                var c = new Vector3(s * (mx - 0.62f), Altura(z), z);
                var color = ColorBicho[(n * 2 + (s > 0 ? 1 : 0)) % NumTipos];
                Cilindro(Oscuro, c + Vector3.up * 0.15f, 0.52f, 0.3f, sala);
                Cilindro(vidrio, c + Vector3.up * 1.35f, 0.46f, 2.1f, sala);
                Cilindro(Gel(color), c + Vector3.up * 1.05f, 0.38f, 1.45f, sala);
                Cilindro(Oscuro, c + Vector3.up * 2.5f, 0.52f, 0.22f, sala);
                Cilindro(Acero, c + Vector3.up * (alto / 2 + 1.3f - Altura(z) / 2), 0.07f, alto - 2.6f - Altura(z), sala);
                Bola(Brillante(color), c + new Vector3(-s * 0.3f, 2.66f, 0), Vector3.one * 0.12f, sala);
            }
        // Banderines cruzando la nave
        var colores = new[] { Hex(0xff5ea8), Hex(0xffd23c), Hex(0x3db4ff), Hex(0x4ddb45) };
        for (float z = 8; z < d - 2; z += 10)
        {
            float y = alto - 0.55f;
            Caja(Negro, new Vector3(0, y, z), new Vector3(w - 0.6f, 0.02f, 0.02f), sala, 0);
            int k = 0;
            for (float x = -mx + 1; x < mx - 1; x += 0.9f, k++)
                Caja(Mat(colores[k % 4], Tex.Tela), new Vector3(x, y - 0.2f, z), new Vector3(0.34f, 0.34f, 0.02f), sala, 0).localRotation = Rot(0, 0, 45);
        }
        // Carteles contra las gelatinas
        foreach (float s in new[] { -1f, 1f })
            for (float z = 11.5f; z < Mathf.Min(d, ZEscalera) - 1; z += 10)
            {
                if (s < 0 && Mathf.Abs(z - ZPuerta) < 3 || JuntoAPuerta(s, z)) continue;
                Caja(Oro, new Vector3(s * (mx - 0.05f), 2.3f, z), new Vector3(0.08f, 1.5f, 1.5f), sala, 0.03f, 1);
                var e = Malla(Estampa(), Polera, new Vector3(s * (mx - 0.1f), 2.3f, z), sala, false);
                e.localScale = new Vector3(1.3f, 1.3f, 1);
                e.localRotation = Rot(0, s * 90, 0);
            }
        // Maquina expendedora, plantas y extintores en la entrada
        var v = new Vector3(-mx + 0.6f, 0, 4.5f);
        Caja(Mat(Hex(0xd32f2f), Tex.Metal, 0.6f, 0.3f), v + new Vector3(0, 1.1f, 0), new Vector3(0.9f, 2.2f, 1.3f), sala, 0.1f, 1);
        Caja(Brillante(Hex(0xbfe9ff), 0.8f), v + new Vector3(0.46f, 1.35f, -0.15f), new Vector3(0.03f, 1.2f, 0.8f), sala, 0);
        for (int i = 0; i < 12; i++) Bola(Gel(ColorBicho[i]), v + new Vector3(0.48f, 0.9f + i / 3 * 0.3f, -0.4f + i % 3 * 0.25f), Vector3.one * 0.17f, sala);
        foreach (var p in new[] { new Vector3(-mx + 0.7f, 0, 1f), new Vector3(mx - 0.7f, 0, 1f), new Vector3(-mx + 0.7f, 0, 9.6f), new Vector3(mx - 0.7f, 0, 9.6f) })
        {
            Cilindro(Mat(Hex(0xb5651d), Tex.Ladrillo), p + Vector3.up * 0.28f, 0.32f, 0.56f, sala);
            for (int i = 0; i < 7; i++)
                Bola(Mat(Hex(i % 2 == 0 ? 0x2e7d32 : 0x43a047), Tex.Liso, 0.35f), p + new Vector3(Mathf.Sin(i * 2.3f) * 0.22f, 0.75f + i * 0.09f, Mathf.Cos(i * 2.3f) * 0.22f), new Vector3(0.42f, 0.24f, 0.42f), sala);
        }
        for (float z = 12; z < d - 2; z += 14)
            foreach (float s in new[] { -1f, 1f })
            {
                if (s < 0 && Mathf.Abs(z - ZPuerta) < 3 || JuntoAPuerta(s, z)) continue;
                var p = new Vector3(s * (mx - 0.3f), Altura(z) + 0.95f, z);
                Cilindro(Mat(Hex(0xd50000), Tex.Liso, 0.8f), p, 0.13f, 0.55f, sala);
                Cilindro(Oscuro, p + Vector3.up * 0.34f, 0.05f, 0.14f, sala);
            }
        // Reloj grande en la pared del fondo
        var r = new Vector3(0, alto - 1.3f, d - 0.12f);
        Malla(Toro(0.8f, 0.09f), Oro, r, sala, false).localRotation = Rot(90, 0, 0);
        Cilindro(Blanco, r + new Vector3(0, 0, 0.04f), 0.8f, 0.04f, sala).localRotation = Rot(90, 0, 0);
        Caja(Negro, r + new Vector3(0, 0.22f, -0.02f), new Vector3(0.07f, 0.5f, 0.02f), sala, 0);
        Caja(Negro, r + new Vector3(0.16f, 0, -0.02f), new Vector3(0.36f, 0.07f, 0.02f), sala, 0);
    }
}
