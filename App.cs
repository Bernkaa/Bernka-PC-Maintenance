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
    public const string CloseEvent = "BernkaPC.Tutup";
    [STAThread]
    static int Main(string[] args)
    {
#if TEST
        if (args.Length > 1 && args[0] == "--selftest") return SelfTest.Run(args[1]);
#endif
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Ui.Init(Main_.W, Main_.H);
        try
        {
            if (args.Contains("--hapus")) return Setup.Uninstall(args.Contains("--diam"));
            if (args.Contains("--pasang")) { Setup.Install(args.Contains("--desktop")); if (args.Contains("--buka")) Setup.Launch(); return 0; }
        }
        catch (Exception e) { Log.Write(e.ToString()); if (!args.Contains("--diam")) MessageBox.Show(e.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
        if (Setup.IsSetupFile) { Application.Run(new SetupForm()); return 0; }
        bool mine; using (var mx = new Mutex(true, "BernkaPC.Satu", out mine)) using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "BernkaPC.Tampilkan")) using (var close = new EventWaitHandle(false, EventResetMode.AutoReset, CloseEvent))
        {
            if (!mine) { show.Set(); return 0; }
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { var x = e.ExceptionObject as Exception; if (x != null) { Log.Write(x.ToString()); Perf.Fault("crash", x); } };
            Application.ThreadException += (s, e) => { Log.Write(e.Exception.ToString()); Perf.Fault("tampilan", e.Exception); MessageBox.Show("Terjadi kesalahan: " + e.Exception.Message + "\n\nRinciannya dicatat di " + Log.FilePath, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); };
            var f = new Main_(args.Contains("--tray"), show, close);
            Application.Run(f); GC.KeepAlive(mx); return 0;
        }
    }
}

