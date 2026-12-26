using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChispaRgb
{
    static class Tema
    {
        public static readonly Color Fondo = Color.FromArgb(0x0E, 0x13, 0x1B), Tarjeta = Color.FromArgb(0x18, 0x20, 0x2B), Pieza = Color.FromArgb(0x24, 0x2E, 0x3C),
            Sobre = Color.FromArgb(0x2E, 0x3A, 0x4B), Texto = Color.FromArgb(0xEC, 0xF1, 0xF8), Suave = Color.FromArgb(0x9A, 0xA9, 0xBC), Error = Color.FromArgb(0xFF, 0xB0, 0x70);
        /// Lo seleccionado se pinta con el color de las luces.
        public static Color Acento = Color.FromArgb(0x2F, 0x7B, 0xF6);
        public static Color SobreAcento { get { return Acento.R * 0.299 + Acento.G * 0.587 + Acento.B * 0.114 > 140 ? Color.FromArgb(0x10, 0x16, 0x1E) : Color.White; } }
        public static readonly Font Normal = new Font("Segoe UI", 10f), Chica = new Font("Segoe UI", 9f), Titulo = new Font("Segoe UI Semibold", 11f), Grande = new Font("Segoe UI Semibold", 15f), Iconos = new Font("Segoe MDL2 Assets", 14f);

        public static GraphicsPath Redondo(RectangleF r, float d)
        {
            var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static void Rellenar(Graphics g, RectangleF r, float d, Color c) { using (var p = Redondo(r, d)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
        public static void Borde(Graphics g, RectangleF r, float d, Color c) { using (var p = Redondo(r, d)) using (var l = new Pen(c, 2)) g.DrawPath(l, p); }
        public static void Escribir(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags a) { TextRenderer.DrawText(g, s, f, r, c, a | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); }
    }

    /// Base de los controles: sin parpadeo, con teclado y borde de foco solo al navegar con Tab.
    abstract class Pieza : Control
    {
        protected bool Encima;
        protected Pieza()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false); Font = Tema.Normal; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.PushButton;
        }
        protected bool Foco { get { return Focused && ShowFocusCues; } }
        protected override void OnMouseEnter(EventArgs e) { Encima = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Encima = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; } base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.Clear(Parent.BackColor); Pintar(e.Graphics); }
        protected abstract void Pintar(Graphics g);
    }

    /// Boton de efecto: icono arriba y nombre abajo.
    class Boton : Pieza
    {
        public bool Activo; public string Icono;
        protected override void Pintar(Graphics g)
        {
            var r = new RectangleF(1, 1, Width - 3, Height - 3); Tema.Rellenar(g, r, 16, Activo ? Tema.Acento : Encima ? Tema.Sobre : Tema.Pieza);
            Color t = Activo ? Tema.SobreAcento : Tema.Texto;
            Tema.Escribir(g, Icono, Tema.Iconos, new Rectangle(0, 8, Width, 26), t, TextFormatFlags.HorizontalCenter);
            Tema.Escribir(g, Text, Tema.Chica, new Rectangle(0, 36, Width, 20), t, TextFormatFlags.HorizontalCenter);
            if (Foco) Tema.Borde(g, r, 16, Color.White);
        }
    }

    /// Circulo de color. Sin color propio es el "+" para elegir otro.
    class Muestra : Pieza
    {
        public bool Activo; public Color Color = Color.Empty;
        protected override void Pintar(Graphics g)
        {
            float d = Math.Min(Width, Height) - 9; var r = new RectangleF((Width - d) / 2 - 0.5f, (Height - d) / 2 - 0.5f, d, d);
            if (Encima && !Activo) r.Inflate(1.5f, 1.5f);
            using (var b = new SolidBrush(Color.IsEmpty ? Tema.Pieza : Color)) g.FillEllipse(b, r);
            if (Color.IsEmpty) using (var p = new Pen(Tema.Texto, 2)) { float x = r.X + r.Width / 2, y = r.Y + r.Height / 2; g.DrawLine(p, x - 5, y, x + 5, y); g.DrawLine(p, x, y - 5, x, y + 5); }
            if (Activo || Foco) { r.Inflate(3, 3); using (var p = new Pen(Color.White, 2)) g.DrawEllipse(p, r); }
        }
    }

    /// Nombre a la izquierda e interruptor a la derecha.
    class Interruptor : Pieza
    {
        bool si; public event EventHandler Cambio;
        public Interruptor() { AccessibleRole = AccessibleRole.CheckButton; }
        public bool Encendido { get { return si; } set { si = value; Invalidate(); } }
        protected override AccessibleObject CreateAccessibilityInstance() { return new Acc(this); }
        class Acc : ControlAccessibleObject
        {
            readonly Interruptor i; public Acc(Interruptor x) : base(x) { i = x; }
            public override AccessibleStates State { get { return base.State | (i.si ? AccessibleStates.Checked : AccessibleStates.None); } }
        }
        protected override void OnClick(EventArgs e) { si = !si; Invalidate(); if (Cambio != null) Cambio(this, e); base.OnClick(e); }
        protected override void Pintar(Graphics g)
        {
            var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2); Tema.Rellenar(g, r, 14, Encima ? Tema.Sobre : Tema.Pieza);
            Tema.Escribir(g, Text, Font, new Rectangle(12, 0, Width - 68, Height), si ? Tema.Texto : Tema.Suave, TextFormatFlags.Left);
            var c = new RectangleF(Width - 50, Height / 2f - 10, 36, 20); Tema.Rellenar(g, c, 20, si ? Tema.Acento : Color.FromArgb(0x4A, 0x58, 0x6B));
            using (var b = new SolidBrush(si ? Tema.SobreAcento : Tema.Texto)) g.FillEllipse(b, si ? c.Right - 17 : c.X + 3, c.Y + 3, 14, 14);
            if (Foco) Tema.Borde(g, r, 14, Color.White);
        }
    }

    class Deslizador : Pieza
    {
        int v = 50; public int Min = 5, Max = 100; public event EventHandler Cambio;
        public Deslizador() { AccessibleRole = AccessibleRole.Slider; }
        public int Valor { get { return v; } set { int n = Math.Max(Min, Math.Min(Max, value)); if (n == v) return; v = n; AccessibleDescription = v + " %"; Invalidate(); if (Cambio != null) Cambio(this, EventArgs.Empty); } }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Valor -= 5; else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Valor += 5; }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); Mover(e); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { Mover(e); base.OnMouseMove(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { Valor += e.Delta > 0 ? 5 : -5; }
        void Mover(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Valor = Min + (int)Math.Round((e.X - 10.0) / (Width - 20) * (Max - Min)); }
        protected override void Pintar(Graphics g)
        {
            float x = 10 + (Width - 20f) * (v - Min) / (Max - Min), y = Height / 2f;
            Tema.Rellenar(g, new RectangleF(2, y - 3, Width - 5, 6), 6, Tema.Pieza); Tema.Rellenar(g, new RectangleF(2, y - 3, Math.Max(8, x - 2), 6), 6, Tema.Acento);
            float d = Encima || Foco ? 20 : 17; using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x - d / 2, y - d / 2, d, d);
        }
    }

    /// Grupo con titulo y fondo propio.
    class Tarjeta : Panel
    {
        public string Titulo, Dato = "";
        public Tarjeta() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Tema.Tarjeta; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Tema.Fondo); Tema.Rellenar(g, new RectangleF(0, 0, Width - 1, Height - 1), 22, Tema.Tarjeta);
            Tema.Escribir(g, Titulo, Tema.Titulo, new Rectangle(16, 10, Width - 100, 26), Tema.Texto, TextFormatFlags.Left);
            Tema.Escribir(g, Dato, Tema.Normal, new Rectangle(Width - 116, 10, 100, 26), Tema.Suave, TextFormatFlags.Right);
        }
        public void Dice(string s) { if (Dato != s) { Dato = s; Invalidate(); } }
    }
}
