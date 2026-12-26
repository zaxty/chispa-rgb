using System; using System.IO; using System.Media; using System.Text; using System.Threading;
namespace ChispaRgb
{
    static class DiagMusica
    {
        // Golpes de 90 Hz muy bajitos: 0,2 s de sonido y 0,3 s de silencio.
        static MemoryStream Tono()
        {
            int hz = 48000, n = hz * 5; var m = new MemoryStream(); var w = new BinaryWriter(m);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int i = 0; i < n; i++) w.Write((short)(i % (hz / 2) < hz / 5 ? 1000 * Math.Sin(2 * Math.PI * 90 * i / hz) : 0));
            m.Position = 0; return m;
        }
        static string Muestra(int seg)
        {
            double min = 1, max = 0; int subidas = 0; double a = 0; var s = new StringBuilder();
            for (int i = 0; i < seg * 20; i++) { Thread.Sleep(50); double f = Musica.Fuerza; if (f < min) min = f; if (f > max) max = f; if (a < 0.5 && f >= 0.5) subidas++; a = f; if (i < 30) s.Append((int)(f * 9)); }
            return "min " + min.ToString("0.00") + " max " + max.ToString("0.00") + " golpes " + subidas + " " + s;
        }
        static void Main()
        {
            var a = Ajustes.Leer(); a.Placa = a.Prism = a.Teclado = a.Gpu = true; a.Windows = true; a.Modo = 5; a.Brillo = 75;
            Console.WriteLine("aplicar: [" + string.Join("; ", a.Aplicar().ToArray()) + "]"); Musica.Iniciar(a);
            Thread.Sleep(1500); Console.WriteLine("antes  " + Muestra(2));
            lock (Musica.Envios) Musica.Envios.Clear();
            using (var p = new SoundPlayer(Tono())) { p.Play(); Console.WriteLine("tono   " + Muestra(5)); }
            lock (Musica.Envios) foreach (var x in Musica.Envios) Console.WriteLine("  " + x.Key + ": " + (x.Value / 5.0) + " cambios/s");
            Thread.Sleep(500); Console.WriteLine("despues " + Muestra(2));
            var t = System.Diagnostics.Stopwatch.StartNew(); Musica.Parar(); Console.WriteLine("parar " + t.ElapsedMilliseconds + " ms; CPU total " + (int)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds + " ms");
            a.Modo = 1; Console.WriteLine("volver a fijo: [" + string.Join("; ", a.Aplicar().ToArray()) + "]");
            using (var x = Teclado.Abrir()) Console.WriteLine("teclado guardado " + Hid.Hex(x.Config(), 9));
            string f = Path.Combine(Ajustes.Dir, "error.txt"); Console.WriteLine("errores: " + (File.Exists(f) ? File.ReadAllText(f) : "ninguno"));
        }
    }
}
