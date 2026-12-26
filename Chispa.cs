using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Chispa RGB")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace ChispaRgb
{
    /// Lo que el usuario eligio. Se guarda en config.txt junto al programa.
    class Ajustes
    {
        public Color Color = Color.FromArgb(0x2F, 0x7B, 0xF6);
        public int Brillo = 75, Modo = 1; // 0 apagado, 1 fijo, 2 respirar, 4 ciclo, 5 musica
        public bool Placa = true, Prism = true, Teclado = true, Gpu = true, Windows = true;
        public static string Dir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        static string Ruta { get { return Path.Combine(Dir, "config.txt"); } }
        public static Ajustes Leer()
        {
            var a = new Ajustes();
            try
            {
                foreach (string l in File.ReadAllLines(Ruta))
                {
                    var p = l.Split('='); if (p.Length != 2) continue;
                    switch (p[0])
                    {
                        case "color": a.Color = Color.FromArgb(255, Color.FromArgb(int.Parse(p[1], NumberStyles.HexNumber))); break;
                        case "brillo": a.Brillo = Math.Max(5, Math.Min(100, int.Parse(p[1]))); break;
                        case "modo": int m = int.Parse(p[1]); if (m == 0 || m == 1 || m == 2 || m == 4 || m == 5) a.Modo = m; break;
                        case "placa": a.Placa = p[1] == "1"; break;
                        case "prism": a.Prism = p[1] == "1"; break;
                        case "teclado": a.Teclado = p[1] == "1"; break;
                        case "gpu": a.Gpu = p[1] == "1"; break;
                        case "windows": a.Windows = p[1] == "1"; break;
                    }
                }
            }
            catch (IOException) { } catch (FormatException) { }
            return a;
        }
        public void Guardar()
        {
            File.WriteAllLines(Ruta, new[] { "color=" + (Color.ToArgb() & 0xFFFFFF).ToString("X6"), "brillo=" + Brillo, "modo=" + Modo,
                "placa=" + (Placa ? 1 : 0), "prism=" + (Prism ? 1 : 0), "teclado=" + (Teclado ? 1 : 0), "gpu=" + (Gpu ? 1 : 0), "windows=" + (Windows ? 1 : 0) });
        }
        /// Manda los ajustes a los equipos marcados. Devuelve los errores.
        public List<string> Aplicar()
        {
            // El arranque y la ventana pueden coincidir: uno a la vez.
            using (var mx = new Mutex(false, "ChispaRGB.Luces"))
            {
                bool mio; try { mio = mx.WaitOne(10000); } catch (AbandonedMutexException) { mio = true; }
                if (!mio) return new List<string> { "Las luces estan ocupadas" };
                try { return AplicarYa(); } finally { mx.ReleaseMutex(); }
            }
        }
        List<string> AplicarYa()
        {
            if (Windows) Color = Acento.Vivo(Acento.Leer());
            var err = new List<string>(); int m = Modo == 0 || Modo == 5 ? 1 : Modo, b = Modo == 0 ? 0 : Brillo; Color c = Modo == 0 ? Color.Black : Color;
            if (Placa) Uno(err, "Placa", () => { using (var x = ChispaRgb.Placa.Abrir()) { if (x == null) throw new IOException("no aparece"); x.Poner(m, c.R, c.G, c.B, b); } });
            if (Prism) Uno(err, "Disipador", () => { using (var x = ChispaRgb.Prism.Abrir()) { if (x == null) throw new IOException("no aparece"); x.Poner(m, c.R, c.G, c.B, b); } });
            if (Teclado) Uno(err, "Teclado", () =>
            {
                using (var x = ChispaRgb.Teclado.Abrir())
                {
                    if (x == null) throw new IOException("no aparece");
                    x.Poner(m == 2 ? 5 : m == 4 ? 4 : 6, c.R, c.G, c.B, b, Path.Combine(Dir, "teclado-original.txt"));
                }
            });
            if (Gpu) Uno(err, "GPU", () =>
            {
                var x = ChispaRgb.Gpu.Abrir(); if (x == null) throw new IOException("no aparece");
                x.Poner(m, c.R, c.G, c.B, b, Path.Combine(Dir, "gpu-original.txt"));
            });
            return err;
        }
        static void Uno(List<string> e, string n, Action f) { try { f(); } catch (Exception x) { e.Add(n + ": " + x.Message); } }
    }

    static class Programa
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length > 1 && args[0] == "--foto")
            {
                // Captura de la ventana para revisarla sin tocar las luces.
                var f = new Ventana(Ajustes.Leer()) { Salir = true };
                f.Shown += (s, e) => { f.Refresh(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(args[1]); } f.Close(); };
                Application.Run(f); return 0;
            }
            bool nueva; using (var mx = new Mutex(true, "ChispaRGB", out nueva)) using (var abrir = new EventWaitHandle(false, EventResetMode.AutoReset, "ChispaRGB.Abrir"))
            {
                bool inicio = args.Length > 0 && args[0] == "--aplicar";
                if (!nueva) { if (!inicio) abrir.Set(); return 0; } // ya esta en segundo plano: solo mostrarla
                var v = new Ventana(Ajustes.Leer()); v.SegundoPlano(abrir);
                if (inicio) v.AplicarAlInicio(); else v.Mostrar();
                Application.Run();
            }
            return 0;
        }
    }
}