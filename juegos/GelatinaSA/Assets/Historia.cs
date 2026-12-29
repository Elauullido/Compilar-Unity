using System;
using UnityEngine;

// Por que hay que aplastar gelatinas, y los distintos finales
public partial class Juego
{
    static readonly string[] Cuento = {
        "En Villa Cuajada no pasaba nada, hasta que la fábrica de postres de Don Chancho quiso hacer la gelatina más grande del mundo.\n\nLe echó un polvo brillante que cayó del cielo... y la gelatina despertó.",
        "Ahora las gelatinas se multiplican y se comen todo lo dulce, y después todo lo demás.\n\nSi se juntan forman la GRAN CUAJADA, capaz de tragarse el pueblo entero. La única forma de pararlas es aplastarlas y triturarlas.",
        "Don Chancho te contrató: cada ronda hay que venderle su cuota de cubos para mantener la fábrica abierta.\n\nSi la cierra, nadie podrá detenerlas. Aguanta 50 rondas hasta encontrar el Núcleo, el origen de todas." };
    static readonly string[] Diario = {
        "Diario, ronda 10: las gelatinas nuevas traen restos del polvo brillante. Algo las está fabricando.",
        "Diario, ronda 20: Don Chancho no quiere que bajemos al sótano. ¿Qué guarda ahí?",
        "Diario, ronda 30: algunas gelatinas no atacan. Solo miran... como si pidieran ayuda.",
        "Diario, ronda 40: el Núcleo late bajo la fábrica. Falta poco." };

    static readonly string[] NombreFinal = { "Villa Cuajada a salvo", "Las paces", "Alcalde de Villa Cuajada", "Juanito S.A.", "La Gran Cuajada", "Embargo total" };
    static readonly string[] TextoFinal = {
        "Apagaste el Núcleo. Las gelatinas se derritieron en un charco dulce y el pueblo volvió a dormir tranquilo. Don Chancho ahora vende flanes... normales.",
        "En vez de apagar el Núcleo, lo escuchaste. Las gelatinas solo querían un lugar donde rebotar. Hoy trabajan en la fábrica contigo, y nadie tritura a nadie.",
        "Con tu ciudadcita llena de casas y la amenaza controlada, el pueblo te eligió alcalde. Tu primera ley: prohibido el polvo brillante.",
        "Salvaste el pueblo, pero todavía le debías a Juanito. Se quedó con la fábrica como pago. Ahora tú trabajas para él... con interés.",
        "No alcanzaste la cuota y Don Chancho cerró la fábrica. Las gelatinas se juntaron en una sola, enorme, y Villa Cuajada quedó bajo ella.",
        "No le pagaste a Juanito. Se llevó la fábrica, las herramientas y hasta tu ciudad. Sin nadie que las pare, las gelatinas ganaron." };

    int historia = -1, finales, final_ = -1;
    bool Alcalde => Edificios(1) + Edificios(2) + Edificios(3) + Edificios(4) + Edificios(5) >= 20;

    void EmpezarHistoria() { if (ronda == 1 && !prueba) historia = 0; }

    void Conseguir(int f)
    {
        final_ = f;
        finales |= 1 << f;
        PlayerPrefs.SetInt("v4_finales", finales);
        PlayerPrefs.Save();
    }

    void ElegirFinal(int f)
    {
        if (esInvitado || fase != Victoria_) return;
        Conseguir(f);
        ausentes.Clear();
        Guardar();
    }

    int CuantosFinales { get { int n = 0; for (int i = 0; i < NombreFinal.Length; i++) if ((finales >> i & 1) == 1) n++; return n; } }

    void PantallaHistoria()
    {
        Fondo(new Rect(0, 0, W, 720), new Color(0.05f, 0.02f, 0.1f, 0.94f));
        var r = new Rect(W / 2 - 370, 130, 740, 460);
        Carta(r, Noche, 28);
        Cintillo(W / 2, 90, 440, "LA HISTORIA", Rosa, 42);
        GUI.DrawTexture(new Rect(W / 2 - 60, r.y + 40, 120, 120), iconos[historia == 0 ? 111 : historia == 1 ? 14 : 100]);
        Texto(new Rect(r.x + 50, r.y + 170, r.width - 100, 190), Cuento[historia], 23, Crema, TextAnchor.MiddleCenter, false, 0, true);
        if (Boton(new Rect(W / 2 + 20, r.yMax - 76, 280, 56), historia < Cuento.Length - 1 ? "Siguiente" : "¡A trabajar!", Lima, (int)Ico.Flecha))
            historia = historia < Cuento.Length - 1 ? historia + 1 : -1;
        if (Boton(new Rect(W / 2 - 300, r.yMax - 76, 280, 56), "Saltar", Gris, (int)Ico.Equis)) historia = -1;
    }

    void Victoria()
    {
        Velo(0.7f);
        for (int i = 0; i < 46; i++)
        {
            float x = Mathf.Repeat(i * 173.7f, W), y = Mathf.Repeat(Time.unscaledTime * (60 + i % 7 * 18) + i * 97, 760) - 20;
            Redondo(new Rect(x, y, 10 + i % 3 * 4, 14), ColorBicho[i % 5], 4);
        }
        var r = new Rect(W / 2 - 350, 130, 700, 500);
        Carta(r, Noche, 28);
        var t = TimeSpan.FromSeconds(tiempoJugado);
        // Con deuda el final esta decidido
        if (final_ < 0 && deuda > 0 && !esInvitado) ElegirFinal(3);
        if (final_ < 0)
        {
            Cintillo(W / 2, 86, 520, "EL NÚCLEO", Naranja, 50);
            Texto(new Rect(r.x + 50, r.y + 80, r.width - 100, 90), "Superaste las " + RondaFinal + " rondas en " + (int)t.TotalMinutes + " minutos y encontraste el origen de las gelatinas. ¿Qué haces?", 22, Crema, TextAnchor.MiddleCenter, false, 0, true);
            if (esInvitado) Texto(new Rect(r.x, r.y + 240, r.width, 40), "El anfitrión está decidiendo...", 24, Dorado);
            else
            {
                if (Boton(new Rect(r.x + 90, r.y + 196, 520, 70), "Apagar el Núcleo", Rojo, (int)Ico.Equis)) ElegirFinal(0);
                if (Boton(new Rect(r.x + 90, r.y + 280, 520, 70), "Hacer las paces", Lima, (int)Ico.Gota)) ElegirFinal(1);
                if (Boton(new Rect(r.x + 90, r.y + 364, 520, 70), Alcalde ? "Postular a alcalde" : "Alcalde: pide 20 edificios", Dorado, (int)Ico.Ciudad, Alcalde)) ElegirFinal(2);
            }
            return;
        }
        Cintillo(W / 2, 86, 600, "FINAL " + (final_ + 1) + " DE " + NombreFinal.Length, Naranja, 44);
        Titular(new Rect(r.x, r.y + 80, r.width, 56), NombreFinal[final_], 40, Dorado);
        Texto(new Rect(r.x + 50, r.y + 146, r.width - 100, 140), TextoFinal[final_], 22, Crema, TextAnchor.MiddleCenter, false, 0, true);
        if (Boton(new Rect(r.x + 110, r.y + 308, 480, 72), "Seguir (rondas sin fin)", Lima, (int)Ico.Flecha)) EntrarFase(Descanso_);
        if (Boton(new Rect(r.x + 110, r.y + 398, 480, 62), "Menú principal", Gris, (int)Ico.Puerta)) Transicion("Menú principal", () => { Guardar(); Salir(""); });
    }
}
