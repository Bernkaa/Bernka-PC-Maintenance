// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Ui
{
    public static readonly Color Bg = Color.FromArgb(24, 27, 31), Side = Color.FromArgb(18, 20, 24), Card = Color.FromArgb(34, 38, 44), Line = Color.FromArgb(56, 62, 71), Hover = Color.FromArgb(47, 52, 60),
        Text = Color.FromArgb(238, 236, 231), Muted = Color.FromArgb(164, 169, 177), Accent = Color.FromArgb(255, 138, 76), Warn = Color.FromArgb(245, 200, 96), Ink = Color.FromArgb(38, 18, 6), Good = Color.FromArgb(126, 205, 150), Bad = Color.FromArgb(255, 128, 118), Cache = Color.FromArgb(108, 132, 168);
    public static float K = 1;
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int l);
    [DllImport("uxtheme", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
    public static int S(double v) { return (int)Math.Round(v * K); }
    public static void Init(int w, int h)
    {
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) K = g.DpiX / 96f;
        var a = Screen.PrimaryScreen.WorkingArea; K = Math.Max(0.75f, Math.Min(K, Math.Min((a.Width - 20) / (float)w, (a.Height - 50) / (float)h)));
    }
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    public static Font F(double pt, bool bold = false)
    {
        var k = pt + "|" + bold; Font f; if (fonts.TryGetValue(k, out f)) return f;
        return fonts[k] = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", (float)(pt * 96 / 72 * K), FontStyle.Regular, GraphicsUnit.Pixel);
    }
    public static T At<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds(S(x), S(y), S(w), S(h)); return c; }
    public static Label Lbl(Control p, string t, int x, int y, int w, int h, double pt = 10, bool bold = false, Color? c = null)
    { var l = At(new Label { Text = t, Font = F(pt, bold), ForeColor = c ?? Text, BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false }, x, y, w, h); p.Controls.Add(l); return l; }
    public static Btn Button(Control p, string t, int x, int y, int w, Action a, bool primary = false, int h = 36)
    { var b = At(new Btn { Text = t, Primary = primary, Font = F(10, primary) }, x, y, w, h); b.Click += (s, e) => a(); p.Controls.Add(b); return b; }
    public static CardPanel CardAt(Control p, int x, int y, int w, int h) { var c = At(new CardPanel(), x, y, w, h); p.Controls.Add(c); return c; }
    public static Panel Scroll(Control p, int x, int y, int w, int h)
    { var c = At(new ScrollPanel { AutoScroll = true, BackColor = Bg }, x, y, w, h); p.Controls.Add(c); Dark(c); return c; }
    public static void Dark(Control c) { c.HandleCreated += (s, e) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }; }
    public static void DarkTitle(Form f) { f.HandleCreated += (s, e) => { try { int v = 1; if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref v, 4); } catch { } }; }
    public static GraphicsPath Round(RectangleF r, float d)
    { var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height)); if (d < 1) { p.AddRectangle(r); return p; } p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    public static void Fill(Graphics g, RectangleF r, float d, Color c) { using (var p = Round(r, d)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    public static bool Ask(Form f, string t) { return MessageBox.Show(f, t, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes; }
    public static void Info(Form f, string t) { MessageBox.Show(f, t, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); }
    public static TextBox Reader(Control p, string t, int x, int y, int w, int h)
    { var b = At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Card, ForeColor = Text, Font = F(10), ScrollBars = ScrollBars.Vertical, Text = t.Replace("\r", "").Replace("\n", "\r\n") }, x, y, w, h); Dark(b); p.Controls.Add(b); b.Select(0, 0); return b; }
}

// Tidak melompat ke atas saat fokus berpindah di dalam daftar
class ScrollPanel : Panel { public ScrollPanel() { DoubleBuffered = true; } protected override Point ScrollToControl(Control c) { return c is Toggle || c is Btn ? base.ScrollToControl(c) : DisplayRectangle.Location; } }

class CardPanel : Panel
{
    public CardPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Ui.Card; }
    protected override void OnPaintBackground(PaintEventArgs e)
    { e.Graphics.Clear(Parent == null ? Ui.Bg : Parent.BackColor); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Ui.Fill(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(16), Ui.Card); }
}

