using System;
using System.IO;
using System.Text;

namespace ChispaRgb
{
    /// Placa Gigabyte (ITE 048D:5702). Protocolo segun liquidctl.
    public sealed class Placa : IDisposable
    {
        readonly Hid d; Placa(Hid x) { d = x; }
        public static Placa Abrir() { var x = Hid.Open(0x048D, 0x5702, 0xFF89, 0x00CC); return x == null ? null : new Placa(x); }
        public string Info()
        {
            d.SetFeature(new byte[] { 0xCC, 0x60 }); var r = d.GetFeature(0xCC);
            int n = Array.IndexOf(r, (byte)0, 12); if (n < 0) n = r.Length;
            return Encoding.ASCII.GetString(r, 12, n - 12) + " firmware " + r[4] + "." + r[5] + "." + r[6] + "." + r[7];
        }
        /// modo: 1 fijo, 2 respirar, 4 ciclo de colores.
        public void Poner(int modo, int r, int g, int b, int brillo)
        {
            for (int i = 0; i < 8; i++)
            {
                var p = new byte[64]; p[0] = 0xCC; p[1] = (byte)(0x20 + i); p[2] = (byte)(1 << i);
                p[11] = (byte)modo; p[12] = (byte)(modo == 4 ? brillo : brillo * 90 / 100);
                if (modo != 4) { p[14] = (byte)b; p[15] = (byte)g; p[16] = (byte)r; }
                byte[] v = modo == 2 ? new byte[] { 0xB0, 4, 0xB0, 4, 0xF4, 1 } : modo == 4 ? new byte[] { 0x52, 3, 0xEE, 2, 0, 0 } : new byte[6];
                Array.Copy(v, 0, p, 22, 6);
                p[30] = (byte)(modo == 4 ? 7 : 0); p[31] = (byte)(modo == 2 ? 1 : 0);
                d.SetFeature(p);
            }
            d.SetFeature(new byte[] { 0xCC, 0x28, 0xFF });
        }
        public void Dispose() { d.Dispose(); }
    }

    /// AMD Wraith Prism (2516:0051). Protocolo segun cm-rgb.
    public sealed class Prism : IDisposable
    {
        readonly Hid d; Prism(Hid x) { d = x; }
        public static Prism Abrir() { var x = Hid.Open(0x2516, 0x0051, 0xFF00, 0x0001); return x == null ? null : new Prism(x); }
        byte[] Orden(byte relleno, params byte[] a)
        {
            var p = new byte[65]; for (int i = 1; i < 65; i++) p[i] = relleno;
            Array.Copy(a, 0, p, 1, a.Length); d.Write(p);
            var r = d.Read(700); if (r == null) throw new IOException("el disipador no respondio"); return r;
        }
        public string Info()
        {
            var r = Orden(0, 0x12, 0x20); var s = new StringBuilder();
            for (int i = 9; i < r.Length && r[i] != 0; i += 2) s.Append((char)r[i]);
            return "firmware " + s;
        }
        /// modo: 1 fijo, 2 respirar, 4 ciclo de colores.
        public void Poner(int modo, int r, int g, int b, int brillo)
        {
            if (modo == 1) { Directo(r * brillo / 100, g * brillo / 100, b * brillo / 100); return; }
            Orden(0, 0x41, 0x80); Orden(0, 0x51, 0x96);
            byte br = (byte)(brillo * 255 / 100);
            if (modo == 4)
            {
                // El canal de ciclo del propio disipador para aro, logo y ventilador.
                foreach (byte c in new byte[] { 5, 6 }) Orden(0xFF, 0x51, 0x2C, 1, 0, c, 0x80, 0, 2, 0xFF, (byte)(br / 2), 0xFF, 0xFF, 0xFF, 0, 0, 0);
                Zonas(5, 6, 2); Orden(0xFF, 0x51, 0x2C, 1, 0, 2, 0x80, 0, 0xFF, 0xFF, br, 0xFF, 0xFF, 0xFF, 0, 0, 0);
            }
            else
            {
                byte m = (byte)(modo == 2 ? 3 : 1), v = (byte)(modo == 2 ? 0x31 : 0xFF), aro = (byte)(modo == 2 ? 1 : 0);
                foreach (byte c in new byte[] { 5, 6 })
                    Orden(0xFF, 0x51, 0x2C, 1, 0, c, v, 0x20, m, 0xFF, br, (byte)r, (byte)g, (byte)b, 0, 0, 0);
                Zonas(5, 6, aro);
                // El aro fijo lleva su propio modo (0xFF); con el de logo y ventilador ignora el color.
                Orden(0xFF, 0x51, 0x2C, 1, 0, aro, v, 0, (byte)(modo == 2 ? 3 : 0xFF), 0xFF, br, (byte)r, (byte)g, (byte)b, 0, 0, 0);
            }
            Orden(0, 0x51, 0x28, 0, 0, 0xE0);
        }
        /// Color fijo pintando cada LED: 0 logo, 1 ventilador, 2 a 16 aro.
        void Directo(int r, int g, int b)
        {
            Orden(0, 0x41, 0x03); Orden(0, 0x51, 0x28, 0, 0, 0xE0);
            Leds(0, 2, r, g, b); Leds(2, 15, r, g, b);
        }
        /// Cambio rapido, ya en modo directo.
        public void EnVivo(int r, int g, int b) { Leds(0, 2, r, g, b); Leds(2, 15, r, g, b); }
        void Leds(int desde, int n, int r, int g, int b)
        {
            var p = new byte[4 + n * 4]; p[0] = 0xC0; p[1] = 1; p[2] = (byte)n;
            for (int i = 0; i < n; i++) { int o = 4 + i * 4; p[o] = (byte)(desde + i); p[o + 1] = (byte)r; p[o + 2] = (byte)g; p[o + 3] = (byte)b; }
            Orden(0, p);
        }
        void Zonas(byte logo, byte vent, byte aro)
        {
            var p = new byte[25]; p[0] = 0x51; p[1] = 0xA0; p[2] = 1; p[5] = 3; p[8] = logo; p[9] = vent;
            for (int i = 10; i < 25; i++) p[i] = aro;
            Orden(0, p);
        }
        public void Dispose() { d.Dispose(); }
    }

