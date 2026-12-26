using System;
namespace ChispaRgb
{
    /// Solo pregunta: no cambia ninguna luz.
    static class Consulta
    {
        static void Paso(string n, Func<string> f) { try { Console.WriteLine(n + ": " + f()); } catch (Exception e) { Console.WriteLine(n + ": ERROR " + e.Message); } }
        static void Main()
        {
            Paso("PLACA", () => { using (var x = Placa.Abrir()) return x == null ? "no encontrada" : x.Info(); });
            Paso("PRISM", () => { using (var x = Prism.Abrir()) return x == null ? "no encontrado" : x.Info(); });
            Paso("TECLADO", () =>
            {
                using (var x = Teclado.Abrir())
                {
                    if (x == null) return "no encontrado";
                    return "\n  capacidades " + Hid.Hex(x.Capacidades(), 42) + "\n  config      " + Hid.Hex(x.Orden(5, 0x1D, 0, null), 37)
                         + "\n  config 2a   " + Hid.Hex(x.Orden(5, 0x1D, 0, null), 37);
                }
            });
        }
    }
}
