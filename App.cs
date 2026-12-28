// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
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
#if STORE
    const string Akhiran = ".Store";   // boleh berjalan berdampingan dengan edisi GitHub
#else
    const string Akhiran = "";
#endif
    public const string CloseEvent = "BernkaPC.Tutup" + Akhiran;
    [STAThread]
    static int Main(string[] args)
    {
#if TEST
        if (args.Length > 1 && args[0] == "--selftest") return Edisi.Toko ? args.Contains("--paket") ? SelfTest.RunPaket(args[1]) : SelfTest.RunToko(args[1]) : SelfTest.Run(args[1]);
#endif
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Ui.Init(Main_.W, Main_.H); Ui.Apply(Ui.WantDark());
        try
        {
            if (Edisi.Toko) args = args.Where(x => x == "--tray" || x == "--tunggu").ToArray();   // dipasang dan dihapus oleh Windows
            if (args.Contains("--hapus")) return Setup.Uninstall(args.Contains("--diam"));
            if (args.Contains("--pasang")) { Setup.Install(args.Contains("--desktop")); if (args.Contains("--buka")) Setup.Launch(args.Contains("--tray")); return 0; }
        }
        catch (Exception e)
        {
            Log.Write(e.ToString()); if (args.Contains("--pasang") && args.Contains("--buka") && File.Exists(Setup.Target)) try { Setup.Launch(args.Contains("--tray")); } catch (Exception x) { Log.Write(x.Message); }   // pembaruan gagal: versi lama dibuka lagi
            if (!args.Contains("--diam")) MessageBox.Show(e.Message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1;
        }
        if (!Edisi.Toko && Setup.IsSetupFile) { do { SetupForm.Ulang = false; Application.Run(new SetupForm()); } while (SetupForm.Ulang); return 0; }
        bool mine; using (var mx = new Mutex(true, "BernkaPC.Satu" + Akhiran, out mine)) using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, "BernkaPC.Tampilkan" + Akhiran)) using (var close = new EventWaitHandle(false, EventResetMode.AutoReset, CloseEvent))
        {
            // Dibuka ulang untuk berganti bahasa: menunggu yang lama selesai menutup
            if (!mine && args.Contains("--tunggu")) try { mine = mx.WaitOne(20000); } catch (AbandonedMutexException) { mine = true; }
            if (!mine) { show.Set(); return 0; }
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { var x = e.ExceptionObject as Exception; if (x != null) { Log.Write(x.ToString()); Perf.Fault("crash", x); } };
            Application.ThreadException += (s, e) => { Log.Write(e.Exception.ToString()); Perf.Fault("tampilan", e.Exception); MessageBox.Show(Tr("Terjadi kesalahan: ") + e.Exception.Message + Tr("\n\nRinciannya dicatat di ") + Log.FilePath, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); };
            var f = new Main_(args.Contains("--tray"), show, close); if (args.Contains("--tunggu")) f.Go(8);
            Application.Run(f); GC.KeepAlive(mx); return 0;
        }
    }
}

