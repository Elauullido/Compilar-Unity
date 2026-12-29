using UnityEngine;

// Zona de vestuarios: casilleros, banca y espejo para cambiar de ropa. La ropa la ven todos.
public partial class Juego
{
    static readonly Color[] ColorRopa = { Hex(0x1e88e5), Hex(0xfb8c00), Hex(0x8e24aa), Hex(0x43a047), Hex(0xe53935), Hex(0x23263a) };
    static readonly string[] NombreColor = { "Azul", "Naranja", "Morado", "Verde", "Rojo", "Negro" };
    static readonly string[] NombrePolera = { "Anti gelatinas", "Anti gelatinas negra", "A rayas", "Del jefe" };
    static readonly string[] NombreGorro = { "Gorra", "Casco", "Gelatina", "Corona" };
    Transform maniqui;
    int maniquiDe = -1;

    static int Atuendo(int color, int polera, int gorro) => color + 8 * polera + 64 * gorro;
    static int ColorDeAtuendo(int a) => Mathf.Abs(a) % 8 % ColorRopa.Length;
    static int PoleraDe(int a) => Mathf.Abs(a) / 8 % 8 % NombrePolera.Length;
    static int GorroDe(int a) => Mathf.Abs(a) / 64 % NombreGorro.Length;

    Vector3 PosVestuario => new Vector3(Ancho / 2 - 2.4f, 0, 5);

    void ModeloVestuario(float mx)
    {
        var azul = Mat(Hex(0x3f7fbf), Tex.Metal, 0.5f, 0.4f);
        for (int i = 0; i < 6; i++)
        {
            float z = 2.4f + i * 0.85f;
            Caja(azul, new Vector3(mx - 0.35f, 1.1f, z), new Vector3(0.6f, 2.2f, 0.8f), sala, 0.04f, 1);
            for (int k = 0; k < 3; k++) Caja(Negro, new Vector3(mx - 0.66f, 1.8f - k * 0.1f, z), new Vector3(0.02f, 0.03f, 0.45f), sala, 0);
            Bola(Oro, new Vector3(mx - 0.68f, 1.1f, z + 0.25f), Vector3.one * 0.08f, sala);
        }
        // Banca, alfombra y espejo
        Caja(Madera, new Vector3(mx - 1.5f, 0.45f, 4.5f), new Vector3(0.45f, 0.1f, 3), sala, 0.03f, 1);
        foreach (float z in new[] { 3.2f, 5.8f }) Caja(Oscuro, new Vector3(mx - 1.5f, 0.2f, z), new Vector3(0.35f, 0.4f, 0.12f), sala);
        Caja(Mat(Hex(0x8e3b8a), Tex.Tela), new Vector3(mx - 1.9f, 0.006f, 4.8f), new Vector3(3, 0.012f, 5.6f), sala, 0, 1);
        Caja(Oro, new Vector3(mx - 0.06f, 1.4f, 8.3f), new Vector3(0.1f, 2.3f, 1.3f), sala, 0.03f, 1);
        Caja(Mat(Hex(0xcfe8ff), Tex.Liso, 0.95f, 0.8f), new Vector3(mx - 0.13f, 1.4f, 8.3f), new Vector3(0.03f, 2.1f, 1.1f), sala, 0);
    }

    void Vestir(int atuendo)
    {
        yo.atuendo = atuendo;
        PlayerPrefs.SetInt("atuendo", atuendo);
        PlayerPrefs.Save();
        if (red != null && esInvitado) red.Todos("U " + atuendo);
        Sonar(sPop, 0.5f, 1.2f);
    }

    // El maniqui muestra como te ves mientras eliges
    void AnimarVestuario()
    {
        bool ver = panel == Panel.Vestuario;
        if (!ver)
        {
            if (maniqui != null) { Destroy(maniqui.gameObject); maniqui = null; maniquiDe = -1; }
            return;
        }
        if (maniqui == null || maniquiDe != yo.atuendo)
        {
            if (maniqui != null) Destroy(maniqui.gameObject);
            maniqui = ModeloAvatar(yo.atuendo);
            maniquiDe = yo.atuendo;
        }
        maniqui.position = PosVestuario;
        maniqui.rotation = Quaternion.Euler(0, -90 + Mathf.Sin(Time.unscaledTime) * 35, 0);
        AnimarCuerpo(maniqui, 0, 0, -30);
    }

    void PantallaVestuario()
    {
        var r = new Rect(30, 110, 470, 560);
        Carta(r, Noche, 28);
        Cintillo(r.center.x, 66, 380, "VESTUARIOS", Morado, 40);
        int color = ColorDeAtuendo(yo.atuendo), polera = PoleraDe(yo.atuendo), gorro = GorroDe(yo.atuendo);
        float y = r.y + 70;
        Fila("Color de la gorra", NombreColor[color], ref color, NombreColor.Length, r, ref y);
        Fila("Polera", NombrePolera[polera], ref polera, NombrePolera.Length, r, ref y);
        Fila("En la cabeza", NombreGorro[gorro], ref gorro, NombreGorro.Length, r, ref y);
        bool cerrada = gorro == 3 && finales == 0;
        if (cerrada) Texto(new Rect(r.x, y, r.width, 26), "La corona se gana consiguiendo un final", 17, Naranja);
        int nuevo = Atuendo(color, polera, gorro);
        if (nuevo != yo.atuendo) Vestir(nuevo);
        if (Boton(new Rect(r.x + 110, r.yMax - 80, 250, 58), "Listo", Lima, (int)Ico.Jugar))
        {
            if (cerrada) Vestir(Atuendo(color, polera, 0));
            panel = Panel.Ninguno;
        }
    }

    void Fila(string titulo, string valor, ref int v, int n, Rect r, ref float y)
    {
        Texto(new Rect(r.x, y, r.width, 26), titulo, 18, Apagado);
        v = (v + Selector(new Rect(r.x + 60, y + 30, r.width - 120, 50), valor) + n) % n;
        y += 108;
    }
}
