// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Gambar layar kecil dengan pulau di atasnya. Pulau melebar saat fitur menyala.
class IslandArt : Control
{
    [DllImport("user32")] static extern bool SystemParametersInfo(int a, int b, out bool v, int f);
    readonly Timer t = new Timer { Interval = 15 }; float k; bool on, dock; DateTime last; public bool Dock_ { get { return dock; } set { if (dock == value) return; dock = value; Invalidate(); } }
    public IslandArt() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; AccessibleRole = AccessibleRole.Graphic; AccessibleName = Tr("Contoh Dynamic Island di atas layar"); t.Tick += (s, e) => Move_(); }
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
        using (var f = new Font("Segoe UI Semibold", 13 * u, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(a, Ui.Text))) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(DateTime.Now.ToString(Tr("HH.mm")), f, b, new RectangleF(x, y, pw, ph), sf);
        var tinggi = new[] { 7f, 15f, 10f, 18f, 8f }; for (int i = 0; i < 5; i++) Ui.Fill(g, new RectangleF(x + pw - (37 - i * 5.4f) * u, cy - tinggi[i] * u / 2, 3.2f * u, tinggi[i] * u), 3 * u, Color.FromArgb(a, Ui.Accent));
    }
}

// Kartu sorotan, dibedakan dengan rona hangat dan garis tepi
class HeroCard : CardPanel
{
    public HeroCard() { BackColor = Ui.Tone; }
    protected override void OnPaintBackground(PaintEventArgs e) { var g = e.Graphics; g.Clear(Parent == null ? Ui.Bg : Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; Ui.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), Ui.S(36), BackColor); }
}

// Cincin pemakaian RAM: dipakai, cache, dan sisanya kosong
class Ring : Control
{
    MemInfo m; public MemInfo Mem { set { m = value; AccessibleDescription = value.Percent + "%"; Invalidate(); } }
    public Ring() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; AccessibleRole = AccessibleRole.ProgressBar; AccessibleName = Tr("RAM terpakai"); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float s = Ui.S(11), d = Math.Min(Width, Height) - s - 2; var r = new RectangleF(s / 2 + 1, s / 2 + 1, d, d);
        using (var p = new Pen(Ui.Hover, s)) g.DrawEllipse(p, r); if (m == null || m.Total == 0) return; float u = 360f * m.Used / m.Total, c = 360f * m.Standby / m.Total;
        using (var p = new Pen(Ui.Cache, s)) g.DrawArc(p, r, -90 + u, c); using (var p = new Pen(m.Percent >= 90 ? Ui.Bad : Ui.Accent, s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(p, r, -90, Math.Max(1, u));
        TextRenderer.DrawText(g, m.Percent + "%", Ui.F(18, true), new Rectangle(0, 0, (int)(d + s) + 2, (int)(d + s) + 2), Ui.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

class Meter : Control
{
    public int Tone;   // 1 = warna pembanding
    int v; public int Value { set { value = Math.Max(0, Math.Min(100, value)); if (v == value) return; v = value; Invalidate(); } }
    public Meter() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; }
    protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float h = Height - 1, w = Width - 1; Ui.Fill(g, new RectangleF(0, 0, w, h), h, Ui.Hover); if (v > 0) Ui.Fill(g, new RectangleF(0, 0, Math.Max(h, w * v / 100f), h), h, Tone == 1 ? Ui.Cache : Hot && v >= 90 ? Ui.Bad : Ui.Accent); } public bool Hot;
}

// Pengenalan sekali saja, sekaligus persetujuan sebelum aplikasi pihak lain dipasang
class IslandForm : Form
{
    public bool WantDock = true;
    public IslandForm()
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(540), Ui.S(572)); Ui.DarkTitle(this);
        var art = Ui.At(new IslandArt { Dock_ = true }, 24, 24, 492, 176); Controls.Add(art); Shown += (s, e) => art.On = true;
        Ui.Lbl(this, Tr("Kenalan dengan Dynamic Island Mode"), 24, 214, 492, 34, 16, true);
        Ui.Lbl(this, Tr("Pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip, ditambah dock di bawah untuk membuka aplikasi."), 24, 252, 492, 44, 10.5, false, Ui.Muted);
        var t = Ui.At(new Toggle { Checked = true, AccessibleName = Tr("Ganti taskbar Windows dengan dock") }, 24, 306, 50, 30); t.CheckedChanged += (s, e) => WantDock = art.Dock_ = t.Checked; Controls.Add(t);
        Ui.Lbl(this, Tr("Ganti taskbar Windows dengan dock"), 82, 310, 430, 22, 10.5, true); Ui.Lbl(this, PixelPerch.Old ? Tr("Bisa dikembalikan kapan saja. Di Windows 10, dock ini masih baru.") : Tr("Taskbar Windows bisa dikembalikan kapan saja."), 82, 332, 430, 20, 9, false, Ui.Muted);
        var c = Ui.CardAt(this, 24, 368, 492, 128); Ui.Lbl(c, Tr("Yang perlu diketahui"), 18, 12, 400, 22, 10, true);
        Ui.Lbl(c, Tr("Sudah termasuk di aplikasi ini, jadi tidak ada yang diunduh. Ikut terbuka saat masuk Windows. Riwayat papan klip dan waktu pemakaian aplikasi disimpan di PC ini saja. Bisa dimatikan kapan saja dari Beranda.\nBerdasarkan PixelPerch ") + PixelPerch.Version + Tr(" buatan Rover1218 (lisensi MIT)."), 18, 36, 456, 88, 9.5, false, Ui.Muted);
        Ui.Button(this, Tr("Aktifkan sekarang"), 336, 512, 180, () => DialogResult = DialogResult.OK, true, 42); CancelButton = Ui.Button(this, Tr("Nanti saja"), 206, 512, 120, () => DialogResult = DialogResult.Cancel, false, 42);
    }
}

