// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Main_
{
    Label pInfo; Panel pGames; Label[] pStat; List<Drive> lastDrives = new List<Drive>(); Dictionary<string, object> snap; int snapDue; readonly Queue<int> cpuQ = new Queue<int>();
    static string Fmt(double v, string f = "0") { return v.ToString(f, Bahasa.Budaya); }

    void PerfPage(Panel p)
    {
        pInfo = Ui.Lbl(p, "", 33, 76, 740, 22, 10, false, Ui.Muted); pGames = Ui.Scroll(p, 32, 108, 784, 366);
        var g = Config.Cur; var c = Ui.Group(p, 32, 490, 760); int y = 0; Ui.Switch(c, ref y, 56, Tr("Ukur sendiri saat bermain"), Tr("Mode Game dijeda tiga kali sekitar 1 menit untuk membandingkan FPS."), g.AutoMeasure, v => { g.AutoMeasure = v; Config.Save(); });
        Ui.Switch(c, ref y, 56, Tr("Catat performa di PC ini"), Tr("Tidak ada yang dikirim otomatis."), g.PerfLog, v => { g.PerfLog = v; Config.Save(); if (!v) System.Threading.ThreadPool.QueueUserWorkItem(_ => Tracker.Stop()); });
        Ui.Button(p, Tr("Ukur ulang"), 32, 618, 130, () => { if (!Ui.Ask(this, Tr("Hasil ukur sekarang disembunyikan, dan tiap game diukur lagi saat dimainkan berikutnya."), Tr("Ukur ulang"))) return; Config.Cur.Ringan.Clear(); Config.Cur.MeasureAfter = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"); Config.Save(); LoadPerf(); }, false, 42);
    }
    void ReportPage(Panel p)
    {
        Ui.Lbl(p, Tr("Keandalan aplikasi ini dalam 30 hari"), 34, 92, 500, 26, 11.5, true); var k = Ui.CardAt(p, 32, 122, 760, 112); pStat = new Label[8]; var st = new[] { Tr("Berjalan"), Tr("Berhenti mendadak"), Tr("Gagal bekerja"), Tr("Beban ke PC") };
        for (int i = 0; i < 4; i++) { Ui.Lbl(k, st[i], 24 + i * 180, 18, 172, 18, 9, false, Ui.Muted); pStat[i] = Ui.Lbl(k, "", 23 + i * 180, 38, 172, 28, 13, true); pStat[i + 4] = Ui.Lbl(k, "", 24 + i * 180, 70, 172, 20, 9, false, Ui.Muted); }
        Ui.Lbl(p, Tr("Ada masalah atau saran?"), 34, 258, 500, 26, 11.5, true); var c = Ui.CardAt(p, 32, 288, 760, 126); Ui.Lbl(c, Tr("Laporan berisi data performa dan jenis perangkat PC, tanpa nama, folder pribadi, atau nomor seri. Anda melihat seluruh isinya dulu, lalu mengirimnya sendiri lewat GitHub."), 24, 18, 712, 44, 10, false, Ui.Muted);
        Ui.Button(c, Tr("Kirim masukan"), 24, 68, 160, Feedback, true, 42); Ui.Button(c, Tr("Buka folder catatan"), 194, 68, 170, () => Process.Start(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + Config.Dir + "\""), false, 42);
    }
    void LoadPerf()
    {
        pInfo.Text = Tr("Membaca log...");
        Bg(() => { var l = Perf.Read(30); return new KeyValuePair<List<Perf.Impact>, Dictionary<string, object>>(Perf.Impacts(l), Perf.Summary(l, 30)); }, r => ShowPerf(r.Key, r.Value), x => pInfo.Text = x.Message);
    }
    public void ShowPerf(List<Perf.Impact> im, Dictionary<string, object> s)
    {
        foreach (Control c in pGames.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
        pInfo.Text = Tracker.Status != "" ? Tracker.Status : Tracker.Current != null ? Tr("Sedang mencatat ") + Tracker.Current + "." : Tr("Apakah Mode Game membuat game Anda lebih lancar?");
        if (im.Count == 0)
        {
            var c = Ui.CardAt(pGames, 0, 0, 760, 150); Ui.Lbl(c, Tr("Belum ada hasil"), 24, 20, 600, 32, 15, true); Ui.Lbl(c, Tr("Mainkan game di daftar selama sekitar 7 menit dengan Mode Game menyala. Setelah itu FPS dengan dan tanpa Mode Game muncul di sini.\nYang terbaca adalah game DirectX. Game Vulkan dan OpenGL belum bisa."), 25, 56, 690, 80, 10, false, Ui.Muted);
        }
        foreach (var i in im)
        {
            bool lim = i.Limit != ""; var c = Ui.CardAt(pGames, 0, y, 760, lim ? 152 : 124); if (lim) Ui.Lbl(c, i.Limit, 24, 114, 712, 24, 9.5).AutoEllipsis = true; double top = Math.Max(1, Math.Max(i.Off == null ? 0 : i.Off.Fps, i.On == null ? 0 : i.On.Fps)); Ui.Lbl(c, i.Game, 24, 16, 320, 28, 13, true).AutoEllipsis = true;
            var h = Ui.Lbl(c, (i.Delta != null && i.Verdict != "kurang_data" ? (i.Delta > 0 ? "+" : "") + Fmt(i.Delta.Value, "0.0") + "%  " : "") + (i.Verdict == "kurang_data" ? Tr("Belum cukup data") : i.Text), 350, 18, 386, 24, 10, true, i.Verdict == "lebih_baik" ? Ui.Good : i.Verdict == "lebih_buruk" ? Ui.Bad : Ui.Muted); h.TextAlign = ContentAlignment.TopRight; h.AutoEllipsis = true;
            for (int q = 0; q < 2; q++) { var v = q == 0 ? i.Off : i.On; int yy = 54 + q * 28; Ui.Lbl(c, q == 0 ? Tr("Tanpa") : Tr("Dengan"), 24, yy, 64, 22, 9.5, false, Ui.Muted); var b = Ui.At(new Meter { Tone = q == 0 ? 1 : 0, Value = v == null ? 0 : (int)(v.Fps * 100 / top) }, 92, yy + 5, 330, 10); c.Controls.Add(b); Ui.Lbl(c, v == null ? Tr("Belum diukur") : Fmt(v.Fps) + " FPS", 436, yy, 100, 22, 10, true); if (v != null) Ui.Lbl(c, Tr("saat terberat ") + Fmt(v.Low1) + " FPS", 540, yy + 1, 184, 20, 9, false, Ui.Muted); } y += lim ? 164 : 136;
        }
        var self = s["diri"] as Dictionary<string, object>; var ops = (Dictionary<string, object>[])s["kerja"]; int fail = (int)ops.Sum(o => Perf.N(o, "gagal")), all = (int)ops.Sum(o => Perf.N(o, "n")), crash = (int)Perf.N(s, "berhenti_mendadak"); var err = ((Dictionary<string, object>[])s["galat"]).Length;
        pStat[0].Text = Jml(Fmt(Perf.N(s, "jam_jalan"), "0.#"), " jam"); pStat[4].Text = Jml(Perf.N(s, "sesi"), " kali dibuka"); pStat[1].Text = Jml(crash, " kali"); pStat[1].ForeColor = crash > 0 ? Ui.Bad : Ui.Text; pStat[5].Text = Jml(Perf.N(s, "macet"), " kali tampilan macet");
        pStat[2].Text = fail + Tr(" dari ") + all; pStat[2].ForeColor = fail > 0 ? Ui.Warn : Ui.Text; pStat[6].Text = Jml(err, " jenis error"); pStat[3].Text = self == null ? Tr("Belum ada") : Fmt(Perf.N(self, "cpu_median"), "0.0#") + Tr("% prosesor"); pStat[7].Text = self == null ? Tr("diukur tiap 10 menit") : Fmt(Perf.N(self, "ram_mb_median")) + " MB RAM";
    }
    void Feedback()
    {
        pInfo.Text = Tr("Menyiapkan laporan..."); var dr = lastDrives;
        Bg(() => new[] { Perf.Report(30, true, dr), Perf.Report(30, false, dr) }, r => { LoadPerf(); using (var d = new FeedbackForm(r[0], r[1])) d.ShowDialog(this); });
    }

    // Potret sebelum Mode Game, dibandingkan sekitar 30 detik setelahnya
    static int ProcCount() { var a = Process.GetProcesses(); foreach (var x in a) x.Dispose(); return a.Length; }
    double CpuAvg() { return cpuQ.Count == 0 ? 0 : Math.Round(cpuQ.Average(), 1); }
    void ImpactBefore() { var m = Ram.Read(); snap = Perf.R("ram", (int)(m.Used >> 20), "proses", ProcCount(), "cpu", CpuAvg()); snapDue = 0; }
    void ImpactTick(int cp)
    {
        cpuQ.Enqueue(cp); while (cpuQ.Count > 8) cpuQ.Dequeue(); if (snap == null || !GameMode.Active || gameBusy) return; if (++snapDue < 15) return;
        var m = Ram.Read(); var a = snap; snap = null; Perf.Write("dampak", Perf.R("ram_mb", (int)(m.Used >> 20) - (int)Perf.N(a, "ram"), "proses", ProcCount() - (int)Perf.N(a, "proses"), "cpu", Math.Round(CpuAvg() - Perf.N(a, "cpu"), 1), "game_jalan", Tracker.Current != null));
    }
}

class FeedbackForm : Form
{
    readonly TextBox view; int kind; readonly Toggle games; readonly Dictionary<string, object> full, anon; Label info;
    static readonly string[] Kinds = { "Masalah atau error", "Performa atau Mode Game", "Kesehatan drive", "Saran fitur" };
    public FeedbackForm(Dictionary<string, object> withGames, Dictionary<string, object> without)
    {
        full = withGames; anon = without; Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(620), Ui.S(560)); Ui.DarkTitle(this);
        Ui.Lbl(this, Tr("Kirim masukan"), 24, 16, 560, 34, 15, true); Ui.Lbl(this, Tr("Ini seluruh isi laporan. Tidak ada yang terkirim sampai Anda sendiri menempel dan mengirimnya di GitHub, dan isinya akan bisa dilihat publik."), 24, 52, 572, 42, 9.5, false, Ui.Muted);
        Ui.Choice(this, 326, 100, Edisi.Toko ? new[] { Tr("Masalah"), Tr("Performa"), Tr("Saran") } : new[] { Tr("Masalah"), Tr("Performa"), "Drive", Tr("Saran") }, 0, i => kind = Edisi.Toko && i == 2 ? 3 : i); games = Ui.At(new Toggle { Checked = Config.Cur.ShareGames, AccessibleName = Tr("Sertakan nama game") }, 350, 103, 50, 30); games.CheckedChanged += (s, e) => { Config.Cur.ShareGames = games.Checked; Config.Save(); Fill(); }; Controls.Add(games); Ui.Lbl(this, Tr("Sertakan nama game"), 406, 108, 190, 22);
        view = Ui.Reader(this, "", 24, 144, 572, 300); view.Font = new Font("Consolas", Ui.F(9).Size, FontStyle.Regular, GraphicsUnit.Pixel); info = Ui.Lbl(this, "", 24, 454, 572, 38, 9.5, false, Ui.Muted); Fill();
        AcceptButton = Ui.Button(this, Tr("Salin dan buka GitHub"), 396, 502, 200, Send, true, 40); Ui.Button(this, Tr("Simpan file log"), 238, 502, 148, SaveLog, false, 40); CancelButton = Ui.Button(this, Tr("Tutup"), 24, 502, 100, () => DialogResult = DialogResult.Cancel, false, 40);
        info.Text = Tr("Nama pengguna, nama PC, folder pribadi, dan nomor seri drive tidak disertakan.");
    }
    Dictionary<string, object> Cur { get { return games.Checked ? full : anon; } }
    void Fill() { view.Text = Perf.Scrub(Perf.Pretty(Cur)).Replace("\n", "\r\n"); view.Select(0, 0); }
    public static string Url(int kind) { return "https://github.com/" + AppInfo.Repo + "/issues/new?template=masukan.yml&versi=" + Uri.EscapeDataString(AppInfo.Version) + "&jenis=" + Uri.EscapeDataString(Kinds[kind]); }
    void Send()
    {
        try { Clipboard.SetDataObject(view.Text, true, 5, 100); } catch (Exception e) { info.ForeColor = Ui.Bad; info.Text = Tr("Laporan tidak bisa disalin: ") + e.Message; return; }
        Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + Url(kind) + "\"")); info.ForeColor = Ui.Good; info.Text = Tr("Laporan sudah disalin. Di halaman GitHub, tulis masalahnya, lalu tekan Ctrl+V di kolom Laporan aplikasi.");
    }
    void SaveLog()
    {
        try { var f = Perf.SaveZip(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Cur, 30, games.Checked); Process.Start(Path.Combine(Sys.WinDir, "explorer.exe"), "/select,\"" + f + "\""); info.ForeColor = Ui.Good; info.Text = Tr("Disimpan di Desktop: ") + Path.GetFileName(f) + Tr(". Seret file ini ke halaman GitHub bila diminta."); }
        catch (Exception e) { info.ForeColor = Ui.Bad; info.Text = Tr("File log tidak bisa disimpan: ") + e.Message; }
    }
}
