using UnityEngine;

// Escenas animadas dibujadas con formas (no necesitan imagenes)
public static class Dibujo
{
    static readonly int[] Ropa = { 0xff5d73, 0x2ec4a6, 0xffb020, 0x6c7bff };
    static readonly int[] Piel = { 0xf2c9a0, 0xc98e63, 0xe8b48a, 0x8d5a3b };

    static void Fondo(Rect r, int f, float t)
    {
        int[] cielo = { 0xffe2b8, 0xcfd8ea, 0x9fd3f5, 0x1d1b4a, 0x8fd0ff, 0x7cc6ff, 0x141a3d, 0x3a2433 };
        int[] piso = { 0xb9774a, 0x7b7f91, 0x555a6b, 0x4e7a42, 0x5fae52, 0x3f9b45, 0x6b3f46, 0x4a3b36 };
        f = Mathf.Abs(f) % cielo.Length;
        UI.Caja(r, UI.C(cielo[f]));
        float suelo = r.y + r.height * 0.72f;
        if (f == 2) // ventanas de la micro con la calle pasando
            for (int i = 0; i < 5; i++)
            {
                UI.Caja(new Rect(r.x + 20 + i * r.width / 5, r.y + 40, r.width / 5 - 30, r.height * 0.4f), UI.C(0xe8f6ff), 18);
                float x = Mathf.Repeat(i * 190 - t * 420, r.width - 60);
                UI.Caja(new Rect(r.x + x, r.y + 110, 22, 70), UI.C(0x3f8f55), 10);
            }
        if (f == 3 || f == 6) // noche con estrellas o fuegos artificiales
        {
            for (int i = 0; i < 40; i++)
                UI.Circulo(r.x + (i * 137 % 997) / 997f * r.width, r.y + (i * 71 % 211) / 211f * r.height * 0.6f, 2, Color.white);
            if (f == 6)
                for (int k = 0; k < 3; k++)
                {
                    float p = Mathf.Repeat(t * 0.6f + k * 0.37f, 1);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6;
                        UI.Circulo(r.x + r.width * (0.2f + 0.3f * k) + Mathf.Cos(a) * p * 90,
                                   r.y + 100 + (k % 2) * 50 + Mathf.Sin(a) * p * 90, 6 * (1 - p), UI.C(Ropa[(k + 2) % 4]));
                    }
                }
        }
        if (f == 4 || f == 5) UI.Circulo(r.x + r.width - 90, r.y + 80, 45, UI.C(0xffe066));
        if (f == 5) // arco
        {
            float x = r.x + r.width * 0.25f, w = r.width * 0.5f;
            UI.Caja(new Rect(x, r.y + 120, w, 12), Color.white);
            UI.Caja(new Rect(x, r.y + 120, 12, suelo - r.y - 120), Color.white);
            UI.Caja(new Rect(x + w - 12, r.y + 120, 12, suelo - r.y - 120), Color.white);
        }
        if (f == 0 || f == 1)
            for (int i = 0; i < 3; i++) UI.Caja(new Rect(r.x + 60 + i * r.width / 3, r.y + 50, 150, 110), UI.C(f == 0 ? 0xffffff : 0x8fb8de, 0.7f), 10);
        if (f == 7) for (int i = 0; i < 9; i++) UI.Circulo(r.x + i * r.width / 8, r.y, 50 + i % 3 * 18, UI.C(0x21131d));
        UI.Caja(new Rect(r.x, suelo, r.width, r.yMax - suelo), UI.C(piso[f]));
    }

    // boca: 0 cerrada, 1 abierta al maximo. hablando: indice del personaje o -1
    public static void Escena(Rect r, Escena e, float t, int hablando, int gesto, float boca)
    {
        Fondo(r, e.fondo, t);
        int n = Mathf.Max(1, e.personajes.Count);
        float esc = r.height / 450f;
        for (int i = 0; i < n; i++)
        {
            bool yo = i == hablando;
            float x = r.x + r.width * (i + 1f) / (n + 1f), y = r.y + r.height * 0.86f;
            float tam = esc, mira = i < n / 2f ? 1 : -1;
            y += Mathf.Sin(t * 2 + i * 2) * 3 * esc;
            if (yo && gesto == 1) y -= Mathf.Abs(Mathf.Sin(t * 8)) * 45 * esc;
            if (yo && gesto == 2) x += Mathf.Sin(t * 45) * 7 * esc;
            if (yo && gesto == 3) tam = esc * 1.22f;
            if (yo && gesto == 4) mira = -mira;
            Mono(x, y, tam, i, mira, yo ? boca : 0, t);
            UI.Texto(new Rect(x - 110, r.y + r.height * 0.87f, 220, 30), e.personajes[i], Mathf.RoundToInt(18 * esc),
                yo ? UI.C(0xffe066) : Color.white, TextAnchor.MiddleCenter, true);
        }
    }

    static void Mono(float x, float y, float k, int i, float mira, float boca, float t)
    {
        var ropa = UI.C(Ropa[i % 4]);
        var piel = UI.C(Piel[i % 4]);
        var negro = UI.C(0x1b1420);
        UI.Caja(new Rect(x - 70 * k, y - 10 * k, 140 * k, 22 * k), new Color(0, 0, 0, 0.2f), 11 * k);
        UI.Caja(new Rect(x - 55 * k, y - 130 * k, 110 * k, 130 * k), ropa, 40 * k);
        float cy = y - 185 * k;
        UI.Circulo(x, cy, 68 * k, piel);
        UI.Caja(new Rect(x - 62 * k, cy - 76 * k, 124 * k, 36 * k), UI.C(Ropa[(i + 2) % 4]), 18 * k); // gorro
        bool parpadeo = Mathf.Repeat(t + i * 1.3f, 3.5f) < 0.12f;
        for (int o = -1; o <= 1; o += 2)
        {
            float ox = x + o * 24 * k + mira * 10 * k;
            if (parpadeo) UI.Caja(new Rect(ox - 12 * k, cy - 12 * k, 24 * k, 4 * k), negro);
            else
            {
                UI.Circulo(ox, cy - 12 * k, 14 * k, Color.white);
                UI.Circulo(ox + mira * 5 * k, cy - 11 * k, 7 * k, negro);
            }
        }
        float alto = (6 + 34 * Mathf.Clamp01(boca)) * k;
        UI.Caja(new Rect(x - 22 * k + mira * 10 * k, cy + 20 * k, 44 * k, alto), negro, Mathf.Min(alto / 2, 20 * k));
    }
}
