using System;
using UnityEngine;

// Si pierdes, tu primo Juanito presta una sola vez: cobra 25% de interes y se queda con el 5% de cada venta.
// Perder debiendo borra todo, hasta la ciudad.
public partial class Juego
{
    const double Interes = 0.25, Cuotita = 0.05;
    double deuda;
    bool prestado, quiebra;

    double Prestable => Cuota;

    void PedirPrestamo()
    {
        if (esInvitado || fase != Derrota_ || prestado) return;
        prestado = true;
        double monto = Prestable;
        deuda = Math.Ceiling(monto * (1 + Interes));
        double parte = Math.Floor(monto / (1 + otros.Count));
        yo.dinero += parte;
        foreach (var o in otros.Values) o.dinero += parte;
        VaciarFabrica();
        EntrarFase(Descanso_);
        Anunciar("Juanito prestó $" + Num(monto) + ". Deben $" + Num(deuda));
        Guardar();
    }

    // De cada venta Juanito se lleva un poco; devuelve lo que queda para el vendedor
    double CobrarJuanito(double venta)
    {
        if (deuda <= 0) return venta;
        double cobro = Math.Min(deuda, venta * Cuotita);
        deuda -= cobro;
        if (deuda < 0.5) { deuda = 0; Anunciar("¡Deuda con Juanito pagada!"); }
        return venta - cobro;
    }

    void PagarTodo(Jugador j)
    {
        if (fase != Descanso_ && fase != Victoria_ || deuda <= 0 || j.dinero < deuda) return;
        j.dinero -= deuda;
        deuda = 0;
        Sonar(sMoneda, 0.8f, 0.8f);
        Anunciar("¡Deuda con Juanito pagada!");
        Guardar();
    }

    void PedirPago() { if (esInvitado) red.Todos("J"); else PagarTodo(yo); }

    // Perder debiendo: se va todo
    void Embargar()
    {
        quiebra = deuda > 0;
        if (!quiebra) return;
        for (int i = 0; i < ciudad.Length; i++) ciudad[i] = '0';
    }
}
