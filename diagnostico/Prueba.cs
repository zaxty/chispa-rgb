using System;
namespace ChispaRgb
{
    /// Prueba de color: placa ROJA, disipador VERDE, teclado AZUL.
    static class Prueba
    {
        static void Paso(string n, Action f) { try { f(); Console.WriteLine(n + ": orden aceptada"); } catch (Exception e) { Console.WriteLine(n + ": ERROR " + e.Message); } }
        static void Main()
        {
            string resp = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"herramientas\chispa-rgb\teclado-original.txt");
            Paso("PLACA rojo", () => { using (var x = Placa.Abrir()) x.Poner(1, 255, 0, 0, 100); });
            Paso("PRISM verde", () => { using (var x = Prism.Abrir()) x.Poner(1, 0, 255, 0, 100); });
            Paso("TECLADO azul", () => { using (var x = Teclado.Abrir()) { x.Poner(6, 0, 0, 255, 75, resp); Console.WriteLine("  config " + Hid.Hex(x.Config(), 10)); } });
        }
    }
}
