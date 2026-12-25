// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
#if TEST
        if (args.Length > 1 && args[0] == "--selftest") return SelfTest.Run(args[1]);
#endif
        bool mine; using (var mx = new Mutex(true, "RinganPC.Satu", out mine)) using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "RinganPC.Tampilkan"))
        {
            if (args.Contains("--pulihkan"))
            {
                // Dipanggil uninstaller: kembalikan semua yang pernah diubah
                try { GameMode.Stop(); Tweaks.RestoreAll(); } catch (Exception e) { Log.Write(e.ToString()); return 1; } return 0;
            }
            if (!mine) { show.Set(); return 0; }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => { Log.Write(e.Exception.ToString()); MessageBox.Show("Terjadi kesalahan: " + e.Exception.Message + "\n\nRinciannya dicatat di " + Log.FilePath, "RinganPC", MessageBoxButtons.OK, MessageBoxIcon.Warning); };
            Ui.Init(Main_.W, Main_.H);
            var f = new Main_(args.Contains("--tray"), show);
            Application.Run(f); GC.KeepAlive(mx); return 0;
        }
    }
}

class Main_ : Form
{
    public const int W = 940, H = 640;
    readonly Panel[] pages; readonly Btn[] nav; readonly NotifyIcon tray; readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 2000 };
    bool hidden, quit, ramBusy, tuneBusy, gameBusy, updBusy, autoStarted, watching; int gone; DateTime lastAuto = DateTime.MinValue;
    // Beranda
    RamBar bar; Label ramBig, ramSub, legUsed, legCache, legFree, ramResult, tuneInfo, gameInfo, cpu, disk; Label[] topN, topV; Btn bRam, bGame, bTune;
    // Perawatan
    List<CleanTask> tasks; readonly Dictionary<string, Label> tState = new Dictionary<string, Label>(); readonly List<Toggle> tTog = new List<Toggle>(); Btn bRun, bScan; Label runInfo; volatile bool cancel;
    // Mode Game
    Label gState, gLog; Btn gBtn; Panel gList;
    Panel sList; Label sInfo; bool sLoaded;
    Label uState; Btn uCheck, uInstall; ProgressBar uBar; Release found; Label warn;

    public Main_(bool startHidden, EventWaitHandle show)
    {
        hidden = startHidden; Text = "RinganPC"; BackColor = Ui.Bg; ForeColor = Ui.Text; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(Ui.S(W), Ui.S(H)); Font = Ui.F(10); Ui.DarkTitle(this);
        try { Icon = Icon.ExtractAssociatedIcon(Sys.Exe); } catch { }
        var h = Handle;   // hasil pekerjaan latar hanya bisa diterima setelah handle ada
        var side = Ui.At(new Panel { BackColor = Ui.Side }, 0, 0, 200, H);
        Ui.Lbl(side, "RinganPC", 20, 22, 170, 34, 16, true);
        var names = new[] { "Beranda", "Perawatan", "Mode Game", "Setelan Windows", "Startup", "Pembaruan", "Pengaturan" };
        pages = new Panel[names.Length]; nav = new Btn[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            int n = i; nav[i] = Ui.Button(side, names[i], 12, 76 + i * 44, 176, () => Go(n), false, 40); nav[i].Nav = true;
            pages[i] = Ui.At(new Panel { BackColor = Ui.Bg, Visible = false }, 200, 0, W - 200, H); Controls.Add(pages[i]);
            if (i > 0) Ui.Lbl(pages[i], names[i], 28, 22, 600, 36, 18, true);
        }
        Ui.Lbl(side, "Versi " + AppInfo.Version, 20, H - 36, 160, 20, 9, false, Ui.Muted); Controls.Add(side);
        Home(pages[0]); Care(pages[1]); Game(pages[2]); Settings(pages[3]); StartupPage(pages[4]); Update_(pages[5]); Options(pages[6]); Go(0);

        var menu = new ContextMenuStrip(); menu.Items.Add("Buka RinganPC", null, (s, e) => ShowMe()); menu.Items.Add("Bersihkan RAM", null, (s, e) => CleanRam(true)); menu.Items.Add("Mode Game nyala/mati", null, (s, e) => ToggleGame()); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Keluar", null, (s, e) => { quit = true; Close(); });
        tray = new NotifyIcon { Icon = Icon, Text = "RinganPC", ContextMenuStrip = menu, Visible = true }; tray.DoubleClick += (s, e) => ShowMe();
        var th = new Thread(() => { while (show.WaitOne()) Post(ShowMe); }) { IsBackground = true }; th.Start();
        tick.Tick += (s, e) => Tick(); GC.KeepAlive(h); tick.Start(); Tick();
        // Mode Game tersisa dari sesi yang mati mendadak
        if (GameMode.Active) Bg(() => GameMode.Stop(), ok => { GameUi(); tray.ShowBalloonTip(4000, "RinganPC", "Mode Game dari sesi sebelumnya sudah dimatikan dan dikembalikan.", ToolTipIcon.Info); });
        GameUi(); AutoUpdate();
    }
    protected override void SetVisibleCore(bool v) { if (hidden) { v = false; } base.SetVisibleCore(v); }
    void ShowMe() { hidden = false; Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
    public void Go(int n) { for (int i = 0; i < pages.Length; i++) { pages[i].Visible = i == n; nav[i].Selected = i == n; nav[i].Invalidate(); } if (n == 4 && !sLoaded) LoadStartup(); }
    void Post(Action a) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); } catch (InvalidOperationException) { } }
    void Bg<T>(Func<T> work, Action<T> done, Action<Exception> fail = null)
    {
        Task.Factory.StartNew(() => { try { var r = work(); Post(() => done(r)); } catch (Exception e) { Log.Write(e.ToString()); Post(() => { if (fail != null) fail(e); else Ui.Info(this, e.Message); }); } }, TaskCreationOptions.LongRunning);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !quit && Config.Cur.Tray) { e.Cancel = true; Hide(); return; }
        if (e.CloseReason == CloseReason.UserClosing && tuneBusy && !Ui.Ask(this, "Perawatan masih berjalan. Tetap keluar?")) { e.Cancel = true; quit = false; return; }
        tick.Stop(); if (GameMode.Active) { Cursor = Cursors.WaitCursor; try { GameMode.Stop(); } catch (Exception x) { Log.Write(x.ToString()); } }
        tray.Visible = false; tray.Dispose(); base.OnFormClosing(e);
    }

    // ---------- Beranda
    void Home(Panel p)
    {
        var c = Ui.CardAt(p, 28, 24, 684, 232);
        Ui.Lbl(c, "RAM", 22, 16, 200, 24, 11, true, Ui.Muted); ramBig = Ui.Lbl(c, "", 20, 40, 440, 52, 26, true); ramSub = Ui.Lbl(c, "", 22, 92, 440, 22, 10, false, Ui.Muted);
        bRam = Ui.Button(c, "Bersihkan RAM", 492, 46, 170, () => CleanRam(false), true, 42);
        bar = Ui.At(new RamBar(), 22, 126, 640, 26); c.Controls.Add(bar);
        int[] x = { 22, 232, 442 }; var cs = new[] { Ui.Accent, Ui.Cache, Color.FromArgb(82, 89, 100) }; var ls = new Label[3];
        for (int i = 0; i < 3; i++) { c.Controls.Add(Ui.At(new Panel { BackColor = cs[i] }, x[i], 167, 10, 10)); ls[i] = Ui.Lbl(c, "", x[i] + 18, 161, 190, 22, 10); }
        legUsed = ls[0]; legCache = ls[1]; legFree = ls[2]; ramResult = Ui.Lbl(c, "", 22, 194, 640, 24, 10, false, Ui.Muted);

        var t = Ui.CardAt(p, 28, 272, 334, 164); Ui.Lbl(t, "Tune up 1 klik", 20, 14, 290, 28, 13, true); tuneInfo = Ui.Lbl(t, "", 20, 46, 294, 58, 10, false, Ui.Muted); bTune = Ui.Button(t, "Jalankan tune up", 20, 112, 180, Tune, true);
        var g = Ui.CardAt(p, 378, 272, 334, 164); Ui.Lbl(g, "Mode Game", 20, 14, 290, 28, 13, true); gameInfo = Ui.Lbl(g, "", 20, 46, 294, 58, 10, false, Ui.Muted); bGame = Ui.Button(g, "Nyalakan", 20, 112, 150, ToggleGame);

        var m = Ui.CardAt(p, 28, 452, 684, 164); Ui.Lbl(m, "Pemakai RAM terbesar", 20, 14, 280, 24, 11, true); topN = new Label[4]; topV = new Label[4];
        for (int i = 0; i < 4; i++) { topN[i] = Ui.Lbl(m, "", 20, 46 + i * 26, 230, 22); topV[i] = Ui.Lbl(m, "", 250, 46 + i * 26, 84, 22, 10, false, Ui.Muted); topV[i].TextAlign = ContentAlignment.TopRight; topN[i].AutoEllipsis = true; }
        Ui.Lbl(m, "Sistem", 390, 14, 200, 24, 11, true); cpu = Ui.Lbl(m, "", 390, 46, 280, 22); disk = Ui.Lbl(m, "", 390, 72, 280, 22); warn = Ui.Lbl(m, "", 390, 100, 280, 56, 9, false, Ui.Bad);
        var other = Sys.OtherLoginUser(); if (!Sys.IsAdmin) warn.Text = "Berjalan tanpa hak Administrator, sebagian fungsi tidak akan bekerja."; else if (other != null) warn.Text = "Berjalan sebagai " + Environment.UserName + ", bukan " + other + ". Setelan dan file milik " + other + " tidak tersentuh.";
        TuneUi();
    }
    void TuneUi() { var c = Config.Cur; tuneInfo.Text = c.LastTune == "" ? "Bersihkan file sampah, segarkan DNS, optimalkan SSD, dan longgarkan RAM. File pribadi tidak disentuh." : "Terakhir: " + c.LastTune + "\n" + Sys.Size(c.LastFreed) + " dibersihkan, total " + Sys.Size(c.TotalFreed) + "."; }

    int n_; void Tick()
    {
        var m = Ram.Read(); int cp = Ram.Cpu();
        if (Visible && pages[0].Visible || n_ == 0)
        {
            ramBig.Text = Sys.Size(m.Used) + " dipakai"; ramSub.Text = m.Percent + "% dari " + Sys.Size(m.Total); bar.Mem = m; legUsed.Text = "Dipakai " + Sys.Size(m.Used); legCache.Text = "Cache " + Sys.Size(m.Standby); legFree.Text = "Kosong " + Sys.Size(m.Free);
            if (n_ > 0) cpu.Text = "Prosesor " + cp + "%"; else cpu.Text = "Prosesor";
            if (n_ % 3 == 0)
            {
                try { var d = new DriveInfo(Sys.WinDir.Substring(0, 1)); disk.Text = "Drive " + d.Name.Substring(0, 2) + " tersisa " + Sys.Size(d.AvailableFreeSpace) + " dari " + Sys.Size(d.TotalSize); } catch { }
                Bg(() => Ram.Top(4), l => { for (int i = 0; i < 4; i++) { topN[i].Text = i < l.Count ? l[i].Key : ""; topV[i].Text = i < l.Count ? Sys.Size(l[i].Value) : ""; } }, x => { });
            }
        }
        n_++;
        var c = Config.Cur;
        if (c.AutoRam && m.Percent >= c.AutoRamPercent && !ramBusy && !tuneBusy && DateTime.UtcNow - lastAuto > TimeSpan.FromMinutes(10)) { lastAuto = DateTime.UtcNow; CleanRam(false); }
        if (c.Games.Count > 0 && c.AutoGame && !watching && !gameBusy)
        {
            watching = true; bool boost = c.GamePriority && GameMode.Active;
            Bg(() => GameMode.Running(boost), g =>
            {
                watching = false; if (gameBusy) return;
                if (g != null) { gone = 0; if (!GameMode.Active && !manualOff) { autoStarted = true; SetGame(true, g); } }
                else { manualOff = false; if (GameMode.Active && autoStarted && ++gone >= 3) { gone = 0; autoStarted = false; SetGame(false, null); } }
            }, x => watching = false);
        }
    }
    bool manualOff;
    void CleanRam(bool balloon)
    {
        if (ramBusy) return; ramBusy = true; bRam.Enabled = false; bRam.Text = "Membersihkan..."; bool trim = !GameMode.Active;   // saat bermain cukup kosongkan cache, jangan ganggu aplikasi
        Bg(() => Ram.Clean(trim), r => { ramBusy = false; bRam.Enabled = true; bRam.Text = "Bersihkan RAM"; ramResult.Text = r.Text; Tick(); if (balloon) tray.ShowBalloonTip(3000, "RinganPC", r.Text, ToolTipIcon.Info); }, x => { ramBusy = false; bRam.Enabled = true; bRam.Text = "Bersihkan RAM"; ramResult.Text = x.Message; });
    }

    // ---------- Perawatan
    void Care(Panel p)
    {
        runInfo = Ui.Lbl(p, "Pilih yang ingin dijalankan. Pilihan ini juga dipakai tombol Tune up di Beranda.", 28, 64, 684, 24, 10, false, Ui.Muted);
        var l = Ui.Scroll(p, 28, 98, 700, 464); tasks = Cleaner.All(); int y = 0;
        foreach (var t in tasks)
        {
            var c = Ui.CardAt(l, 0, y, 672, 74); var tg = Ui.At(new Toggle { Checked = t.On, AccessibleName = t.Title }, 16, 22, 50, 30); var tt = t; tg.CheckedChanged += (s, e) => { tt.On = tg.Checked; Config.Save(); }; c.Controls.Add(tg); tTog.Add(tg);
            Ui.Lbl(c, t.Title, 78, 9, 330, 22, 10.5, true); Ui.Lbl(c, t.Note, 78, 32, 404, 38, 9, false, Ui.Muted);
            tState[t.Id] = Ui.Lbl(c, "", 490, 10, 170, 56, 9, false, Ui.Muted); tState[t.Id].TextAlign = ContentAlignment.MiddleRight; y += 82;
        }
        bRun = Ui.Button(p, "Jalankan tune up", 28, 580, 180, () => { if (tuneBusy) { cancel = true; bRun.Enabled = false; bRun.Text = "Menghentikan..."; } else Tune(); }, true, 42);
        bScan = Ui.Button(p, "Hitung dulu", 218, 580, 130, Scan, false, 42);
    }
    void Scan()
    {
        if (tuneBusy) return; bScan.Enabled = bRun.Enabled = bTune.Enabled = false; runInfo.Text = "Menghitung ukuran...";
        Bg(() => { long sum = 0; foreach (var t in tasks.Where(x => x.Measure != null)) { var tt = t; long n = t.Measure(); if (t.On) sum += n; Post(() => State(tt, Sys.Size(n), Ui.Text)); } return sum; },
            s => { bScan.Enabled = bRun.Enabled = bTune.Enabled = true; runInfo.Text = "Sekitar " + Sys.Size(s) + " bisa dibersihkan dari pilihan yang menyala."; }, x => { bScan.Enabled = bRun.Enabled = bTune.Enabled = true; runInfo.Text = x.Message; });
    }
    void State(CleanTask t, string s, Color c) { tState[t.Id].ForeColor = c; tState[t.Id].Text = s; }
    void Tune()
    {
        if (tuneBusy) return; var run = tasks.Where(t => t.On).ToList(); Go(1); if (run.Count == 0) { runInfo.Text = "Belum ada yang dipilih."; return; }
        if (run.Any(t => t.Id == "bin") && !Ui.Ask(this, "Recycle Bin akan dikosongkan dan isinya tidak bisa dikembalikan. Lanjutkan tune up?")) return;
        tuneBusy = true; cancel = false; bScan.Enabled = bTune.Enabled = false; bRun.Text = "Hentikan"; foreach (var t in tTog) t.Enabled = false; foreach (var t in run) State(t, "Menunggu", Ui.Muted);
        Bg(() =>
        {
            long sum = 0; int i = 0;
            foreach (var t in run)
            {
                var tt = t; int no = ++i; if (cancel) { Post(() => State(tt, "Dibatalkan", Ui.Muted)); continue; }
                Post(() => { State(tt, "Berjalan...", Ui.Accent); runInfo.Text = "Langkah " + no + " dari " + run.Count + ": " + tt.Title; }); t.Freed = 0;
                try { var s = t.Run(() => cancel); Log.Write("Perawatan " + t.Id + ": " + s); Post(() => State(tt, s, Ui.Good)); } catch (Exception e) { Log.Write("Perawatan " + t.Id + ": " + e); Post(() => State(tt, "Gagal: " + e.Message, Ui.Bad)); }
                sum += t.Freed;
            }
            return sum;
        }, sum =>
        {
            tuneBusy = false; bScan.Enabled = bTune.Enabled = bRun.Enabled = true; bRun.Text = "Jalankan tune up"; foreach (var t in tTog) t.Enabled = true;
            var c = Config.Cur; c.LastTune = DateTime.Now.ToString("d MMMM yyyy, HH.mm", new System.Globalization.CultureInfo("id-ID")); c.LastFreed = sum; c.TotalFreed += sum; Config.Save(); TuneUi();
            runInfo.Text = (cancel ? "Dihentikan. " : "Tune up selesai. ") + Sys.Size(sum) + " ruang disk dibersihkan."; if (!Visible) tray.ShowBalloonTip(3000, "RinganPC", runInfo.Text, ToolTipIcon.Info);
        });
    }

    // ---------- Mode Game
    void Game(Panel p)
    {
        var c = Ui.CardAt(p, 28, 74, 684, 116); gState = Ui.Lbl(c, "", 20, 14, 460, 28, 13, true); gLog = Ui.Lbl(c, "", 20, 46, 470, 62, 9.5, false, Ui.Muted); gBtn = Ui.Button(c, "Nyalakan", 512, 36, 150, ToggleGame, true, 42);
        Ui.Lbl(p, "Yang dilakukan saat aktif", 28, 208, 330, 26, 11.5, true); var k = Config.Cur; int y = 240;
        Opt(p, 28, ref y, "Paket daya High performance", k.GamePower, v => k.GamePower = v); Opt(p, 28, ref y, "Jeda pengindeks, SysMain, telemetri", k.GameServices, v => k.GameServices = v);
        Opt(p, 28, ref y, "Bersihkan RAM saat mulai", k.GameRam, v => k.GameRam = v); Opt(p, 28, ref y, "Naikkan prioritas game terdaftar", k.GamePriority, v => k.GamePriority = v); Opt(p, 28, ref y, "Nyala sendiri saat game dibuka", k.AutoGame, v => k.AutoGame = v);
        Btn cl = null; cl = Ui.Button(p, "", 28, y + 8, 316, () =>
        {
            var open = new SortedSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in Process.GetProcesses()) using (x) try { if (x.MainWindowHandle != IntPtr.Zero && x.MainWindowTitle != "" && !new[] { "explorer", "RinganPC", "ApplicationFrameHost", "SystemSettings", "TextInputHost", "ShellExperienceHost" }.Contains(x.ProcessName, StringComparer.OrdinalIgnoreCase)) open.Add(x.ProcessName); } catch { }
            foreach (var x in k.CloseApps) open.Add(x);
            if (open.Count == 0) { Ui.Info(this, "Buka dulu aplikasi yang ingin ditutup saat bermain, lalu coba lagi."); return; }
            using (var d = new PickForm("Tutup saat bermain", "Aplikasi diminta menutup dengan cara biasa, jadi dokumen yang belum disimpan tetap ditanyakan.", open.ToList(), new HashSet<string>(k.CloseApps, StringComparer.OrdinalIgnoreCase))) if (d.ShowDialog(this) == DialogResult.OK) { k.CloseApps = d.Picked; Config.Save(); cl.Text = CloseText(); }
        }); cl.Text = CloseText();
        Ui.Lbl(p, "Semua dikembalikan seperti semula saat Mode Game dimatikan atau RinganPC ditutup.", 28, y + 56, 316, 60, 9.5, false, Ui.Muted);
        Ui.Lbl(p, "Daftar game", 378, 208, 200, 26, 11.5, true); gList = Ui.Scroll(p, 378, 240, 340, 300);
        Ui.Button(p, "Tambah game (.exe)", 378, 556, 180, () =>
        {
            using (var d = new OpenFileDialog { Filter = "Program (*.exe)|*.exe", Title = "Pilih file .exe game", Multiselect = true }) if (d.ShowDialog(this) == DialogResult.OK)
            { foreach (var f in d.FileNames) if (!k.Games.Any(g => Path.GetFileName(g).Equals(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase))) k.Games.Add(f); Config.Save(); Games(); }
        });
        Games();
    }
    string CloseText() { int n = Config.Cur.CloseApps.Count; return n == 0 ? "Pilih aplikasi yang ditutup" : "Aplikasi yang ditutup: " + n; }
    void Opt(Panel p, int x, ref int y, string t, bool on, Action<bool> set, bool save = true)
    { var g = Ui.At(new Toggle { Checked = on, AccessibleName = t }, x, y, 50, 30); g.CheckedChanged += (s, e) => { set(g.Checked); if (save) Config.Save(); }; p.Controls.Add(g); Ui.Lbl(p, t, x + 58, y + 5, 420, 22); y += 38; }
    void Games()
    {
        foreach (Control c in gList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
        if (Config.Cur.Games.Count == 0) Ui.Lbl(gList, "Belum ada game. Tambahkan file .exe game supaya Mode Game menyala sendiri saat game itu dibuka. RinganPC harus tetap berjalan (lihat Pengaturan).", 0, 0, 310, 90, 10, false, Ui.Muted);
        foreach (var g in Config.Cur.Games.ToArray())
        {
            var gg = g; var c = Ui.CardAt(gList, 0, y, 314, 46); var l = Ui.Lbl(c, Path.GetFileNameWithoutExtension(g), 14, 12, 200, 24, 10, true); l.AutoEllipsis = true;
            Ui.Button(c, "Hapus", 226, 7, 78, () => { Config.Cur.Games.Remove(gg); Config.Save(); BeginInvoke((Action)Games); }, false, 32); y += 54;
        }
    }
    void ToggleGame() { if (gameBusy) return; bool on = !GameMode.Active; autoStarted = false; manualOff = !on; SetGame(on, null); }
    void SetGame(bool on, string game)
    {
        if (gameBusy) return; gameBusy = true; gBtn.Enabled = bGame.Enabled = false; gBtn.Text = bGame.Text = on ? "Menyiapkan..." : "Mengembalikan...";
        if (on) Bg(() => { var r = GameMode.Start(); if (Config.Cur.GamePriority) GameMode.Running(true); return r; }, r => { gameBusy = false; GameUi(); gLog.Text = string.Join("\n", r); if (game != null) tray.ShowBalloonTip(2500, "Mode Game aktif", game + " terdeteksi.", ToolTipIcon.Info); }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
        else Bg(() => GameMode.Stop(), ok => { gameBusy = false; GameUi(); gLog.Text = ok ? "Semua sudah dikembalikan seperti semula." : "Sebagian tidak bisa dikembalikan sekarang. Restart PC akan memulihkan layanan yang tersisa."; }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
    }
    void GameUi()
    {
        bool a = GameMode.Active; gBtn.Enabled = bGame.Enabled = true; gBtn.Text = bGame.Text = a ? "Matikan" : "Nyalakan"; gState.Text = a ? "Mode Game aktif" : "Mode Game mati"; gState.ForeColor = a ? Ui.Good : Ui.Text;
        gameInfo.ForeColor = a ? Ui.Good : Ui.Muted; gameInfo.Text = a ? "Aktif. PC sedang mendahulukan game." : "Longgarkan PC selama bermain, lalu kembalikan semuanya setelah selesai."; if (!a) gLog.Text = "Nyalakan sebelum bermain, atau daftarkan game supaya menyala sendiri.";
    }

    // ---------- Setelan Windows
    void Settings(Panel p)
    {
        Ui.Lbl(p, "Berlaku terus sampai dimatikan. Nilai aslinya dicatat dan dikembalikan saat tombol digeser kembali.", 28, 64, 684, 24, 10, false, Ui.Muted);
        var l = Ui.Scroll(p, 28, 98, 700, 464); var all = Tweaks.All(); var tg = new Dictionary<Tweak, Toggle>(); int y = 0; bool sync = false;
        Action refresh = () => { sync = true; foreach (var x in tg) x.Value.Checked = x.Key.On; sync = false; };
        foreach (var t in all.Where(x => x.Available))
        {
            var tt = t; var c = Ui.CardAt(l, 0, y, 672, 74); var g = Ui.At(new Toggle { Checked = t.On, AccessibleName = t.Title }, 16, 22, 50, 30); c.Controls.Add(g); tg[t] = g;
            g.CheckedChanged += (s, e) => { if (sync) return; try { if (g.Checked) tt.Apply(); else tt.Revert(); } catch (Exception x) { Ui.Info(this, "Setelan ini tidak bisa diubah: " + x.Message); } refresh(); };
            Ui.Lbl(c, t.Title, 78, 9, 400, 22, 10.5, true); Ui.Lbl(c, t.Note, 78, 32, 570, 38, 9, false, Ui.Muted); if (t.Recommended) { var r = Ui.Lbl(c, "Disarankan", 530, 10, 126, 20, 9, false, Ui.Good); r.TextAlign = ContentAlignment.TopRight; }
            y += 82;
        }
        Ui.Button(p, "Terapkan yang disarankan", 28, 580, 220, () => { try { foreach (var t in tg.Keys.Where(x => x.Recommended)) t.Apply(); } catch (Exception x) { Ui.Info(this, x.Message); } refresh(); }, true, 42);
        Ui.Button(p, "Kembalikan semua", 258, 580, 170, () => { try { int n = Tweaks.RestoreAll(); Ui.Info(this, n == 0 ? "Tidak ada setelan yang diubah oleh RinganPC." : n + " setelan dikembalikan ke nilai aslinya."); } catch (Exception x) { Ui.Info(this, x.Message); } refresh(); }, false, 42);
    }

    // ---------- Startup
    void StartupPage(Panel p)
    {
        sInfo = Ui.Lbl(p, "", 28, 64, 684, 24, 10, false, Ui.Muted); sList = Ui.Scroll(p, 28, 98, 700, 464); Ui.Button(p, "Muat ulang", 28, 580, 130, LoadStartup, false, 42);
        Ui.Lbl(p, "Sama dengan tab Startup di Task Manager. Aplikasinya tidak dihapus dan tetap bisa dibuka manual.", 172, 582, 540, 40, 9.5, false, Ui.Muted);
    }
    void LoadStartup()
    {
        sLoaded = true; sInfo.Text = "Membaca daftar...";
        Bg(Startup.List, l =>
        {
            foreach (Control c in sList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
            Action info = () => sInfo.Text = l.Count == 0 ? "Tidak ada aplikasi yang ikut berjalan saat Windows dinyalakan." : l.Count(i => i.Enabled) + " dari " + l.Count + " aplikasi ikut berjalan saat Windows dinyalakan."; info();
            foreach (var i in l)
            {
                var ii = i; var c = Ui.CardAt(sList, 0, y, 672, 58); var g = Ui.At(new Toggle { Checked = i.Enabled, AccessibleName = i.Name }, 16, 14, 50, 30); c.Controls.Add(g);
                g.CheckedChanged += (s, e) => { if (g.Checked == ii.Enabled) return; try { ii.Enabled = g.Checked; } catch (Exception x) { Ui.Info(this, "Tidak bisa diubah: " + x.Message); g.Checked = ii.Enabled; } info(); };
                var a = Ui.Lbl(c, i.Name, 78, 8, 570, 22, 10.5, true); var b = Ui.Lbl(c, i.Desc, 78, 31, 570, 20, 9, false, Ui.Muted); a.AutoEllipsis = b.AutoEllipsis = true; y += 66;
            }
        }, x => sInfo.Text = x.Message);
    }

    // ---------- Pembaruan
    void Update_(Panel p)
    {
        var c = Ui.CardAt(p, 28, 74, 684, 132); Ui.Lbl(c, "Versi terpasang: " + AppInfo.Version, 20, 14, 400, 28, 13, true); uState = Ui.Lbl(c, "Belum diperiksa.", 20, 46, 640, 24, 10, false, Ui.Muted);
        uCheck = Ui.Button(c, "Periksa pembaruan", 20, 80, 180, () => Check(true), true); uInstall = Ui.Button(c, "Unduh dan pasang", 210, 80, 180, Install); uInstall.Visible = false; uBar = Ui.At(new ProgressBar { Visible = false }, 404, 88, 258, 20); c.Controls.Add(uBar);
        Ui.Lbl(p, "Catatan rilis", 28, 224, 300, 26, 11.5, true); Ui.Reader(p, AppInfo.NotesText(), 28, 258, 684, 300);
        Ui.Button(p, "Lisensi MIT", 28, 580, 130, () => { using (var d = new NotesForm("Lisensi MIT", System.Text.RegularExpressions.Regex.Replace(AppInfo.License, @"(?<!\n)\n(?!\n)", " "))) d.ShowDialog(this); }, false, 42);
        Ui.Button(p, "Halaman GitHub", 168, 580, 160, () => Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"https://github.com/" + AppInfo.Repo + "\"")), false, 42);
    }
    void AutoUpdate()
    {
        var c = Config.Cur; if (c.LastSeen != AppInfo.Version) { bool upd = c.LastSeen != ""; c.LastSeen = AppInfo.Version; Config.Save(); if (upd) { Go(5); uState.Text = "Berhasil diperbarui ke versi " + AppInfo.Version + "."; } }
        var today = DateTime.Today.ToString("yyyy-MM-dd"); if (c.LastCheck == today) return; Check(false);
    }
    void Check(bool manual)
    {
        if (updBusy) return; updBusy = true; uCheck.Enabled = false; uState.ForeColor = Ui.Muted; uState.Text = "Memeriksa versi terbaru...";
        Bg(() => Updater.Latest(), r =>
        {
            updBusy = false; uCheck.Enabled = true; Config.Cur.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Config.Save(); found = Updater.Newer(r) ? r : null; uInstall.Visible = found != null;
            if (r == null) uState.Text = "Belum ada rilis di GitHub."; else if (found == null) { uState.ForeColor = Ui.Good; uState.Text = "Anda sudah memakai versi terbaru."; }
            else
            {
                uState.ForeColor = Ui.Accent; uState.Text = "Versi " + r.Version + " tersedia (" + Sys.Size(r.Size) + ")."; nav[5].Text = "Pembaruan (1)";
                if (!Visible) { if (Config.Cur.SkipVersion != r.Version) tray.ShowBalloonTip(4000, "RinganPC", "Versi " + r.Version + " tersedia di menu Pembaruan.", ToolTipIcon.Info); }
                else if (manual || Config.Cur.SkipVersion != r.Version) using (var d = new NotesForm("Versi " + r.Version + " tersedia", r.Notes == "" ? "Tidak ada catatan untuk rilis ini." : r.Notes, "Unduh dan pasang", "Nanti saja")) if (d.ShowDialog(this) == DialogResult.OK) Install(); else { Config.Cur.SkipVersion = r.Version; Config.Save(); }
            }
        }, x => { updBusy = false; uCheck.Enabled = true; uState.ForeColor = manual ? Ui.Bad : Ui.Muted; uState.Text = x.Message; });
    }
    void Install()
    {
        if (found == null || updBusy) return; if (tuneBusy) { Ui.Info(this, "Tunggu perawatan selesai dulu."); return; }
        updBusy = true; uCheck.Enabled = uInstall.Enabled = false; uBar.Visible = true; uBar.Value = 0; uState.ForeColor = Ui.Muted; uState.Text = "Mengunduh..."; Go(5); var r = found;
        // Installer berjalan diam-diam, menunggu aplikasi ini tertutup, lalu membukanya lagi
        Bg(() => Updater.Download(r, pc => Post(() => { uBar.Value = pc; uState.Text = "Mengunduh " + pc + "%"; })), f => { Process.Start(new ProcessStartInfo(f, "/S /BUKA") { UseShellExecute = false }); quit = true; Close(); },
            x => { updBusy = false; uCheck.Enabled = uInstall.Enabled = true; uBar.Visible = false; uState.ForeColor = Ui.Bad; uState.Text = x.Message; });
    }

    // ---------- Pengaturan
    void Options(Panel p)
    {
        var k = Config.Cur; int y = 78;
        Opt(p, 28, ref y, "Bersihkan RAM otomatis saat pemakaian tinggi", k.AutoRam, v => k.AutoRam = v);
        Ui.Lbl(p, "Mulai membersihkan pada", 86, y + 4, 180, 24, 10, false, Ui.Muted);
        var num = Ui.At(new NumericUpDown { Minimum = 50, Maximum = 95, Increment = 5, Value = k.AutoRamPercent, BackColor = Ui.Card, ForeColor = Ui.Text, BorderStyle = BorderStyle.FixedSingle, Font = Ui.F(10), AccessibleName = "Batas persen RAM" }, 268, y, 64, 28); num.ValueChanged += (s, e) => { k.AutoRamPercent = (int)num.Value; Config.Save(); }; p.Controls.Add(num);
        Ui.Lbl(p, "% RAM terpakai, paling sering sekali per 10 menit", 340, y + 4, 370, 24, 10, false, Ui.Muted); y += 48;
        Opt(p, 28, ref y, "Tetap berjalan di dekat jam saat jendela ditutup", k.Tray, v => k.Tray = v);
        Toggle self = null; Opt(p, 28, ref y, "Mulai bersama Windows (tersembunyi di dekat jam)", false, v => { if (self == null || !self.Enabled) return; self.Enabled = false; Bg(() => { Startup.SelfSet(v); return true; }, _ => self.Enabled = true, x => { self.Checked = !v; self.Enabled = true; Ui.Info(this, x.Message); }); }, false);
        var tg = p.Controls.OfType<Toggle>().Last(); tg.Enabled = false; Bg(() => Startup.SelfOn, on => { tg.Checked = on; tg.Enabled = true; self = tg; });
        y += 16; Ui.Lbl(p, "Tentang pembersihan RAM", 28, y, 600, 26, 11.5, true);
        Ui.Lbl(p, "Windows sengaja memakai RAM kosong sebagai cache supaya aplikasi terbuka lebih cepat, jadi RAM yang penuh cache bukan masalah. Pembersihan paling berguna tepat sebelum membuka game berat atau saat RAM hampir habis. Melakukannya terus-menerus justru membuat aplikasi terasa lambat karena harus memuat ulang data.", 28, y + 30, 660, 96, 10, false, Ui.Muted);
        Ui.Button(p, "Buka catatan aktivitas", 28, 580, 190, () => { if (File.Exists(Log.FilePath)) Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + Log.FilePath + "\""); else Ui.Info(this, "Belum ada catatan."); }, false, 42);
    }
}
