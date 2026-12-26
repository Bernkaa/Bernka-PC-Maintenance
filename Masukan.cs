// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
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
    static string Fmt(double v, string f = "0") { return v.ToString(f, new System.Globalization.CultureInfo("id-ID")); }

    void PerfPage(Panel p)
    {
        pInfo = Ui.Lbl(p, "", 28, 64, 684, 24, 10, false, Ui.Muted);
        var c = Ui.CardAt(p, 28, 98, 684, 236); Ui.Lbl(c, "Dampak Mode Game pada FPS", 20, 14, 400, 26, 12, true);
        int[] x = { 20, 200, 320, 440 }; var hd = new[] { "Game", "Tanpa", "Dengan", "Hasil" }; for (int i = 0; i < 4; i++) Ui.Lbl(c, hd[i], x[i], 46, (i < 3 ? x[i + 1] - x[i] : 220) - 6, 20, 9, false, Ui.Muted);
        pGames = Ui.At(new ScrollPanel { AutoScroll = true, BackColor = Ui.Card }, 12, 68, 660, 156); Ui.Dark(pGames); c.Controls.Add(pGames);
        var k = Ui.CardAt(p, 28, 346, 684, 126); Ui.Lbl(k, "Keandalan 30 hari", 20, 14, 400, 26, 12, true); pStat = new Label[8]; var st = new[] { "Aplikasi berjalan", "Berhenti mendadak", "Fitur gagal", "Beban aplikasi ini" };
        for (int i = 0; i < 4; i++) { Ui.Lbl(k, st[i], 20 + i * 164, 48, 160, 18, 9, false, Ui.Muted); pStat[i] = Ui.Lbl(k, "", 20 + i * 164, 66, 160, 26, 12, true); pStat[i + 4] = Ui.Lbl(k, "", 20 + i * 164, 94, 160, 20, 9, false, Ui.Muted); }
        int y = 484; var g = Config.Cur; Opt(p, 28, ref y, "Catat performa di PC ini (tidak dikirim otomatis)", g.PerfLog, v => { g.PerfLog = v; if (!v) System.Threading.ThreadPool.QueueUserWorkItem(_ => Tracker.Stop()); });
        Opt(p, 28, ref y, "Ukur dampak otomatis saat bermain dengan Mode Game", g.AutoMeasure, v => g.AutoMeasure = v);
        Ui.Button(p, "Kirim masukan", 28, 580, 170, Feedback, true, 42); Ui.Button(p, "Ukur ulang", 208, 580, 120, () => { if (!Ui.Ask(this, "Hasil ukur sekarang disembunyikan, dan tiap game diukur lagi saat dimainkan berikutnya.\n\nLanjutkan?")) return; Config.Cur.MeasureAfter = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"); Config.Save(); LoadPerf(); }, false, 42); Ui.Button(p, "Buka folder log", 338, 580, 150, () => Process.Start(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + Config.Dir + "\""), false, 42);
    }
    void LoadPerf()
    {
        pInfo.Text = "Membaca log...";
        Bg(() => { var l = Perf.Read(30); return new KeyValuePair<List<Perf.Impact>, Dictionary<string, object>>(Perf.Impacts(l), Perf.Summary(l, 30)); }, r => ShowPerf(r.Key, r.Value), x => pInfo.Text = x.Message);
    }
    public void ShowPerf(List<Perf.Impact> im, Dictionary<string, object> s)
    {
        foreach (Control c in pGames.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0;
        pInfo.Text = Tracker.Status != "" ? Tracker.Status : Tracker.Current != null ? "Sedang mencatat " + Tracker.Current + "." : "Cukup nyalakan Mode Game lalu bermain. Sekitar 7 menit kemudian hasilnya muncul di sini.";
        if (im.Count == 0) Ui.Lbl(pGames, "Belum ada hasil. Nyalakan Mode Game, lalu mainkan game di daftar selama sekitar 7 menit. Aplikasi menjeda Mode Game dua kali, masing-masing sekitar 1 menit, untuk mengukur FPS tanpa Mode Game. FPS terbaca untuk game DirectX, belum untuk Vulkan dan OpenGL.", 8, 6, 620, 90, 10, false, Ui.Muted);
        foreach (var i in im)
        {
            Func<Perf.Side, string> f = v => v == null ? "-" : Fmt(v.Fps) + " FPS\n1% low " + Fmt(v.Low1); var a = Ui.Lbl(pGames, i.Game, 8, y + 2, 172, 38, 10, true); a.AutoEllipsis = true; Ui.Lbl(pGames, f(i.Off), 188, y + 2, 116, 40, 9.5); Ui.Lbl(pGames, f(i.On), 308, y + 2, 116, 40, 9.5);
            var col = i.Verdict == "lebih_baik" ? Ui.Good : i.Verdict == "lebih_buruk" ? Ui.Bad : Ui.Muted; Ui.Lbl(pGames, (i.Delta != null && i.Verdict != "kurang_data" ? (i.Delta > 0 ? "+" : "") + Fmt(i.Delta.Value, "0.0") + "%  " : "") + i.Text, 428, y + 2, 206, 40, 9.5, false, col); y += 48;
        }
        var self = s["diri"] as Dictionary<string, object>; var ops = (Dictionary<string, object>[])s["kerja"]; int fail = (int)ops.Sum(o => Perf.N(o, "gagal")), all = (int)ops.Sum(o => Perf.N(o, "n")), crash = (int)Perf.N(s, "berhenti_mendadak"); var err = ((Dictionary<string, object>[])s["galat"]).Length;
        pStat[0].Text = Fmt(Perf.N(s, "jam_jalan"), "0.#") + " jam"; pStat[4].Text = Perf.N(s, "sesi") + " kali dibuka"; pStat[1].Text = crash + " kali"; pStat[1].ForeColor = crash > 0 ? Ui.Bad : Ui.Text; pStat[5].Text = Perf.N(s, "macet") + " kali tampilan macet";
        pStat[2].Text = fail + " dari " + all; pStat[2].ForeColor = fail > 0 ? Ui.Warn : Ui.Text; pStat[6].Text = err + " jenis error"; pStat[3].Text = self == null ? "Belum ada" : Fmt(Perf.N(self, "cpu_median"), "0.0#") + "% prosesor"; pStat[7].Text = self == null ? "diukur tiap 10 menit" : Fmt(Perf.N(self, "ram_mb_median")) + " MB RAM";
    }
    void Feedback()
    {
        pInfo.Text = "Menyiapkan laporan..."; var dr = lastDrives;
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
    readonly TextBox view; readonly ComboBox kind; readonly Toggle games; readonly Dictionary<string, object> full, anon; Label info;
    static readonly string[] Kinds = { "Masalah atau error", "Performa atau Mode Game", "Kesehatan drive", "Saran fitur" };
    public FeedbackForm(Dictionary<string, object> withGames, Dictionary<string, object> without)
    {
        full = withGames; anon = without; Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ClientSize = new Size(Ui.S(620), Ui.S(560)); Ui.DarkTitle(this);
        Ui.Lbl(this, "Kirim masukan", 24, 16, 560, 34, 15, true); Ui.Lbl(this, "Ini seluruh isi laporan. Tidak ada yang terkirim sampai Anda sendiri menempel dan mengirimnya di GitHub, dan isinya akan bisa dilihat publik.", 24, 52, 572, 42, 9.5, false, Ui.Muted);
        kind = Ui.At(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Ui.Card, ForeColor = Ui.Text, Font = Ui.F(10), AccessibleName = "Jenis masukan" }, 24, 102, 260, 30); kind.Items.AddRange(Kinds); kind.SelectedIndex = 0; Controls.Add(kind);
        games = Ui.At(new Toggle { Checked = Config.Cur.ShareGames, AccessibleName = "Sertakan nama game" }, 306, 100, 50, 30); games.CheckedChanged += (s, e) => { Config.Cur.ShareGames = games.Checked; Config.Save(); Fill(); }; Controls.Add(games); Ui.Lbl(this, "Sertakan nama game", 362, 105, 230, 22);
        view = Ui.Reader(this, "", 24, 144, 572, 300); view.Font = new Font("Consolas", Ui.F(9).Size, FontStyle.Regular, GraphicsUnit.Pixel); info = Ui.Lbl(this, "", 24, 454, 572, 38, 9.5, false, Ui.Muted); Fill();
        AcceptButton = Ui.Button(this, "Salin dan buka GitHub", 396, 502, 200, Send, true, 40); Ui.Button(this, "Simpan file log", 238, 502, 148, SaveLog, false, 40); CancelButton = Ui.Button(this, "Tutup", 24, 502, 100, () => DialogResult = DialogResult.Cancel, false, 40);
        info.Text = "Nama pengguna, nama PC, folder pribadi, dan nomor seri drive tidak disertakan.";
    }
    Dictionary<string, object> Cur { get { return games.Checked ? full : anon; } }
    void Fill() { view.Text = Perf.Scrub(Perf.Pretty(Cur)).Replace("\n", "\r\n"); view.Select(0, 0); }
    public static string Url(int kind) { return "https://github.com/" + AppInfo.Repo + "/issues/new?template=masukan.yml&versi=" + Uri.EscapeDataString(AppInfo.Version) + "&jenis=" + Uri.EscapeDataString(Kinds[kind]); }
    void Send()
    {
        try { Clipboard.SetDataObject(view.Text, true, 5, 100); } catch (Exception e) { info.ForeColor = Ui.Bad; info.Text = "Laporan tidak bisa disalin: " + e.Message; return; }
        Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + Url(kind.SelectedIndex) + "\"")); info.ForeColor = Ui.Good; info.Text = "Laporan sudah disalin. Di halaman GitHub, tulis masalahnya, lalu tekan Ctrl+V di kolom Laporan aplikasi.";
    }
    void SaveLog()
    {
        try { var f = Perf.SaveZip(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Cur, 30, games.Checked); Process.Start(Path.Combine(Sys.WinDir, "explorer.exe"), "/select,\"" + f + "\""); info.ForeColor = Ui.Good; info.Text = "Disimpan di Desktop: " + Path.GetFileName(f) + ". Seret file ini ke halaman GitHub bila diminta."; }
        catch (Exception e) { info.ForeColor = Ui.Bad; info.Text = "File log tidak bisa disimpan: " + e.Message; }
    }
}
