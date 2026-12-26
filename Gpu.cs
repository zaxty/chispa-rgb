using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ChispaRgb
{
    /// MSI GTX 1660 Gaming X (10DE:2184, 1462:3790). Usa el NVAPI del propio driver. Registros segun OpenRGB.
    public sealed class Gpu
    {
        [StructLayout(LayoutKind.Sequential)]
        struct I2c
        {
            public uint version, mask; public byte ddc, dev; public IntPtr reg; public uint regLen; public IntPtr data; public uint size;
            public uint speed, khz; public byte port; public uint portSet;
        }
        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr Query(uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DInit();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DEnum([Out] IntPtr[] h, out int n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DPci(IntPtr h, out uint dev, out uint sub, out uint rev, out uint ext);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DI2c(IntPtr h, ref I2c i, ref uint x);
        static T Fn<T>(uint id) where T : class
        {
            IntPtr p = Query(id); if (p == IntPtr.Zero) throw new IOException("el driver no ofrece esa funcion");
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }

        const byte Dir = 0x68;
        // Unicos registros que este programa puede tocar: todos son de luces.
        static readonly byte[] Permitidos = { 0x22, 0x26, 0x30, 0x31, 0x32, 0x36, 0x38 };
        readonly IntPtr h; readonly DI2c lee, escribe;
        Gpu(IntPtr x) { h = x; lee = Fn<DI2c>(0x4D7B0709); escribe = Fn<DI2c>(0x283AC65A); }

        /// Solo abre el modelo exacto; con cualquier otra tarjeta devuelve null.
        public static Gpu Abrir()
        {
            if (Fn<DInit>(0x0150E828)() != 0) throw new IOException("NVAPI no inicio");
            var hs = new IntPtr[64]; int n; if (Fn<DEnum>(0xE5AC921F)(hs, out n) != 0) return null;
            var pci = Fn<DPci>(0x2DDFB66E);
            for (int i = 0; i < n; i++)
            {
                uint d, s, r, e;
                if (pci(hs[i], out d, out s, out r, out e) == 0 && d == 0x218410DE && s == 0x37901462) return new Gpu(hs[i]);
            }
            return null;
        }
        int Xfer(DI2c f, byte reg, ref byte v)
        {
            IntPtr m = Marshal.AllocHGlobal(16);
            try
            {
                Marshal.WriteByte(m, 0, reg); Marshal.WriteByte(m, 8, v);
                var i = new I2c { dev = Dir << 1, reg = m, regLen = 1, data = IntPtr.Add(m, 8), size = 1, speed = 0xFFFF, port = 1, portSet = 1 };
                i.version = (uint)Marshal.SizeOf(typeof(I2c)) | (3u << 16); uint x = 0;
                int r = f(h, ref i, ref x); v = Marshal.ReadByte(m, 8); return r;
            }
            finally { Marshal.FreeHGlobal(m); }
        }
        public byte Leer(byte reg) { byte v = 0; int r = Xfer(lee, reg, ref v); if (r != 0) throw new IOException("lectura GPU error " + r); return v; }
        void Escribir(byte reg, byte v)
        {
            if (Array.IndexOf(Permitidos, reg) < 0) throw new InvalidOperationException("registro no permitido");
            // La tarjeta rechaza un cambio de vez en cuando si esta ocupada: basta con reintentar.
            for (int i = 0; ; i++)
            {
                byte x = v; int r = Xfer(escribe, reg, ref x); if (r == 0) return;
                if (i == 5) throw new IOException("escritura GPU error " + r);
                Thread.Sleep(5 << i);
            }
        }
        public string Info()
        {
            var s = new StringBuilder(); foreach (byte r in Permitidos) s.AppendFormat("{0:X2}={1:X2} ", r, Leer(r)); return s.ToString().Trim();
        }
        /// Solo el color, ya en modo fijo.
        public void EnVivo(int r, int g, int b) { Escribir(0x30, (byte)r); Escribir(0x31, (byte)g); Escribir(0x32, (byte)b); }
        /// modo: 1 fijo, 2 respirar, 4 colores. No usa el guardado permanente de la tarjeta.
        public void Poner(int modo, int r, int g, int b, int brillo, string respaldo)
        {
            if (!File.Exists(respaldo)) File.WriteAllText(respaldo, Info());
            byte m = (byte)(brillo == 0 ? 0x01 : modo == 2 ? 0x04 : modo == 4 ? 0x08 : 0x13);
            Escribir(0x36, (byte)(Math.Max(brillo == 0 ? 0 : 1, (brillo + 10) / 20) * 20));
            if (modo != 1) Escribir(0x38, 0x02);
            Escribir(0x22, m);
            Escribir(0x26, 0); Escribir(0x30, (byte)r); Escribir(0x31, (byte)g); Escribir(0x32, (byte)b);
        }
    }
}
