using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ChispaRgb
{
    /// Acceso minimo a dispositivos HID de Windows, sin drivers ni librerias extra.
    public sealed class Hid : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct IfData { public int cb; public Guid g; public int flags; public IntPtr r; }
        [StructLayout(LayoutKind.Sequential)] struct Attr { public int size; public ushort vid, pid, ver; }
        [StructLayout(LayoutKind.Sequential)]
        struct Caps
        {
            public ushort Usage, UsagePage, InLen, OutLen, FeatLen;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] res;
            public ushort a, b, c, d, e, f, g, h, i, j;
        }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attr a);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps c);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevsW(ref Guid g, string e, IntPtr w, int f);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IfData o);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref IfData i, IntPtr d, int n, out int req, IntPtr x);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string n, uint acc, uint share, IntPtr sec, uint disp, uint flags, IntPtr t);

        SafeFileHandle h; FileStream fs;
        public int InLen, OutLen, FeatLen;

        static List<string> Paths()
        {
            var r = new List<string>(); Guid g; HidD_GetHidGuid(out g);
            IntPtr s = SetupDiGetClassDevsW(ref g, null, IntPtr.Zero, 0x12);
            var d = new IfData(); d.cb = Marshal.SizeOf(typeof(IfData));
            for (int i = 0; SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref g, i, ref d); i++)
            {
                int n; SetupDiGetDeviceInterfaceDetailW(s, ref d, IntPtr.Zero, 0, out n, IntPtr.Zero);
                IntPtr b = Marshal.AllocHGlobal(n); Marshal.WriteInt32(b, IntPtr.Size == 8 ? 8 : 6); int q;
                if (SetupDiGetDeviceInterfaceDetailW(s, ref d, b, n, out q, IntPtr.Zero)) r.Add(Marshal.PtrToStringUni(IntPtr.Add(b, 4)));
                Marshal.FreeHGlobal(b);
            }
            SetupDiDestroyDeviceInfoList(s); return r;
        }

        /// Abre solo el equipo y el canal exactos; si no coincide todo, devuelve null.
        public static Hid Open(int vid, int pid, int usagePage, int usage)
        {
            string tag = string.Format("vid_{0:x4}&pid_{1:x4}", vid, pid);
            foreach (string p in Paths())
            {
                if (p.ToLowerInvariant().IndexOf(tag) < 0) continue;
                var h = CreateFileW(p, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
                if (h.IsInvalid) { h.Dispose(); continue; }
                var a = new Attr(); a.size = Marshal.SizeOf(typeof(Attr)); IntPtr pp; var c = new Caps(); bool ok = false;
                if (HidD_GetAttributes(h, ref a) && a.vid == vid && a.pid == pid && HidD_GetPreparsedData(h, out pp))
                {
                    HidP_GetCaps(pp, out c); HidD_FreePreparsedData(pp);
                    ok = c.UsagePage == usagePage && c.Usage == usage;
                }
                if (!ok) { h.Dispose(); continue; }
                var r = new Hid(); r.h = h; r.InLen = c.InLen; r.OutLen = c.OutLen; r.FeatLen = c.FeatLen;
                if (c.InLen > 0) r.fs = new FileStream(h, FileAccess.ReadWrite, c.InLen, true);
                return r;
            }
            return null;
        }

        public void SetFeature(byte[] d)
        {
            var b = new byte[FeatLen]; Array.Copy(d, b, Math.Min(d.Length, b.Length));
            if (!HidD_SetFeature(h, b, b.Length)) throw new IOException("SetFeature error " + Marshal.GetLastWin32Error());
        }
        public byte[] GetFeature(byte id)
        {
            var b = new byte[FeatLen]; b[0] = id;
            if (!HidD_GetFeature(h, b, b.Length)) throw new IOException("GetFeature error " + Marshal.GetLastWin32Error());
            return b;
        }
        public void Write(byte[] d)
        {
            var b = new byte[OutLen]; Array.Copy(d, b, Math.Min(d.Length, b.Length));
            var r = fs.BeginWrite(b, 0, b.Length, null, null);
            if (!r.AsyncWaitHandle.WaitOne(1000)) throw new IOException("el equipo no recibio la orden");
            fs.EndWrite(r);
        }
        IAsyncResult pend; byte[] pbuf;
        /// Lee una respuesta o devuelve null si no llega a tiempo.
        public byte[] Read(int ms)
        {
            if (pend == null) { pbuf = new byte[InLen]; pend = fs.BeginRead(pbuf, 0, pbuf.Length, null, null); }
            if (!pend.AsyncWaitHandle.WaitOne(ms)) return null;
            int n = fs.EndRead(pend); pend = null; var o = new byte[n]; Array.Copy(pbuf, o, n); return o;
        }
        public void Dispose() { try { if (fs != null) fs.Dispose(); } catch { } if (h != null) h.Dispose(); }
        public static string Hex(byte[] b, int n) { return b == null ? "(sin respuesta)" : BitConverter.ToString(b, 0, Math.Min(n, b.Length)).Replace('-', ' '); }
    }
}