partial class Main_ : Form
{
    public const int W = 1040, H = 680;
    readonly Panel[] pages; readonly Btn[] nav; readonly NotifyIcon tray; readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 2000 };
    bool hidden, quit, forced, ramBusy, tuneBusy, gameBusy, updBusy, autoStarted, watching; int gone; DateTime lastAuto = DateTime.MinValue;
    // Beranda
    Label ramBig, ramSub, ramResult, tuneInfo, gameInfo, cpu, disk; Label ramTop; Label driveInfo, dInfo; Panel dList; Btn dCheck; bool dBusy; volatile bool dStop; Btn bRam, bGame, bTune;
    // Perawatan
    List<CleanTask> tasks; readonly Dictionary<string, Label> tState = new Dictionary<string, Label>(); readonly List<Toggle> tTog = new List<Toggle>(); Btn bRun, bScan; Label runInfo; volatile bool cancel;
    // Mode Game
    Label gState, gLog; Btn gBtn; Panel gList;
    Panel sList; Label sInfo; bool sLoaded;
    Label uState; Btn uCheck, uInstall; Meter uBar; Release found;

    public Main_(bool startHidden, EventWaitHandle show, EventWaitHandle close)
    {
        Latar.OnUi = true; Thread.CurrentThread.Priority = ThreadPriority.Highest;   // tampilan jarang bekerja, tetapi harus tetap merespons saat game memenuhi prosesor
        hidden = startHidden; Text = AppInfo.Name; BackColor = Ui.Bg; ForeColor = Ui.Text; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(Ui.S(W), Ui.S(H)); Font = Ui.F(10); Ui.DarkTitle(this);
        try { Icon = Icon.ExtractAssociatedIcon(Sys.Exe); } catch { }
        var h = Handle;   // hasil pekerjaan latar hanya bisa diterima setelah handle ada
        var side = Ui.At(new Panel { BackColor = Ui.Side }, 0, 0, 216, H);
        Ui.Lbl(side, "Bernka", 24, 24, 170, 34, 18, true); Ui.Lbl(side, "PC Utility", 25, 57, 170, 20, 9, false, Ui.Muted);
        // Nomor halaman tetap; menu hanya menampilkan tujuh tujuan. Halaman yang satu urusan digabung dengan pilihan di kanan atas.
        var title = new[] { "", Tr("Rapikan PC"), Tr("Kesehatan drive"), "Game", "Windows", "Windows", Tr("Pengaturan"), "Game", Tr("Pengaturan"), Sebutan("Dynamic Island Mode"), Tr("Pengaturan"), "Defragment", "Game" };
        var names = new[] { Tr("Beranda"), Tr("Rapikan PC"), "Game", Tr("Kesehatan drive"), "Defragment", Sebutan(Edisi.Toko ? "Dynamic Island Mode" : "Dynamic Island"), "Windows", Tr("Pengaturan") }; var first = new[] { 0, 1, 3, 2, 11, 9, 4, 8 }; var icon = new[] { "\uE80F", "\uE90F", "\uE7FC", "\uEDA2", "\uE80A", "\uE7F4", "\uE770", "\uE713" };
        if (Edisi.Toko) { var ada = new[] { 0, 1, 2, 3, 5, 6, 7 }; names = ada.Select(x => names[x]).ToArray(); first = ada.Select(x => first[x]).ToArray(); icon = ada.Select(x => icon[x]).ToArray(); } tujuan = first;
        pages = new Panel[title.Length]; nav = new Btn[names.Length];
        for (int i = 0; i < names.Length; i++) { int n = first[i]; nav[i] = Ui.Button(side, names[i], 14, 104 + i * 48, 188, () => Go(n), false, 44); nav[i].Nav = true; nav[i].Icon = icon[i]; nav[i].Font = Ui.F(10.5); }
        for (int i = 0; i < title.Length; i++) { pages[i] = Ui.At(new Panel { BackColor = Ui.Bg, Visible = false }, 216, 0, W - 216, H); Controls.Add(pages[i]); if (i > 0) Ui.Lbl(pages[i], title[i], 31, 26, 400, 42, 21, true); }
        foreach (var g in tabs) foreach (var n in g) { var gg = g; Ui.Choice(pages[n], 792, 30, g.Select(x => tabName[x]).ToArray(), Array.IndexOf(g, n), i => Go(gg[i])); }
        verLbl = Ui.Lbl(side, Tr("Versi ") + AppInfo.Version, 26, H - 42, 170, 20, 9, false, Ui.Muted); if (!Edisi.Toko) { verLbl.Cursor = Cursors.Hand; verLbl.Click += (s, e) => Go(6); } Controls.Add(side);
        Home(pages[0]); Care(pages[1]); DrivePage(pages[2]); Game(pages[3]); if (Edisi.Toko) AlatPage(pages[4]); else { Settings(pages[4]); StartupPage(pages[5]); } Update_(pages[6]); PerfPage(pages[7]); Options(pages[8]); IslandPage(pages[9]); ReportPage(pages[10]); DefragPage(pages[11]); BoostPage(pages[12]); IslandUi(); Go(0);
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += ThemeChanged;

        var menu = new ContextMenuStrip(); menu.Items.Add(Tr("Buka aplikasi"), null, (s, e) => ShowMe()); menu.Items.Add(Tr("Rapikan PC"), null, (s, e) => { ShowMe(); Tune(); }); menu.Items.Add(Tr("Bersihkan RAM"), null, (s, e) => CleanRam(true)); menu.Items.Add(Tr("Mode Game nyala/mati"), null, (s, e) => ToggleGame()); menu.Items.Add(Tr("Dynamic Island nyala/mati"), null, (s, e) => { if (!PixelPerch.Installed) { ShowMe(); Go(0); } ToggleIsland(); }); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add(Tr("Keluar"), null, (s, e) => { quit = true; Close(); });
        tray = new NotifyIcon { Icon = Icon, Text = AppInfo.Name, ContextMenuStrip = menu, Visible = true }; tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowMe(); };
        var th = new Thread(() => { var w = new WaitHandle[] { show, close }; while (WaitHandle.WaitAny(w) == 0) Post(ShowMe); Post(() => { quit = forced = true; foreach (var o in OwnedForms) o.Close(); Close(); }); }) { IsBackground = true }; th.Start();
        double ms = 0; try { using (var me = Process.GetCurrentProcess()) ms = (DateTime.Now - me.StartTime).TotalMilliseconds; } catch { } Perf.Begin(ms);
        tick.Tick += (s, e) => Tick(); GC.KeepAlive(h); tick.Start(); Tick(); Perf.Watch();
        // Mode Game tersisa dari sesi yang mati mendadak
        if (GameMode.Active) Bg(() => GameMode.Stop(), ok => { GameUi(); Balon(4000, AppInfo.Name, Tr("Mode Game dari sesi sebelumnya sudah dimatikan dan dikembalikan."), ToolTipIcon.Info); });
        GameUi(); LoadSteam(); LoadDrives(); AutoUpdate();
        // Mesin Dynamic Island ikut diperbarui, dan PixelPerch dari versi lama digantikan
        if (Config.Cur.IslandAsked && PixelPerch.Supported && PixelPerch.Installed && Sys.OtherLoginUser() == null) { islBusy = true; islStep = Tr("Menyiapkan..."); Bg(() => { PixelPerch.Ensure(); PixelPerch.SyncLang(); return 0; }, _ => { islBusy = false; IslandUi(); }, x => { islBusy = false; IslandUi(); Log.Write("Dynamic Island: " + x); }); }
    }
    protected override void SetVisibleCore(bool v) { if (hidden) { v = false; } base.SetVisibleCore(v); }
    void ShowMe() { hidden = false; Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
    // Halaman yang satu urusan, dan nama pilihannya
    static readonly int[][] tabs = Edisi.Toko ? new[] { new[] { 3, 12 }, new[] { 8, 10 } } : new[] { new[] { 3, 12, 7 }, new[] { 4, 5 }, new[] { 8, 6, 10 } }; static Dictionary<int, string> tabName { get { return new Dictionary<int, string> { { 3, Tr("Mode Game") }, { 12, Tr("Naikkan FPS") }, { 7, Tr("Hasil FPS") }, { 4, Tr("Setelan") }, { 5, Tr("Saat dinyalakan") }, { 8, Tr("Umum") }, { 6, Tr("Pembaruan") }, { 10, Tr("Laporan") } }; } }
    static readonly int[] indukOf = { 0, 1, 2, 3, 4, 4, 8, 3, 8, 9, 8, 11, 3 }; readonly int[] tujuan; Label verLbl; bool scanned;
    void ThemeChanged(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e) { if (e.Category == Microsoft.Win32.UserPreferenceCategory.General) Post(() => Ui.Retheme(this, Ui.WantDark())); }
    public void Go(int n)
    {
        for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == n; for (int i = 0; i < nav.Length; i++) { nav[i].Selected = tujuan[i] == indukOf[n]; nav[i].Invalidate(); }
        if (n == 5 && !sLoaded) LoadStartup(); if (n == 11 && Created && !fLoaded && !GameMode.Active) LoadVols(); if (n == 9 || n == 0) IslandUi(); if (n == 12 && Created) LoadBoost(); if ((n == 7 || n == 10) && Created) LoadPerf(); if (n == 1 && Created && !scanned && !GameMode.Active) { scanned = true; Scan(); }
    }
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
            if (!Config.Cur.TrayHint) { Config.Cur.TrayHint = true; Config.Save(); Balon(6000, AppInfo.Name, Tr("Aplikasi tetap berjalan di dekat jam. Klik ikonnya untuk membuka, atau klik kanan lalu Keluar untuk menutup."), ToolTipIcon.Info); }
            return;
        }
        if (e.CloseReason == CloseReason.UserClosing && tuneBusy && !forced && !Ui.Ask(this, Tr("PC masih dirapikan. Tetap keluar?"), Tr("Keluar"))) { e.Cancel = true; quit = false; return; }
        if (e.CloseReason == CloseReason.UserClosing && Defrag.Busy && !forced && !Ui.Ask(this, Tr("Drive masih dirapikan. Hentikan lalu keluar?"), Tr("Hentikan dan keluar"))) { e.Cancel = true; quit = false; return; }
        if (Defrag.Busy) { quit = true; Defrag.Stop(); var tunggu = Stopwatch.StartNew(); while (Defrag.Busy && tunggu.ElapsedMilliseconds < 8000) Thread.Sleep(50); }
        tick.Stop(); Perf.Unwatch(); Latar.Drain(5000); Latar.OnUi = false; if (GameMode.Active) { Cursor = Cursors.WaitCursor; try { GameMode.Stop(); } catch (Exception x) { Log.Write(x.ToString()); } }
        Kaca.Stop(); Muat.Stop(); Tracker.Stop(); Perf.End(e.CloseReason == CloseReason.WindowsShutDown ? "windows" : forced ? "pembaruan" : "pengguna");
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= ThemeChanged; tray.Visible = false; tray.Dispose(); base.OnFormClosing(e);
    }

    void TuneUi() { var c = Config.Cur; tuneInfo.Text = c.LastTune == "" ? Tr("Belum pernah dirapikan dengan aplikasi ini.") : Tr("Terakhir dirapikan ") + c.LastTune + ", " + Sys.Size(c.LastFreed) + Tr(" dibersihkan."); }

    int n_; void Tick() { Perf.Step = "tick"; Tick_(); Perf.Step = ""; }
    void Tick_()
    {
        var m = Ram.Read(); int cp = Ram.Cpu();
        if (Visible && (pages[0].Visible || pages[9].Visible)) IslandUi(); if (n_ > 0 && !Edisi.Toko) FirstIsland(); if (!Edisi.Toko && PixelPerch.Old) Kaca.Want(Config.Cur.DockGlass);
        if (Visible && pages[0].Visible || n_ == 0)
        {
            ramBig.Text = Sys.Size(m.Used) + Tr(" dipakai"); ramSub.Text = Tr("dari total ") + Sys.Size(m.Total); ring.Mem = m; HelloUi(m.Percent);
            cpu.Text = n_ > 0 ? cp + "%" : ""; if (n_ > 0) cpuM.Value = cp;
            if (n_ % 3 == 0)
            {
                Bg(() => { var d = new DriveInfo(Sys.WinDir.Substring(0, 1)); return new[] { d.AvailableFreeSpace, d.TotalSize }; }, v => { disk.Text = Sys.Size(v[0]) + Tr(" kosong"); freePct = (int)(v[0] * 100 / Math.Max(1, v[1])); diskM.Value = 100 - freePct; }, x => { });
                Bg(() => Ram.Top(3), l => ramTop.Text = l.Count == 0 ? "" : Tr("Paling banyak memakai RAM: ") + string.Join(", ", l.Select(x => x.Key + " " + Sys.Size(x.Value))), x => { });
            }
        }
        n_++; Perf.Beat(); ImpactTick(cp);
        var c = Config.Cur;
        if (c.AutoRam && m.Percent >= c.AutoRamPercent && !ramBusy && !tuneBusy && DateTime.UtcNow - lastAuto > TimeSpan.FromMinutes(10)) { lastAuto = DateTime.UtcNow; CleanRam(false, true); }
        if (n_ % 900 == 0 && c.LastDrive != "" && c.LastDrive != DateTime.Today.ToString("yyyy-MM-dd") && !GameMode.Active) LoadDrives();
        if (c.AutoUpdate && Perf.Clock > nextCheck && !tuneBusy && !GameMode.Active && (!Visible || c.AutoInstall)) { nextCheck = Perf.Clock + 10800; Check(false); }   // tiap 3 jam, juga saat berhari-hari di tray
        if (n_ % 15 == 0) AutoInstall();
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
                else { var res = Tracker.TakeResult(); if (res != null) { var ln = res.Split('\n'); Balon(10000, Tr("Hasil ukur ") + ln[0], ln[1], ToolTipIcon.Info); if (pages[7].Visible) LoadPerf(); } manualOff = false; if (GameMode.Active && autoStarted && ++gone >= 3) { gone = 0; autoStarted = false; SetGame(false, null); } }
            }, x => watching = false);
        }
    }
    int full; bool crowded, manualOff, hasGames; string testShown = "", loadShown = "";
    // Kemajuan pengukuran, supaya jelas kenapa Mode Game sempat dijeda
    void ShowTest()
    {
        var q = Muat.Status; if (q != loadShown && GameMode.Active && !gameBusy && Tracker.Status == "") { loadShown = q; if (q != "") gLog.Text = gameInfo.Text = q; } else if (!GameMode.Active) loadShown = "";
        var s = Tracker.Status; if (s == testShown) return; testShown = s; var t = s != "" ? s : Tracker.HasResult ? Tr("Pengukuran selesai. Hasilnya ada di Game, Hasil FPS.") : Tr("Belum ada hasil: game kurang lama dimainkan, atau FPS-nya tidak terbaca (Vulkan, OpenGL)."); if (GameMode.Active && !gameBusy) gLog.Text = gameInfo.Text = t; pInfo.Text = t;
    }
    void CleanRam(bool balloon, bool auto = false)
    {
        if (ramBusy) return; ramBusy = true; bRam.Enabled = false; bRam.Text = Tr("Membersihkan..."); bool light = auto || GameMode.Active;   // saat bermain atau berjalan sendiri, jangan ganggu aplikasi yang terbuka
        Bg(() => Perf.Time("ram", () => light ? Ram.Light() : Ram.Clean(), x => x.CacheOk), r => { ramBusy = false; bRam.Enabled = true; bRam.Text = Tr("Bersihkan RAM"); ramResult.Text = r.Text; Tick(); if (balloon) Balon(3000, AppInfo.Name, r.Text, ToolTipIcon.Info); }, x => { ramBusy = false; bRam.Enabled = true; bRam.Text = Tr("Bersihkan RAM"); ramResult.Text = x.Message; });
    }

    // ---------- Rapikan PC
    Meter runBar;
    void Care(Panel p)
    {
        var top = Ui.CardAt(p, 32, 88, 760, 112); runInfo = Ui.Lbl(top, Tr("Pilih yang ingin dirapikan"), 24, 20, 440, 32, 15, true); Ui.Lbl(top, Tr("File pribadi, kata sandi, dan cache shader game tidak disentuh."), 25, 54, 440, 20, 9.5, false, Ui.Muted); runBar = Ui.At(new Meter(), 25, 84, 440, 8); runBar.Visible = false; top.Controls.Add(runBar);
        bRun = Ui.Button(top, Tr("Rapikan sekarang"), 562, 34, 174, () => { if (tuneBusy) { cancel = true; bRun.Enabled = false; bRun.Text = Tr("Menghentikan..."); } else Tune(); }, true, 44); bScan = Ui.Button(top, Tr("Hitung"), 478, 34, 76, Scan, false, 44);
        var l = Ui.Scroll(p, 32, 212, 784, 456); tasks = Cleaner.All(); int gy = 0;
        foreach (var part in new[] { true, false })
        {
            Ui.Lbl(l, part ? Tr("Aman dijalankan kapan saja") : Tr("Jalankan bila perlu"), 2, gy, 500, 24, 11, true); var g = Ui.Group(l, 0, gy + 30, 760); int y = 0;
            foreach (var t in tasks.Where(x => x.Default == part))
            {
                var tt = t; int at = y; tTog.Add(Ui.Switch(g, ref y, 64, t.Title, t.Note, t.On, v => { tt.On = v; Config.Save(); }, 270)); tState[t.Id] = Ui.Lbl(g, "", 500, at + 8, 178, 48, 9, false, Ui.Muted); tState[t.Id].TextAlign = ContentAlignment.MiddleRight;
            }
            gy += 30 + y + 20;
        }
    }
    void Scan()
    {
        if (tuneBusy) return; bScan.Enabled = bRun.Enabled = bTune.Enabled = false; runInfo.Text = Tr("Menghitung...");
        Bg(() => { long sum = 0; foreach (var t in tasks.Where(x => x.Measure != null)) { var tt = t; long n = t.Measure(); if (t.On) sum += n; Post(() => State(tt, n < 1 << 20 ? Tr("Bersih") : Sys.Size(n), n < 1 << 20 ? Ui.Muted : Ui.Text)); } return sum; },
            s => { bScan.Enabled = bRun.Enabled = bTune.Enabled = true; runInfo.Text = s < 1 << 20 ? Tr("Sudah rapi, hampir tidak ada sampah") : Sys.Size(s) + Tr(" bisa dibersihkan"); }, x => { bScan.Enabled = bRun.Enabled = bTune.Enabled = true; runInfo.Text = x.Message; });
    }
    void State(CleanTask t, string s, Color c) { tState[t.Id].ForeColor = c; tState[t.Id].Text = s; }
    void Tune()
    {
        if (tuneBusy) return; var run = tasks.Where(t => t.On).ToList(); Go(1); if (run.Count == 0) { runInfo.Text = Tr("Belum ada yang dipilih"); return; }
        if (run.Any(t => t.Id == "bin") && !Ui.Ask(this, Tr("Isi Recycle Bin akan dihapus permanen dan tidak bisa dikembalikan.\n\nTetap rapikan PC?"), Tr("Rapikan"))) return;
        tuneBusy = true; cancel = false; bScan.Enabled = bTune.Enabled = false; bRun.Text = Tr("Hentikan"); runBar.Value = 0; runBar.Visible = true; foreach (var t in tTog) t.Enabled = false; foreach (var t in run) State(t, Tr("Menunggu"), Ui.Muted);
        Bg(() =>
        {
            long sum = 0; int i = 0;
            foreach (var t in run)
            {
                var tt = t; int no = ++i; if (cancel) { Post(() => State(tt, Tr("Dibatalkan"), Ui.Muted)); continue; }
                Post(() => { State(tt, Tr("Berjalan..."), Ui.Accent); runInfo.Text = tt.Title; runBar.Value = (no - 1) * 100 / run.Count; }); t.Freed = 0;
                try { Perf.SetBusy("perawatan_" + t.Id); var s = Perf.Time("perawatan_" + t.Id, () => tt.Run(() => cancel), v => !v.StartsWith(Tr("Tidak berhasil"))); Log.Write("Perawatan " + t.Id + ": " + s); Post(() => State(tt, s, Ui.Good)); } catch (Exception e) { Log.Write("Perawatan " + t.Id + ": " + e); Post(() => State(tt, Tr("Gagal: ") + e.Message, Ui.Bad)); }
                sum += t.Freed; Perf.SetBusy("");
            }
            return sum;
        }, sum =>
        {
            tuneBusy = false; bScan.Enabled = bTune.Enabled = bRun.Enabled = true; bRun.Text = Tr("Rapikan sekarang"); runBar.Visible = false; foreach (var t in tTog) t.Enabled = true;
            var c = Config.Cur; c.LastTune = DateTime.Now.ToString(Tr("d MMMM yyyy, HH.mm"), Bahasa.Budaya); c.LastFreed = sum; c.TotalFreed += sum; Config.Save(); TuneUi();
            runInfo.Text = (cancel ? Tr("Dihentikan, ") : Tr("Selesai, ")) + Sys.Size(sum) + Tr(" dibersihkan"); if (!Visible) Balon(3000, AppInfo.Name, runInfo.Text, ToolTipIcon.Info);
        });
    }

    // ---------- Kesehatan Drive
    void DrivePage(Panel p)
    {
        dCheck = Ui.Button(p, Tr("Periksa ulang"), 652, 30, 140, LoadDrives, false, 38); dInfo = Ui.Lbl(p, Tr("Membaca drive..."), 33, 70, 740, 22, 10, false, Ui.Muted); dList = Ui.Scroll(p, 32, 104, 784, 528);
        Ui.Lbl(p, Tr("Drive bisa rusak tanpa tanda apa pun, jadi tetap cadangkan data penting."), 33, 644, 740, 22, 9.5, false, Ui.Muted);
    }
    static Color Tint(Health h) { return h == Health.Good ? Ui.Good : h == Health.Watch ? Ui.Warn : h == Health.Bad ? Ui.Bad : Ui.Muted; }
    void LoadDrives()
    {
        if (dBusy) return; dBusy = true; dCheck.Enabled = false; dInfo.Text = Tr("Membaca drive...");
        Bg(() => { var l = Perf.Time("baca_drive", Disks.All); return new KeyValuePair<List<Drive>, List<string>>(l, Disks.Compare(l)); }, r =>
        {
            dBusy = false; dCheck.Enabled = true; Config.Cur.LastDrive = DateTime.Today.ToString("yyyy-MM-dd"); Config.Save(); lastDrives = r.Key; ShowDrives(r.Key); if (r.Value.Count > 0) Balon(8000, Tr("Kesehatan drive"), string.Join("\n", r.Value), ToolTipIcon.Warning);
        }, x => { dBusy = false; dCheck.Enabled = true; dInfo.Text = Tr("Drive tidak bisa dibaca: ") + x.Message; });
    }
    public void ShowDrives(List<Drive> l)
    {
        foreach (Control c in dList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
        dInfo.Text = l.Count == 0 ? Tr("Tidak ada drive yang bisa dibaca.") : Jml(l.Count, " drive diperiksa pada ") + DateTime.Now.ToString(Tr("HH.mm")) + "."; var worst = l.Count == 0 ? Health.Unknown : l.Max(x => x.Status);
        driveInfo.ForeColor = worst >= Health.Watch ? Tint(worst) : Ui.Text; driveBad = l.Count(x => x.Status == Health.Watch || x.Status == Health.Bad); driveInfo.Text = (worst == Health.Watch || worst == Health.Bad ? Jml(l.Count(x => x.Status >= Health.Watch), " perlu perhatian") : Disks.StatusText(worst)) + (l.Any(x => x.Percent != null) ? " (" + l.Min(x => x.Percent ?? 100) + "%)" : "");
        foreach (var d in l)
        {
            if (d.Percent == null && Edisi.Toko)
            {
                // Tanpa data rinci: hanya penilaian Windows, tanpa angka persen yang tidak ada dasarnya
                var r = Ui.CardAt(dList, 0, y, 760, 126); Ui.Lbl(r, d.Model == "" ? "Drive " + d.Number : d.Model, 24, 18, 480, 28, 13, true).AutoEllipsis = true; Ui.Lbl(r, Disks.StatusText(d.Status), 532, 18, 204, 28, 13, true, Tint(d.Status)).TextAlign = ContentAlignment.TopRight;
                Ui.Lbl(r, d.Kind + (d.Bus != "" && !d.Nvme ? " " + d.Bus : "") + ", " + Disks.Big(d.Size) + (d.Letters == "" ? "" : ", " + d.Letters), 24, 46, 712, 20, 9.5, false, Ui.Muted); Ui.Lbl(r, string.Join(" ", d.Reasons.Concat(d.Infos)), 24, 72, 712, 42, 10).AutoEllipsis = true; y += 138; continue;
            }
            var dd = d; var st = Disks.Stats(d).Take(8).ToList(); int rows = (st.Count + 3) / 4, h = 158 + rows * 50 + 56; var c = Ui.CardAt(dList, 0, y, 760, h);
            var m = Ui.Lbl(c, d.Model == "" ? "Drive " + d.Number : d.Model, 24, 18, 480, 28, 13, true); m.AutoEllipsis = true; var s = Ui.Lbl(c, Disks.StatusText(d.Status), 532, 18, 204, 28, 13, true, Tint(d.Status)); s.TextAlign = ContentAlignment.TopRight;
            Ui.Lbl(c, d.Kind + (d.Bus != "" && !d.Nvme ? " " + d.Bus : "") + ", " + Disks.Big(d.Size) + (d.Letters == "" ? "" : ", " + d.Letters), 24, 46, 712, 20, 9.5, false, Ui.Muted); Ui.Lbl(c, string.Join(" ", d.Reasons.Concat(d.Infos)), 24, 70, 712, 38, 10).AutoEllipsis = true;
            Ui.Lbl(c, d.Percent == null ? "-" : d.Percent + "%", 24, 110, 84, 34, 18, true, Tint(d.Status)); c.Controls.Add(Ui.At(new HealthBar(d.Percent, d.Status), 112, 116, 624, 12)); Ui.Lbl(c, d.HealthFrom, 111, 132, 612, 20, 9, false, Ui.Muted).AutoEllipsis = true;
            for (int i = 0; i < st.Count; i++) { int x = 24 + i % 4 * 178, yy = 164 + i / 4 * 50; Ui.Lbl(c, st[i][0], x, yy, 172, 18, 9, false, Ui.Muted); Ui.Lbl(c, st[i][1], x, yy + 18, 172, 24, 11, true); }
            int by = h - 50; Ui.Button(c, Tr("Rincian"), 24, by, 100, () => { using (var f = new NotesForm(dd.Model, Disks.Report(dd))) f.ShowDialog(this); }, false, 34); var res = Ui.Lbl(c, "", 250, by + 1, 476, 36, 9, false, Ui.Muted); Btn t = null; if (!Edisi.Toko) t = Ui.Button(c, Tr("Uji baca"), 134, by, 100, () => TestDrive(dd, t, res), false, 34); y += h + 12;
        }
    }
    // Edisi Store tidak mengubah setelan Windows sendiri, tetapi mengantar ke alat bawaannya
    void AlatPage(Panel p)
    {
        Ui.Lbl(p, Tr("Alat bawaan Windows yang berguna untuk PC dan game. Perubahannya dilakukan di Windows."), 33, 76, 740, 22, 10, false, Ui.Muted); var g = Ui.Group(p, 32, 112, 760); int y = 0;
        var isi = new[] { Tr("Aplikasi saat startup"), Tr("Matikan yang tidak perlu supaya Windows lebih cepat siap."), "ms-settings:startupapps", Tr("Optimalkan drive"), Tr("Defragment hard disk dan TRIM SSD. Windows meminta izin administrator."), Path.Combine(Environment.SystemDirectory, "dfrgui.exe"), Tr("Mode Game Windows"), Tr("Bawaan Windows, bisa menyala bersama Mode Game aplikasi ini."), "ms-settings:gaming-gamemode",
            Tr("Rekaman Xbox Game Bar"), Tr("Matikan perekaman di latar bila FPS turun."), "ms-settings:gaming-gamedvr", Tr("Setelan grafis"), Tr("Pilih kartu grafis untuk tiap game, dan penjadwalan GPU."), "ms-settings:display-advancedgraphics", Tr("Penyimpanan"), Tr("Lihat isi drive dan nyalakan Storage Sense."), "ms-settings:storagesense", Tr("Efek visual"), Tr("Matikan animasi dan transparansi agar terasa lebih ringan."), PixelPerch.Old ? "ms-settings:easeofaccess-display" : "ms-settings:easeofaccess-visualeffects", "Windows Update", Tr("Pastikan Windows dan driver terbaru."), "ms-settings:windowsupdate" };
        for (int i = 0; i < isi.Length; i += 3) { var tuju = isi[i + 2]; int at = y; Ui.Row(g, ref y, 62, isi[i], isi[i + 1], 140); Ui.Button(g, Tr("Buka"), 636, at + 13, 100, () => Diagnosa.Buka(tuju), false, 36).AccessibleName = Tr("Buka") + " " + isi[i]; }
    }
    void TestDrive(Drive d, Btn b, Label res)
    {
        if (dBusy) { dStop = true; return; } if (d.Status == Health.Bad && !Ui.Ask(this, Tr("Drive ini berisiko rusak. Cadangkan data penting dulu, karena membaca seluruh drive menambah bebannya.\n\nTetap uji sekarang?"), Tr("Uji sekarang"))) return;
        dBusy = true; dStop = false; dCheck.Enabled = false; b.Text = Tr("Hentikan"); res.ForeColor = Ui.Muted; res.Text = Tr("Membaca..."); Action end = () => { dBusy = false; dCheck.Enabled = true; b.Text = Tr("Uji baca"); };
        Bg(() => Disks.ReadTest(d, 1000, pc => Post(() => { if (!res.IsDisposed) res.Text = Tr("Membaca contoh di seluruh drive: ") + pc + "%"; }), () => dStop), r =>
        {
            end(); Log.Write("Uji baca " + d.Model + ": " + r.Done + Tr(" titik, ") + r.Errors + Tr(" error, ") + r.Slow + Tr(" lambat")); res.ForeColor = r.Errors > 0 ? Ui.Bad : r.Slow > 0 ? Ui.Warn : Ui.Good;
            res.Text = (r.Cancelled ? Tr("Dihentikan. ") : "") + (r.Errors > 0 ? r.Errors + Tr(" dari ") + r.Done + Tr(" titik gagal dibaca. Segera cadangkan data.") : r.Done + Tr(" titik terbaca tanpa error") + (r.Slow > 0 ? ", " + r.Slow + Tr(" titik sangat lambat (di atas 1 detik).") : Tr(", rata-rata ") + r.Avg.ToString("0.0", Bahasa.Budaya) + Tr(" ms per MB. Ini uji contoh, bukan seluruh isi drive.")));
        }, x => { end(); res.ForeColor = Ui.Bad; res.Text = x.Message; });
    }

    // ---------- Mode Game
    void Game(Panel p)
    {
        var c = Ui.CardAt(p, 32, 88, 760, 104); gState = Ui.Lbl(c, "", 24, 16, 500, 32, 15, true); gLog = Ui.Lbl(c, "", 25, 48, 520, 50, 9.5, false, Ui.Muted); gBtn = Ui.Button(c, Tr("Nyalakan"), 586, 30, 150, ToggleGame, true, 44);
        var k = Config.Cur; Ui.Lbl(p, Tr("Saat Mode Game menyala"), 34, 208, 340, 26, 11.5, true); var g = Ui.Group(p, 32, 238, 372); int y = 0;
        Ui.Switch(g, ref y, 48, Tr("Tenaga penuh"), Tr("Memakai paket daya High performance."), k.GamePower, v => { k.GamePower = v; Config.Save(); }); if (!Edisi.Toko) Ui.Switch(g, ref y, 48, Tr("Jeda pekerjaan latar"), Tr("Pengindeks pencarian dan telemetri Windows."), k.GameServices, v => { k.GameServices = v; Config.Save(); });
        Ui.Switch(g, ref y, 48, Tr("Tenangkan aplikasi lain"), Tr("Browser dan lainnya mengalah pada game."), k.GameQuiet, v => { k.GameQuiet = v; Config.Save(); if (!v) Bg(() => { Tenang.Restore(); return 0; }, _ => { }); });
        Ui.Switch(g, ref y, 48, Tr("Dahulukan game"), Tr("Game mendapat giliran prosesor lebih dulu."), k.GamePriority, v => { k.GamePriority = v; Config.Save(); }); if (!Edisi.Toko) Ui.Switch(g, ref y, 48, Tr("Lepas cache RAM lama"), Tr("Hanya bila RAM kosong hampir habis."), k.GameRam, v => { k.GameRam = v; Config.Save(); });
        if (!Edisi.Toko) Ui.Switch(g, ref y, 48, Tr("Siapkan file game di RAM"), Tr("Senjata dan inventory lebih cepat muncul."), k.Preload, v => { k.Preload = v; Config.Save(); }); int at = y; closeNote = Ui.Row(g, ref y, 48, Tr("Tutup aplikasi lain"), CloseText(), 110).Parent.Controls.OfType<Label>().Last();
        Ui.Button(g, Tr("Pilih"), 274, at + 7, 74, () =>
        {
            var open = new SortedSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in Process.GetProcesses()) using (x) try { if (x.MainWindowHandle != IntPtr.Zero && x.MainWindowTitle != "" && !new[] { "explorer", "BernkaPC", "BernkaIsland", "pixelperch", "ApplicationFrameHost", "SystemSettings", "TextInputHost", "ShellExperienceHost" }.Contains(x.ProcessName, StringComparer.OrdinalIgnoreCase)) open.Add(x.ProcessName); } catch { }
            foreach (var x in k.CloseApps) open.Add(x);
            if (open.Count == 0) { Ui.Info(this, Tr("Buka dulu aplikasi yang ingin ditutup saat bermain, lalu coba lagi.")); return; }
            using (var d = new PickForm(Tr("Tutup saat bermain"), Tr("Aplikasi diminta menutup dengan cara biasa, jadi dokumen yang belum disimpan tetap ditanyakan."), open.ToList(), new HashSet<string>(k.CloseApps, StringComparer.OrdinalIgnoreCase))) if (d.ShowDialog(this) == DialogResult.OK) { k.CloseApps = d.Picked; Config.Save(); closeNote.Text = CloseText(); }
        }, false, 34);
        Ui.Lbl(p, Tr("Semua kembali seperti semula saat Mode Game dimatikan atau aplikasi ini ditutup."), 34, Edisi.Toko ? 442 : 586, 368, 40, 9.5, false, Ui.Muted);
        gTitle = Ui.Lbl(p, Tr("Daftar game"), 422, 208, 340, 26, 11.5, true); gList = Ui.Scroll(p, 420, 238, 396, 270); var a = Ui.Group(p, 420, 518, 372); y = 0;
        Ui.Switch(a, ref y, 46, Tr("Nyala sendiri saat game dibuka"), null, k.AutoGame, v => { k.AutoGame = v; Config.Save(); }); Ui.Switch(a, ref y, 46, Tr("Masukkan game Steam otomatis"), null, k.SteamGames, v => { k.SteamGames = v; Config.Save(); if (v) LoadSteam(); BeginInvoke((Action)Games); });
        Ui.Button(p, Tr("Tambah game"), 420, 622, 150, () =>
        {
            using (var d = new OpenFileDialog { Filter = Tr("Program (*.exe)|*.exe"), Title = Tr("Pilih file .exe game"), Multiselect = true }) if (d.ShowDialog(this) == DialogResult.OK)
            { foreach (var f in d.FileNames) if (!k.Games.Any(q => Path.GetFileName(q).Equals(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase))) k.Games.Add(f); Config.Save(); Games(); }
        }, false, 38);
        Ui.Button(p, Tr("Pindai Steam"), 580, 622, 130, () => LoadSteam(), false, 38);
        Games();
    }
    Label closeNote;
    Label gTitle; string gShown = null; bool steamBusy;
    void LoadSteam() { if (steamBusy || !Config.Cur.SteamGames) return; steamBusy = true; Bg(() => { GameList.Refresh(); return true; }, _ => { steamBusy = false; Games(); }, x => steamBusy = false); }
    string CloseText() { int n = Config.Cur.CloseApps.Count; return n == 0 ? Tr("Belum ada yang dipilih.") : Jml(n, " aplikasi akan diminta menutup."); }
    void Games()
    {
        var all = GameList.All(); hasGames = all.Any(x => !x.Ignored); int on = all.Count(x => !x.Ignored); gTitle.Text = on == 0 ? Tr("Daftar game") : Tr("Daftar game (") + on + ")";
        var key = string.Join("|", all.Select(x => x.Name + x.Id + x.Ignored)); if (key == gShown) return; gShown = key;   // tidak menggambar ulang bila isinya sama
        gList.SuspendLayout(); foreach (Control c in gList.Controls.Cast<Control>().ToArray()) c.Dispose(); gList.AutoScrollPosition = Point.Empty; int y = 0;
        if (all.Count == 0) Ui.Lbl(gList, Tr("Belum ada game.\n\nGame Steam yang terpasang muncul sendiri di sini. Untuk game lain, klik Tambah game lalu pilih file .exe-nya."), 2, 4, 340, 110, 10, false, Ui.Muted);
        else
        {
            var c = Ui.Group(gList, 0, 0, 372); foreach (var g in all)
            {
                var gg = g; int at = y; Ui.Row(c, ref y, 56, g.Name, g.Ignored ? Tr("Steam, tidak dipakai") : g.Steam ? "Steam" : Tr("Ditambahkan sendiri"), 116, g.Ignored ? Ui.Muted : Ui.Text);
                Ui.Button(c, g.Ignored ? Tr("Pakai") : g.Steam ? Tr("Abaikan") : Tr("Hapus"), 256, at + 11, 92, () => { var k = Config.Cur; if (gg.Ignored) k.SteamOff.Remove(gg.Id); else if (gg.Steam) k.SteamOff.Add(gg.Id); else k.Games.Remove(gg.Exe); Config.Save(); BeginInvoke((Action)Games); }, false, 34);
            }
        }
        gList.ResumeLayout();
    }
    void ToggleGame() { if (gameBusy) return; bool on = !GameMode.Active; autoStarted = false; manualOff = !on; SetGame(on, null); }
    void SetGame(bool on, string game)
    {
        if (gameBusy) return; gameBusy = true; Perf.Step = "SetGame"; gBtn.Enabled = bGame.Enabled = false; gBtn.Text = bGame.Text = on ? Tr("Menyiapkan...") : Tr("Mengembalikan...");
        if (on) ImpactBefore(); Perf.SetBusy(on ? "mode_game_nyala" : "mode_game_mati");
        if (on) Bg(() => { var r = Perf.Time("mode_game_nyala", GameMode.Start); if (GameMode.CanBoost) GameMode.Running(true); return r; }, r => { gameBusy = false; GameUi(); gLog.Text = string.Join("\n", r); if (game != null) Balon(2500, Tr("Mode Game aktif"), game + Tr(" terdeteksi."), ToolTipIcon.Info); }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
        else Bg(() => Perf.Time("mode_game_mati", GameMode.Stop, v => v), ok => { gameBusy = false; GameUi(); gLog.Text = ok ? Tr("Semua sudah dikembalikan seperti semula.") : Tr("Sebagian tidak bisa dikembalikan sekarang. Restart PC akan memulihkan layanan yang tersisa."); }, x => { gameBusy = false; GameUi(); gLog.Text = x.Message; });
    }
    void GameUi()
    {
        Perf.SetBusy(""); bool a = GameMode.Active; gBtn.Enabled = bGame.Enabled = true; gBtn.Text = bGame.Text = a ? Tr("Matikan") : Tr("Nyalakan"); gBtn.Primary = !a; gBtn.Invalidate(); gState.Text = a ? Tr("Mode Game menyala") : Tr("Mode Game mati"); gameState.Text = a ? Tr("Menyala") : Tr("Mati"); gameState.ForeColor = a ? Ui.Good : Ui.Muted; gState.ForeColor = a ? Ui.Good : Ui.Text;
        gameInfo.Text = a ? Tr("PC sedang mendahulukan game.") : Tr("Longgarkan PC selama bermain, lalu kembalikan semuanya setelah selesai."); if (!a) gLog.Text = Tr("Menyala sendiri saat game di daftar dibuka, atau nyalakan sekarang.");
    }

    // ---------- Setelan Windows
    void Settings(Panel p)
    {
        Ui.Lbl(p, Tr("Berlaku sampai Anda mematikannya. Nilai aslinya dicatat, jadi selalu bisa dikembalikan."), 33, 76, 740, 22, 10, false, Ui.Muted);
        var l = Ui.Scroll(p, 32, 108, 784, 496); var all = Tweaks.All(); var tg = new Dictionary<Tweak, Toggle>(); int gy = 0; bool sync = false;
        Action refresh = () => { sync = true; foreach (var x in tg) x.Value.Checked = x.Key.On; sync = false; };
        foreach (var part in new[] { true, false })
        {
            Ui.Lbl(l, part ? Tr("Disarankan") : Tr("Sesuai selera"), 2, gy, 500, 24, 11, true); var c = Ui.Group(l, 0, gy + 30, 760); int y = 0;
            foreach (var t in all.Where(x => x.Available && x.Recommended == part)) { var tt = t; Toggle g = null; g = Ui.Switch(c, ref y, 66, t.Title, t.Note, t.On, v => { if (sync) return; try { if (v) tt.Apply(); else tt.Revert(); } catch (Exception x) { Ui.Info(this, Tr("Setelan ini tidak bisa diubah: ") + x.Message); } refresh(); }); tg[t] = g; }
            gy += 30 + y + 20;
        }
        Ui.Button(p, Tr("Terapkan yang disarankan"), 32, 618, 220, () => { try { foreach (var t in tg.Keys.Where(x => x.Recommended)) t.Apply(); } catch (Exception x) { Ui.Info(this, x.Message); } refresh(); }, true, 42);
        Ui.Button(p, Tr("Kembalikan semua"), 262, 618, 170, () => { try { int n = Tweaks.RestoreAll(); Ui.Info(this, n == 0 ? Tr("Tidak ada setelan yang diubah oleh aplikasi ini.") : Jml(n, " setelan dikembalikan ke nilai aslinya.")); } catch (Exception x) { Ui.Info(this, x.Message); } refresh(); }, false, 42);
    }

    // ---------- Startup
    void StartupPage(Panel p)
    {
        sInfo = Ui.Lbl(p, "", 33, 76, 740, 22, 10, false, Ui.Muted); sList = Ui.Scroll(p, 32, 108, 784, 496); Ui.Button(p, Tr("Muat ulang"), 32, 618, 130, LoadStartup, false, 42);
        Ui.Lbl(p, Tr("Makin sedikit yang menyala, makin cepat Windows siap dipakai. Aplikasinya tidak dihapus dan tetap bisa dibuka sendiri."), 180, 620, 600, 40, 9.5, false, Ui.Muted);
    }
    void LoadStartup()
    {
        sLoaded = true; sInfo.Text = Tr("Membaca daftar...");
        Bg(Startup.List, l =>
        {
            foreach (Control c in sList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
            Action info = () => sInfo.Text = l.Count == 0 ? Tr("Tidak ada aplikasi yang ikut terbuka saat Windows dinyalakan.") : l.Count(i => i.Enabled) + Tr(" dari ") + l.Count + Tr(" aplikasi ikut terbuka saat Windows dinyalakan."); info();
            if (l.Count == 0) return; var c2 = Ui.Group(sList, 0, 0, 760);
            foreach (var i in l) { var ii = i; Toggle g = null; g = Ui.Switch(c2, ref y, 60, i.Name, i.Desc, i.Enabled, v => { if (v == ii.Enabled) return; try { ii.Enabled = v; } catch (Exception x) { Ui.Info(this, Tr("Tidak bisa diubah: ") + x.Message); g.Checked = ii.Enabled; } info(); }); }
        }, x => sInfo.Text = x.Message);
    }

    // ---------- Pembaruan
    Toggle autoT;
    void Update_(Panel p)
    {
        var c = Ui.CardAt(p, 32, 88, 760, 104); Ui.Lbl(c, Tr("Versi ") + AppInfo.Version, 24, 16, 350, 32, 15, true); uState = Ui.Lbl(c, Tr("Belum diperiksa."), 25, 50, 350, 34, 10, false, Ui.Muted);
        uCheck = Ui.Button(c, Tr("Periksa pembaruan"), 566, 30, 170, () => Check(true), false, 44); uInstall = Ui.Button(c, Tr("Unduh dan pasang"), 386, 30, 170, Install, true, 44); uInstall.Visible = false; uBar = Ui.At(new Meter(), 25, 88, 340, 8); uBar.Visible = false; c.Controls.Add(uBar);
        var g = Ui.Group(p, 32, 204, 760); int y = 0; Ui.Switch(g, ref y, 54, Tr("Pasang pembaruan otomatis"), Tr("Dipasang sendiri saat PC tidak dipakai, dan tidak pernah saat Anda bermain."), Config.Cur.AutoInstall, v => { Config.Cur.AutoInstall = v; if (v && !Config.Cur.AutoUpdate) { Config.Cur.AutoUpdate = true; if (autoT != null) autoT.Checked = true; } Config.Save(); });
        Ui.Lbl(p, Tr("Yang baru"), 34, 278, 300, 26, 11.5, true); Ui.Reader(p, AppInfo.NotesText(), 36, 312, 756, 288);
        Ui.Button(p, Tr("Lisensi"), 32, 618, 110, () => { using (var d = new NotesForm(Tr("Lisensi MIT"), AppInfo.LicenseText)) d.ShowDialog(this); }, false, 42);
        Ui.Button(p, Tr("Halaman GitHub"), 152, 618, 160, () => Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"https://github.com/" + AppInfo.Repo + "\"")), false, 42);
    }
    double nextCheck = Perf.Clock + 600; string siap;
    static readonly double IdleHidden = 60, IdleOpen = 600;
    // Memasang versi baru tanpa bertanya, hanya saat tidak ada yang terganggu: diunduh di latar, lalu dipasang setelah PC tidak disentuh
    void AutoInstall()
    {
        var c = Config.Cur; var r = found; if (r == null || updBusy || !c.AutoUpdate || !c.AutoInstall || !Updater.MayTry(c.AutoTry, r.Version, DateTime.Today)) return;
        if (GameMode.Active || GameList.Running().Count > 0) return;
        if (siap == null)
        {
            updBusy = true; uCheck.Enabled = uInstall.Enabled = false; Bg(() => Perf.Time("unduh_pembaruan", () => { var f = Updater.Download(r, _ => { }); Updater.SameSigner(f); return f; }), f => { updBusy = false; uCheck.Enabled = uInstall.Enabled = true; siap = f; },
                x => { updBusy = false; uCheck.Enabled = uInstall.Enabled = true; c.AutoTry = Updater.NextTry(c.AutoTry, r.Version, DateTime.Today); Config.Save(); uState.ForeColor = Ui.Warn; uState.Text = x.Message; Log.Write("Pembaruan otomatis: " + x.Message); }); return;
        }
        bool open = Visible && WindowState != FormWindowState.Minimized; if (tuneBusy || ramBusy || gameBusy || dBusy || fBusy || islBusy || dockBusy || bBusy || Defrag.Busy || OwnedForms.Any(f => f.Modal) || Sys.IdleSeconds < (open ? IdleOpen : IdleHidden) || Sys.FullScreen) return;
        if (!File.Exists(siap) || Updater.Hash(siap) != r.Sha256) { siap = null; return; }
        c.AutoTry = Updater.NextTry(c.AutoTry, r.Version, DateTime.Today); Config.Save(); Log.Write("Memasang versi " + r.Version + " otomatis"); updBusy = true;
        try { Process.Start(new ProcessStartInfo(siap, "--pasang --buka --diam" + (open ? "" : " --tray")) { UseShellExecute = false }); } catch (Exception x) { updBusy = false; Log.Write("Pembaruan otomatis: " + x.Message); return; }
        quit = forced = true; Close();
    }
    void AutoUpdate()
    {
        var c = Config.Cur; if (c.LastSeen != AppInfo.Version) { bool upd = c.LastSeen != ""; if (upd && Updater.Older(c.LastSeen, "1.6.0")) c.MeasureAfter = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");   // Mode Game berubah, jadi hasil lama tidak berlaku lagi
            c.LastSeen = AppInfo.Version; Config.Save(); if (upd && c.IslandAsked && !Edisi.Toko) { Go(6); uState.Text = Tr("Berhasil diperbarui ke versi ") + AppInfo.Version + "."; if (hidden) Balon(4000, AppInfo.Name, uState.Text, ToolTipIcon.Info); } }
        var today = DateTime.Today.ToString("yyyy-MM-dd"); if (!c.AutoUpdate || c.LastCheck == today) return; Check(false);
    }
    void Check(bool manual)
    {
        if (updBusy) return; updBusy = true; uCheck.Enabled = false; uState.ForeColor = Ui.Muted; uState.Text = Tr("Memeriksa versi terbaru...");
        Bg(() => Perf.Time("cek_pembaruan", () => Updater.Latest()), r =>
        {
            updBusy = false; uCheck.Enabled = true; Config.Cur.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Config.Save(); found = Updater.Newer(r) ? r : null; uInstall.Visible = found != null;
            if (r == null) uState.Text = Tr("Belum ada rilis di GitHub."); else if (found == null) { uState.ForeColor = Ui.Good; uState.Text = Tr("Anda sudah memakai versi terbaru."); }
            else
            {
                uState.ForeColor = Ui.Accent; uState.Text = Tr("Versi ") + r.Version + Tr(" tersedia (") + Sys.Size(r.Size) + ")."; verLbl.Text = Tr("Versi ") + r.Version + Tr(" tersedia"); verLbl.ForeColor = Ui.Accent;
                if (!manual && Config.Cur.AutoInstall && Updater.MayTry(Config.Cur.AutoTry, r.Version, DateTime.Today)) uState.Text = Tr("Versi ") + r.Version + Tr(" akan dipasang sendiri saat PC tidak dipakai.");
                else if (!Visible) { if (Config.Cur.SkipVersion != r.Version) Balon(4000, AppInfo.Name, Tr("Versi ") + r.Version + Tr(" tersedia. Buka Pengaturan, Pembaruan."), ToolTipIcon.Info); }
                else if (manual || Config.Cur.SkipVersion != r.Version) using (var d = new NotesForm(Tr("Versi ") + r.Version + Tr(" tersedia"), r.Notes == "" ? Tr("Tidak ada catatan untuk rilis ini.") : r.Notes, Tr("Unduh dan pasang"), Tr("Nanti saja"))) if (d.ShowDialog(this) == DialogResult.OK) Install(); else { Config.Cur.SkipVersion = r.Version; Config.Save(); }
            }
        }, x => { updBusy = false; uCheck.Enabled = true; uState.ForeColor = manual ? Ui.Bad : Ui.Muted; uState.Text = x.Message; });
    }
    void Install()
    {
        if (found == null || updBusy) return; if (tuneBusy) { Ui.Info(this, Tr("Tunggu sampai PC selesai dirapikan, lalu coba lagi.")); return; }
        updBusy = true; uCheck.Enabled = uInstall.Enabled = false; uBar.Visible = true; uBar.Value = 0; uState.ForeColor = Ui.Muted; uState.Text = Tr("Mengunduh..."); Go(6); var r = found;
        // Installer berjalan diam-diam, menunggu aplikasi ini tertutup, lalu membukanya lagi
        Bg(() => Perf.Time("unduh_pembaruan", () => Updater.Download(r, pc => Post(() => { uBar.Value = pc; uState.Text = Tr("Mengunduh ") + pc + "%"; }))), f => { Process.Start(new ProcessStartInfo(f, "--pasang --buka --diam") { UseShellExecute = false }); quit = true; Close(); },
            x => { updBusy = false; uCheck.Enabled = uInstall.Enabled = true; uBar.Visible = false; uState.ForeColor = Ui.Bad; uState.Text = x.Message; });
    }

    // ---------- Pengaturan
    void SetLang(string l)
    {
        if (Config.Cur.Lang == l) return; Config.Cur.Lang = l; Config.Save();
        if (GameMode.Active || gameBusy || tuneBusy || updBusy || islBusy || Defrag.Busy || dBusy) { Ui.Info(this, Tr("Bahasa tersimpan dan berganti saat aplikasi dibuka lagi.")); return; }
        Latar.Drain(5000); Process.Start(new ProcessStartInfo(Sys.Exe, "--tunggu") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(Sys.Exe) }); quit = forced = true; Close();
    }
    void Options(Panel p)
    {
        var k = Config.Cur; Ui.Lbl(p, Tr("Tampilan"), 34, 92, 400, 26, 11.5, true); var a = Ui.Group(p, 32, 122, 760); int y = 0; Ui.Row(a, ref y, 54, Tr("Tema"), Tr("Ikuti Windows menyesuaikan sendiri saat Windows berganti tema."), 330);
        var th = new[] { "ikut", "terang", "gelap" }; Ui.Choice(a, 740, 9, new[] { Tr("Ikuti Windows"), Tr("Terang"), Tr("Gelap") }, Math.Max(0, Array.IndexOf(th, k.Theme)), i => { k.Theme = th[i]; Config.Save(); Ui.Retheme(this, Ui.WantDark()); });
        // Nama bahasa selalu ditulis dalam bahasanya sendiri, supaya tetap bisa ditemukan
        int by = y; Ui.Row(a, ref y, 54, Bahasa.English ? "Language / Bahasa" : "Bahasa / Language", Tr("Bahasa aplikasi dan Dynamic Island. Aplikasi dibuka ulang sebentar."), 330); Ui.Choice(a, 740, by + 9, new[] { "Indonesia", "English" }, k.Lang == "en" ? 1 : 0, i => SetLang(i == 1 ? "en" : "id"));
        Ui.Lbl(p, Tr("Perilaku"), 34, 244, 400, 26, 11.5, true); var b = Ui.Group(p, 32, 272, 760); y = 0; Toggle self = null;
        if (Edisi.Toko)
        {
            // Windows yang mengatur aplikasi Store saat masuk, jadi pilihannya ada di setelan Windows
            Ui.Row(b, ref y, 54, Tr("Mulai bersama Windows"), Tr("Nyalakan di setelan Windows, supaya Mode Game selalu siap."), 200); Ui.Button(b, Tr("Buka setelan"), 596, 9, 140, () => Diagnosa.Buka("ms-settings:startupapps"), false, 36);
            Ui.Switch(b, ref y, 54, Tr("Tetap berjalan saat ditutup"), Tr("Tombol X menyembunyikan aplikasi ke dekat jam. Untuk keluar, klik kanan ikonnya."), k.CloseToTray, v => { k.CloseToTray = v; Config.Save(); });
            Ui.Switch(b, ref y, 54, Tr("Catat performa di PC ini"), Tr("Tidak ada yang dikirim otomatis."), k.PerfLog, v => { k.PerfLog = v; Config.Save(); if (!v) ThreadPool.QueueUserWorkItem(_ => Tracker.Stop()); });
            Ui.Lbl(p, Tr("Pembaruan datang dari Microsoft Store."), 34, 448, 700, 22, 10, false, Ui.Muted); Catatan(p); return;
        }
        var tg = Ui.Switch(b, ref y, 54, Tr("Mulai bersama Windows"), Tr("Terbuka tersembunyi di dekat jam, supaya Mode Game selalu siap."), false, v => { if (self == null || !self.Enabled) return; self.Enabled = false; Bg(() => { Startup.SelfSet(v); return true; }, _ => self.Enabled = true, x => { self.Checked = !v; self.Enabled = true; Ui.Info(this, x.Message); }); });
        tg.Enabled = false; Bg(() => Startup.SelfOn, on => { tg.Checked = on; tg.Enabled = true; self = tg; });
        Ui.Switch(b, ref y, 54, Tr("Tetap berjalan saat ditutup"), Tr("Tombol X menyembunyikan aplikasi ke dekat jam. Untuk keluar, klik kanan ikonnya."), k.CloseToTray, v => { k.CloseToTray = v; Config.Save(); }); autoT = Ui.Switch(b, ref y, 54, Tr("Periksa pembaruan otomatis"), Tr("Cara memasangnya dipilih di tab Pembaruan."), k.AutoUpdate, v => { k.AutoUpdate = v; Config.Save(); });
        Ui.Lbl(p, "RAM", 34, 448, 400, 26, 11.5, true); var c = Ui.Group(p, 32, 476, 760); y = 0; Ui.Switch(c, ref y, 54, Tr("Lepas cache RAM otomatis"), Tr("Paling sering sekali per 10 menit. Biasanya tidak perlu, karena Windows sudah mengatur RAM sendiri."), k.AutoRam, v => { k.AutoRam = v; Config.Save(); });
        int at = y; Ui.Row(c, ref y, 54, Tr("Mulai saat RAM terpakai"), null, 330); var pct = new[] { 70, 80, 85, 90, 95 }; Ui.Choice(c, 740, at + 9, pct.Select(x => x + "%").ToArray(), Array.IndexOf(pct, k.AutoRamPercent), i => { k.AutoRamPercent = pct[i]; Config.Save(); });
        Catatan(p);
    }
    void Catatan(Panel p)
    {
        Ui.Button(p, Tr("Buka catatan aktivitas"), 32, 618, 190, () => { if (File.Exists(Log.FilePath)) Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + Log.FilePath + "\""); else Ui.Info(this, Tr("Belum ada catatan.")); }, false, 42);
        if (Edisi.Toko) { Ui.Button(p, Tr("Lisensi"), 232, 618, 110, () => { using (var d = new NotesForm(Tr("Lisensi MIT"), AppInfo.LicenseText)) d.ShowDialog(this); }, false, 42); Ui.Button(p, Tr("Kebijakan privasi"), 352, 618, 170, () => Diagnosa.Buka("https://github.com/" + AppInfo.Repo + "/blob/main/PRIVASI.md" + (Bahasa.English ? "#privacy-policy" : "")), false, 42); }
    }
}
