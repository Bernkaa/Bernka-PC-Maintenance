// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Gambar layar kecil dengan pulau di atasnya. Pulau melebar saat fitur menyala.
class IslandArt : Control
{
    [DllImport("user32")] static extern bool SystemParametersInfo(int a, int b, out bool v, int f);
    readonly Timer t = new Timer { Interval = 15 }; float k; bool on, dock; DateTime last; public bool Dock_ { get { return dock; } set { if (dock == value) return; dock = value; Invalidate(); } }
    public IslandArt() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; AccessibleRole = AccessibleRole.Graphic; AccessibleName = "Contoh Dynamic Island di atas layar"; t.Tick += (s, e) => Move_(); }
    public bool On { set { if (on == value) return; on = value; bool anim; if (!Visible || !SystemParametersInfo(0x1042, 0, out anim, 0) || !anim) { k = on ? 1 : 0; Invalidate(); return; } last = DateTime.UtcNow; t.Start(); } }   // mengikuti pilihan animasi Windows
    void Move_() { var n = DateTime.UtcNow; float d = (float)(n - last).TotalMilliseconds / 380f; last = n; k = Math.Max(0, Math.Min(1, k + (on ? d : -d))); if (k <= 0 || k >= 1) t.Stop(); Invalidate(); }
    protected override void Dispose(bool d) { if (d) t.Dispose(); base.Dispose(d); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; float w = Width - 1, h = Height - 1, u = Math.Min(w / 270f, h / 138f), v = 1 - (1 - k) * (1 - k) * (1 - k);
        var layar = new RectangleF(0, 0, w, h);
        using (var p = Ui.Round(layar, 22 * u))
        {
            using (var b = new LinearGradientBrush(new RectangleF(-1, -1, w + 3, h + 3), Color.FromArgb(58, 52, 92), Color.FromArgb(236, 124, 78), 62f)) { b.InterpolationColors = new ColorBlend { Colors = new[] { Color.FromArgb(37, 41, 78), Color.FromArgb(110, 66, 104), Color.FromArgb(240, 132, 82) }, Positions = new[] { 0f, .55f, 1f } }; g.FillPath(b, p); }
            var st = g.Save(); g.SetClip(p);
            using (var b = new SolidBrush(Color.FromArgb(70, 255, 214, 170))) g.FillEllipse(b, w * .66f, h * .52f, 74 * u, 74 * u);
            using (var b = new SolidBrush(Color.FromArgb(120, 28, 24, 48))) using (var gn = new GraphicsPath()) { gn.AddCurve(new[] { new PointF(-10, h * .86f), new PointF(w * .2f, h * .66f), new PointF(w * .42f, h * .8f), new PointF(w * .68f, h * .6f), new PointF(w + 10, h * .82f) }); gn.AddLine(w + 10, h + 5, -10, h + 5); g.FillPath(b, gn); }
            if (v < 1) using (var b = new SolidBrush(Color.FromArgb((int)(95 * (1 - v)), 18, 20, 24))) g.FillRectangle(b, 0, 0, w, h);
            g.Restore(st);
        }
        float pw = (58 + 122 * v) * u, ph = (16 + 26 * v) * u, x = (w - pw) / 2, y = 11 * u; Ui.Fill(g, new RectangleF(x, y, pw, ph), ph, Color.FromArgb(10, 10, 12));
        if (dock && v > 0)
        {
            float dw = 150 * u, dh = 24 * u, dx = (w - dw) / 2, dy = h - (dh + 8 * u) * v; var sv = g.Save(); using (var p = Ui.Round(layar, 22 * u)) g.SetClip(p); Ui.Fill(g, new RectangleF(dx, dy, dw, dh), 14 * u, Color.FromArgb(215, 16, 16, 20));
            var warna = new[] { Ui.Accent, Ui.Cache, Ui.Good, Ui.Warn, Ui.Text, Color.FromArgb(150, 118, 190) }; for (int i = 0; i < 6; i++) Ui.Fill(g, new RectangleF(dx + (12 + i * 22) * u, dy + 5 * u, 14 * u, 14 * u), 7 * u, warna[i]); g.Restore(sv);
        }
        if (v < .55f) return;
        int a = (int)(255 * (v - .55f) / .45f); float cy = y + ph / 2;
        Ui.Fill(g, new RectangleF(x + 11 * u, cy - 11 * u, 22 * u, 22 * u), 9 * u, Color.FromArgb(a, Ui.Accent)); using (var b = new SolidBrush(Color.FromArgb(a, Ui.Ink))) g.FillPolygon(b, new[] { new PointF(x + 18.5f * u, cy - 5.5f * u), new PointF(x + 18.5f * u, cy + 5.5f * u), new PointF(x + 28 * u, cy) });
        using (var f = new Font("Segoe UI Semibold", 13 * u, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(a, Ui.Text))) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(DateTime.Now.ToString("HH.mm"), f, b, new RectangleF(x, y, pw, ph), sf);
        var tinggi = new[] { 7f, 15f, 10f, 18f, 8f }; for (int i = 0; i < 5; i++) Ui.Fill(g, new RectangleF(x + pw - (37 - i * 5.4f) * u, cy - tinggi[i] * u / 2, 3.2f * u, tinggi[i] * u), 3 * u, Color.FromArgb(a, Ui.Accent));
    }
}

