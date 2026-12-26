using System;
namespace ChispaRgb
{
    /// Solo lee la GPU, dos veces, para ver si responde de forma estable.
    static class ConsultaGpu
    {
        static void Main()
        {
            try { var g = Gpu.Abrir(); if (g == null) { Console.WriteLine("GPU no reconocida"); return; } Console.WriteLine(g.Info()); Console.WriteLine(g.Info()); }
            catch (Exception e) { Console.WriteLine("ERROR " + e.Message); }
        }
    }
}
