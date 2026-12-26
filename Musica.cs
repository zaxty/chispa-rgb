using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ChispaRgb
{
    /// Escucha lo que suena en el PC (WASAPI loopback). No graba ni guarda audio: solo calcula un nivel.
    sealed class Oido : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerador { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEnum { void Enumerar(int f, int m, out IntPtr c); void Predeterminado(int flujo, int rol, out IDisp d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDisp
        {
            void Activar(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            void Propiedades(int modo, out IntPtr p); void Id([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IClient
        {
            void Iniciar(int modo, int flags, long dur, long per, IntPtr fmt, IntPtr sesion); void Tam(out uint n); void Latencia(out long l); void Relleno(out uint n);
            void Soporta(int modo, IntPtr f, IntPtr c); void Formato(out IntPtr f); void Periodo(out long a, out long b);
            void Start(); void Stop(); void Reset(); void Evento(IntPtr h); void Servicio(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICaptura { void Leer(out IntPtr d, out int cuadros, out int flags, out long pos, out long qpc); void Soltar(int cuadros); void Siguiente(out int cuadros); }

        readonly IClient cli; readonly ICaptura cap; readonly string id; readonly int canales; readonly double k; double bajo; float[] buf = new float[0];

        static IDisp Salida() { IDisp d; ((IEnum)new Enumerador()).Predeterminado(0, 1, out d); return d; }
        static string IdSalida() { string s; Salida().Id(out s); return s; }

        public Oido()
        {
            IDisp d = Salida(); d.Id(out id); object o; Guid g = typeof(IClient).GUID; d.Activar(ref g, 23, IntPtr.Zero, out o); cli = (IClient)o;
            IntPtr f; cli.Formato(out f);
            try
            {
                canales = Marshal.ReadInt16(f, 2); int hz = Marshal.ReadInt32(f, 4); int bits = Marshal.ReadInt16(f, 14);
                if (bits != 32) throw new IOException("formato de audio no compatible");
                k = 1 - Math.Exp(-2 * Math.PI * 150 / hz); // filtro de graves: 150 Hz
                cli.Iniciar(0, 0x20000, 2000000, 0, f, IntPtr.Zero);
            }
            finally { Marshal.FreeCoTaskMem(f); }
            g = typeof(ICaptura).GUID; cli.Servicio(ref g, out o); cap = (ICaptura)o; cli.Start();
        }
        /// Cambio de audifonos a parlantes, por ejemplo.
        public bool CambioSalida() { return IdSalida() != id; }
        /// Energia desde la ultima lectura, con mas peso en los graves. Sin sonido devuelve 0.
        public double Nivel()
        {
            double sb = 0, st = 0; int total = 0, n; cap.Siguiente(out n);
            while (n > 0)
            {
                IntPtr p; int c, fl; long a, b; cap.Leer(out p, out c, out fl, out a, out b);
                if ((fl & 2) == 0) // 2 = silencio
                {
                    int m = c * canales; if (buf.Length < m) buf = new float[m]; Marshal.Copy(p, buf, 0, m);
                    for (int i = 0; i < c; i++)
                    {
                        double x = 0; for (int q = 0; q < canales; q++) x += buf[i * canales + q]; x /= canales;
                        bajo += k * (x - bajo); sb += bajo * bajo; st += x * x;
                    }
                }
                total += c; cap.Soltar(c); cap.Siguiente(out n);
            }
            return total == 0 ? 0 : 0.7 * Math.Sqrt(sb / total) + 0.3 * Math.Sqrt(st / total);
        }
        public void Dispose() { try { cli.Stop(); } catch (COMException) { } Marshal.ReleaseComObject(cap); Marshal.ReleaseComObject(cli); }
    }

    /// Respiracion al ritmo de lo que suena. Cada equipo va en su hilo: uno lento no frena a los demas.
    static class Musica
    {
        static readonly object cerrojo = new object();
        static List<Thread> hilos; static ManualResetEvent parar;
        static double fuerza; // 0 a 1, lo que se ve ahora mismo
        public static readonly Dictionary<string, int> Envios = new Dictionary<string, int>();
        public static double Fuerza { get { lock (cerrojo) return fuerza; } }

        /// Los equipos deben estar ya en color fijo (Ajustes.Aplicar).
        public static void Iniciar(Ajustes a)
        {
            Parar(); var fin = parar = new ManualResetEvent(false); hilos = new List<Thread>(); fuerza = 0; Envios.Clear();
            Color c = a.Color; int br = a.Brillo;
            Lanzar(() => Escuchar(fin));
            if (a.Placa) Equipo(fin, "Placa", c, br, 40, 0, () => { var x = Existe(Placa.Abrir()); return Par.De(x, (r, g, b) => x.Poner(1, r, g, b, 100)); });
            if (a.Prism) Equipo(fin, "Disipador", c, br, 33, 0, () => { var x = Existe(Prism.Abrir()); x.Poner(1, 0, 0, 0, 100); return Par.De(x, x.EnVivo); });
            if (a.Teclado) Equipo(fin, "Teclado", c, br, 33, 120, () => { var x = Existe(Teclado.Abrir()); return Par.De(x, x.EnVivo, x.FinEnVivo); });
            if (a.Gpu) Equipo(fin, "GPU", c, br, 80, 0, () => { var x = Existe(Gpu.Abrir()); return Par.De(null, x.EnVivo); });
        }
        public static void Parar()
        {
            if (hilos == null) return;
            parar.Set(); foreach (var h in hilos) h.Join(4000); hilos = null;
        }
        static T Existe<T>(T x) where T : class { if (x == null) throw new IOException("no aparece"); return x; }
        static void Lanzar(ThreadStart f) { var h = new Thread(f) { IsBackground = true }; hilos.Add(h); h.Start(); }

        class Par
        {
            public IDisposable Equipo; public Action<int, int, int> Pintar; public Action Fin;
            public static Par De(IDisposable e, Action<int, int, int> p, Action fin = null) { return new Par { Equipo = e, Pintar = p, Fin = fin }; }
        }

        static void Escuchar(ManualResetEvent fin)
        {
            while (!fin.WaitOne(0))
            {
                try
                {
                    using (var o = new Oido())
                    {
                        double min = 0, max = 0, env = 0; int n = 0;
                        while (!fin.WaitOne(20))
                        {
                            if (++n % 100 == 0 && o.CambioSalida()) break;
                            double x = o.Nivel(), v = 0;
                            // El volumen se ajusta solo: importa el contraste de la cancion, no que tan duro suene.
                            max = Math.Max(x, max * 0.997); min = x < min ? x : min + (x - min) * 0.004;
                            if (max > 0.0005) v = Math.Max(0, Math.Min(1, (x - min) / Math.Max(max - min, max * 0.15)));
                            env = v > env ? env + (v - env) * 0.6 : env + (v - env) * 0.10; // sube rapido, baja suave
                            lock (cerrojo) fuerza = env;
                        }
                    }
                }
                catch (Exception x) { if (!(x is COMException || x is IOException)) throw; lock (cerrojo) fuerza = 0; fin.WaitOne(2000); }
            }
        }

        static void Equipo(ManualResetEvent fin, string nombre, Color c, int brillo, int pausa, int refresco, Func<Par> abrir)
        {
            Lanzar(() =>
            {
                while (!fin.WaitOne(0))
                {
                    try
                    {
                        var p = abrir();
                        using (p.Equipo)
                        {
                            int ultimo = -1, quieto = 0;
                            while (!fin.WaitOne(pausa))
                            {
                                double f = (0.12 + 0.88 * Math.Pow(Fuerza, 1.3)) * brillo / 100;
                                int r = (int)(c.R * f), g = (int)(c.G * f), b = (int)(c.B * f), v = r << 16 | g << 8 | b;
                                quieto += pausa; if (v == ultimo && (refresco == 0 || quieto < refresco)) continue;
                                p.Pintar(r, g, b); ultimo = v; quieto = 0;
                                lock (Envios) { int n; Envios.TryGetValue(nombre, out n); Envios[nombre] = n + 1; }
                            }
                            if (p.Fin != null) p.Fin();
                        }
                    }
                    catch (Exception x) { Acento.Registrar(new List<string> { nombre + ": " + x.Message }); fin.WaitOne(2000); }
                }
            });
        }
    }
}
