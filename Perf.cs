// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Rec = System.Collections.Generic.Dictionary<string, object>;

// Log performa dan keandalan. Disimpan di PC ini saja (satu baris JSON per kejadian) dan tidak pernah dikirim otomatis.
// Penjelasan tiap kejadian ada di MASUKAN.md.
static class Perf
{
    [DllImport("kernel32")] static extern bool QueryUnbiasedInterruptTime(out ulong t);
    [DllImport("kernel32")] static extern ulong GetTickCount64();
    [DllImport("user32")] static extern int GetGuiResources(IntPtr h, int f);
    static readonly object gate = new object(); public const int KeepDays = 60; const long MaxBytes = 4 << 20;
    public static string FilePath { get { return Path.Combine(Config.Dir, "performa.jsonl"); } }
    static string MarkPath { get { return Path.Combine(Config.Dir, "sesi.json"); } }
    static JavaScriptSerializer J { get { return new JavaScriptSerializer { MaxJsonLength = 32 << 20 }; } }
    // Detik sejak PC menyala, tanpa menghitung waktu tidur
    public static double Clock { get { ulong t; QueryUnbiasedInterruptTime(out t); return t / 1e7; } }
    public static Rec R(params object[] kv) { var d = new Rec(); for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1]; return d; }

    public static void Write(string e, Rec d)
    {
        if (!Config.Cur.PerfLog) return;
        try
        {
            var o = R("t", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), "v", AppInfo.Version, "e", e); if (d != null) foreach (var x in d) o[x.Key] = x.Value;
            var baris = J.Serialize(o) + "\n"; Latar.Run(() => { lock (gate) { Directory.CreateDirectory(Config.Dir); File.AppendAllText(FilePath, baris); } });
        }
        catch { }
    }
    public static List<Rec> Read(int days)
    {
        var l = new List<Rec>(); string[] a; lock (gate) { if (!File.Exists(FilePath)) return l; a = File.ReadAllLines(FilePath); }
        var min = DateTime.UtcNow.AddDays(-days).ToString("yyyy-MM-ddTHH:mm:ssZ");
        foreach (var s in a) try { var d = J.DeserializeObject(s) as Rec; if (d != null && string.CompareOrdinal(S(d, "t"), min) >= 0) l.Add(d); } catch { }   // baris yang terpotong dilewati
        return l;
    }
    static void Trim()
    {
        lock (gate) try
        {
            if (!File.Exists(FilePath)) return; var min = "{\"t\":\"" + DateTime.UtcNow.AddDays(-KeepDays).ToString("yyyy-MM-dd"); var a = File.ReadAllLines(FilePath); var keep = a.Where(x => string.CompareOrdinal(x, min) >= 0).ToList();
            long size = keep.Sum(x => (long)x.Length + 1); int skip = 0; while (size > MaxBytes && skip < keep.Count) size -= keep[skip++].Length + 1;
            if (skip > 0 || keep.Count != a.Length) File.WriteAllLines(FilePath, keep.Skip(skip));
        }
        catch { }
    }
    public static string S(Rec d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : ""; }
    public static double N(Rec d, string k) { object v; if (!d.TryGetValue(k, out v) || v == null) return 0; try { return Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture); } catch { return 0; } }
    public static bool B(Rec d, string k) { object v; return d.TryGetValue(k, out v) && v is bool && (bool)v; }
    static bool Has(Rec d, string k) { object v; return d.TryGetValue(k, out v) && v != null; }

    // Mencatat lama dan hasil sebuah pekerjaan. Kesalahan tetap diteruskan ke pemanggil.
    public static T Time<T>(string name, Func<T> f, Func<T, bool> good = null)
    {
        double t = Clock; try { var r = f(); Write("kerja", R("nama", name, "ms", (int)((Clock - t) * 1000), "ok", good == null || good(r))); return r; }
        catch (Exception x) { Write("kerja", R("nama", name, "ms", (int)((Clock - t) * 1000), "ok", false)); Fault(name, x); throw; }
    }
    public static void Fault(string where, Exception x)
    {
        var top = (x.StackTrace ?? "").Split('\n').Select(l => Regex.Match(l, @"at (\S+?)\s*[\(<\[]").Groups[1].Value).Where(v => v != "").Take(4);
        Write("galat", R("di", where, "jenis", x.GetType().Name, "pesan", Cut(Scrub(x.Message), 200), "jejak", string.Join(" < ", top)));
    }
    static string Cut(string s, int n) { return s.Length <= n ? s : s.Substring(0, n); }

    // ---------- Sesi: penanda yang tertinggal berarti aplikasi berhenti tidak wajar
    static double lastTick, lastSample; static TimeSpan lastCpu; static DateTime begun;
    public static void Begin(double startupMs)
    {
        Trim(); begun = DateTime.UtcNow;
        try
        {
            if (File.Exists(MarkPath))
            {
                var m = J.DeserializeObject(File.ReadAllText(MarkPath)) as Rec; var alive = DateTime.Parse(S(m, "hidup"), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal); var boot = DateTime.UtcNow.AddMilliseconds(-(double)GetTickCount64());
                // PC menyala setelah tanda hidup terakhir: yang mati adalah PC-nya, bukan aplikasinya
                Write("berhenti_mendadak", R("sebab", boot > alive ? "pc_mati" : "aplikasi", "versi", S(m, "v"), "menit", (int)N(m, "menit"), "sedang", S(m, "sedang"), "mode_game", B(m, "mode")));
            }
        }
        catch { }
        Write("mulai", R("ms", (int)startupMs, "windows", Os(), "admin", Sys.IsAdmin)); lastTick = lastSample = Clock; using (var p = Process.GetCurrentProcess()) lastCpu = p.TotalProcessorTime; Alive("");
    }
    public static string Busy = "";
    static void Alive(string busy) { if (!Config.Cur.PerfLog) return; try { var isi = J.Serialize(R("v", AppInfo.Version, "hidup", DateTime.UtcNow.ToString("o"), "menit", (int)(DateTime.UtcNow - begun).TotalMinutes, "sedang", busy, "mode", GameMode.Active)); Latar.Run(() => { Directory.CreateDirectory(Config.Dir); File.WriteAllText(MarkPath, isi); }); } catch { } }
    public static void SetBusy(string s) { Busy = s; Alive(s); }
    public static void End(string why) { Write("selesai", R("sebab", why, "menit", (int)(DateTime.UtcNow - begun).TotalMinutes)); try { File.Delete(MarkPath); } catch { } }
    // Mengawasi tampilan dari luar. Saat macet, dicatat apa yang ditunggu: Ready = kehabisan giliran prosesor, Wait = menunggu sesuatu.
    public static volatile string Step = ""; static volatile string stuckStep = "", stuckState = ""; [DllImport("kernel32")] static extern int GetCurrentThreadId(); static volatile bool watching;
    public static void Watch()
    {
        int id = GetCurrentThreadId(); watching = true; var th = new Thread(() =>
        {
            var seen = new Dictionary<string, int>();
            while (watching)
            {
                Thread.Sleep(1000); if (Clock - lastTick < 4) { seen.Clear(); continue; }
                try { using (var p = Process.GetCurrentProcess()) foreach (ProcessThread t in p.Threads) using (t) if (t.Id == id) { var k = t.ThreadState + (t.ThreadState == System.Diagnostics.ThreadState.Wait ? "/" + t.WaitReason : ""); int n; seen.TryGetValue(k, out n); seen[k] = n + 1; var langkah = Step; if (langkah != "") stuckStep = langkah; stuckState = seen.OrderByDescending(x => x.Value).First().Key; } } catch { }
            }
        }) { IsBackground = true, Priority = ThreadPriority.Highest }; th.Start();
    }
    public static void Unwatch() { watching = false; }
    // Dipanggil dari UI tiap 2 detik. Bila jaraknya jauh lebih lama, berarti tampilan sempat macet.
    public static void Beat()
    {
        double now = Clock, gap = now - lastTick; lastTick = now; if (gap > 6 && gap < 3600) Write("macet", R("ms", (int)((gap - 2) * 1000), "sedang", Busy, "langkah", stuckStep, "keadaan", stuckState, "mode_game", GameMode.Active, "game_jalan", Tracker.Current != null)); stuckStep = stuckState = "";
        if (now - lastSample < 600) return; SelfSample(now);
    }
    public static void SelfSample(double now)
    {
        using (var p = Process.GetCurrentProcess()) { var c = p.TotalProcessorTime; double dt = Math.Max(0.001, now - lastSample); Write("diri", R("cpu", Math.Round((c - lastCpu).TotalSeconds / dt / Environment.ProcessorCount * 100, 2), "ram_mb", (int)(p.WorkingSet64 >> 20), "privat_mb", (int)(p.PrivateMemorySize64 >> 20), "handle", p.HandleCount, "gdi", GetGuiResources(p.Handle, 0), "thread", p.Threads.Count)); lastCpu = c; lastSample = now; }
        Alive(Busy);
    }

    // ---------- Dampak Mode Game
    public class Side { public int Sessions; public double Fps, Low1, Stutter, Min, Max; }
    public class Impact { public string Game, Verdict, Text, Limit = ""; public Side Off, On; public double? Delta, DeltaLow; public int Runs; public DateTime Last; }
    public static double Med(IEnumerable<double> v) { var a = v.OrderBy(x => x).ToArray(); return a.Length == 0 ? 0 : a.Length % 2 == 1 ? a[a.Length / 2] : (a[a.Length / 2 - 1] + a[a.Length / 2]) / 2; }
    static double Pct(IEnumerable<double> v, double q) { var a = v.OrderBy(x => x).ToArray(); return a.Length == 0 ? 0 : a[(int)Math.Min(a.Length - 1, Math.Ceiling(a.Length * q) - 1 < 0 ? 0 : Math.Ceiling(a.Length * q) - 1)]; }
    static Side Of(List<Rec> l) { return l.Count == 0 ? null : new Side { Sessions = l.Count, Fps = Med(l.Select(x => N(x, "fps"))), Low1 = Med(l.Select(x => N(x, "low1"))), Stutter = Med(l.Select(x => N(x, "sendat_per_menit"))), Min = l.Min(x => N(x, "fps")), Max = l.Max(x => N(x, "fps")) }; }
    public const int NeedSessions = 2;
    // Hanya menyimpulkan bila tiap sisi punya cukup sesi, selisihnya minimal 3%, dan rentang hasilnya tidak saling menutupi
    public static List<Impact> Impacts(List<Rec> log)
    {
        var r = new List<Impact>(); var after = Config.Cur.MeasureAfter; log = log.Where(x => S(x, "e") != "uji_mode" && S(x, "e") != "sesi_game" || Unreal.Since(S(x, "game")) == "" || string.CompareOrdinal(S(x, "t"), Unreal.Since(S(x, "game"))) > 0).ToList();   // setelan grafis berubah: hasil lama tidak lagi setara
         var uji = log.Where(x => S(x, "e") == "uji_mode" && (after == "" || string.CompareOrdinal(S(x, "t"), after) > 0)).GroupBy(x => S(x, "game")).ToList(); foreach (var g in uji) r.Add(Measured(g.Key, g.ToList()));
        foreach (var g in log.Where(x => S(x, "e") == "sesi_game" && Has(x, "fps")).GroupBy(x => S(x, "game")).Where(g => !uji.Any(u => u.Key == g.Key)))
        {
            var i = new Impact { Game = g.Key, Off = Of(g.Where(x => !B(x, "mode")).ToList()), On = Of(g.Where(x => B(x, "mode")).ToList()) };
            int a = i.Off == null ? 0 : i.Off.Sessions, b = i.On == null ? 0 : i.On.Sessions;
            if (a > 0 && b > 0) { i.Delta = Math.Round((i.On.Fps / i.Off.Fps - 1) * 100, 1); if (i.Off.Low1 > 0) i.DeltaLow = Math.Round((i.On.Low1 / i.Off.Low1 - 1) * 100, 1); }
            if (a < NeedSessions || b < NeedSessions) { i.Verdict = "kurang_data"; i.Text = Tr("Belum diukur. Nyalakan Mode Game lalu main sekitar 7 menit"); }
            else if (Math.Abs(i.Delta.Value) < 3) { i.Verdict = "sama"; i.Text = Tr("Tidak ada beda berarti"); }
            else if (i.Delta > 0 ? i.On.Min > i.Off.Fps && i.Off.Max < i.On.Fps : i.On.Max < i.Off.Fps && i.Off.Min > i.On.Fps) { i.Verdict = i.Delta > 0 ? "lebih_baik" : "lebih_buruk"; i.Text = i.Delta > 0 ? Tr("Lebih lancar dengan Mode Game") : Tr("Lebih lambat dengan Mode Game"); }
            else { i.Verdict = "belum_pasti"; i.Text = Tr("Hasil antar-sesi masih naik turun"); }
            r.Add(i);
        }
        return r.OrderByDescending(x => x.Runs > 0).ThenByDescending(x => x.Last).ThenByDescending(x => (x.Off == null ? 0 : x.Off.Sessions) + (x.On == null ? 0 : x.On.Sessions)).ToList();
    }
    // Hasil ukur dalam satu sesi. Paling banyak 3 pengukuran terakhir per game digabung.
    static double[] Arr(Rec d, string k) { object v; var a = d.TryGetValue(k, out v) ? v as IEnumerable : null; return a == null || v is string ? new double[0] : a.Cast<object>().Select(x => Convert.ToDouble(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); }
    static Rec Sub(Rec d, string k) { object v; return d.TryGetValue(k, out v) ? v as Rec ?? new Rec() : new Rec(); }
    static Side Avg(List<Rec> l, string k) { var a = l.Select(x => Sub(x, k)).ToList(); return new Side { Sessions = l.Count, Fps = a.Average(x => N(x, "fps")), Low1 = a.Average(x => N(x, "low1")), Stutter = a.Average(x => N(x, "sendat_per_menit")) }; }
    static readonly int[] Caps = { 30, 60, 72, 75, 90, 100, 120, 144, 165, 180, 240 };
    static Impact Measured(string game, List<Rec> l)
    {
        l = l.Skip(Math.Max(0, l.Count - 3)).ToList(); double m, ml; var lowV = Banding.Verdict(l.SelectMany(x => Arr(x, "pasangan_low1")).ToArray(), out ml); var i = new Impact { Game = game, Runs = l.Count, Off = Avg(l, "tanpa"), On = Avg(l, "dengan") }; i.Verdict = Banding.Verdict(l.SelectMany(x => Arr(x, "pasangan")).ToArray(), out m); i.Delta = Math.Round(m, 1); i.DeltaLow = Math.Round(l.SelectMany(x => Arr(x, "pasangan_low1")).DefaultIfEmpty(0).Average(), 1);
        DateTime.TryParse(S(l.Last(), "t"), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out i.Last); int cap = Caps.FirstOrDefault(c => Math.Abs(i.On.Fps / c - 1) < .01 && Math.Abs(i.Off.Fps / c - 1) < .01);
        i.Text = i.Verdict == "lebih_baik" ? Tr("Lebih lancar dengan Mode Game") : i.Verdict == "lebih_buruk" ? Tr("Lebih lambat dengan Mode Game") : (i.Verdict == "sama" || i.Verdict == "belum_pasti") && lowV == "lebih_baik" ? Tr("Rata-rata sama, saat terberat lebih lancar") : i.Verdict == "sama" ? (cap > 0 ? Tr("Sama, FPS dibatasi di ") + cap : Tr("Tidak ada beda berarti")) : i.Runs >= 3 ? Tr("Terlalu naik turun untuk disimpulkan") : Tr("Belum pasti, diukur lagi saat bermain berikutnya"); var z = l.Last(); Func<string, double> v = k => Has(z, k) ? N(z, k) : -1; double gu = v("gpu"); i.Limit = GpuMeter.Advice(gu < 3 ? -1 : gu,   // 0% saat game berjalan berarti tidak terbaca
            v("cpu"), v("vram"), cap); return i;
    }
    // Sudah jelas: ukur lagi setelah 14 hari. Belum jelas: ukur di sesi berikutnya, sampai 3 kali.
    public static bool NeedMeasure(string game) { var i = Impacts(Read(14)).FirstOrDefault(x => x.Game == game); return i == null || i.Runs == 0 || i.Runs < 3 && (i.Verdict == "belum_pasti" || i.Verdict == "kurang_data"); }
    public static string Describe(Impact i) { var id = Bahasa.Budaya; return Tr("Tanpa Mode Game ") + i.Off.Fps.ToString("0", id) + Tr(" FPS, dengan Mode Game ") + i.On.Fps.ToString("0", id) + Tr(" FPS. ") + i.Text + "."; }

    // ---------- Laporan untuk pengembang
    static string Os() { try { using (var k = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int b; int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out b); return (Convert.ToString(k.GetValue("InstallationType")) == "Server" ? "Server " : b >= 22000 ? "11 " : "10 ") + k.GetValue("DisplayVersion") + " (" + b + "." + k.GetValue("UBR") + ")"; } } catch { return "?"; } }
    static List<string> Wmi(string cls, string prop) { var l = new List<string>(); try { using (var s = new ManagementObjectSearcher("SELECT " + prop + " FROM " + cls)) foreach (ManagementObject o in s.Get()) l.Add(Regex.Replace(Convert.ToString(o[prop]) ?? "", @"\s+", " ").Trim()); } catch { } return l; }
    // Menghapus nama pengguna, nama PC, folder pribadi, dan email dari teks
    public static string Scrub(string s)
    {
        if (string.IsNullOrEmpty(s)) return ""; s = Regex.Replace(s, @"(?i)([a-z]:\\+users\\+)[^\\/:*?""<>|\r\n]+", "$1(pengguna)"); s = Regex.Replace(s, @"[\w.+-]+@[\w-]+\.[\w.]+", "(email)");
        foreach (var n in new[] { Environment.UserName, Environment.MachineName }) if (n != null && n.Length >= 3) s = Regex.Replace(s, @"(?i)(?<![\w])" + Regex.Escape(n) + @"(?![\w])", "(disamarkan)"); return s;
    }
    // Pemakaian kartu grafis dan memorinya dari pengukuran terakhir; -1 = belum terbaca
    public static void LastUse(List<Rec> log, string game, out double gpu, out double vram) { var x = log.LastOrDefault(z => S(z, "e") == "uji_mode" && S(z, "game") == game); gpu = x != null && Has(x, "gpu") && N(x, "gpu") >= 3 ? N(x, "gpu") : -1; vram = x != null && Has(x, "vram") ? N(x, "vram") : -1; }
    // Rata-rata FPS per tingkat setelan grafis, dari sesi dengan Mode Game menyala. Sessions = 0 bila belum ada.
    public static Side ByLevel(List<Rec> log, string game, string level)
    {
        var v = log.Where(x => S(x, "game") == game && S(x, "grafis") == level).Select(x => S(x, "e") == "uji_mode" ? Sub(x, "dengan") : S(x, "e") == "sesi_game" && B(x, "mode") && Has(x, "fps") ? x : null).Where(x => x != null && N(x, "fps") > 0).ToList(); return v.Count == 0 ? new Side() : new Side { Sessions = v.Count, Fps = Med(v.Select(x => N(x, "fps"))), Low1 = Med(v.Select(x => N(x, "low1"))) };
    }
    static Func<string, string> Namer(bool games) { var m = new Dictionary<string, string>(); return g => { if (games || g == "") return g; string v; if (!m.TryGetValue(g, out v)) m[g] = v = "Game " + (m.Count + 1); return v; }; }
    public static Rec Summary(List<Rec> log, int days)
    {
        Func<string, List<Rec>> E = e => log.Where(x => S(x, "e") == e).ToList(); var self = E("diri"); var end = E("selesai"); var stop = E("berhenti_mendadak"); var start = E("mulai");
        var o = R("hari", days, "sesi", start.Count, "jam_jalan", Math.Round((end.Sum(x => N(x, "menit")) + stop.Sum(x => N(x, "menit"))) / 60, 1), "berhenti_mendadak", stop.Count(x => S(x, "sebab") == "aplikasi"), "pc_mati", stop.Count(x => S(x, "sebab") == "pc_mati"), "saat_berhenti", stop.Where(x => S(x, "sebab") == "aplikasi").Select(x => S(x, "sedang")).Where(x => x != "").Distinct().Take(5).ToArray(), "macet", E("macet").Count, "macet_maks_ms", E("macet").Select(x => N(x, "ms")).DefaultIfEmpty(0).Max(), "macet_rinci", E("macet").Skip(Math.Max(0, E("macet").Count - 5)).Select(x => R("versi", S(x, "v"), "ms", (int)N(x, "ms"), "sedang", S(x, "sedang"), "langkah", S(x, "langkah"), "keadaan", S(x, "keadaan"), "game_jalan", B(x, "game_jalan"))).ToArray(), "buka_ms", Med(start.Select(x => N(x, "ms"))));
        o["diri"] = self.Count == 0 ? null : R("sampel", self.Count, "cpu_median", Med(self.Select(x => N(x, "cpu"))), "cpu_p95", Pct(self.Select(x => N(x, "cpu")), .95), "ram_mb_median", Med(self.Select(x => N(x, "ram_mb"))), "privat_mb_maks", self.Max(x => N(x, "privat_mb")), "handle_awal", N(self[0], "handle"), "handle_maks", self.Max(x => N(x, "handle")), "gdi_maks", self.Max(x => N(x, "gdi")));
        o["kerja"] = E("kerja").GroupBy(x => S(x, "nama")).Select(g => R("nama", g.Key, "n", g.Count(), "gagal", g.Count(x => !B(x, "ok")), "ms_median", Med(g.Select(x => N(x, "ms"))), "ms_p95", Pct(g.Select(x => N(x, "ms")), .95))).OrderByDescending(x => N(x, "gagal")).ThenByDescending(x => N(x, "n")).Take(20).ToArray();
        o["galat"] = E("galat").GroupBy(x => S(x, "di") + "|" + S(x, "jenis") + "|" + S(x, "jejak")).Select(g => R("di", S(g.Last(), "di"), "jenis", S(g.Last(), "jenis"), "pesan", S(g.Last(), "pesan"), "jejak", S(g.Last(), "jejak"), "n", g.Count(), "versi", S(g.Last(), "v"), "terakhir", S(g.Last(), "t"))).OrderByDescending(x => N(x, "n")).Take(8).ToArray(); return o;
    }
    static Rec SideRec(Side s) { return s == null ? null : R("sesi", s.Sessions, "fps", Math.Round(s.Fps, 1), "low1", Math.Round(s.Low1, 1), "sendat_per_menit", Math.Round(s.Stutter, 2)); }
    static object OnHdd(string game) { var g = GameList.Active().FirstOrDefault(x => x.Name == game); var d = g == null ? null : Muat.RootOf(g); return d == null ? null : (object)(Cleaner.IsSsd(d.Substring(0, 2)) == false); }
    public static Rec Report(int days, bool games, List<Drive> drives)
    {
        var log = Read(days); var name = Namer(games); var c = Config.Cur; var m = Ram.Read();
        var o = R("skema", 1, "bahasa", Config.Cur.Lang, "versi", AppInfo.Version, "dibuat", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), "windows", Os());
        o["pc"] = R("prosesor", Wmi("Win32_Processor", "Name").FirstOrDefault() ?? "", "thread", Environment.ProcessorCount, "ram_gb", Math.Round(m.Total / 1073741824.0), "ram_mts", Diagnosa.RamNow, "layar_hz", Diagnosa.Hz, "paket_daya", GameMode.Plan().ToString(), "gpu", Wmi("Win32_VideoController", "Name").Take(3).ToArray(), "drive", (drives ?? new List<Drive>()).Take(8).Select(d => R("model", d.Model, "jenis", d.Kind, "bus", d.Bus, "status", Disks.StatusId(d.Status), "persen", d.Percent, "sumber", d.Source)).ToArray());
        o["setelan"] = R("game_terdaftar", GameList.Active().Count, "game_steam", GameList.Active().Count(x => x.Steam), "auto_game", c.AutoGame, "daya", c.GamePower, "layanan", c.GameServices, "ram", c.GameRam, "prioritas", c.GamePriority, "auto_ram", c.AutoRam, "ukur_otomatis", c.AutoMeasure);
        o["keandalan"] = Summary(log, days);
        var d2 = log.Where(x => S(x, "e") == "dampak").ToList(); o["dampak_awal"] = d2.Count == 0 ? null : R("n", d2.Count, "ram_mb", Med(d2.Select(x => N(x, "ram_mb"))), "proses", Med(d2.Select(x => N(x, "proses"))), "cpu", Med(d2.Where(x => !B(x, "game_jalan")).Select(x => N(x, "cpu"))));
        o["game"] = Impacts(log).Take(10).Select(i => R("game", name(i.Game), "tanpa", SideRec(i.Off), "dengan", SideRec(i.On), "selisih_fps", i.Delta, "selisih_low1", i.DeltaLow, "hasil", i.Verdict, "penahan", i.Limit, "cara", i.Runs > 0 ? "satu_sesi" : "antar_sesi")).ToArray();
        o["file_game"] = log.Where(x => S(x, "e") == "siap_file").GroupBy(x => S(x, "game")).Take(10).Select(g => R("game", name(g.Key), "siap_mb", N(g.Last(), "siap_mb"), "detik", N(g.Last(), "detik"), "dari_ram_persen", g.Last().ContainsKey("dari_ram_persen") ? g.Last()["dari_ram_persen"] : null, "hard_disk", OnHdd(g.Key))).ToArray();
        o["grafis"] = GameList.Active().Where(x => Unreal.LevelOf(x.Name) != "").Take(10).Select(x => { var a = ByLevel(log, x.Name, ""); var b = ByLevel(log, x.Name, Unreal.LevelOf(x.Name)); return R("game", name(x.Name), "tingkat", Unreal.LevelOf(x.Name), "fps_asli", a.Sessions == 0 ? (object)null : Math.Round(a.Fps, 1), "fps_sekarang", b.Sessions == 0 ? (object)null : Math.Round(b.Fps, 1)); }).ToArray(); try { o["temuan"] = Diagnosa.Semua().Select(x => x.Id).Distinct().ToArray(); } catch { } o["game_tanpa_fps"] = log.Count(x => S(x, "e") == "sesi_game" && !Has(x, "fps")); return o;
    }
    public static string Pretty(Rec o)
    {
        var s = J.Serialize(o); var b = new StringBuilder(); int d = 0; bool q = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i]; if (c == '"' && (i == 0 || s[i - 1] != '\\' || i > 1 && s[i - 2] == '\\')) q = !q; if (q) { b.Append(c); continue; }
            if (c == '{' || c == '[') { b.Append(c); if (s[i + 1] == '}' || s[i + 1] == ']') continue; d++; b.Append('\n').Append(' ', d); }
            else if (c == '}' || c == ']') { if (s[i - 1] != '{' && s[i - 1] != '[') { d--; b.Append('\n').Append(' ', d); } b.Append(c); }
            else if (c == ',') { b.Append(c).Append('\n').Append(' ', d); } else if (c == ':') b.Append(": "); else b.Append(c);
        }
        return b.ToString();
    }
    // File log lengkap yang sudah disamarkan, untuk dilampirkan bila diminta
    public static string SaveZip(string folder, Rec report, int days, bool games)
    {
        var f = Path.Combine(folder, "Bernka-log-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip"); var name = Namer(games); var log = Read(days).Where(x => S(x, "e") != "beban_latar").ToList();
        using (var fs = File.Create(f)) using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            Action<string, string> add = (n, t) => { using (var w = new StreamWriter(z.CreateEntry(n).Open(), new UTF8Encoding(false))) w.Write(t); };
            add("laporan.json", Scrub(Pretty(report))); foreach (var x in log) if (Has(x, "game")) x["game"] = name(S(x, "game")); add("performa.jsonl", Scrub(string.Join("\n", log.Select(x => J.Serialize(x)))));
            var a = ""; try { a = File.ReadAllText(Log.FilePath); } catch { } if (!games) foreach (var g in GameList.All()) a = Regex.Replace(a, Regex.Escape(g.Name), "(game)", RegexOptions.IgnoreCase); add("catatan.log", Scrub(a));
        }
        return f;
    }
}