// Kartu sorotan, dibedakan dengan rona hangat dan garis tepi
class HeroCard : CardPanel
{
    public static readonly Color Tone = Color.FromArgb(48, 39, 37);
    public HeroCard() { BackColor = Tone; }
    protected override void OnPaintBackground(PaintEventArgs e)
    { var g = e.Graphics; g.Clear(Parent == null ? Ui.Bg : Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; var r = new RectangleF(.5f, .5f, Width - 2, Height - 2); Ui.Fill(g, r, Ui.S(20), Tone); using (var p = Ui.Round(r, Ui.S(20))) using (var n = new Pen(Color.FromArgb(104, 74, 60), 1)) g.DrawPath(n, p); }
}

// Cincin pemakaian RAM: dipakai, cache, dan sisanya kosong
class Ring : Control
{
    MemInfo m; public MemInfo Mem { set { m = value; AccessibleDescription = value.Percent + "%"; Invalidate(); } }
    public Ring() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; AccessibleRole = AccessibleRole.ProgressBar; AccessibleName = "RAM terpakai"; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float s = Ui.S(11), d = Math.Min(Width, Height) - s - 2; var r = new RectangleF(s / 2 + 1, s / 2 + 1, d, d);
        using (var p = new Pen(Ui.Hover, s)) g.DrawEllipse(p, r); if (m == null || m.Total == 0) return; float u = 360f * m.Used / m.Total, c = 360f * m.Standby / m.Total;
        using (var p = new Pen(Ui.Cache, s)) g.DrawArc(p, r, -90 + u, c); using (var p = new Pen(m.Percent >= 90 ? Ui.Bad : Ui.Accent, s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(p, r, -90, Math.Max(1, u));
        TextRenderer.DrawText(g, m.Percent + "%", Ui.F(17, true), new Rectangle(0, 0, (int)(d + s) + 2, (int)(d + s) + 2), Ui.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

class Meter : Control
{
    int v; public int Value { set { value = Math.Max(0, Math.Min(100, value)); if (v == value) return; v = value; Invalidate(); } }
    public Meter() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; }
    protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float h = Height - 1, w = Width - 1; Ui.Fill(g, new RectangleF(0, 0, w, h), h, Ui.Hover); if (v > 0) Ui.Fill(g, new RectangleF(0, 0, Math.Max(h, w * v / 100f), h), h, v >= 90 ? Ui.Bad : Ui.Accent); }
}

// Pengenalan sekali saja, sekaligus persetujuan sebelum aplikasi pihak lain dipasang
class IslandForm : Form
{
    public bool WantDock = true;
    public IslandForm()
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(540), Ui.S(572)); Ui.DarkTitle(this);
        var art = Ui.At(new IslandArt { Dock_ = true }, 24, 24, 492, 176); Controls.Add(art); Shown += (s, e) => art.On = true;
        Ui.Lbl(this, "Kenalan dengan Dynamic Island Mode", 24, 214, 492, 34, 16, true);
        Ui.Lbl(this, "Pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip, ditambah dock di bawah untuk membuka aplikasi.", 24, 252, 492, 44, 10.5, false, Ui.Muted);
        var t = Ui.At(new Toggle { Checked = true, AccessibleName = "Ganti taskbar Windows dengan dock" }, 24, 306, 50, 30); t.CheckedChanged += (s, e) => WantDock = art.Dock_ = t.Checked; Controls.Add(t);
        Ui.Lbl(this, "Ganti taskbar Windows dengan dock", 82, 310, 430, 22, 10.5, true); Ui.Lbl(this, PixelPerch.Old ? "Bisa dikembalikan kapan saja. Di Windows 10, dock ini masih baru." : "Taskbar Windows bisa dikembalikan kapan saja.", 82, 332, 430, 20, 9, false, Ui.Muted);
        var c = Ui.CardAt(this, 24, 368, 492, 128); Ui.Lbl(c, "Yang akan dipasang", 18, 12, 400, 22, 10, true);
        Ui.Lbl(c, "PixelPerch " + PixelPerch.Version + " buatan Rover1218, gratis, sekitar 3 MB, diunduh dari GitHub resminya. Ikut terbuka saat masuk Windows. Riwayat papan klip dan waktu pemakaian aplikasi disimpan di PC ini saja.\nBisa dimatikan kapan saja dari Beranda.", 18, 36, 456, 88, 9.5, false, Ui.Muted);
        Ui.Button(this, "Aktifkan sekarang", 336, 512, 180, () => DialogResult = DialogResult.OK, true, 42); CancelButton = Ui.Button(this, "Nanti saja", 206, 512, 120, () => DialogResult = DialogResult.Cancel, false, 42);
    }
}

// Muncul sekali setelah dock dinyalakan oleh pembaruan, supaya perubahan taskbar tidak membingungkan
class DockForm : Form
{
    public DockForm()
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = false; TopMost = true; ClientSize = new Size(Ui.S(500), Ui.S(396)); Ui.DarkTitle(this);
        var art = Ui.At(new IslandArt { Dock_ = true }, 24, 24, 452, 160); Controls.Add(art); Shown += (s, e) => art.On = true;
        Ui.Lbl(this, "Taskbar Anda kini memakai dock", 24, 200, 452, 34, 16, true);
        Ui.Lbl(this, "Dynamic Island Mode sekarang lengkap dengan dock di bagian bawah layar. Aplikasi yang disematkan dan yang sedang terbuka ada di sana." + (PixelPerch.Old ? " Di Windows 10, dock ini masih baru, jadi kembalikan saja bila ada yang kurang cocok." : ""), 24, 238, 452, 80, 10.5, false, Ui.Muted);
        AcceptButton = Ui.Button(this, "Pakai dock", 326, 336, 150, () => DialogResult = DialogResult.OK, true, 42); Ui.Button(this, "Kembalikan taskbar", 146, 336, 170, () => DialogResult = DialogResult.No, false, 42);
    }
}