partial class Main_ : Form
{
    public const int W = 940, H = 640;
    readonly Panel[] pages; readonly Btn[] nav; readonly NotifyIcon tray; readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 2000 };
    bool hidden, quit, forced, ramBusy, tuneBusy, gameBusy, updBusy, autoStarted, watching; int gone; DateTime lastAuto = DateTime.MinValue;
    // Beranda
    RamBar bar; Label ramBig, ramSub, legUsed, legCache, legFree, ramResult, tuneInfo, gameInfo, cpu, disk; Label[] topN, topV; Label driveInfo, dInfo; Panel dList; Btn dCheck; bool dBusy; volatile bool dStop; Btn bRam, bGame, bTune;
    // Perawatan
    List<CleanTask> tasks; readonly Dictionary<string, Label> tState = new Dictionary<string, Label>(); readonly List<Toggle> tTog = new List<Toggle>(); Btn bRun, bScan; Label runInfo; volatile bool cancel;
    // Mode Game
    Label gState, gLog; Btn gBtn; Panel gList;
    Panel sList; Label sInfo; bool sLoaded;
    Label uState; Btn uCheck, uInstall; ProgressBar uBar; Release found; Label warn;

    public Main_(bool startHidden, EventWaitHandle show, EventWaitHandle close)
    {
        Latar.OnUi = true; Thread.CurrentThread.Priority = ThreadPriority.Highest;   // tampilan jarang bekerja, tetapi harus tetap merespons saat game memenuhi prosesor
        hidden = startHidden; Text = AppInfo.Name; BackColor = Ui.Bg; ForeColor = Ui.Text; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(Ui.S(W), Ui.S(H)); Font = Ui.F(10); Ui.DarkTitle(this);
        try { Icon = Icon.ExtractAssociatedIcon(Sys.Exe); } catch { }
        var h = Handle;   // hasil pekerjaan latar hanya bisa diterima setelah handle ada
        var side = Ui.At(new Panel { BackColor = Ui.Side }, 0, 0, 200, H);
        Ui.Lbl(side, "Bernka", 20, 16, 170, 32, 16, true); Ui.Lbl(side, "PC Maintenance", 21, 46, 170, 22, 9.5, false, Ui.Muted);
        var names = new[] { "Beranda", "Perawatan", "Kesehatan Drive", "Mode Game", "Setelan Windows", "Startup", "Pembaruan", "Performa", "Pengaturan" };
        pages = new Panel[names.Length]; nav = new Btn[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            int n = i; nav[i] = Ui.Button(side, names[i], 12, 84 + i * 44, 176, () => Go(n), false, 40); nav[i].Nav = true;
            pages[i] = Ui.At(new Panel { BackColor = Ui.Bg, Visible = false }, 200, 0, W - 200, H); Controls.Add(pages[i]);
            if (i > 0) Ui.Lbl(pages[i], names[i], 28, 22, 600, 36, 18, true);
        }
        Ui.Lbl(side, "Versi " + AppInfo.Version, 20, H - 36, 160, 20, 9, false, Ui.Muted); Controls.Add(side);
        Home(pages[0]); Care(pages[1]); DrivePage(pages[2]); Game(pages[3]); Settings(pages[4]); StartupPage(pages[5]); Update_(pages[6]); PerfPage(pages[7]); Options(pages[8]); Go(0);

        var menu = new ContextMenuStrip(); menu.Items.Add("Buka aplikasi", null, (s, e) => ShowMe()); menu.Items.Add("Bersihkan RAM", null, (s, e) => CleanRam(true)); menu.Items.Add("Mode Game nyala/mati", null, (s, e) => ToggleGame()); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Keluar", null, (s, e) => { quit = true; Close(); });
        tray = new NotifyIcon { Icon = Icon, Text = AppInfo.Name, ContextMenuStrip = menu, Visible = true }; tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowMe(); };
        var th = new Thread(() => { var w = new WaitHandle[] { show, close }; while (WaitHandle.WaitAny(w) == 0) Post(ShowMe); Post(() => { quit = forced = true; Close(); }); }) { IsBackground = true }; th.Start();
        double ms = 0; try { using (var me = Process.GetCurrentProcess()) ms = (DateTime.Now - me.StartTime).TotalMilliseconds; } catch { } Perf.Begin(ms);
        tick.Tick += (s, e) => Tick(); GC.KeepAlive(h); tick.Start(); Tick(); Perf.Watch();
        // Mode Game tersisa dari sesi yang mati mendadak
        if (GameMode.Active) Bg(() => GameMode.Stop(), ok => { GameUi(); Balon(4000, AppInfo.Name, "Mode Game dari sesi sebelumnya sudah dimatikan dan dikembalikan.", ToolTipIcon.Info); });
        GameUi(); LoadSteam(); LoadDrives(); AutoUpdate();
    }
    protected override void SetVisibleCore(bool v) { if (hidden) { v = false; } base.SetVisibleCore(v); }
    void ShowMe() { hidden = false; Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
    public void Go(int n) { for (int i = 0; i < pages.Length; i++) { pages[i].Visible = i == n; nav[i].Selected = i == n; nav[i].Invalidate(); } if (n == 5 && !sLoaded) LoadStartup(); if (n == 7 && Created) LoadPerf(); }
    void Balon(int ms, string t, string s, ToolTipIcon i) { Perf.Step = "notifikasi"; tray.ShowBalloonTip(ms, t, s, i); Perf.Step = ""; }
    void Post(Action a) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); } catch (InvalidOperationException) { } }
    void Bg<T>(Func<T> work, Action<T> done, Action<Exception> fail = null)
    {
        Task.Factory.StartNew(() => { try { var r = work(); Post(() => { Perf.Step = done.Method.Name; done(r); Perf.Step = ""; }); } catch (Exception e) { Log.Write(e.ToString()); Post(() => { if (fail != null) fail(e); else Ui.Info(this, e.Message); }); } }, TaskCreationOptions.LongRunning);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !quit && Config.Cur.CloseToTray)
        {
            e.Cancel = true; Hide();
            if (!Config.Cur.TrayHint) { Config.Cur.TrayHint = true; Config.Save(); Balon(6000, AppInfo.Name, "Aplikasi tetap berjalan di dekat jam. Klik ikonnya untuk membuka, atau klik kanan lalu Keluar untuk menutup.", ToolTipIcon.Info); }
            return;
        }
        if (e.CloseReason == CloseReason.UserClosing && tuneBusy && !forced && !Ui.Ask(this, "Perawatan masih berjalan. Tetap keluar?")) { e.Cancel = true; quit = false; return; }
        tick.Stop(); Perf.Unwatch(); Latar.Drain(5000); Latar.OnUi = false; if (GameMode.Active) { Cursor = Cursors.WaitCursor; try { GameMode.Stop(); } catch (Exception x) { Log.Write(x.ToString()); } }
        Muat.Stop(); Tracker.Stop(); Perf.End(e.CloseReason == CloseReason.WindowsShutDown ? "windows" : forced ? "pembaruan" : "pengguna");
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
        Ui.Lbl(m, "Sistem", 390, 14, 200, 24, 11, true); cpu = Ui.Lbl(m, "", 390, 46, 280, 22); disk = Ui.Lbl(m, "", 390, 72, 280, 22); driveInfo = Ui.Lbl(m, "", 390, 98, 280, 22); warn = Ui.Lbl(m, "", 390, 122, 280, 36, 8.5, false, Ui.Bad);
        var other = Sys.OtherLoginUser(); if (!Sys.IsAdmin) warn.Text = "Berjalan tanpa hak Administrator, sebagian fungsi tidak akan bekerja."; else if (other != null) warn.Text = "Berjalan sebagai " + Environment.UserName + ", bukan " + other + ". Setelan dan file milik " + other + " tidak tersentuh.";
        TuneUi();
    }
    void TuneUi() { var c = Config.Cur; tuneInfo.Text = c.LastTune == "" ? "Bersihkan file sampah, segarkan DNS, optimalkan SSD, dan longgarkan RAM. File pribadi tidak disentuh." : "Terakhir: " + c.LastTune + "\n" + Sys.Size(c.LastFreed) + " dibersihkan, total " + Sys.Size(c.TotalFreed) + "."; }

    int n_; void Tick() { Perf.Step = "tick"; Tick_(); Perf.Step = ""; }
    void Tick_()
    {
        var m = Ram.Read(); int cp = Ram.Cpu();
        if (Visible && pages[0].Visible || n_ == 0)
        {
            ramBig.Text = Sys.Size(m.Used) + " dipakai"; ramSub.Text = m.Percent + "% dari " + Sys.Size(m.Total); bar.Mem = m; legUsed.Text = "Dipakai " + Sys.Size(m.Used); legCache.Text = "Cache " + Sys.Size(m.Standby); legFree.Text = "Kosong " + Sys.Size(m.Free);
            if (n_ > 0) cpu.Text = "Prosesor " + cp + "%"; else cpu.Text = "Prosesor";
            if (n_ % 3 == 0)
            {
                Bg(() => { var d = new DriveInfo(Sys.WinDir.Substring(0, 1)); return "Drive " + d.Name.Substring(0, 2) + " tersisa " + Sys.Size(d.AvailableFreeSpace) + " dari " + Sys.Size(d.TotalSize); }, v => disk.Text = v, x => { });
                Bg(() => Ram.Top(4), l => { for (int i = 0; i < 4; i++) { topN[i].Text = i < l.Count ? l[i].Key : ""; topV[i].Text = i < l.Count ? Sys.Size(l[i].Value) : ""; } }, x => { });
            }
        }
        n_++; Perf.Beat(); ImpactTick(cp);
        var c = Config.Cur;
        if (c.AutoRam && m.Percent >= c.AutoRamPercent && !ramBusy && !tuneBusy && DateTime.UtcNow - lastAuto > TimeSpan.FromMinutes(10)) { lastAuto = DateTime.UtcNow; CleanRam(false, true); }
        if (n_ % 900 == 0 && c.LastDrive != "" && c.LastDrive != DateTime.Today.ToString("yyyy-MM-dd") && !GameMode.Active) LoadDrives();
        if (n_ % 900 == 0 && !Visible && !tuneBusy && !GameMode.Active) AutoUpdate();   // tetap dicek walau berhari-hari di tray
        if (n_ % 300 == 0) LoadSteam();   // game yang baru dipasang dari Steam ikut terdeteksi
        if (hasGames && (c.AutoGame || c.PerfLog || c.Preload) && !watching && !gameBusy)
        {
            watching = true; full = cp >= 90 ? Math.Min(full + 1, 8) : cp < 75 ? Math.Max(full - 1, 0) : full; if (full >= 3) crowded = true; else if (full == 0) crowded = false;
            bool boost = GameMode.CanBoost && GameMode.Active && !crowded;   // prosesor penuh (misalnya game menyusun shader): beri giliran ke Steam dan aplikasi lain
            ShowTest();
            Bg(() => { int[] ids; var x = GameMode.Running(boost, out ids); Tracker.Update(x, ids, GameMode.Active, cp, m.Percent); Muat.Update(x, GameMode.Active); return x; }, g =>
            {
                watching = false; if (gameBusy) return;
                if (g != null)
                {
                    gone = 0; if (!c.AutoGame || GameMode.Active || manualOff) return;
                    autoStarted = true; SetGame(true, g);
                }
                else { var res = Tracker.TakeResult(); if (res != null) { var ln = res.Split('\n'); Balon(10000, "Hasil ukur " + ln[0], ln[1], ToolTipIcon.Info); if (pages[7].Visible) LoadPerf(); } manualOff = false; if (GameMode.Active && autoStarted && ++gone >= 3) { gone = 0; autoStarted = false; SetGame(false, null); } }
            }, x => watching = false);
        }
    }
    int full; bool crowded, manualOff, hasGames; string testShown = "", loadShown = "";
    // Kemajuan pengukuran, supaya jelas kenapa Mode Game sempat dijeda
    void ShowTest()
    {
        var q = Muat.Status; if (q != loadShown && GameMode.Active && !gameBusy && Tracker.Status == "") { loadShown = q; if (q != "") gLog.Text = gameInfo.Text = q; } else if (!GameMode.Active) loadShown = "";
        var s = Tracker.Status; if (s == testShown) return; testShown = s; var t = s != "" ? s : Tracker.HasResult ? "Pengukuran selesai. Hasilnya ada di menu Performa." : "Belum ada hasil: game kurang lama dimainkan, atau FPS-nya tidak terbaca (Vulkan, OpenGL)."; if (GameMode.Active && !gameBusy) gLog.Text = gameInfo.Text = t; pInfo.Text = t;
    }
    void CleanRam(bool balloon, bool auto = false)
    {
        if (ramBusy) return; ramBusy = true; bRam.Enabled = false; bRam.Text = "Membersihkan..."; bool light = auto || GameMode.Active;   // saat bermain atau berjalan sendiri, jangan ganggu aplikasi yang terbuka
        Bg(() => Perf.Time("ram", () => light ? Ram.Light() : Ram.Clean(), x => x.CacheOk), r => { ramBusy = false; bRam.Enabled = true; bRam.Text = "Bersihkan RAM"; ramResult.Text = r.Text; Tick(); if (balloon) Balon(3000, AppInfo.Name, r.Text, ToolTipIcon.Info); }, x => { ramBusy = false; bRam.Enabled = true; bRam.Text = "Bersihkan RAM"; ramResult.Text = x.Message; });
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
                try { Perf.SetBusy("perawatan_" + t.Id); var s = Perf.Time("perawatan_" + t.Id, () => tt.Run(() => cancel), v => !v.StartsWith("Tidak berhasil")); Log.Write("Perawatan " + t.Id + ": " + s); Post(() => State(tt, s, Ui.Good)); } catch (Exception e) { Log.Write("Perawatan " + t.Id + ": " + e); Post(() => State(tt, "Gagal: " + e.Message, Ui.Bad)); }
                sum += t.Freed; Perf.SetBusy("");
            }
            return sum;
        }, sum =>
        {
            tuneBusy = false; bScan.Enabled = bTune.Enabled = bRun.Enabled = true; bRun.Text = "Jalankan tune up"; foreach (var t in tTog) t.Enabled = true;
            var c = Config.Cur; c.LastTune = DateTime.Now.ToString("d MMMM yyyy, HH.mm", new System.Globalization.CultureInfo("id-ID")); c.LastFreed = sum; c.TotalFreed += sum; Config.Save(); TuneUi();
            runInfo.Text = (cancel ? "Dihentikan. " : "Tune up selesai. ") + Sys.Size(sum) + " ruang disk dibersihkan."; if (!Visible) Balon(3000, AppInfo.Name, runInfo.Text, ToolTipIcon.Info);
        });
    }

    // ---------- Kesehatan Drive
    void DrivePage(Panel p)
    {
        dInfo = Ui.Lbl(p, "Membaca drive...", 28, 64, 684, 24, 10, false, Ui.Muted); dList = Ui.Scroll(p, 28, 98, 700, 464); dCheck = Ui.Button(p, "Periksa ulang", 28, 580, 150, LoadDrives, true, 42);
        Ui.Lbl(p, "Data berasal dari catatan drive sendiri. Drive bisa rusak tanpa tanda apa pun, jadi tetap cadangkan data penting.", 194, 582, 518, 40, 9.5, false, Ui.Muted);
    }
    static Color Tint(Health h) { return h == Health.Good ? Ui.Good : h == Health.Watch ? Ui.Warn : h == Health.Bad ? Ui.Bad : Ui.Muted; }
    void LoadDrives()
    {
        if (dBusy) return; dBusy = true; dCheck.Enabled = false; dInfo.Text = "Membaca drive...";
        Bg(() => { var l = Perf.Time("baca_drive", Disks.All); return new KeyValuePair<List<Drive>, List<string>>(l, Disks.Compare(l)); }, r =>
        {
            dBusy = false; dCheck.Enabled = true; Config.Cur.LastDrive = DateTime.Today.ToString("yyyy-MM-dd"); Config.Save(); lastDrives = r.Key; ShowDrives(r.Key); if (r.Value.Count > 0) Balon(8000, "Kesehatan drive", string.Join("\n", r.Value), ToolTipIcon.Warning);
        }, x => { dBusy = false; dCheck.Enabled = true; dInfo.Text = "Drive tidak bisa dibaca: " + x.Message; });
    }
    public void ShowDrives(List<Drive> l)
    {
        foreach (Control c in dList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
        dInfo.Text = l.Count == 0 ? "Tidak ada drive yang bisa dibaca." : l.Count + " drive diperiksa pada " + DateTime.Now.ToString("HH.mm") + "."; var worst = l.Count == 0 ? Health.Unknown : l.Max(x => x.Status);
        driveInfo.ForeColor = worst >= Health.Watch ? Tint(worst) : Ui.Text; driveInfo.Text = "Kesehatan drive: " + (worst == Health.Watch || worst == Health.Bad ? l.Count(x => x.Status >= Health.Watch) + " perlu perhatian" : Disks.StatusText(worst).ToLower()) + (l.Any(x => x.Percent != null) ? " (" + l.Min(x => x.Percent ?? 100) + "%)" : "");
        foreach (var d in l)
        {
            var dd = d; var st = Disks.Stats(d).Take(8).ToList(); int rows = (st.Count + 3) / 4, h = 162 + rows * 50 + 48; var c = Ui.CardAt(dList, 0, y, 672, h);
            var m = Ui.Lbl(c, d.Model == "" ? "Drive " + d.Number : d.Model, 20, 12, 440, 26, 12, true); m.AutoEllipsis = true; var s = Ui.Lbl(c, Disks.StatusText(d.Status), 470, 12, 182, 26, 12, true, Tint(d.Status)); s.TextAlign = ContentAlignment.TopRight;
            Ui.Lbl(c, d.Kind + (d.Bus != "" && !d.Nvme ? " " + d.Bus : "") + ", " + Disks.Big(d.Size) + (d.Letters == "" ? "" : ", " + d.Letters), 20, 40, 630, 22, 9.5, false, Ui.Muted); Ui.Lbl(c, string.Join(" ", d.Reasons.Concat(d.Infos)), 20, 64, 632, 42, 9.5).AutoEllipsis = true;
            Ui.Lbl(c, d.Percent == null ? "-" : d.Percent + "%", 20, 108, 76, 30, 15, true, Tint(d.Status)); c.Controls.Add(Ui.At(new HealthBar(d.Percent, Tint(d.Status)), 100, 115, 552, 14)); Ui.Lbl(c, d.HealthFrom, 98, 133, 556, 20, 9, false, Ui.Muted).AutoEllipsis = true;
            for (int i = 0; i < st.Count; i++) { int x = 20 + i % 4 * 160, yy = 164 + i / 4 * 50; Ui.Lbl(c, st[i][0], x, yy, 156, 18, 9, false, Ui.Muted); Ui.Lbl(c, st[i][1], x, yy + 18, 156, 24, 11, true); }
            int by = h - 46; Ui.Button(c, "Rincian", 20, by, 100, () => { using (var f = new NotesForm(dd.Model, Disks.Report(dd))) f.ShowDialog(this); }, false, 34); var res = Ui.Lbl(c, "", 240, by + 1, 414, 36, 9, false, Ui.Muted); Btn t = null; t = Ui.Button(c, "Uji baca", 128, by, 100, () => TestDrive(dd, t, res), false, 34); y += h + 10;
        }
    }
    void TestDrive(Drive d, Btn b, Label res)
    {
        if (dBusy) { dStop = true; return; } if (d.Status == Health.Bad && !Ui.Ask(this, "Drive ini berisiko rusak. Cadangkan data penting dulu, karena membaca seluruh drive menambah bebannya.\n\nTetap uji sekarang?")) return;
        dBusy = true; dStop = false; dCheck.Enabled = false; b.Text = "Hentikan"; res.ForeColor = Ui.Muted; res.Text = "Membaca..."; Action end = () => { dBusy = false; dCheck.Enabled = true; b.Text = "Uji baca"; };
        Bg(() => Disks.ReadTest(d, 1000, pc => Post(() => { if (!res.IsDisposed) res.Text = "Membaca contoh di seluruh drive: " + pc + "%"; }), () => dStop), r =>
        {
            end(); Log.Write("Uji baca " + d.Model + ": " + r.Done + " titik, " + r.Errors + " error, " + r.Slow + " lambat"); res.ForeColor = r.Errors > 0 ? Ui.Bad : r.Slow > 0 ? Ui.Warn : Ui.Good;
            res.Text = (r.Cancelled ? "Dihentikan. " : "") + (r.Errors > 0 ? r.Errors + " dari " + r.Done + " titik gagal dibaca. Segera cadangkan data." : r.Done + " titik terbaca tanpa error" + (r.Slow > 0 ? ", " + r.Slow + " titik sangat lambat (di atas 1 detik)." : ", rata-rata " + r.Avg.ToString("0.0", new System.Globalization.CultureInfo("id-ID")) + " ms per MB. Ini uji contoh, bukan seluruh isi drive."));
        }, x => { end(); res.ForeColor = Ui.Bad; res.Text = x.Message; });
    }

    // ---------- Mode Game
    void Game(Panel p)
    {
        var c = Ui.CardAt(p, 28, 74, 684, 116); gState = Ui.Lbl(c, "", 20, 14, 460, 28, 13, true); gLog = Ui.Lbl(c, "", 20, 46, 470, 62, 9.5, false, Ui.Muted); gBtn = Ui.Button(c, "Nyalakan", 512, 36, 150, ToggleGame, true, 42);
        Ui.Lbl(p, "Yang dilakukan saat aktif", 28, 208, 330, 26, 11.5, true); var k = Config.Cur; int y = 240;
        Opt(p, 28, ref y, "Paket daya High performance", k.GamePower, v => k.GamePower = v); Opt(p, 28, ref y, "Jeda pengindeks, SysMain, telemetri", k.GameServices, v => k.GameServices = v);
        Opt(p, 28, ref y, "Lepas cache RAM lama saat mulai", k.GameRam, v => k.GameRam = v); Opt(p, 28, ref y, "Naikkan prioritas game terdaftar", k.GamePriority, v => k.GamePriority = v); Opt(p, 28, ref y, "Siapkan gambar dan file game di RAM", k.Preload, v => k.Preload = v); Opt(p, 28, ref y, "Nyala sendiri saat game dibuka", k.AutoGame, v => k.AutoGame = v);
        Btn cl = null; cl = Ui.Button(p, "", 28, y + 8, 316, () =>
        {
            var open = new SortedSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in Process.GetProcesses()) using (x) try { if (x.MainWindowHandle != IntPtr.Zero && x.MainWindowTitle != "" && !new[] { "explorer", "BernkaPC", "ApplicationFrameHost", "SystemSettings", "TextInputHost", "ShellExperienceHost" }.Contains(x.ProcessName, StringComparer.OrdinalIgnoreCase)) open.Add(x.ProcessName); } catch { }
            foreach (var x in k.CloseApps) open.Add(x);
            if (open.Count == 0) { Ui.Info(this, "Buka dulu aplikasi yang ingin ditutup saat bermain, lalu coba lagi."); return; }
            using (var d = new PickForm("Tutup saat bermain", "Aplikasi diminta menutup dengan cara biasa, jadi dokumen yang belum disimpan tetap ditanyakan.", open.ToList(), new HashSet<string>(k.CloseApps, StringComparer.OrdinalIgnoreCase))) if (d.ShowDialog(this) == DialogResult.OK) { k.CloseApps = d.Picked; Config.Save(); cl.Text = CloseText(); }
        }); cl.Text = CloseText();
        Ui.Lbl(p, "Semua dikembalikan seperti semula saat Mode Game dimatikan atau saat keluar dari aplikasi ini.", 28, y + 56, 316, 60, 9.5, false, Ui.Muted);
        gTitle = Ui.Lbl(p, "Daftar game", 378, 208, 330, 26, 11.5, true); gList = Ui.Scroll(p, 378, 240, 340, 288); int y2 = 536;
        Opt(p, 378, ref y2, "Masukkan game Steam otomatis", k.SteamGames, v => { k.SteamGames = v; if (v) LoadSteam(); BeginInvoke((Action)Games); });
        Ui.Button(p, "Tambah game (.exe)", 378, 580, 180, () =>
        {
            using (var d = new OpenFileDialog { Filter = "Program (*.exe)|*.exe", Title = "Pilih file .exe game", Multiselect = true }) if (d.ShowDialog(this) == DialogResult.OK)
            { foreach (var f in d.FileNames) if (!k.Games.Any(g => Path.GetFileName(g).Equals(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase))) k.Games.Add(f); Config.Save(); Games(); }
        });
        Ui.Button(p, "Pindai Steam", 568, 580, 130, () => LoadSteam());
        Games();
    }
    Label gTitle; string gShown = null; bool steamBusy;
    void LoadSteam() { if (steamBusy || !Config.Cur.SteamGames) return; steamBusy = true; Bg(() => { GameList.Refresh(); return true; }, _ => { steamBusy = false; Games(); }, x => steamBusy = false); }
    string CloseText() { int n = Config.Cur.CloseApps.Count; return n == 0 ? "Pilih aplikasi yang ditutup" : "Aplikasi yang ditutup: " + n; }
    void Opt(Panel p, int x, ref int y, string t, bool on, Action<bool> set, bool save = true)
    { var g = Ui.At(new Toggle { Checked = on, AccessibleName = t }, x, y, 50, 30); g.CheckedChanged += (s, e) => { set(g.Checked); if (save) Config.Save(); }; p.Controls.Add(g); var tl = Ui.Lbl(p, t, x + 58, y + 5, 420, 22); tl.Width = TextRenderer.MeasureText(t, tl.Font).Width + Ui.S(6); y += 38; }
    void Games()
    {
        var all = GameList.All(); hasGames = all.Any(x => !x.Ignored); int on = all.Count(x => !x.Ignored); gTitle.Text = on == 0 ? "Daftar game" : "Daftar game (" + on + ")";
        var key = string.Join("|", all.Select(x => x.Name + x.Id + x.Ignored)); if (key == gShown) return; gShown = key;   // tidak menggambar ulang bila isinya sama
        gList.SuspendLayout(); foreach (Control c in gList.Controls.Cast<Control>().ToArray()) c.Dispose(); gList.AutoScrollPosition = Point.Empty; int y = 0;
        if (all.Count == 0) Ui.Lbl(gList, "Belum ada game. Game Steam yang terpasang muncul sendiri di sini. Untuk game lain, tambahkan file .exe-nya. Mode Game menyala sendiri saat game di daftar ini dibuka, selama aplikasi ini berjalan.", 0, 0, 310, 110, 10, false, Ui.Muted);
        foreach (var g in all)
        {
            var gg = g; var c = Ui.CardAt(gList, 0, y, 314, 54); var l = Ui.Lbl(c, g.Name, 14, 8, 200, 20, 10, true, g.Ignored ? Ui.Muted : Ui.Text); l.AutoEllipsis = true;
            Ui.Lbl(c, g.Ignored ? "Steam, diabaikan" : g.Steam ? "Steam" : "Ditambahkan sendiri", 14, 29, 200, 18, 9, false, Ui.Muted);
            Ui.Button(c, g.Ignored ? "Pakai" : g.Steam ? "Abaikan" : "Hapus", 222, 11, 82, () => { var k = Config.Cur; if (gg.Ignored) k.SteamOff.Remove(gg.Id); else if (gg.Steam) k.SteamOff.Add(gg.Id); else k.Games.Remove(gg.Exe); Config.Save(); BeginInvoke((Action)Games); }, false, 32); y += 62;
        }
        gList.ResumeLayout();
    }
    void ToggleGame() { if (gameBusy) return; bool on = !GameMode.Active; autoStarted = false; manualOff = !on; SetGame(on, null); }
    void SetGame(bool on, string game)
    {
        if (gameBusy) return; gameBusy = true; Perf.Step = "SetGame"; gBtn.Enabled = bGame.Enabled = false; gBtn.Text = bGame.Text = on ? "Menyiapkan..." : "Mengembalikan...";
        if (on) ImpactBefore(); Perf.SetBusy(on ? "mode_game_nyala" : "mode_game_mati");
        if (on) Bg(() => { var r = Perf.Time("mode_game_nyala", GameMode.Start); if (GameMode.CanBoost) GameMode.Running(true); return r; }, r => { gameBusy = false; GameUi(); gLog.Text = string.Join("\n", r); if (game != null) Balon(2500, "Mode Game aktif", game + " terdeteksi.", ToolTipIcon.Info); }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
        else Bg(() => Perf.Time("mode_game_mati", GameMode.Stop, v => v), ok => { gameBusy = false; GameUi(); gLog.Text = ok ? "Semua sudah dikembalikan seperti semula." : "Sebagian tidak bisa dikembalikan sekarang. Restart PC akan memulihkan layanan yang tersisa."; }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
    }
    void GameUi()
    {
        Perf.SetBusy(""); bool a = GameMode.Active; gBtn.Enabled = bGame.Enabled = true; gBtn.Text = bGame.Text = a ? "Matikan" : "Nyalakan"; gState.Text = a ? "Mode Game aktif" : "Mode Game mati"; gState.ForeColor = a ? Ui.Good : Ui.Text;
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
        Ui.Button(p, "Kembalikan semua", 258, 580, 170, () => { try { int n = Tweaks.RestoreAll(); Ui.Info(this, n == 0 ? "Tidak ada setelan yang diubah oleh aplikasi ini." : n + " setelan dikembalikan ke nilai aslinya."); } catch (Exception x) { Ui.Info(this, x.Message); } refresh(); }, false, 42);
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
        Ui.Button(p, "Lisensi MIT", 28, 580, 130, () => { using (var d = new NotesForm("Lisensi MIT", AppInfo.LicenseText)) d.ShowDialog(this); }, false, 42);
        Ui.Button(p, "Halaman GitHub", 168, 580, 160, () => Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"https://github.com/" + AppInfo.Repo + "\"")), false, 42);
    }
    void AutoUpdate()
    {
        var c = Config.Cur; if (c.LastSeen != AppInfo.Version) { bool upd = c.LastSeen != ""; c.LastSeen = AppInfo.Version; Config.Save(); if (upd) { Go(6); uState.Text = "Berhasil diperbarui ke versi " + AppInfo.Version + "."; } }
        var today = DateTime.Today.ToString("yyyy-MM-dd"); if (!c.AutoUpdate || c.LastCheck == today) return; Check(false);
    }
    void Check(bool manual)
    {
        if (updBusy) return; updBusy = true; uCheck.Enabled = false; uState.ForeColor = Ui.Muted; uState.Text = "Memeriksa versi terbaru...";
        Bg(() => Perf.Time("cek_pembaruan", () => Updater.Latest()), r =>
        {
            updBusy = false; uCheck.Enabled = true; Config.Cur.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Config.Save(); found = Updater.Newer(r) ? r : null; uInstall.Visible = found != null;
            if (r == null) uState.Text = "Belum ada rilis di GitHub."; else if (found == null) { uState.ForeColor = Ui.Good; uState.Text = "Anda sudah memakai versi terbaru."; }
            else
            {
                uState.ForeColor = Ui.Accent; uState.Text = "Versi " + r.Version + " tersedia (" + Sys.Size(r.Size) + ")."; nav[6].Text = "Pembaruan (1)";
                if (!Visible) { if (Config.Cur.SkipVersion != r.Version) Balon(4000, AppInfo.Name, "Versi " + r.Version + " tersedia di menu Pembaruan.", ToolTipIcon.Info); }
                else if (manual || Config.Cur.SkipVersion != r.Version) using (var d = new NotesForm("Versi " + r.Version + " tersedia", r.Notes == "" ? "Tidak ada catatan untuk rilis ini." : r.Notes, "Unduh dan pasang", "Nanti saja")) if (d.ShowDialog(this) == DialogResult.OK) Install(); else { Config.Cur.SkipVersion = r.Version; Config.Save(); }
            }
        }, x => { updBusy = false; uCheck.Enabled = true; uState.ForeColor = manual ? Ui.Bad : Ui.Muted; uState.Text = x.Message; });
    }
    void Install()
    {
        if (found == null || updBusy) return; if (tuneBusy) { Ui.Info(this, "Tunggu perawatan selesai dulu."); return; }
        updBusy = true; uCheck.Enabled = uInstall.Enabled = false; uBar.Visible = true; uBar.Value = 0; uState.ForeColor = Ui.Muted; uState.Text = "Mengunduh..."; Go(6); var r = found;
        // Installer berjalan diam-diam, menunggu aplikasi ini tertutup, lalu membukanya lagi
        Bg(() => Perf.Time("unduh_pembaruan", () => Updater.Download(r, pc => Post(() => { uBar.Value = pc; uState.Text = "Mengunduh " + pc + "%"; }))), f => { Process.Start(new ProcessStartInfo(f, "--pasang --buka --diam") { UseShellExecute = false }); quit = true; Close(); },
            x => { updBusy = false; uCheck.Enabled = uInstall.Enabled = true; uBar.Visible = false; uState.ForeColor = Ui.Bad; uState.Text = x.Message; });
    }

    // ---------- Pengaturan
    void Options(Panel p)
    {
        var k = Config.Cur; int y = 78;
        Opt(p, 28, ref y, "Lepas cache RAM otomatis saat pemakaian tinggi", k.AutoRam, v => k.AutoRam = v);
        Ui.Lbl(p, "Mulai membersihkan pada", 86, y + 4, 180, 24, 10, false, Ui.Muted);
        var num = Ui.At(new NumericUpDown { Minimum = 50, Maximum = 95, Increment = 5, Value = k.AutoRamPercent, BackColor = Ui.Card, ForeColor = Ui.Text, BorderStyle = BorderStyle.FixedSingle, Font = Ui.F(10), AccessibleName = "Batas persen RAM" }, 268, y, 64, 28); num.ValueChanged += (s, e) => { k.AutoRamPercent = (int)num.Value; Config.Save(); }; p.Controls.Add(num);
        Ui.Lbl(p, "% RAM terpakai, paling sering sekali per 10 menit", 340, y + 4, 370, 24, 10, false, Ui.Muted); y += 48;
        Opt(p, 28, ref y, "Tombol X menyembunyikan aplikasi ke dekat jam", k.CloseToTray, v => k.CloseToTray = v);
        Opt(p, 28, ref y, "Periksa pembaruan di GitHub sekali sehari", k.AutoUpdate, v => k.AutoUpdate = v);
        Toggle self = null; Opt(p, 28, ref y, "Mulai bersama Windows (tersembunyi di dekat jam)", false, v => { if (self == null || !self.Enabled) return; self.Enabled = false; Bg(() => { Startup.SelfSet(v); return true; }, _ => self.Enabled = true, x => { self.Checked = !v; self.Enabled = true; Ui.Info(this, x.Message); }); }, false);
        var tg = p.Controls.OfType<Toggle>().Last(); tg.Enabled = false; Bg(() => Startup.SelfOn, on => { tg.Checked = on; tg.Enabled = true; self = tg; });
        y += 16; Ui.Lbl(p, "Tentang pembersihan RAM", 28, y, 600, 26, 11.5, true);
        Ui.Lbl(p, "Windows sengaja memakai RAM kosong sebagai cache supaya aplikasi terbuka lebih cepat, jadi RAM yang penuh cache bukan masalah. Pembersihan paling berguna tepat sebelum membuka game berat atau saat RAM hampir habis. Melakukannya terus-menerus justru membuat aplikasi terasa lambat karena harus memuat ulang data.", 28, y + 30, 660, 96, 10, false, Ui.Muted);
        Ui.Button(p, "Buka catatan aktivitas", 28, 580, 190, () => { if (File.Exists(Log.FilePath)) Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + Log.FilePath + "\""); else Ui.Info(this, "Belum ada catatan."); }, false, 42);
    }
}