// Muncul sekali setelah dock dinyalakan oleh pembaruan, supaya perubahan taskbar tidak membingungkan
class DockForm : Form
{
    public DockForm()
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = false; TopMost = true; ClientSize = new Size(Ui.S(500), Ui.S(396)); Ui.DarkTitle(this);
        var art = Ui.At(new IslandArt { Dock_ = true }, 24, 24, 452, 160); Controls.Add(art); Shown += (s, e) => art.On = true;
        Ui.Lbl(this, Tr("Taskbar Anda kini memakai dock"), 24, 200, 452, 34, 16, true);
        Ui.Lbl(this, Tr("Dynamic Island Mode sekarang lengkap dengan dock di bagian bawah layar. Aplikasi yang disematkan dan yang sedang terbuka ada di sana.") + (PixelPerch.Old ? Tr(" Di Windows 10, dock ini masih baru, jadi kembalikan saja bila ada yang kurang cocok.") : ""), 24, 238, 452, 80, 10.5, false, Ui.Muted);
        AcceptButton = Ui.Button(this, Tr("Pakai dock"), 326, 336, 150, () => DialogResult = DialogResult.OK, true, 42); Ui.Button(this, Tr("Kembalikan taskbar"), 146, 336, 170, () => DialogResult = DialogResult.No, false, 42);
    }
}

