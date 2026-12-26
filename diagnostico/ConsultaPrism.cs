using System;
using System.Collections.Generic;
namespace ChispaRgb
{
    /// Solo lee el disipador: las ordenes 0x52 son las consultas de las 0x51.
    static class ConsultaPrism
    {
        static void Main()
        {
            using (var d = Hid.Open(0x2516, 0x0051, 0xFF00, 0x0001))
            {
                if (d == null) { Console.WriteLine("no encontrado"); return; }
                Console.WriteLine("tamanos " + d.InLen + "/" + d.OutLen);
                var l = new List<byte[]> { new byte[] { 0x12, 0x20 }, new byte[] { 0x52, 0xA0, 1, 0, 0, 3 }, new byte[] { 0x52, 0x28 }, new byte[] { 0x52, 0x96 } };
                foreach (byte c in new byte[] { 0, 1, 2, 5, 6, 7 }) l.Add(new byte[] { 0x52, 0x2C, 1, 0, c });
                foreach (var a in l)
                {
                    var p = new byte[65]; Array.Copy(a, 0, p, 1, a.Length); d.Write(p);
                    Console.WriteLine(Hid.Hex(a, 6) + "  ->  " + Hid.Hex(d.Read(700), 30));
                }
            }
        }
    }
}
