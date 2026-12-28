// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Ui
{
    // Warna senja: nila malam untuk latar, aprikot untuk tindakan. Tiap warna unik supaya tema bisa diganti tanpa membuka ulang aplikasi.
    public static Color Bg, Side, Card, Line, Hover, Text, Muted, Accent, Warn, Ink, Good, Bad, Cache, Tone, Soft, Pick; public static bool Dark_ = true;
    static Color C(int v) { return Color.FromArgb(255, Color.FromArgb(v)); }
    static Color[] All { get { return new[] { Bg, Side, Card, Line, Hover, Text, Muted, Accent, Warn, Ink, Good, Bad, Cache, Tone, Soft, Pick }; } }
    static Ui() { Apply(true); }
    public static void Apply(bool dark)
    {
        var v = dark ? new[] { 0x171829, 0x11121F, 0x21233A, 0x333654, 0x2D3050, 0xF2F0F8, 0xABADC8, 0xFF9C61, 0xF5CB62, 0x2C1307, 0x74D6A8, 0xFF8088, 0x7F86C9, 0x2A2750, 0x292B49, 0x474C78 }
                     : new[] { 0xF4F4FB, 0xE9E9F6, 0xFFFFFF, 0xDCDCEC, 0xE4E4F2, 0x1B1C3B, 0x565879, 0xB5400A, 0x8A5A00, 0xFFFFFE, 0x0F7548, 0xBE2433, 0x8C92D6, 0xE3DFFA, 0xD9D8F0, 0xFEFEFF };
        Dark_ = dark; Bg = C(v[0]); Side = C(v[1]); Card = C(v[2]); Line = C(v[3]); Hover = C(v[4]); Text = C(v[5]); Muted = C(v[6]); Accent = C(v[7]); Warn = C(v[8]); Ink = C(v[9]); Good = C(v[10]); Bad = C(v[11]); Cache = C(v[12]); Tone = C(v[13]); Soft = C(v[14]); Pick = C(v[15]);
    }
    public static bool WantDark()
    {
        var t = Config.Cur.Theme; if (t == "gelap") return true; if (t == "terang") return false;
        try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k == null || !(k.GetValue("AppsUseLightTheme") is int) || (int)k.GetValue("AppsUseLightTheme") == 0; } catch { return true; }
    }
    // Mengganti tema pada jendela yang sedang terbuka
    public static void Retheme(Form f, bool dark)
    {
        if (dark == Dark_) return; var a = All; Apply(dark); var b = All; Func<Color, Color> map = c => { for (int i = 0; i < a.Length; i++) if (c.A == 255 && a[i].ToArgb() == c.ToArgb()) return b[i]; return c; };
        Action<Control> go = null; go = c => { if (!(c is Btn)) { c.BackColor = map(c.BackColor); c.ForeColor = map(c.ForeColor); } if (c is ScrollPanel || c is TextBox) Bars(c); foreach (Control x in c.Controls) go(x); }; f.SuspendLayout(); go(f); f.ResumeLayout(); Title(f); f.Invalidate(true);
    }
    public static Color Mix(Color a, Color b, double t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    public static float K = 1;
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int l);
    [DllImport("uxtheme", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
    public static int S(double v) { return (int)Math.Round(v * K); }
    public static void Init(int w, int h)
    {
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) K = g.DpiX / 96f;
        var a = Screen.PrimaryScreen.WorkingArea; K = Math.Max(0.75f, Math.Min(K, Math.Min((a.Width - 20) / (float)w, (a.Height - 50) / (float)h)));
    }
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(); static string big;
    // Judul dan angka memakai Bahnschrift, huruf rambu dan panel alat yang sudah ada di Windows 10 dan 11. Teks biasa memakai Segoe UI.
    static string Big { get { if (big == null) { big = "Segoe UI Semibold"; foreach (var n in new[] { "Bahnschrift SemiBold", "Bahnschrift" }) try { using (var x = new FontFamily(n)) if (x.Name == n) { big = n; break; } } catch (ArgumentException) { } } return big; } }
    public static Font F(double pt, bool bold = false)
    {
        var k = pt + "|" + bold; Font f; if (fonts.TryGetValue(k, out f)) return f; var n = bold ? pt >= 12.5 ? Big : "Segoe UI Semibold" : "Segoe UI";
        return fonts[k] = new Font(n, (float)(pt * 96 / 72 * K), n == "Bahnschrift" ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }
    public static T At<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds(S(x), S(y), S(w), S(h)); var k = c as CardPanel; if (k != null) k.W = w; return c; }
    public static Label Lbl(Control p, string t, int x, int y, int w, int h, double pt = 10, bool bold = false, Color? c = null)
    { var l = At(new Label { Text = t, Font = F(pt, bold), ForeColor = c ?? Text, BackColor = Color.Transparent, AutoSize = false, UseMnemonic = false }, x, y, w, h); p.Controls.Add(l); return l; }
    public static Btn Button(Control p, string t, int x, int y, int w, Action a, bool primary = false, int h = 36)
    { var b = At(new Btn { Text = t, Primary = primary, Font = F(10, primary) }, x, y, w, h); b.Click += (s, e) => a(); p.Controls.Add(b); return b; }
    public static CardPanel CardAt(Control p, int x, int y, int w, int h) { var c = At(new CardPanel(), x, y, w, h); p.Controls.Add(c); return c; }
    public static Panel Scroll(Control p, int x, int y, int w, int h)
    { var c = At(new ScrollPanel { AutoScroll = true, BackColor = Bg }, x, y, w, h); p.Controls.Add(c); Dark(c); return c; }
    static void Bars(Control c) { try { if (c.IsHandleCreated) SetWindowTheme(c.Handle, Dark_ ? "DarkMode_Explorer" : "Explorer", null); } catch { } }
    public static void Dark(Control c) { c.HandleCreated += (s, e) => Bars(c); }
    static void Title(Form f) { try { if (!f.IsHandleCreated) return; int v = Dark_ ? 1 : 0; if (DwmSetWindowAttribute(f.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(f.Handle, 19, ref v, 4); } catch { } }
    public static void DarkTitle(Form f) { f.HandleCreated += (s, e) => Title(f); }
    // Daftar dalam satu wadah dengan garis pemisah, supaya mudah dipindai dari atas ke bawah
    public static CardPanel Group(Control p, int x, int y, int w) { return CardAt(p, x, y, w, 10); }
    public static Label Row(CardPanel g, ref int y, int h, string title, string note, int right = 86, Color? c = null)
    {
        if (y > 0) g.Lines.Add(y); bool two = !string.IsNullOrEmpty(note); int w = g.W - 24 - right, th = two ? 22 : 24, lines = two && TextRenderer.MeasureText(note, F(9)).Width > S(w) - 4 ? 2 : 1, all = th + (two ? 1 + 17 * lines : 0), top = y + (h - all) / 2;
        var l = Lbl(g, title, 24, top, w, th, 10.5, true, c); l.AutoEllipsis = true; if (two) Lbl(g, note, 24, top + th + 1, w, 17 * lines + 2, 9, false, Muted).AutoEllipsis = true; y += h; g.Height = S(y); return l;
    }
    public static Toggle Switch(CardPanel g, ref int y, int h, string title, string note, bool on, Action<bool> set, int right = 86)
    {
        int top = y; var l = Row(g, ref y, h, title, note, right); var t = At(new Toggle { Checked = on, AccessibleName = title, AccessibleDescription = note }, g.W - 70, top + (h - 30) / 2, 50, 30); g.Controls.Add(t); if (set != null) t.CheckedChanged += (s, e) => set(t.Checked);
        l.Click += (s, e) => { if (t.Enabled) t.Checked = !t.Checked; }; l.Cursor = Cursors.Hand; return t;
    }
    // Pilihan bersebelahan. right = tepi kanan.
    public static Btn[] Choice(Control p, int right, int y, string[] names, int sel, Action<int> pick, int h = 36)
    {
        var ws = new int[names.Length]; int sum = 6; for (int i = 0; i < names.Length; i++) { ws[i] = (int)Math.Ceiling(TextRenderer.MeasureText(names[i], F(9.5, true)).Width / K) + 24; sum += ws[i]; }
        var c = At(new CardPanel { BackColor = Hover, Radius = h / 2 }, right - sum, y, sum, h); p.Controls.Add(c); var b = new Btn[names.Length]; int x = 3; for (int i = 0; i < names.Length; i++) { int n = i; b[i] = At(new Btn { Text = names[i], Seg = true, Selected = i == sel, Font = F(9.5, true) }, x, 3, ws[i], h - 6); b[i].Click += (s, e) => { foreach (var q in b) { q.Selected = q == b[n]; q.Invalidate(); } pick(n); }; c.Controls.Add(b[i]); x += ws[i]; } return b;
    }
    public static GraphicsPath Round(RectangleF r, float d)
    { var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height)); if (d < 1) { p.AddRectangle(r); return p; } p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    public static void Fill(Graphics g, RectangleF r, float d, Color c) { using (var p = Round(r, d)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    public static bool Ask(Form f, string t, string ok = null) { using (var d = new SayForm(t, ok ?? Tr("Lanjutkan"), Tr("Batal"))) return Show(d, f) == DialogResult.OK; }
    public static void Info(Form f, string t) { using (var d = new SayForm(t, Tr("Mengerti"), null)) Show(d, f); }
    static DialogResult Show(Form d, Form f) { if (f != null && f.Visible) return d.ShowDialog(f); d.StartPosition = FormStartPosition.CenterScreen; d.TopMost = true; return d.ShowDialog(); }
    public static TextBox Reader(Control p, string t, int x, int y, int w, int h)
    { var b = At(new TextBox { Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Bg, ForeColor = Text, Font = F(10), ScrollBars = ScrollBars.Vertical, Text = t.Replace("\r", "").Replace("\n", "\r\n") }, x, y, w, h); Dark(b); p.Controls.Add(b); b.Select(0, 0); return b; }
}

// Tidak melompat ke atas saat fokus berpindah di dalam daftar
class ScrollPanel : Panel { public ScrollPanel() { DoubleBuffered = true; } protected override Point ScrollToControl(Control c) { return c is Toggle || c is Btn ? base.ScrollToControl(c) : DisplayRectangle.Location; } }

class CardPanel : Panel
{
    public int W, Radius = 14; public readonly List<int> Lines = new List<int>();
    public CardPanel() { DoubleBuffered = true; ResizeRedraw = true; BackColor = Ui.Card; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent == null ? Ui.Bg : Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; Ui.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(Radius * 2), BackColor);
        if (!Ui.Dark_ && BackColor == Ui.Card) using (var p = Ui.Round(new RectangleF(.5f, .5f, Width - 2, Height - 2), Ui.S(Radius * 2))) using (var n = new Pen(Ui.Line)) g.DrawPath(n, p);
        g.SmoothingMode = SmoothingMode.None; using (var n = new Pen(Ui.Line)) foreach (var y in Lines) g.DrawLine(n, Ui.S(24), Ui.S(y), Width - Ui.S(24), Ui.S(y));
    }
}

class Btn : Button
{
    public bool Primary, Nav, Seg, Selected; public string Icon = ""; bool over, down;
    public Btn() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; UseMnemonic = false; }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); if (Seg && Width > 4) using (var p = Ui.Round(new RectangleF(0, 0, Width, Height), Height)) { var old = Region; Region = new Region(p); if (old != null) old.Dispose(); } }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; var under = Parent.BackColor; g.Clear(Seg && Parent.Parent != null ? Parent.Parent.BackColor : under); g.SmoothingMode = SmoothingMode.AntiAlias; if (Seg) Ui.Fill(g, new RectangleF(-Left, -Top, Parent.Width - 1, Parent.Height - 1), Parent.Height, under); var r = new RectangleF(1, 1, Width - 3, Height - 3); float d = Seg ? Height : Ui.S(20);
        Color bg = Primary ? (over ? Ui.Mix(Ui.Accent, Ui.Dark_ ? Color.White : Color.Black, .14) : Ui.Accent) : Nav ? (Selected ? Ui.Soft : over ? Ui.Mix(under, Ui.Soft, .5) : under) : Seg ? (Selected ? Ui.Pick : over ? Ui.Mix(under, Ui.Pick, .4) : under) : Ui.Mix(under, Ui.Text, over ? .2 : .11);
        if (down) bg = Ui.Mix(bg, Color.Black, .1); if (!Enabled) bg = Ui.Mix(under, Ui.Hover, .6);
        Ui.Fill(g, r, d, bg);
        if (Focused && ShowFocusCues) using (var p = Ui.Round(new RectangleF(2, 2, Width - 5, Height - 5), d)) using (var pen = new Pen(Primary ? Ui.Ink : Ui.Accent, Math.Max(1, Ui.S(2)))) g.DrawPath(pen, p);
        var c = !Enabled ? Ui.Mix(bg, Ui.Muted, .75) : Primary ? Ui.Ink : (Nav || Seg) && !Selected ? Ui.Muted : Ui.Text;
        if (Icon != "") using (var f = new Font("Segoe MDL2 Assets", Ui.S(16), GraphicsUnit.Pixel)) TextRenderer.DrawText(g, Icon, f, new Rectangle(Ui.S(14), 0, Ui.S(26), Height), Nav && Selected ? Ui.Accent : c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(Nav ? Ui.S(48) : 0, 0, Width - (Nav ? Ui.S(50) : 0), Height), c, (Nav ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

class Toggle : CheckBox
{
    public Toggle() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float w = Ui.S(42), h = Ui.S(24), x = 2, y = (Height - h) / 2f; var on = Checked; var off = Ui.Mix(Parent.BackColor, Ui.Muted, .55);
        Ui.Fill(g, new RectangleF(x, y, w, h), h, !Enabled ? Ui.Mix(Parent.BackColor, Ui.Muted, .25) : on ? Ui.Accent : off);
        float k = h - Ui.S(6); using (var b = new SolidBrush(!Enabled ? Ui.Mix(Parent.BackColor, Ui.Muted, .5) : on ? Ui.Ink : Color.White)) g.FillEllipse(b, on ? x + w - k - Ui.S(3) : x + Ui.S(3), y + Ui.S(3), k, k);
        if (Focused && ShowFocusCues) using (var p = Ui.Round(new RectangleF(x - 1, y - 2, w + 2, h + 3), h)) using (var pen = new Pen(Ui.Text, 1)) g.DrawPath(pen, p);
    }
}

// Pesan dan pertanyaan. Tombolnya menyebut tindakannya, dan pilihan yang aman menjadi bawaan.
class SayForm : Form
{
    public SayForm(string t, string ok, string cancel)
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; Ui.DarkTitle(this);
        int h = (int)Math.Ceiling(TextRenderer.MeasureText(t, Ui.F(10.5), new Size(Ui.S(400), 0), TextFormatFlags.WordBreak).Height / Ui.K) + 8; h = Math.Min(h, 420); ClientSize = new Size(Ui.S(456), Ui.S(h + 100)); Ui.Lbl(this, t, 28, 26, 404, h, 10.5);
        var a = Ui.Button(this, ok, 288, h + 42, 144, () => DialogResult = DialogResult.OK, true, 40); CancelButton = a; if (cancel == null) { AcceptButton = a; return; }
        var b = Ui.Button(this, cancel, 158, h + 42, 120, () => DialogResult = DialogResult.Cancel, false, 40); CancelButton = b; ActiveControl = b;
    }
}