class Btn : Button
{
    public bool Primary, Nav, Selected; bool over, down;
    public Btn() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; UseMnemonic = false; }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(1, 1, Width - 3, Height - 3); float d = Ui.S(12);
        Color bg = Primary ? (over ? Color.FromArgb(255, 158, 104) : Ui.Accent) : Nav ? (Selected ? Ui.Card : over ? Color.FromArgb(28, 31, 36) : Parent.BackColor) : over ? Color.FromArgb(62, 68, 78) : Ui.Hover;
        if (down) bg = ControlPaint.Dark(bg, 0.02f); if (!Enabled) bg = Color.FromArgb(42, 46, 53);
        Ui.Fill(g, r, d, bg);
        if (Nav && Selected) Ui.Fill(g, new RectangleF(1, Height * .28f, Ui.S(4), Height * .44f), Ui.S(4), Ui.Accent);
        if (Focused && ShowFocusCues) using (var p = Ui.Round(new RectangleF(2, 2, Width - 5, Height - 5), d)) using (var pen = new Pen(Ui.Text, Math.Max(1, Ui.S(2)))) g.DrawPath(pen, p);
        var c = !Enabled ? Color.FromArgb(128, 133, 141) : Primary ? Ui.Ink : Nav && !Selected ? Ui.Muted : Ui.Text;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(Nav ? Ui.S(18) : 0, 0, Width - (Nav ? Ui.S(20) : 0), Height), c, (Nav ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

class Toggle : CheckBox
{
    public Toggle() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float w = Ui.S(42), h = Ui.S(22), x = 2, y = (Height - h) / 2f;
        var on = Checked; Ui.Fill(g, new RectangleF(x, y, w, h), h, !Enabled ? Color.FromArgb(48, 53, 60) : on ? Ui.Accent : Color.FromArgb(82, 89, 100));
        float k = h - Ui.S(6); using (var b = new SolidBrush(!Enabled ? Color.FromArgb(90, 96, 105) : on ? Ui.Ink : Ui.Text)) g.FillEllipse(b, on ? x + w - k - Ui.S(3) : x + Ui.S(3), y + Ui.S(3), k, k);
        if (Focused && ShowFocusCues) using (var p = Ui.Round(new RectangleF(x - 1, y - 2, w + 2, h + 3), h)) using (var pen = new Pen(Ui.Text, 1)) g.DrawPath(pen, p);
    }
}

// Peta RAM: dipakai aplikasi, cache yang bisa dilepas, dan benar-benar kosong
class RamBar : Control
{
    MemInfo m; public MemInfo Mem { set { m = value; Invalidate(); } }
    public RamBar() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(0, 0, Width - 1, Height - 1);
        using (var p = Ui.Round(r, Ui.S(12)))
        {
            using (var b = new SolidBrush(Ui.Hover)) g.FillPath(b, p); if (m == null || m.Total == 0) return;
            g.SetClip(p); float u = r.Width * m.Used / m.Total, c = r.Width * m.Standby / m.Total;
            using (var b = new SolidBrush(Ui.Accent)) g.FillRectangle(b, 0, 0, u, Height); using (var b = new SolidBrush(Ui.Cache)) g.FillRectangle(b, u + Ui.S(2), 0, Math.Max(0, c - Ui.S(2)), Height);
        }
    }
}

// Bar persentase kesehatan drive. Tanpa nilai, bar tampil kosong.
class HealthBar : Control
{
    readonly int? v; readonly Color c;
    public HealthBar(int? value, Color color) { v = value; c = color; TabStop = false; AccessibleRole = AccessibleRole.ProgressBar; AccessibleName = "Kesehatan drive"; AccessibleDescription = v == null ? "tidak diketahui" : v + "%"; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(0, 0, Width - 1, Height - 1); Ui.Fill(g, r, Height, Ui.Hover); if (v == null || v <= 0) return;
        using (var p = Ui.Round(r, Height)) { g.SetClip(p); Ui.Fill(g, new RectangleF(0, 0, Math.Max(Height, r.Width * v.Value / 100f), r.Height), Height, c); }
    }
}

class NotesForm : Form
{
    public NotesForm(string title, string text, string ok = "Tutup", string cancel = null)
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(540), Ui.S(450)); Ui.DarkTitle(this);
        Ui.Lbl(this, title, 24, 18, 490, 32, 14, true); Ui.Reader(this, text, 24, 62, 492, 316);
        AcceptButton = Ui.Button(this, ok, 346, 396, 170, () => DialogResult = DialogResult.OK, true);
        if (cancel != null) CancelButton = Ui.Button(this, cancel, 206, 396, 130, () => DialogResult = DialogResult.Cancel); else CancelButton = AcceptButton;
    }
}

class PickForm : Form
{
    public List<string> Picked = new List<string>();
    public PickForm(string title, string note, List<string> names, ICollection<string> on)
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(460), Ui.S(470)); Ui.DarkTitle(this);
        Ui.Lbl(this, title, 24, 18, 410, 32, 14, true); Ui.Lbl(this, note, 24, 52, 412, 42, 9.5, false, Ui.Muted);
        var l = Ui.At(new CheckedListBox { BackColor = Ui.Card, ForeColor = Ui.Text, BorderStyle = BorderStyle.None, Font = Ui.F(10.5), CheckOnClick = true, IntegralHeight = false }, 24, 102, 412, 296); Ui.Dark(l); Controls.Add(l);
        foreach (var n in names) l.Items.Add(n, on.Contains(n));
        AcceptButton = Ui.Button(this, "Simpan", 306, 416, 130, () => { foreach (var x in l.CheckedItems) Picked.Add((string)x); DialogResult = DialogResult.OK; }, true);
        CancelButton = Ui.Button(this, "Batal", 186, 416, 110, () => DialogResult = DialogResult.Cancel);
    }
}
