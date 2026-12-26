using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ChispaRgb
{
    class Ventana : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const int Margen = 20, Ancho = 440, Hueco = 14, Dentro = 16;
        static readonly string[] Nombres = { "Fijo", "Respirar", "Música", "Colores", "Apagar" };
        static readonly string[] Iconos = { "\uE706", "\uE95E", "\uEC4F", "\uE790", "\uE7E8" };
        static readonly int[] Modos = { 1, 2, 5, 4, 0 };
        static readonly int[] Paleta = { 0x2F7BF6, 0x00D4FF, 0x00FF66, 0xFFC800, 0xFF5000, 0xFF0000, 0xFF0080, 0x8000FF, 0xFFFFFF };

        readonly Ajustes a; readonly List<Muestra> colores = new List<Muestra>(); readonly List<Boton> modos = new List<Boton>();
        readonly Muestra otro = new Muestra(); readonly Interruptor win = new Interruptor(); Tarjeta tBrillo;
        readonly System.Windows.Forms.Timer espera = new System.Windows.Forms.Timer { Interval = 180 };
        bool ocupado, otra; string error = "";

        public Ventana(Ajustes ajustes)
        {
            a = ajustes; Text = "Chispa RGB"; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Fondo; ForeColor = Tema.Texto; Font = Tema.Normal; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
            int util = Ancho - 2 * Dentro, y = 84;

            var t = Grupo("Color", ref y, 146); int paso = util / (Paleta.Length + 1);
            for (int i = 0; i <= Paleta.Length; i++)
            {
                var m = i < Paleta.Length ? new Muestra { Color = Rgb(Paleta[i]), AccessibleName = "Color " + Paleta[i].ToString("X6") } : otro;
                m.Bounds = new Rectangle(Dentro + i * paso, 42, paso, 40); t.Controls.Add(m);
                if (m == otro) { m.AccessibleName = "Elegir otro color"; m.Click += (s, e) => OtroColor(); } else { m.Click += (s, e) => Elegir(m.Color); colores.Add(m); }
            }
            win.Text = "Seguir el color de Windows"; win.Bounds = new Rectangle(Dentro, 92, util, 40); win.Cambio += (s, e) => SeguirWindows(win.Encendido); t.Controls.Add(win);

            t = Grupo("Efecto", ref y, 122); int w = (util - 4 * 8) / 5;
            for (int i = 0; i < Modos.Length; i++)
            {
                int m = Modos[i]; var b = new Boton { Text = Nombres[i], Icono = Iconos[i], Tag = m, Bounds = new Rectangle(Dentro + i * (w + 8), 44, w, 62) };
                b.Click += (s, e) => Efecto(m); modos.Add(b); t.Controls.Add(b);
            }

            t = tBrillo = Grupo("Brillo", ref y, 82); var d = new Deslizador { Valor = a.Brillo, Bounds = new Rectangle(Dentro - 4, 42, util + 8, 28), AccessibleName = "Brillo" };
            tBrillo.Dato = a.Brillo + " %"; d.Cambio += (s, e) => { a.Brillo = d.Valor; tBrillo.Dice(a.Brillo + " %"); Pedir(); }; t.Controls.Add(d);

            t = Grupo("Equipos", ref y, 146); int mitad = (util - 8) / 2;
            Equipo(t, "Placa", Dentro, 44, mitad, a.Placa, v => a.Placa = v); Equipo(t, "Disipador", Dentro + mitad + 8, 44, mitad, a.Prism, v => a.Prism = v);
            Equipo(t, "Teclado", Dentro, 92, mitad, a.Teclado, v => a.Teclado = v); Equipo(t, "Tarjeta gráfica", Dentro + mitad + 8, 92, mitad, a.Gpu, v => a.Gpu = v);

            var ini = new Interruptor { Text = "Iniciar con Windows", Encendido = EnInicio(), Bounds = new Rectangle(Margen, y, Ancho, 42) };
            ini.Cambio += (s, e) => Inicio(ini.Encendido); Controls.Add(ini);
            ClientSize = new Size(Ancho + 2 * Margen, y + 42 + Margen);
            espera.Tick += (s, e) => { espera.Stop(); Mandar(); }; Marcar();
        }
        static Color Rgb(int v) { return Color.FromArgb(255, Color.FromArgb(v)); }
        Tarjeta Grupo(string s, ref int y, int alto) { var t = new Tarjeta { Titulo = s, Bounds = new Rectangle(Margen, y, Ancho, alto) }; Controls.Add(t); y += alto + Hueco; return t; }
        void Equipo(Tarjeta t, string s, int x, int y, int w, bool v, Action<bool> f)
        {
            var i = new Interruptor { Text = s, Encendido = v, Bounds = new Rectangle(x, y, w, 40) }; i.Cambio += (o, e) => { f(i.Encendido); Pedir(); }; t.Controls.Add(i);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = 1; DwmSetWindowAttribute(Handle, 20, ref v, 4); }
        // Encabezado: la chispa con el color de las luces, el nombre y lo que esta haciendo.
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; float x = Margen + 22, y = 42, l = 22, k = 6;
            using (var p = new GraphicsPath())
            {
                p.AddCurve(new[] { new PointF(x, y - l), new PointF(x + k, y - k), new PointF(x + l, y) }, 0.25f); p.AddCurve(new[] { new PointF(x + l, y), new PointF(x + k, y + k), new PointF(x, y + l) }, 0.25f);
                p.AddCurve(new[] { new PointF(x, y + l), new PointF(x - k, y + k), new PointF(x - l, y) }, 0.25f); p.AddCurve(new[] { new PointF(x - l, y), new PointF(x - k, y - k), new PointF(x, y - l) }, 0.25f);
                using (var b = new SolidBrush(a.Modo == 0 ? Tema.Sobre : Tema.Acento)) g.FillPath(b, p);
            }
            Tema.Escribir(g, "Chispa RGB", Tema.Grande, new Rectangle(Margen + 56, 16, 340, 30), Tema.Texto, TextFormatFlags.Left);
            Tema.Escribir(g, error == "" ? Resumen() : error, Tema.Normal, new Rectangle(Margen + 57, 46, Ancho - 57, 22), error == "" ? Tema.Suave : Tema.Error, TextFormatFlags.Left);
        }
        string Resumen()
        {
            if (a.Modo == 0) return "Luces apagadas"; if (a.Modo == 4) return "Recorriendo todos los colores";
            return (a.Modo == 5 ? "Al ritmo de la música" : a.Modo == 2 ? "Respirando" : "Color fijo") + (a.Windows ? ", con el color de Windows" : "");
        }

        // ---- Acciones ----
        void OtroColor() { using (var d = new ColorDialog { FullOpen = true, Color = a.Color }) if (d.ShowDialog(this) == DialogResult.OK) Elegir(Rgb(d.Color.ToArgb())); }
        void Elegir(Color c) { a.Color = c; a.Windows = false; ConColor(); }
        void SeguirWindows(bool si) { a.Windows = si; ConColor(); }
        void ConColor() { if (a.Modo == 0 || a.Modo == 4) a.Modo = 1; Marcar(); Pedir(); } // estos dos efectos no usan color
        void Efecto(int m) { a.Modo = m; Marcar(); Pedir(); }
        void Marcar()
        {
            if (a.Windows) a.Color = Acento.Vivo(Acento.Leer());
            Tema.Acento = a.Color.GetBrightness() < 0.12f ? Color.FromArgb(0x2F, 0x7B, 0xF6) : a.Color; win.Encendido = a.Windows; bool hay = false;
            foreach (var m in colores) { m.Activo = !a.Windows && m.Color.ToArgb() == a.Color.ToArgb(); hay |= m.Activo; }
            otro.Activo = !a.Windows && !hay; otro.Color = otro.Activo ? a.Color : Color.Empty;
            foreach (var b in modos) b.Activo = (int)b.Tag == a.Modo;
            Invalidate(true);
        }
        // Junta los cambios seguidos (arrastrar el brillo) en un solo envio.
        void Pedir() { espera.Stop(); espera.Start(); }
        void Mandar()
        {
            if (ocupado) { otra = true; return; }
            ocupado = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<string> e; try { Musica.Parar(); e = a.Aplicar(); a.Guardar(); Acento.Registrar(e); if (a.Modo == 5) Musica.Iniciar(a); } catch (Exception x) { e = new List<string> { x.Message }; }
                EnVentana(() => { ocupado = false; error = string.Join("; ", e.ToArray()); Invalidate(); if (otra) { otra = false; Mandar(); } });
            });
        }
        static bool EnInicio() { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k != null && k.GetValue("ChispaRGB") != null; }
        static void Inicio(bool si)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Run))
                if (si) k.SetValue("ChispaRGB", "\"" + Application.ExecutablePath + "\" --aplicar"); else k.DeleteValue("ChispaRGB", false);
        }

        // ---- Segundo plano: icono junto al reloj ----
        public bool Salir; NotifyIcon icono;
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Cualquier cierre la esconde, menos Salir y apagar Windows.
            if (!Salir && e.CloseReason != CloseReason.WindowsShutDown) { e.Cancel = true; Hide(); return; }
            if (icono != null) { icono.Visible = false; Musica.Parar(); if (espera.Enabled || a.Modo == 5) { espera.Stop(); a.Aplicar(); a.Guardar(); } }
            base.OnFormClosing(e);
        }
        public void Mostrar() { Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
        public void SegundoPlano(EventWaitHandle abrir)
        {
            IntPtr crear = Handle; // la ventana existe aunque no se vea, para recibir avisos de otros hilos
            var m = new ContextMenuStrip(); m.Items.Add("Abrir Chispa RGB", null, (s, e) => Mostrar()); m.Items.Add(new ToolStripSeparator());
            var w = new ToolStripMenuItem("Seguir el color de Windows"); w.Click += (s, e) => SeguirWindows(!a.Windows); m.Items.Add(w); m.Items.Add(new ToolStripSeparator());
            var fs = new List<ToolStripMenuItem>();
            for (int i = 0; i < Modos.Length; i++) { int v = Modos[i]; var t = new ToolStripMenuItem(Nombres[i]) { Tag = v }; t.Click += (s, e) => Efecto(v); fs.Add(t); m.Items.Add(t); }
            m.Items.Add(new ToolStripSeparator()); m.Items.Add("Salir", null, (s, e) => { Salir = true; Close(); Application.Exit(); });
            m.Opening += (s, e) => { w.Checked = a.Windows; foreach (var t in fs) t.Checked = (int)t.Tag == a.Modo; };
            icono = new NotifyIcon { Icon = Icon, Text = "Chispa RGB", ContextMenuStrip = m, Visible = true };
            icono.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Mostrar(); };
            Hilo(() => Acento.Vigilar(() => EnVentana(() => { if (a.Windows) { Marcar(); Mandar(); } })));
            Hilo(() => { while (true) { abrir.WaitOne(); EnVentana(Mostrar); } });
        }
        void EnVentana(Action f) { try { BeginInvoke(f); } catch (InvalidOperationException) { } }
        static void Hilo(ThreadStart f) { new Thread(f) { IsBackground = true }.Start(); }
        /// Al iniciar Windows un equipo USB puede tardar: hasta 5 intentos.
        public void AplicarAlInicio()
        {
            Hilo(() =>
            {
                for (int i = 0; i < 5; i++) { var e = a.Aplicar(); Acento.Registrar(e); if (e.Count == 0) break; Thread.Sleep(2000); }
                EnVentana(() => { if (a.Modo == 5) Mandar(); });
            });
        }
    }
}