// Mencatat satu sesi bermain per keadaan Mode Game. Bila Mode Game diubah di tengah permainan, sesinya dipecah dua.
static class Tracker
{
    static readonly object gate = new object(); static FrameMeter meter; static LatarMeter latar; static string game; static bool mode, warm; static double began; static int gone; static readonly List<double> cpu = new List<double>(), ram = new List<double>();
    public static double WarmSeconds = 45, MinSeconds = 120;   // awal sesi (layar muat dan menu) tidak dihitung
    public static string Current { get { return game; } }
    // Uji banding dalam satu sesi, lihat Banding.cs
    static Banding ab; static GpuMeter gpu; static readonly List<double> abCpu = new List<double>(); static bool abAsked; static string result; public static Func<bool, bool> Pauser = GameMode.Pause; public static Func<int[], bool> Focused = pids => pids.Contains(Ram.ForegroundPid());
    public static string Status { get { var a = ab; var g = game; return a == null || g == null ? "" : Tr("Mengukur ") + g + Tr(": bagian ") + a.Part + Tr(" dari ") + Banding.Plan.Length + (a.Paused ? Tr(", Mode Game dijeda sebentar.") : "."); } }
    // Hasil yang belum disampaikan, sekali ambil
    public static bool HasResult { get { return result != null; } }
    public static string TakeResult() { return System.Threading.Interlocked.Exchange(ref result, null); }
    static void FinishTest()
    {
        var a = ab; if (a == null) return; a.End(); ab = null; var gp = gpu; gpu = null; if (gp != null) gp.Dispose(); var d = a.Result(); if (d == null) return; d["game"] = game; d["grafis"] = Unreal.LevelOf(game);
        if (abCpu.Count > 0) d["cpu"] = Math.Round(Perf.Med(abCpu), 0); if (gp != null && gp.Use.Count > 3 && Perf.Med(gp.Use) >= 3) d["gpu"] = Math.Round(Perf.Med(gp.Use), 0); long tot = GpuMeter.TotalMemory(); if (gp != null && gp.Mem.Count > 3 && tot > 0) d["vram"] = Math.Round(Perf.Med(gp.Mem) * 100 / tot, 0); Perf.Write("uji_mode", d);
        var i = Perf.Impacts(Perf.Read(30)).FirstOrDefault(x => x.Game == game); if (i != null && i.Verdict == "lebih_buruk" && !Config.Cur.Ringan.Contains(game)) { Config.Cur.Ringan.Add(game); Config.Save(); } if (i != null && i.Runs > 0) result = game + "\n" + Perf.Describe(i);
    }
    static void Open(string g, bool m, int[] pids) { abAsked = false; game = g; latar = new LatarMeter(); mode = m; warm = false; gone = 0; began = Perf.Clock; cpu.Clear(); ram.Clear(); if (meter == null && !Edisi.Toko) try { meter = new FrameMeter(); } catch (Exception e) { Perf.Fault("pencatat_frame", e); } if (meter != null) { meter.Pids = pids; meter.Reset(); } }
    static void Close()
    {
        if (game == null) return; if (latar != null) { latar.Write(); latar = null; } if (ab != null) { FinishTest(); game = null; return; } double sec = Perf.Clock - began - WarmSeconds; var f = warm && meter != null ? meter.Stats() : null;
        if (warm && sec >= MinSeconds)
        {
            var d = Perf.R("game", game, "grafis", Unreal.LevelOf(game), "mode", mode, "detik", (int)sec, "cpu", cpu.Count == 0 ? 0 : Math.Round(cpu.Average(), 1), "ram_persen", ram.Count == 0 ? 0 : Math.Round(ram.Average(), 1));
            // Angka FPS hanya disimpan bila frame tercatat hampir sepanjang sesi; selebihnya tidak bisa dibandingkan
            if (f != null && f.Seconds >= Math.Min(60, MinSeconds) && f.Frames >= 100) { d["fps"] = Math.Round(f.Fps, 1); d["low1"] = Math.Round(f.Low1, 1); d["frame"] = f.Frames; d["sendat_per_menit"] = Math.Round(f.Stutters / f.Seconds * 60, 2); }
            Perf.Write("sesi_game", d);
        }
        game = null;
    }
    public static void Update(string g, int[] pids, bool m, int cpuNow, int ramNow)
    {
        lock (gate)
        {
            if (!Config.Cur.PerfLog) { Shut(); return; }
            if (g == null) { if (game != null && ++gone >= 3) Shut(); return; }
            gone = 0; if (game != null && (game != g || mode != m)) Close(); if (game == null) { Open(g, m, pids); return; }
            if (meter != null) meter.Pids = pids; if (latar != null && warm) latar.Sample(pids); if (!warm) { if (Perf.Clock - began >= WarmSeconds) { warm = true; if (meter != null) meter.Reset(); } return; }
            if (!abAsked && !Muat.Loading) { abAsked = true; if (m && meter != null && Config.Cur.AutoMeasure && (Pauser != GameMode.Pause || GameMode.CanPause) && Perf.NeedMeasure(g)) { ab = new Banding(() => Perf.Clock, meter.Stats, meter.Reset, Pauser); abCpu.Clear(); try { gpu = new GpuMeter(pids); } catch (Exception e) { Perf.Fault("pencatat_gpu", e); } } }
            // Beban mencatatnya harus sama di kedua sisi, kalau tidak Mode Game tampak lebih lambat
            if (ab != null) { bool fokus = Focused(pids); if (fokus) { if (gpu != null) gpu.Sample(); if (!ab.Paused) abCpu.Add(cpuNow); } ab.Step(fokus); if (!ab.Ended) return; FinishTest(); meter.Reset(); cpu.Clear(); ram.Clear(); began = Perf.Clock - WarmSeconds; return; }
            cpu.Add(cpuNow); ram.Add(ramNow);
        }
    }
    static void Shut() { Close(); if (meter != null) { meter.Dispose(); meter = null; } }
    public static void Stop() { lock (gate) Shut(); }
}