    /// Teclado EVision (320F:5063). Solo ordenes de luces: 01, 02, 03, 05, 06, 12 y 13. Ninguna otra puede salir de aqui.
    public sealed class Teclado : IDisposable
    {
        readonly Hid d; Teclado(Hid x) { d = x; }
        public static Teclado Abrir() { var x = Hid.Open(0x320F, 0x5063, 0xFF1C, 0x0092); return x == null ? null : new Teclado(x); }
        public byte[] Orden(byte cmd, int len, int off, byte[] datos)
        {
            bool lee = cmd == 3 || cmd == 5;
            if (!(cmd == 1 || cmd == 2 || lee || cmd == 6 || cmd == 0x12 || cmd == 0x13)) throw new InvalidOperationException("orden no permitida");
            if (off < 0 || len < 0 || len > 0x38 || off + len > (cmd == 0x12 ? 384 : cmd == 6 ? 0x1D : 0x80)) throw new InvalidOperationException("fuera de rango");
            var p = new byte[64]; p[0] = 4; p[3] = cmd; p[4] = (byte)len; p[5] = (byte)off; p[6] = (byte)(off >> 8);
            if (datos != null) Array.Copy(datos, 0, p, 8, len);
            int s = 0; for (int i = 3; i < 64; i++) s += p[i]; p[1] = (byte)s; p[2] = (byte)(s >> 8);
            d.Write(p);
            for (int i = 0; i < 6; i++)
            {
                var r = d.Read(400); if (r == null) break;
                if (r.Length >= 8 && r[0] == 4 && r[3] == cmd && r[5] == p[5] && r[6] == p[6]) return r;
            }
            return null;
        }
        public byte[] Capacidades() { return Orden(3, 0x22, 0, null); }
        public byte[] Config()
        {
            var r = Orden(5, 0x1D, 0, null); if (r == null || r[7] != 0) return null;
            var c = new byte[0x1D]; Array.Copy(r, 8, c, 0, c.Length); return c;
        }
        /// Guarda una sola vez la configuracion original del teclado.
        public static void Respaldar(byte[] c, string archivo) { if (!File.Exists(archivo)) File.WriteAllText(archivo, BitConverter.ToString(c)); }
        /// Escribe la configuracion y la vuelve a leer para comprobarla.
        public void Escribir(byte[] c)
        {
            if (c.Length != 0x1D) throw new InvalidOperationException("tamano incorrecto");
            Orden(1, 0, 0, null);
            var r = Orden(6, 0x1D, 0, c);
            Orden(2, 0, 0, null);
            if (r == null || r[7] != 0) throw new IOException("el teclado rechazo la configuracion");
            var v = Config(); if (v == null) throw new IOException("el teclado no confirmo");
            for (int i = 0; i < 9; i++) if (v[i] != c[i]) throw new IOException("el teclado guardo otro valor en " + i);
        }
        /// modo: numero de efecto del teclado (6 fijo, 5 respirar, 4 espectro). Brillo 0 a 4.
        public void Poner(int modo, int r, int g, int b, int brillo, string respaldo)
        {
            var c = Config(); if (c == null) throw new IOException("el teclado no respondio");
            Respaldar(c, respaldo); var antes = (byte[])c.Clone();
            c[1] = (byte)modo; c[2] = (byte)Math.Max(0, Math.Min(4, (brillo * 4 + 50) / 100)); c[5] = 0;
            c[6] = (byte)r; c[7] = (byte)g; c[8] = (byte)b;
            for (int i = 0; i < c.Length; i++) if (c[i] != antes[i]) { Escribir(c); return; } // no gasta la memoria si nada cambio
        }
        /// Un cuadro en vivo: no se guarda en el teclado, que vuelve solo a su color si dejan de llegar.
        public void EnVivo(int r, int g, int b)
        {
            for (int o = 0; o < 384; o += 0x38)
            {
                int n = Math.Min(0x38, 384 - o); var c = new byte[n];
                for (int i = 0; i < n; i++) c[i] = (byte)((o + i) % 3 == 0 ? r : (o + i) % 3 == 1 ? g : b);
                var x = Orden(0x12, n, o, c); if (x == null || x[7] != 0) throw new IOException("el teclado no acepta color en vivo");
            }
        }
        public void FinEnVivo() { Orden(0x13, 0, 0, null); }
        public void Dispose() { d.Dispose(); }
    }
}