partial class Main_
{
    // Dipakai bersama oleh sorotan di Beranda dan halaman Dynamic Island
    class IslandView { public Label State, Note; public Btn Main, Set; public IslandArt Art; }
    readonly System.Collections.Generic.List<IslandView> isl = new System.Collections.Generic.List<IslandView>(); bool islBusy, offering; string islShown = "", islStep = "";
    void IslandCard(Panel p, int y, bool home)
    {
        var c = Ui.At(new HeroCard(), 28, y, 684, 176); p.Controls.Add(c); var v = new IslandView(); isl.Add(v);
        if (home) Ui.Lbl(c, "BARU", 24, 18, 60, 18, 8.5, true, Ui.Accent); v.State = Ui.Lbl(c, "", 22, home ? 34 : 24, 360, 34, 17, true); v.Note = Ui.Lbl(c, "", 24, home ? 70 : 62, 350, 42, 10, false, Color.FromArgb(200, 192, 186));
        v.Main = Ui.Button(c, "Aktifkan", 24, 120, 140, () => ToggleIsland(), true, 40); v.Set = Ui.Button(c, "Selengkapnya", 174, 120, 130, () => { if (!home || PixelPerch.Running) { if (PixelPerch.Installed) try { PixelPerch.OpenSettings(); } catch (Exception x) { Ui.Info(this, x.Message); } } else Go(9); }, false, 40);
        v.Art = Ui.At(new IslandArt(), 394, 18, 270, 138); c.Controls.Add(v.Art);
    }
    void IslandPage(Panel p)
    {
        IslandCard(p, 76, false); dockT = Ui.At(new Toggle { AccessibleName = "Ganti taskbar Windows dengan dock" }, 28, 264, 50, 30); p.Controls.Add(dockT); dockT.CheckedChanged += (s, e) => { if (!dockSync) SetDock(dockT.Checked); };
        Ui.Lbl(p, "Ganti taskbar Windows dengan dock", 86, 269, 300, 22, 10); int y = 306; Ui.Lbl(p, "Yang bisa dilakukan", 28, y, 600, 26, 11.5, true); y += 30;
        var isi = new[] { "Musik", "Lihat dan atur lagu yang sedang diputar.", "Pencarian", "Tekan Alt + Spasi untuk mencari aplikasi dan file.", "Catatan dan pengingat", "Tulis cepat tanpa membuka aplikasi lain.", "Papan klip", "Temukan lagi yang pernah disalin.", "Tangkapan layar", "Tekan Ctrl + Print Screen untuk mengambil gambar.", "Dock", "Tekan Win + 1 sampai 9 untuk membuka aplikasinya." };
        for (int i = 0; i < 6; i++) { var k = Ui.CardAt(p, 28 + i % 2 * 350, y + i / 2 * 90, 334, 80); Ui.Lbl(k, isi[i * 2], 20, 14, 300, 24, 11, true); Ui.Lbl(k, isi[i * 2 + 1], 20, 41, 304, 24, 9.5, false, Ui.Muted); }
    }
    Toggle dockT; bool dockSync, dockBusy; bool? dockOn;
    void DockUi() { dockSync = true; bool ok = PixelPerch.Supported && PixelPerch.Installed && !islBusy && !dockBusy; dockT.Checked = dockOn == true; dockT.Enabled = ok; dockSync = false; foreach (var v in isl) v.Art.Dock_ = dockOn == true || !PixelPerch.Installed; }
    void DockRead() { if (dockBusy) return; Bg(() => PixelPerch.Dock, d => { if (dockBusy) return; dockOn = d; DockUi(); }, x => { }); }
    void SetDock(bool on, Action done = null) { if (dockBusy) return; dockBusy = true; dockT.Enabled = false; Bg(() => { PixelPerch.SetDock(on); return on; }, v => { dockBusy = false; dockOn = v; DockUi(); if (done != null) done(); }, x => { dockBusy = false; DockRead(); Ui.Info(this, x.Message); }); }
    void IslandUi()
    {
        DockRead();
        bool sup = PixelPerch.Supported, inst = sup && PixelPerch.Installed, run = inst && PixelPerch.Running, login = inst && PixelPerch.AtSignIn; var key = sup + "|" + inst + "|" + run + "|" + login + "|" + islBusy + islStep; if (key == islShown) return; islShown = key;
        foreach (var v in isl)
        {
            bool home = v == isl[0]; v.State.Text = home ? "Dynamic Island Mode" : islBusy ? "Menyiapkan" : !sup ? "Belum didukung di PC ini" : run ? "Menyala" : "Mati"; v.State.ForeColor = !home && run ? Ui.Good : Ui.Text;
            v.Note.Text = islBusy ? islStep : !sup ? "Butuh Windows 11, atau Windows 10 versi 2004 ke atas." : run ? (home ? "Menyala. " : login ? "Ikut terbuka saat masuk Windows. " : "Tidak ikut terbuka saat masuk Windows. ") + "Arahkan kursor ke pulau di atas layar." : "Musik, pencarian, catatan, dan papan klip dalam satu pulau kecil di atas layar.";
            v.Main.Text = islBusy ? "Tunggu..." : run ? "Matikan" : "Aktifkan"; v.Main.Primary = !run; v.Main.Enabled = sup && !islBusy; v.Main.Invalidate(); v.Set.Text = run || !home ? "Pengaturan" : "Selengkapnya"; v.Set.Visible = !islBusy && (home || run); v.Art.On = run || sup && !inst;
        }
    }
    void ToggleIsland() { if (PixelPerch.Installed) SetIsland(!PixelPerch.Running); else OfferIsland(); }
    void SetIsland(bool on, Action done = null, bool? dock = null)
    {
        if (islBusy) return; islBusy = true; islStep = on ? "Membuka..." : "Menutup..."; IslandUi(); bool pasang = on && !PixelPerch.Installed;
        Bg(() => { if (pasang) PixelPerch.Install(pc => Post(() => { islStep = pc < 100 ? "Mengunduh " + pc + "%" : "Memasang..."; IslandUi(); })); if (dock != null) PixelPerch.SetDock(dock.Value); return PixelPerch.Set(on); }, _ => { islBusy = false; IslandUi(); if (done != null) done(); }, x => { islBusy = false; IslandUi(); Ui.Info(this, x.Message); });
    }
    void OfferIsland()
    {
        var other = Sys.OtherLoginUser(); if (other != null) { Ui.Info(this, "Bernka PC berjalan sebagai " + Environment.UserName + ", bukan " + other + ". Aktifkan Dynamic Island Mode dari akun " + other + "."); return; }
        if (offering) return; offering = true; try { DialogResult r; bool dock; using (var d = new IslandForm()) { r = d.ShowDialog(this); dock = d.WantDock; } Config.Cur.IslandAsked = true; if (r == DialogResult.OK) Config.Cur.DockAsked = true; Config.Save(); if (r == DialogResult.OK) SetIsland(true, null, dock); } finally { offering = false; }
    }
    // Sekali setelah pembaruan: langsung menyala bila sudah terpasang, atau diperkenalkan bila belum
    void FirstIsland()
    {
        var c = Config.Cur; if (c.IslandAsked) { FirstDock(); return; } if (offering || islBusy || !PixelPerch.Supported || GameMode.Active || Sys.OtherLoginUser() != null) return;
        if (PixelPerch.Installed) { c.IslandAsked = true; Config.Save(); if (!PixelPerch.Running) SetIsland(true, () => Balon(5000, "Dynamic Island Mode menyala", "Bisa dimatikan kapan saja dari Beranda.", ToolTipIcon.Info)); }
        else if (Visible && WindowState != FormWindowState.Minimized && CanFocus) { Go(0); OfferIsland(); }
    }