partial class Main_
{
    // Dipakai bersama oleh sorotan di Beranda dan halaman Dynamic Island
    class IslandView { public Label State, Note; public Btn Main, Set; public IslandArt Art; }
    readonly System.Collections.Generic.List<IslandView> isl = new System.Collections.Generic.List<IslandView>(); bool islBusy, offering; string islShown = "", islStep = "";
    void IslandCard(Panel p, int y, bool home)
    {
        var c = Ui.At(new HeroCard(), 32, y, 760, 196); p.Controls.Add(c); var v = new IslandView(); isl.Add(v);
        v.State = Ui.Lbl(c, "", 27, 30, 390, 40, 20, true); v.Note = Ui.Lbl(c, "", 29, 74, 370, 46, 10.5, false, Ui.Muted);
        v.Main = Ui.Button(c, Tr("Aktifkan"), 28, 132, 140, () => ToggleIsland(), true, 42); v.Set = Ui.Button(c, Tr("Selengkapnya"), 178, 132, 130, () => { if (!home || PixelPerch.Running) { if (PixelPerch.Installed) try { PixelPerch.OpenSettings(); } catch (Exception x) { Ui.Info(this, x.Message); } } else Go(9); }, false, 42);
        v.Art = Ui.At(new IslandArt(), 430, 20, 310, 156); c.Controls.Add(v.Art);
    }
    void IslandPage(Panel p)
    {
        IslandCard(p, 88, false); var d = Ui.Group(p, 32, 298, 760); int y = 0; dockT = Ui.Switch(d, ref y, 62, Tr("Ganti taskbar Windows dengan dock"), Tr("Taskbar Windows kembali saat pilihan ini atau Dynamic Island dimatikan."), false, v => { if (!dockSync) SetDock(v); });
        bool lama = PixelPerch.Old; int top = 378, jml = 6;
        if (lama)
        {
            // Windows 10 tidak punya kaca, huruf, dan ikon yang dipakai dock di Windows 11
            Ui.Switch(d, ref y, 56, Tr("Kaca buram seperti Windows 11"), Tr("Latar di belakang dock diburamkan selama Bernka PC berjalan."), Config.Cur.DockGlass, v => { Config.Cur.DockGlass = v; Config.Save(); Kaca.Want(v); });
            bool ada; using (var f = new System.Drawing.Text.InstalledFontCollection()) ada = f.Families.Any(x => x.Name == "Segoe Fluent Icons"); int at = y; Ui.Row(d, ref y, 56, Tr("Huruf dan ikon Windows 11"), ada ? Tr("Sudah terpasang dan dipakai dock.") : Tr("Unduh Segoe Fluent Icons dan Segoe UI Variable di situs Microsoft, pasang, lalu mulai ulang PC."), 170);
            if (!ada) Ui.Button(d, Tr("Buka situs"), 616, at + 10, 120, () => Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"https://learn.microsoft.com/windows/apps/design/downloads/#fonts\"")), false, 36); top += 112; jml = 4;
        }
        Ui.Lbl(p, Tr("Yang bisa dilakukan"), 34, top, 600, 26, 11.5, true); int bar = lama ? 66 : 78; var g = Ui.CardAt(p, 32, top + 30, 760, jml / 2 * bar); for (int i = bar; i < jml / 2 * bar; i += bar) g.Lines.Add(i);
        var isi = new[] { "\uE8D6", Tr("Musik"), Tr("Lihat dan atur lagu yang diputar"), "\uE721", Tr("Pencarian"), Tr("Alt + Spasi"), "\uE70B", Tr("Catatan"), Tr("Tulis cepat dan pasang pengingat"), "\uE77F", Tr("Papan klip"), Tr("Temukan lagi yang pernah disalin"), "\uE722", Tr("Tangkapan layar"), "Ctrl + Print Screen", "\uE71D", "Dock", Tr("Win + 1 sampai 9 membuka aplikasi") };
        for (int i = 0; i < jml; i++) { int x = 24 + i % 2 * 372, yy = i / 2 * bar - (78 - bar) / 2; var ic = Ui.Lbl(g, isi[i * 3], x, yy + 26, 30, 28, 10, false, Ui.Accent); ic.Font = new Font("Segoe MDL2 Assets", Ui.S(20), GraphicsUnit.Pixel); Ui.Lbl(g, isi[i * 3 + 1], x + 44, yy + 17, 290, 22, 10.5, true); Ui.Lbl(g, isi[i * 3 + 2], x + 44, yy + 40, 290, 20, 9, false, Ui.Muted); }
    }
    Toggle dockT; bool dockSync, dockBusy; bool? dockOn;
    void DockUi() { dockSync = true; bool ok = PixelPerch.Supported && PixelPerch.Installed && !islBusy && !dockBusy; dockT.Checked = dockOn == true; dockT.Enabled = ok; dockSync = false; foreach (var v in isl) v.Art.Dock_ = dockOn == true || !PixelPerch.Installed; }
    void DockRead() { if (dockBusy) return; Bg(() => PixelPerch.Dock, d => { if (dockBusy) return; dockOn = d; DockUi(); }, x => { }); }
    void SetDock(bool on, Action done = null) { if (dockBusy) return; dockBusy = true; dockT.Enabled = false; Bg(() => { PixelPerch.SetDock(on); return on; }, v => { dockBusy = false; dockOn = v; DockUi(); if (done != null) done(); }, x => { dockBusy = false; DockRead(); Ui.Info(this, x.Message); }); }
    void IslandUi()
    {
        if (Edisi.Toko) return; DockRead();
        bool sup = PixelPerch.Supported, inst = sup && PixelPerch.Installed, run = inst && PixelPerch.Running, login = inst && PixelPerch.AtSignIn; var key = sup + "|" + inst + "|" + run + "|" + login + "|" + islBusy + islStep; if (key == islShown) return; islShown = key;
        foreach (var v in isl)
        {
            bool home = v == isl[0]; v.State.Text = home ? "Dynamic Island Mode" : islBusy ? Tr("Menyiapkan") : !sup ? Tr("Belum didukung di PC ini") : run ? Tr("Menyala") : Tr("Mati"); v.State.ForeColor = !home && run ? Ui.Good : Ui.Text;
            v.Note.Text = islBusy ? islStep : !sup ? Tr("Butuh Windows 11, atau Windows 10 versi 2004 ke atas.") : run ? (home ? Tr("Menyala. ") : login ? Tr("Ikut terbuka saat masuk Windows. ") : Tr("Tidak ikut terbuka saat masuk Windows. ")) + Tr("Arahkan kursor ke pulau di atas layar.") : Tr("Musik, pencarian, catatan, dan papan klip dalam satu pulau kecil di atas layar.");
            v.Main.Text = islBusy ? Tr("Tunggu...") : run ? Tr("Matikan") : Tr("Aktifkan"); v.Main.Primary = !run; v.Main.Enabled = sup && !islBusy; v.Main.Invalidate(); v.Set.Text = run || !home ? Tr("Pengaturan") : Tr("Selengkapnya"); v.Set.Visible = !islBusy && (home || run); v.Art.On = run || sup && !inst;
        }
    }
    void ToggleIsland() { if (PixelPerch.Installed) SetIsland(!PixelPerch.Running); else OfferIsland(); }
    void SetIsland(bool on, Action done = null, bool? dock = null)
    {
        if (islBusy) return; islBusy = true; islStep = on ? Tr("Membuka...") : Tr("Menutup..."); IslandUi();
        Bg(() => { if (on) PixelPerch.Ensure(); if (dock != null) PixelPerch.SetDock(dock.Value); return PixelPerch.Set(on); }, _ => { islBusy = false; IslandUi(); if (done != null) done(); }, x => { islBusy = false; IslandUi(); Ui.Info(this, x.Message); });
    }
    void OfferIsland()
    {
        var other = Sys.OtherLoginUser(); if (other != null) { Ui.Info(this, Tr("Bernka PC berjalan sebagai ") + Environment.UserName + Tr(", bukan ") + other + Tr(". Aktifkan Dynamic Island Mode dari akun ") + other + "."); return; }
        if (offering) return; offering = true; try { DialogResult r; bool dock; using (var d = new IslandForm()) { r = d.ShowDialog(this); dock = d.WantDock; } Config.Cur.IslandAsked = true; if (r == DialogResult.OK) Config.Cur.DockAsked = true; Config.Save(); if (r == DialogResult.OK) SetIsland(true, null, dock); } finally { offering = false; }
    }
    // Sekali setelah pembaruan: langsung menyala bila sudah terpasang, atau diperkenalkan bila belum
    void FirstIsland()
    {
        var c = Config.Cur; if (c.IslandAsked) { FirstDock(); return; } if (offering || islBusy || !PixelPerch.Supported || GameMode.Active || Sys.OtherLoginUser() != null) return;
        if (PixelPerch.Installed) { c.IslandAsked = true; Config.Save(); if (!PixelPerch.Running) SetIsland(true, () => Balon(5000, Tr("Dynamic Island Mode menyala"), Tr("Bisa dimatikan kapan saja dari Beranda."), ToolTipIcon.Info)); }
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
    Label hello, helloSub, gameState; Ring ring; Meter cpuM, diskM; Btn bFix; string warnText = ""; int driveBad, freePct = 100;
    void Home(Panel p)
    {
        // Urutan baca: keadaan PC, satu tindakan utama, lalu fitur
        hello = Ui.Lbl(p, "", 30, 24, 540, 44, 23, true); helloSub = Ui.Lbl(p, "", 33, 70, 530, 22, 10.5, false, Ui.Muted); tuneInfo = Ui.Lbl(p, "", 33, 94, 530, 22, 9.5, false, Ui.Muted);
        bTune = Ui.Button(p, Tr("Rapikan PC"), 612, 30, 180, Tune, true, 48); bTune.Font = Ui.F(11.5, true); bFix = Ui.Button(p, Tr("Lihat drive"), 612, 84, 180, () => Go(2)); bFix.Visible = false;
        int naik = 0; if (Edisi.Toko) naik = 212; else IslandCard(p, 132, true);

        var g = Ui.CardAt(p, 32, 344 - naik, 372, 158); Ui.Lbl(g, Tr("Mode Game"), 24, 20, 200, 30, 14, true); gameState = Ui.Lbl(g, "", 228, 24, 120, 22, 10, true, Ui.Muted); gameState.TextAlign = ContentAlignment.TopRight; gameInfo = Ui.Lbl(g, "", 25, 52, 324, 42, 9.5, false, Ui.Muted); bGame = Ui.Button(g, Tr("Nyalakan"), 24, 102, 130, ToggleGame, false, 38); Ui.Button(g, Tr("Atur"), 164, 102, 80, () => Go(3), false, 38);
        var c = Ui.CardAt(p, 420, 344 - naik, 372, 158); ring = Ui.At(new Ring(), 22, 26, 106, 106); c.Controls.Add(ring); ramBig = Ui.Lbl(c, "", 146, 20, 210, 28, 13, true); ramSub = Ui.Lbl(c, "", 147, 48, 210, 20, 9.5, false, Ui.Muted); ramResult = Ui.Lbl(c, "", 147, 68, 212, 32, 8.5, false, Ui.Good); bRam = Ui.Button(c, Tr("Bersihkan RAM"), 146, 102, 146, () => CleanRam(false), false, 38);

        var m = Ui.CardAt(p, 32, 518 - naik, 760, 104); Ui.Lbl(m, Tr("Prosesor"), 24, 18, 90, 20, 9.5, false, Ui.Muted); cpu = Ui.Lbl(m, "", 114, 16, 106, 24, 11, true); cpu.TextAlign = ContentAlignment.TopRight; cpuM = Ui.At(new Meter { Hot = true }, 24, 48, 196, 8); m.Controls.Add(cpuM);
        Ui.Lbl(m, "Drive " + Sys.WinDir.Substring(0, 2), 272, 18, 60, 20, 9.5, false, Ui.Muted); disk = Ui.Lbl(m, "", 332, 16, 136, 24, 11, true); disk.TextAlign = ContentAlignment.TopRight; diskM = Ui.At(new Meter { Hot = true }, 272, 48, 196, 8); m.Controls.Add(diskM);
        if (Edisi.Toko)
        {
            var b = Ui.CardAt(p, 32, 426, 760, 104); Ui.Lbl(b, Tr("Ringankan grafis game"), 24, 20, 520, 30, 14, true); Ui.Lbl(b, Tr("Turunkan bayangan dan efek game Unreal Engine untuk FPS yang lebih tinggi, dan temukan penahan FPS di PC ini."), 25, 52, 540, 42, 9.5, false, Ui.Muted); Ui.Button(b, Tr("Naikkan FPS"), 596, 32, 140, () => Go(12), false, 42);
        }
        else Ui.Lbl(m, Tr("Kesehatan drive"), 520, 18, 200, 20, 9.5, false, Ui.Muted); driveInfo = Ui.Lbl(m, "", 519, 38, 220, 24, 12, true); ramTop = Ui.Lbl(m, "", 24, 72, 712, 20, 9, false, Ui.Muted); ramTop.AutoEllipsis = true;
        var other = Sys.OtherLoginUser(); if (Edisi.Toko) warnText = ""; else if (!Sys.IsAdmin) warnText = Tr("Berjalan tanpa hak Administrator, sebagian fungsi tidak akan bekerja."); else if (other != null) warnText = Tr("Berjalan sebagai ") + Environment.UserName + Tr(", bukan ") + other + ".";
        TuneUi();
    }
    // Satu kalimat yang menjawab: apakah PC saya baik-baik saja?
    void HelloUi(int ram)
    {
        var l = new System.Collections.Generic.List<string>(); if (driveBad > 0) l.Add(driveBad == 1 ? Tr("Satu drive perlu diperhatikan. Cadangkan data pentingnya.") : driveBad + Tr(" drive perlu diperhatikan. Cadangkan data pentingnya.")); if (freePct < 10) l.Add(Tr("Drive Windows hampir penuh, tersisa ") + freePct + "%."); if (ram >= 90) l.Add(Tr("RAM hampir penuh. Tutup aplikasi yang tidak dipakai.")); if (warnText != "") l.Add(warnText);
        hello.Text = l.Count == 0 ? Tr("PC Anda baik-baik saja") : l.Count == 1 ? Tr("Ada satu hal untuk dicek") : Tr("Ada ") + l.Count + Tr(" hal untuk dicek"); helloSub.Text = l.Count == 0 ? Tr("Tidak ada yang perlu dilakukan sekarang.") : l[0]; helloSub.ForeColor = l.Count == 0 ? Ui.Muted : Ui.Warn; bFix.Visible = driveBad > 0;
    }
}