// Bar persentase kesehatan drive. Tanpa nilai, bar tampil kosong.
class HealthBar : Control
{
    readonly int? v; readonly Health st;
    public HealthBar(int? value, Health status) { v = value; st = status; TabStop = false; AccessibleRole = AccessibleRole.ProgressBar; AccessibleName = Tr("Kesehatan drive"); AccessibleDescription = v == null ? Tr("tidak diketahui") : v + "%"; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(0, 0, Width - 1, Height - 1); Ui.Fill(g, r, Height, Ui.Hover); if (v == null || v <= 0) return;
        using (var p = Ui.Round(r, Height)) { g.SetClip(p); Ui.Fill(g, new RectangleF(0, 0, Math.Max(Height, r.Width * v.Value / 100f), r.Height), Height, st == Health.Good ? Ui.Good : st == Health.Watch ? Ui.Warn : st == Health.Bad ? Ui.Bad : Ui.Muted); }
    }
}

class NotesForm : Form
{
    public NotesForm(string title, string text, string ok = null, string cancel = null)
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(540), Ui.S(450)); Ui.DarkTitle(this);
        Ui.Lbl(this, title, 24, 18, 490, 32, 14, true); Ui.Reader(this, text, 24, 62, 492, 316);
        AcceptButton = Ui.Button(this, ok ?? Tr("Tutup"), 346, 396, 170, () => DialogResult = DialogResult.OK, true);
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
        AcceptButton = Ui.Button(this, Tr("Simpan"), 306, 416, 130, () => { foreach (var x in l.CheckedItems) Picked.Add((string)x); DialogResult = DialogResult.OK; }, true);
        CancelButton = Ui.Button(this, Tr("Batal"), 186, 416, 110, () => DialogResult = DialogResult.Cancel);
    }
}