    // Sekali untuk yang sudah memakai pulau dari versi sebelumnya: dock ikut dinyalakan, lalu langsung ditawari untuk dikembalikan.
    // Yang sudah pernah mengatur dock sendiri di PixelPerch tidak diubah.
    void FirstDock()
    {
        var c = Config.Cur; if (c.DockAsked || offering || islBusy || dockBusy || GameMode.Active || !Visible || WindowState == FormWindowState.Minimized || !CanFocus || Sys.OtherLoginUser() != null || !PixelPerch.Installed || !PixelPerch.Running) return;
        c.DockAsked = true; Config.Save(); Bg(() => PixelPerch.Dock, d =>
        {
            if (d != null) return; SetDock(true, () => { offering = true; try { using (var f = new DockForm()) if (f.ShowDialog(this) == DialogResult.No) SetDock(false); } finally { offering = false; } });
        }, x => { });
    }

    // ---------- Beranda
    Label hello, helloSub; Ring ring; Meter cpuM, diskM; Btn bFix; string warnText = ""; int driveBad, freePct = 100;
    void Home(Panel p)
    {
        hello = Ui.Lbl(p, "", 28, 18, 540, 36, 18, true); helloSub = Ui.Lbl(p, "", 29, 55, 540, 38, 10, false, Ui.Muted); bFix = Ui.Button(p, "Lihat drive", 582, 26, 130, () => Go(2)); bFix.Visible = false;
        IslandCard(p, 100, true);

        var g = Ui.CardAt(p, 28, 290, 334, 144); Ui.Lbl(g, "Mode Game", 20, 14, 240, 26, 12.5, true); gameInfo = Ui.Lbl(g, "", 20, 42, 296, 50, 9.5, false, Ui.Muted); bGame = Ui.Button(g, "Nyalakan", 20, 98, 140, ToggleGame); Ui.Button(g, "Daftar game", 170, 98, 120, () => Go(3));
        var t = Ui.CardAt(p, 378, 290, 334, 144); Ui.Lbl(t, "Tune up 1 klik", 20, 14, 240, 26, 12.5, true); tuneInfo = Ui.Lbl(t, "", 20, 42, 296, 50, 9.5, false, Ui.Muted); bTune = Ui.Button(t, "Jalankan", 20, 98, 140, Tune); Ui.Button(t, "Pilih isinya", 170, 98, 120, () => Go(1));

        var c = Ui.CardAt(p, 28, 448, 440, 176); Ui.Lbl(c, "RAM", 20, 12, 120, 24, 11, true); ring = Ui.At(new Ring(), 20, 46, 108, 108); c.Controls.Add(ring);
        ramBig = Ui.Lbl(c, "", 148, 14, 150, 24, 11, true); ramSub = Ui.Lbl(c, "", 148, 38, 150, 20, 9, false, Ui.Muted); bRam = Ui.Button(c, "Bersihkan RAM", 300, 14, 124, () => CleanRam(false));
        topN = new Label[3]; topV = new Label[3]; for (int i = 0; i < 3; i++) { topN[i] = Ui.Lbl(c, "", 148, 68 + i * 23, 176, 21, 9.5); topN[i].AutoEllipsis = true; topV[i] = Ui.Lbl(c, "", 326, 68 + i * 23, 98, 21, 9.5, false, Ui.Muted); topV[i].TextAlign = ContentAlignment.TopRight; }
        ramResult = Ui.Lbl(c, "", 148, 141, 276, 30, 8.5, false, Ui.Good);

        var m = Ui.CardAt(p, 484, 448, 228, 176); cpu = Ui.Lbl(m, "", 18, 12, 196, 22, 10); cpuM = Ui.At(new Meter(), 18, 36, 192, 7); m.Controls.Add(cpuM); disk = Ui.Lbl(m, "", 18, 58, 196, 22, 10); diskM = Ui.At(new Meter(), 18, 82, 192, 7); m.Controls.Add(diskM);
        Ui.Lbl(m, "Kesehatan drive", 18, 106, 196, 20, 9, false, Ui.Muted); driveInfo = Ui.Lbl(m, "", 18, 126, 196, 42, 10, true);
        var other = Sys.OtherLoginUser(); if (!Sys.IsAdmin) warnText = "Berjalan tanpa hak Administrator, sebagian fungsi tidak akan bekerja."; else if (other != null) warnText = "Berjalan sebagai " + Environment.UserName + ", bukan " + other + ". Setelan dan file milik " + other + " tidak tersentuh.";
        TuneUi();
    }
    // Satu kalimat yang menjawab: apakah PC saya baik-baik saja?
    void HelloUi(int ram)
    {
        var l = new System.Collections.Generic.List<string>(); if (driveBad > 0) l.Add(driveBad == 1 ? "Satu drive perlu diperhatikan. Cadangkan data pentingnya." : driveBad + " drive perlu diperhatikan. Cadangkan data pentingnya."); if (freePct < 10) l.Add("Drive Windows hampir penuh, tersisa " + freePct + "%."); if (ram >= 90) l.Add("RAM hampir penuh. Tutup aplikasi yang tidak dipakai."); if (warnText != "") l.Add(warnText);
        hello.Text = l.Count == 0 ? "PC Anda dalam kondisi baik" : l.Count == 1 ? "Ada satu hal yang perlu dicek" : "Ada " + l.Count + " hal yang perlu dicek"; helloSub.Text = l.Count == 0 ? "Tidak ada yang perlu dilakukan sekarang." : l[0]; helloSub.ForeColor = l.Count == 0 ? Ui.Muted : Ui.Warn; bFix.Visible = driveBad > 0;
    }
}
