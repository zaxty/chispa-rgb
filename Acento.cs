using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace ChispaRgb
{
    /// Color de enfasis de Windows y aviso cuando cambia.
    static class Acento
    {
        const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
        [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(SafeRegistryHandle k, bool sub, int filtro, SafeWaitHandle ev, bool asinc);

        public static Color Leer()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Clave))
            {
                object o = k == null ? null : k.GetValue("AccentColorMenu"); if (!(o is int)) return Color.FromArgb(0x00, 0x78, 0xD4);
                int v = (int)o; return Color.FromArgb(v & 0xFF, (v >> 8) & 0xFF, (v >> 16) & 0xFF); // Windows lo guarda como ABGR
            }
        }
        /// Mismo tono, con la fuerza que necesita un LED: los colores apagados se verian blancos.
        public static Color Vivo(Color c)
        {
            double max = Math.Max(c.R, Math.Max(c.G, c.B)), min = Math.Min(c.R, Math.Min(c.G, c.B));
            if (max == 0 || (max - min) / max < 0.06) return Color.White;
            double s = Math.Max(0.9, (max - min) / max);
            Func<int, int> f = x => (int)Math.Round(255 * (1 - s * (max - x) / (max - min)));
            return Color.FromArgb(f(c.R), f(c.G), f(c.B));
        }
        /// Espera dormido (sin gastar CPU) y avisa cuando Windows cambia de color. Corre en un hilo de fondo.
        public static void Vigilar(Action aviso)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Clave)) using (var ev = new AutoResetEvent(false))
            {
                if (k == null) return;
                int ultimo = Leer().ToArgb();
                while (true)
                {
                    if (RegNotifyChangeKeyValue(k.Handle, false, 4, ev.SafeWaitHandle, true) != 0) return;
                    if (Leer().ToArgb() == ultimo) ev.WaitOne();
                    Thread.Sleep(400); // Windows escribe varios valores seguidos
                    int ahora = Leer().ToArgb(); if (ahora == ultimo) continue;
                    ultimo = ahora; aviso();
                }
            }
        }
        public static void Registrar(System.Collections.Generic.List<string> e)
        {
            string f = Path.Combine(Ajustes.Dir, "error.txt");
            if (e.Count > 0) File.WriteAllLines(f, e.ToArray()); else if (File.Exists(f)) File.Delete(f);
        }
    }
}
