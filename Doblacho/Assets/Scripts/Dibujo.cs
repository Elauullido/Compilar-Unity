using UnityEngine;

// Escenas animadas dibujadas con formas (arte propio)
public static class Dibujo
{
    static readonly int[] Ropa = { 0xff4f6d, 0x19d3b1, 0xffb020, 0x7c5cff };
    static readonly int[] Piel = { 0xffd3a8, 0xc98e63, 0xf0bd92, 0x96603f };
    static readonly int[] Pelo = { 0x4a2b1d, 0x1d1730, 0xd9622b, 0x2d4bc4 };

    static void Caja(float x, float y, float w, float h, int color, float radio, float borde, float k)
    {
        var r = new Rect(x * k, y * k, w * k, h * k);
        if (borde > 0) UI.Forma(r, UI.C(color), radio * k, borde * k); else UI.Caja(r, UI.C(color), radio * k);
    }
    static void Bola(float x, float y, float radio, int color, float borde, float k)
    {
        if (borde > 0) UI.Bola(x * k, y * k, radio * k, UI.C(color), borde * k); else UI.Circulo(x * k, y * k, radio * k, UI.C(color));
    }

    // Dibuja en un lienzo de 800x450 escalado al rectangulo
    static void Fondo(int f, float t, float k, float ancho)
    {
        int[] cielo = { 0xffd9a0, 0xbcd0f5, 0x8fd6ff, 0x211a5c, 0x86d2ff, 0x66bfff, 0x161a48, 0x3a1830 };
        int[] bajo = { 0xffeccb, 0xdfe8ff, 0xd8f2ff, 0x5a3a8c, 0xd9f3ff, 0xc4e9ff, 0x3d3a7a, 0x80303c };
        int[] piso = { 0xc47a45, 0x6d7391, 0x4d5266, 0x477a3e, 0x62b84f, 0x3fa745, 0x50355c, 0x4b3430 };
        f = Mathf.Abs(f) % 8;
        var medio = Color.Lerp(UI.C(cielo[f]), UI.C(bajo[f]), 0.5f);
        UI.Caja(new Rect(0, 0, ancho, 450 * k), UI.C(cielo[f]));
        UI.Caja(new Rect(0, 140 * k, ancho, 100 * k), medio);
        UI.Caja(new Rect(0, 230 * k, ancho, 90 * k), UI.C(bajo[f]));
        float w = ancho / k;

        switch (f)
        {
            case 0: // cocina
                for (int i = 0; i < 12; i++) { Caja(i * 80, 215, 76, 52, 0xfff7e8, 6, 0, k); Caja(i * 80 - 40, 271, 76, 52, 0xffe9c4, 6, 0, k); }
                Caja(60, 90, 170, 110, 0xaee3ff, 14, 7, k); Caja(141, 90, 8, 110, 0x160e28, 0, 0, k); Caja(60, 142, 170, 8, 0x160e28, 0, 0, k);
                Caja(w - 270, 150, 210, 14, 0x8a4f2d, 6, 4, k);
                for (int i = 0; i < 3; i++) Caja(w - 250 + i * 66, 106, 42, 44, Ropa[i], 10, 4, k);
                break;
            case 1: // oficina
                Caja(50, 80, 230, 150, 0x8ec5ff, 12, 7, k);
                for (int i = 0; i < 5; i++) Caja(62 + i * 43, 150 - i % 3 * 24, 34, 80 + i % 3 * 24, 0x7388bd, 4, 0, k);
                Caja(w - 240, 90, 90, 70, 0xffffff, 8, 5, k); Bola(w - 195, 125, 20, 0xffc93c, 0, k);
                Caja(w - 130, 120, 70, 90, 0xffffff, 8, 5, k); Caja(w - 112, 140, 34, 50, 0x19d3b1, 12, 0, k);
                Caja(w - 88, 255, 34, 66, 0xc96a3d, 8, 4, k); Bola(w - 71, 240, 30, 0x3fa745, 4, k);
                break;
            case 2: // micro
                for (int i = 0; i < 5; i++)
                {
                    float x = i * w / 5 + 14;
                    Caja(x, 70, w / 5 - 30, 150, 0xeaf8ff, 22, 7, k);
                    float a = x + Mathf.Repeat(i * 53 - t * 260, w / 5 - 70);
                    Caja(a + 10, 160, 14, 55, 0x7a4b2a, 3, 0, k); Bola(a + 17, 150, 24, 0x52b35a, 0, k);
                }
                Caja(0, 38, w, 10, 0xffc93c, 4, 3, k);
                for (int i = 0; i < 7; i++) { Caja(60 + i * 115, 45, 7, 40, 0x160e28, 2, 0, k); Bola(63 + i * 115, 92, 13, 0xffc93c, 4, k); }
                for (int i = 0; i < 6; i++) Caja(20 + i * 140, 250, 96, 110, 0x2f6fd6, 24, 5, k);
                break;
            case 3: // fonda
                for (int i = 0; i < 45; i++) Bola(i * 137 % 997 / 997f * w, i * 71 % 211, 1.6f + Mathf.Sin(t * 3 + i), 0xffffff, 0, k);
                Caja(40, 190, 220, 130, 0xb5713c, 8, 5, k);
                for (int i = 0; i < 6; i++) Caja(30 + i * 40, 165, 40, 38, i % 2 == 0 ? 0xff4f6d : 0xffffff, 14, 3, k);
                for (int i = 0; i < 22; i++)
                {
                    float x = i * w / 21, y = 38 + Mathf.Sin(i * Mathf.PI / 7) * 18 + Mathf.Sin(t * 2 + i) * 3;
                    Caja(x - 13, y, 26, 32, i % 3 == 0 ? 0xd52b1e : i % 3 == 1 ? 0xffffff : 0x1c4fd0, 4, 3, k);
                }
                break;
            case 4: // patio
                Bola(w - 90, 80, 42, 0xffe066, 5, k);
                Nube(Mathf.Repeat(t * 14, w + 200) - 100, 80, k); Nube(Mathf.Repeat(t * 9 + 420, w + 200) - 100, 140, k);
                for (int i = 0; i < 16; i++) Caja(i * 62 + 8, 235, 44, 90, 0xd99a5b, 12, 4, k);
                Caja(0, 265, w, 12, 0x9b5f30, 2, 3, k);
                Caja(w - 190, 270, 130, 46, 0x2b2b35, 18, 5, k);
                for (int i = 0; i < 3; i++) { float p = Mathf.Repeat(t * 0.4f + i * 0.33f, 1); UI.Circulo((w - 125 + Mathf.Sin(p * 6) * 14) * k, (255 - p * 110) * k, (8 + p * 22) * k, new Color(1, 1, 1, 0.55f * (1 - p))); }
                break;
            case 5: // cancha
                for (int i = 0; i < 130; i++)
                    Bola(i * 61 % 800 * w / 800f, 130 + i % 4 * 26 + Mathf.Abs(Mathf.Sin(t * 5 + i)) * -6, 13, Ropa[i * 7 % 4], 0, k);
                Caja(0, 235, w, 20, 0xffffff, 0, 3, k);
                float gx = w * 0.25f, gw = w * 0.5f;
                for (int i = 1; i < 12; i++) Caja(gx + i * gw / 12, 105, 2, 220, 0xeeeeee, 0, 0, k);
                for (int i = 1; i < 8; i++) Caja(gx, 105 + i * 27, gw, 2, 0xeeeeee, 0, 0, k);
                Caja(gx, 98, gw, 12, 0xffffff, 5, 4, k); Caja(gx, 104, 12, 218, 0xffffff, 5, 4, k); Caja(gx + gw - 12, 104, 12, 218, 0xffffff, 5, 4, k);
                break;
            case 6: // noche de fuegos
                for (int i = 0; i < 40; i++) Bola(i * 137 % 997 / 997f * w, i * 71 % 211, 2, 0xffffff, 0, k);
                for (int n = 0; n < 3; n++)
                {
                    float p = Mathf.Repeat(t * 0.55f + n * 0.37f, 1);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * Mathf.PI / 7;
                        Bola(w * (0.18f + 0.32f * n) + Mathf.Cos(a) * p * 100, 95 + n % 2 * 55 + Mathf.Sin(a) * p * 100, 8 * (1 - p), Ropa[(n + 2) % 4], 0, k);
                    }
                }
                for (int i = 0; i < 10; i++)
                {
                    float alto = 70 + i * 47 % 90;
                    Caja(i * w / 10, 320 - alto, w / 10 - 6, alto + 10, 0x100c30, 4, 0, k);
                    for (int v = 0; v < 6; v++) Caja(i * w / 10 + 12 + v % 2 * 30, 330 - alto + v / 2 * 24, 12, 12, 0xffd86b, 2, 0, k);
                }
                break;
            default: // cueva
                for (int i = 0; i < 4; i++) UI.Circulo(w * k / 2, 330 * k, (260 - i * 55) * k, UI.C(0xff7a2d, 0.13f));
                for (int i = 0; i < 12; i++) Caja(i * w / 11 - 22, -40, 44, 70 + i * 53 % 80, 0x1d0f1a, 22, 0, k);
                Caja(-60, 130, 140, 230, 0x2a1622, 60, 0, k); Caja(w - 80, 100, 140, 260, 0x2a1622, 60, 0, k);
                break;
        }
        Caja(-10, 320, w + 20, 140, piso[f], 0, 5, k);
        for (int i = 0; i < 8; i++) UI.Caja(new Rect(i * w / 8 * k, 325 * k, w / 16 * k, 125 * k), new Color(0, 0, 0, 0.07f));
    }

    static void Nube(float x, float y, float k)
    {
        Bola(x, y, 24, 0xffffff, 0, k); Bola(x + 30, y - 10, 30, 0xffffff, 0, k); Bola(x + 62, y, 22, 0xffffff, 0, k);
    }

    // boca: 0 cerrada, 1 abierta al maximo. hablando: indice del personaje o -1
    public static void Escena(Rect r, Escena e, float t, int hablando, int gesto, float boca)
    {
        float k = r.height / 450f;
        GUI.BeginGroup(r);
        Fondo(e.fondo, t, k, r.width);
        int n = Mathf.Max(1, e.personajes.Count);
        for (int i = 0; i < n; i++)
        {
            bool yo = i == hablando;
            float x = r.width * (i + 1f) / (n + 1f), y = r.height * 0.9f;
            float tam = k, mira = i < n / 2f ? 1 : -1;
            y += Mathf.Sin(t * 2 + i * 2) * 3 * k;
            if (yo && gesto == 1) y -= Mathf.Abs(Mathf.Sin(t * 8)) * 45 * k;
            if (yo && gesto == 2) x += Mathf.Sin(t * 45) * 7 * k;
            if (yo && gesto == 3) tam = k * 1.1f;
            if (yo && gesto == 4) mira = -mira;
            Mono(x, y, tam, i, mira, yo ? boca : 0, t, yo);
            if (r.height > 250)
            {
                var placa = new Rect(r.width * (i + 1f) / (n + 1f) - 80 * k, r.height - 40 * k, 160 * k, 30 * k);
                UI.Forma(placa, yo ? UI.Sol : UI.Borde, 14 * k, 3 * k);
                UI.Texto(placa, e.personajes[i], Mathf.RoundToInt(19 * k), yo ? UI.Borde : Color.white, TextAnchor.MiddleCenter, true);
            }
        }
        GUI.EndGroup();
    }

    static void Mono(float x, float y, float k, int i, float mira, float boca, float t, bool habla)
    {
        var ropa = UI.C(Ropa[i % 4]);
        var piel = UI.C(Piel[i % 4]);
        var pelo = UI.C(Pelo[i % 4]);
        float b = 5 * k;
        UI.Caja(new Rect(x - 80 * k, y - 12 * k, 160 * k, 28 * k), new Color(0, 0, 0, 0.28f), 14 * k);
        // brazos
        float mueve = habla ? Mathf.Sin(t * 9) * 16 * k : 0;
        UI.Forma(new Rect(x - 80 * k, y - 112 * k + mueve, 30 * k, 78 * k), ropa, 15 * k, b);
        UI.Forma(new Rect(x + 50 * k, y - 112 * k - mueve, 30 * k, 78 * k), ropa, 15 * k, b);
        UI.Bola(x - 65 * k, y - 34 * k + mueve, 15 * k, piel, b);
        UI.Bola(x + 65 * k, y - 34 * k - mueve, 15 * k, piel, b);
        UI.Forma(new Rect(x - 55 * k, y - 132 * k, 110 * k, 128 * k), ropa, 40 * k, b);
        UI.Caja(new Rect(x - 18 * k, y - 132 * k, 36 * k, 24 * k), Color.white, 12 * k);
        float cy = y - 190 * k;
        int estilo = i % 4;
        if (estilo == 1) { UI.Bola(x - 66 * k, cy + 6 * k, 32 * k, pelo, b); UI.Bola(x + 66 * k, cy + 6 * k, 32 * k, pelo, b); }
        if (estilo == 2) for (int p = -2; p <= 2; p++) UI.Bola(x + p * 30 * k, cy - (60 - p * p * 5) * k, 24 * k, pelo, b);
        UI.Bola(x, cy, 70 * k, piel, b);
        if (estilo == 0) { UI.Forma(new Rect(x - 62 * k, cy - 80 * k, 124 * k, 38 * k), UI.C(Ropa[2]), 19 * k, b); UI.Forma(new Rect(x + mira * 30 * k - 42 * k, cy - 52 * k, 84 * k, 14 * k), UI.C(Ropa[2]), 7 * k, b); }
        else if (estilo == 3) { UI.Forma(new Rect(x - 70 * k, cy - 78 * k, 140 * k, 30 * k), pelo, 15 * k, b); UI.Forma(new Rect(x - 84 * k, cy - 20 * k, 24 * k, 52 * k), UI.Borde, 12 * k, 2 * k); UI.Forma(new Rect(x + 60 * k, cy - 20 * k, 24 * k, 52 * k), UI.Borde, 12 * k, 2 * k); }
        else UI.Forma(new Rect(x - 55 * k, cy - 72 * k, 110 * k, 30 * k), pelo, 15 * k, b);
        bool parpadeo = Mathf.Repeat(t + i * 1.3f, 3.5f) < 0.12f;
        for (int o = -1; o <= 1; o += 2)
        {
            float ox = x + o * 25 * k + mira * 10 * k;
            UI.Caja(new Rect(ox - 15 * k, cy - (habla ? 38 : 32) * k, 30 * k, 7 * k), UI.Borde, 3 * k);
            UI.Circulo(x + o * 45 * k + mira * 6 * k, cy + 18 * k, 11 * k, new Color(1, 0.3f, 0.4f, 0.4f));
            if (parpadeo) UI.Caja(new Rect(ox - 13 * k, cy - 8 * k, 26 * k, 6 * k), UI.Borde, 3 * k);
            else
            {
                UI.Bola(ox, cy - 7 * k, 15 * k, Color.white, 3 * k);
                UI.Circulo(ox + mira * 5 * k, cy - 6 * k, 8 * k, UI.Borde);
                UI.Circulo(ox + mira * 8 * k, cy - 10 * k, 3 * k, Color.white);
            }
        }
        float alto = (8 + 36 * Mathf.Clamp01(boca)) * k;
        var bocaR = new Rect(x - 23 * k + mira * 10 * k, cy + 24 * k, 46 * k, alto);
        UI.Forma(bocaR, UI.C(0x5a1030), Mathf.Min(alto / 2, 21 * k), 3 * k);
        if (alto > 26 * k) UI.Caja(new Rect(bocaR.x + 10 * k, bocaR.yMax - 12 * k, 26 * k, 10 * k), UI.C(0xff7d93), 5 * k);
    }
}
