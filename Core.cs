// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Edisi Microsoft Store berjalan tanpa hak administrator di dalam paket MSIX. Yang membutuhkan hak itu, memakai fungsi Windows yang tidak
// didokumentasikan, atau mengubah tampilan Windows tidak disertakan. Pembaruannya dibawa oleh Store.
static class Edisi
{
#if STORE
    public static readonly bool Toko = true;
#else
    public static readonly bool Toko = false;
#endif
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetCurrentPackageFamilyName(ref int n, StringBuilder s);
    static string Keluarga() { try { int n = 256; var s = new StringBuilder(n); return GetCurrentPackageFamilyName(ref n, s) == 0 ? s.ToString() : null; } catch (EntryPointNotFoundException) { return null; } }
    // Folder data milik paket. Alamat ini juga terbaca program lain, misalnya Notepad saat membuka catatan.
    public static string Folder()
    {
        var k = Toko ? Keluarga() : null; if (k != null) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", k, "LocalState");
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Toko ? "Bernka PC Store" : "Bernka PC Maintenance");
    }
    public static void Atur(Config c, bool baru)
    {
        if (!Toko) return; c.GameServices = c.GameRam = c.Preload = c.AutoMeasure = c.AutoUpdate = c.AutoInstall = c.AutoRam = c.DockGlass = false; c.IslandAsked = c.DockAsked = true;
        if (baru) c.Lang = System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "id" || System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "id" ? "id" : "en";
    }
}

// Pengaturan dan catatan perubahan, disimpan di %APPDATA%\Bernka PC Maintenance\config.json.
// File ini bisa ditulis tanpa hak admin, jadi isinya hanya kunci dan nilai:
// path registry, nama layanan, dan alamat pembaruan selalu berasal dari kode.
class Config
{
    public bool AutoRam = false; public int AutoRamPercent = 85;
    public bool CloseToTray = true, TrayHint = false, AutoGame = true, AutoUpdate = true, AutoInstall = true, PerfLog = true, AutoMeasure = true, Preload = true, ShareGames = true, SteamGames = true;
    public List<string> SteamOff = new List<string>();   // appid Steam yang diabaikan
    public bool GamePower = true, GameServices = true, GameRam = true, GamePriority = true, GameQuiet = true;
    public List<string> Games = new List<string>(), CloseApps = new List<string>();
    public Dictionary<string, bool> Clean = new Dictionary<string, bool>();
    public Dictionary<string, List<string>> Backup = new Dictionary<string, List<string>>();
    public bool IslandAsked = false, DockAsked = false, DockGlass = true;
    public string Lang = "id", IslandLang = "";   // bahasa: "id" atau "en". IslandLang = yang terakhir diteruskan ke Dynamic Island
    public string Theme = "ikut", LastGame = "", MeasureAfter = "";   // hasil ukur sebelum waktu ini diabaikan (tombol Ukur ulang)
    public Dictionary<string, List<string>> Grafis = new Dictionary<string, List<string>>();   // berkas setelan game -> tingkat, lalu nama|asli|baru
    public Dictionary<string, string> GrafisSejak = new Dictionary<string, string>();   // nama game -> waktu|tingkat
    public List<string> RecentGames = new List<string>(), Ringan = new List<string>();   // Ringan = game yang terukur lebih lambat dengan Mode Game
    public string LastTune = ""; public long LastFreed = 0, TotalFreed = 0;
    public string LastCheck = "", LastSeen = "", SkipVersion = "", AutoTry = "";   // AutoTry = percobaan pasang otomatis terakhir: versi|tanggal|kali
    public string LastDrive = ""; public Dictionary<string, string> Drives = new Dictionary<string, string>(), Defrags = new Dictionary<string, string>();   // hasil pemeriksaan drive terakhir
    // Keadaan sebelum Mode Game aktif. Tetap tersimpan bila aplikasi mati mendadak, lalu dipulihkan saat dibuka lagi.
    public bool GameActive = false; public string OldPlan = ""; public List<string> StoppedServices = new List<string>(), Lowered = new List<string>();

    static readonly object gate = new object();
    public static string Dir = Edisi.Folder();
    static string FilePath { get { return Path.Combine(Dir, "config.json"); } }
    static volatile Config cur;
    public static Config Cur
    {
        get
        {
            var siap = cur; if (siap != null) return siap;   // tanpa mengunci, supaya tampilan tidak ikut menunggu
            lock (gate)
            {
                if (cur != null) return cur;
                // Versi 1.0.0 bernama RinganPC: bawa pengaturan dan catatan nilai aslinya
                var old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"RinganPC\config.json");
                try { if (!Edisi.Toko && !File.Exists(FilePath) && File.Exists(old)) { Directory.CreateDirectory(Dir); File.Copy(old, FilePath); } } catch { }
                Config c = null; try { c = new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(FilePath)); } catch { }
                bool baru = c == null; if (baru) c = new Config(); Edisi.Atur(c, baru);
                c.Games = c.Games ?? new List<string>(); c.SteamOff = c.SteamOff ?? new List<string>(); c.CloseApps = c.CloseApps ?? new List<string>();
                c.Clean = c.Clean ?? new Dictionary<string, bool>(); c.Backup = c.Backup ?? new Dictionary<string, List<string>>();
                c.Drives = c.Drives ?? new Dictionary<string, string>(); c.StoppedServices = c.StoppedServices ?? new List<string>(); c.Defrags = c.Defrags ?? new Dictionary<string, string>(); c.Lowered = c.Lowered ?? new List<string>(); c.Grafis = c.Grafis ?? new Dictionary<string, List<string>>(); c.GrafisSejak = c.GrafisSejak ?? new Dictionary<string, string>(); c.RecentGames = c.RecentGames ?? new List<string>(); c.Ringan = c.Ringan ?? new List<string>();
                c.AutoRamPercent = Math.Max(50, Math.Min(95, c.AutoRamPercent));
                cur = c; return c;
            }
        }
    }
    static readonly object io = new object(); static string pending;
    // Isinya diambil saat itu juga. Penulisannya: langsung bila dari latar, atau lewat antrean bila dari tampilan.
    public static void Save()
    {
        string t = null; for (int i = 0; i < 5 && t == null; i++) try { t = new JavaScriptSerializer().Serialize(Cur); } catch (InvalidOperationException) { Thread.Sleep(5); }   // daftar sedang diubah pihak lain
        if (t == null) return; Interlocked.Exchange(ref pending, t); Latar.Run(Flush);
    }
    static void Flush()
    {
        lock (io)
        {
            var t = Interlocked.Exchange(ref pending, null); if (t == null) return;
            try
            {
                Directory.CreateDirectory(Dir);
                var tmp = FilePath + ".tmp"; File.WriteAllText(tmp, t);
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Log.Write("Gagal menyimpan pengaturan: " + e.Message); }
        }
    }
}

// Pekerjaan drive yang diminta dari tampilan dijalankan berurutan di latar, supaya tampilan tidak macet saat drive sibuk
static class Latar
{
    static readonly Queue<Action> q = new Queue<Action>(); static bool busy; static volatile int ui;
    public static bool OnUi { set { ui = value ? Thread.CurrentThread.ManagedThreadId : 0; } }
    public static void Run(Action a)
    {
        if (ui != Thread.CurrentThread.ManagedThreadId) { a(); return; }
        lock (q) { q.Enqueue(a); if (busy) return; busy = true; } ThreadPool.QueueUserWorkItem(_ => Work());
    }
    static void Work() { while (true) { Action a; lock (q) { if (q.Count == 0) { busy = false; Monitor.PulseAll(q); return; } a = q.Dequeue(); } try { a(); } catch { } } }
    // Dipakai saat menutup aplikasi
    public static void Drain(int ms) { var end = DateTime.UtcNow.AddMilliseconds(ms); lock (q) while (busy) { var left = end - DateTime.UtcNow; if (left <= TimeSpan.Zero || !Monitor.Wait(q, left)) return; } }
}

static class Log
{
    static readonly object gate = new object();
    public static string FilePath { get { return Path.Combine(Config.Dir, "catatan.log"); } }
    public static void Write(string s) { var t = DateTime.Now; Latar.Run(() => Put(t, s)); }
    static void Put(DateTime at, string s)
    {
        lock (gate) try
        {
            Directory.CreateDirectory(Config.Dir);
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 512 * 1024) File.Delete(FilePath);
            File.AppendAllText(FilePath, at.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\r\n");
        }
        catch { }
    }
}

static class Sys
{
    [DllImport("advapi32", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint a, out IntPtr t);
    [DllImport("advapi32", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string s, string n, out long luid);
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct TP { public int Count; public long Luid; public int Attr; }
    [DllImport("advapi32", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr t, bool d, ref TP n, int l, IntPtr p, IntPtr r);
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("wtsapi32", CharSet = CharSet.Unicode)] static extern bool WTSQuerySessionInformation(IntPtr s, int id, int cls, out IntPtr buf, out int n);
    [DllImport("wtsapi32")] static extern void WTSFreeMemory(IntPtr p);

    public static bool Privilege(string name)
    {
        IntPtr t; if (!OpenProcessToken(GetCurrentProcess(), 0x28, out t)) return false;
        try
        {
            var tp = new TP { Count = 1, Attr = 2 }; if (!LookupPrivilegeValue(null, name, out tp.Luid)) return false;
            return AdjustTokenPrivileges(t, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
        }
        finally { CloseHandle(t); }
    }
    public static bool IsAdmin { get { try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { return false; } } }
    // Bila UAC diisi akun admin lain, HKCU dan folder Temp yang terbuka adalah milik akun admin itu, bukan pengguna yang login
    public static string OtherLoginUser()
    {
        try
        {
            IntPtr b; int n; if (!WTSQuerySessionInformation(IntPtr.Zero, -1, 5, out b, out n)) return null;
            var u = Marshal.PtrToStringUni(b); WTSFreeMemory(b);
            return string.IsNullOrEmpty(u) || u.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase) ? null : u;
        }
        catch { return null; }
    }
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size; public uint Time; }
    [DllImport("user32")] static extern bool GetLastInputInfo(ref LastInput i);
    [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int s);
    public static double IdleSeconds { get { var i = new LastInput { Size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) / 1000.0 : 0; } }
    // Game, video, atau presentasi sedang memenuhi layar
    public static bool FullScreen { get { int s; return SHQueryUserNotificationState(out s) == 0 && s >= 2 && s <= 4; } }
    public static string WinDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); } }
    public static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
    public static string Exe { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
    // Folder di Program Files hanya bisa ditulis admin, jadi aman untuk file yang nanti dijalankan sebagai admin
    public static string SafeDir()
    {
        var d = Path.Combine(Setup.Dir, "data"); Directory.CreateDirectory(d); return d;
    }
    public static int Run(string exe, string args, int timeoutMs = 60000)
    {
        string o; return Run(exe, args, timeoutMs, out o);
    }
    public static int Run(string exe, string args, int timeoutMs, out string output)
    {
        var sb = new StringBuilder();
        var full = Path.Combine(Environment.SystemDirectory, exe);
        using (var p = new Process())
        {
            p.StartInfo = new ProcessStartInfo(full, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
            p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } output = ""; throw new TimeoutException(exe + Tr(" terlalu lama, dihentikan.")); }
            p.WaitForExit(); lock (sb) output = sb.ToString(); return p.ExitCode;
        }
    }
    static System.Globalization.CultureInfo Id { get { return Bahasa.Budaya; } }
    public static string Size(long b)
    {
        double v = Math.Abs((double)b); string s = b < 0 ? "-" : "";
        if (v >= 1L << 30) return s + (v / (1L << 30)).ToString("0.0", Id) + " GB";
        if (v >= 1 << 20) return s + (v / (1 << 20)).ToString("0", Id) + " MB";
        return s + (v / 1024).ToString("0", Id) + " KB";
    }
}

class MemInfo { public long Total, Used, Standby, Free; public int Percent; }

static class Ram
{
    [StructLayout(LayoutKind.Sequential)] class MSX { public int len = 64; public int load; public ulong total, avail, tp, ap, tv, av, ex; }
    [DllImport("kernel32", SetLastError = true)] static extern bool GlobalMemoryStatusEx([In, Out] MSX m);
#if STORE
    static int NtSetSystemInformation(int cls, ref int cmd, int len) { return -1; }
#else
    [DllImport("ntdll")] static extern int NtSetSystemInformation(int cls, ref int cmd, int len);
#endif
    [DllImport("ntdll")] static extern int NtQuerySystemInformation(int cls, IntPtr buf, int len, out int ret);
    [DllImport("psapi")] static extern bool EmptyWorkingSet(IntPtr h);
    [DllImport("kernel32")] static extern IntPtr OpenProcess(int a, bool i, int pid);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
    public static int ForegroundPid() { int id; GetWindowThreadProcessId(GetForegroundWindow(), out id); return id; }
    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    const int ListInfo = 80, PurgeStandby = 4, PurgeLow = 5;
    static bool priv;
    static void Priv() { if (priv || Edisi.Toko) return; Sys.Privilege("SeProfileSingleProcessPrivilege"); Sys.Privilege("SeDebugPrivilege"); priv = true; }

    public static MemInfo Read()
    {
        Priv();
        var m = new MSX(); GlobalMemoryStatusEx(m);
        var r = new MemInfo { Total = (long)m.total, Used = (long)(m.total - m.avail), Free = (long)m.avail };
        r.Percent = r.Total > 0 ? (int)(r.Used * 100 / r.Total) : 0;
        // SYSTEM_MEMORY_LIST_INFORMATION: 5 penghitung, lalu halaman standby untuk 8 prioritas, lalu 8 + 1 penghitung lain
        int sz = IntPtr.Size, len = 22 * sz, got; var b = Marshal.AllocHGlobal(len);
        try
        {
            if (NtQuerySystemInformation(ListInfo, b, len, out got) == 0)
            {
                long pages = 0; for (int i = 5; i < 13; i++) pages += Marshal.ReadIntPtr(b, i * sz).ToInt64();
                r.Standby = Math.Min(pages * Environment.SystemPageSize, r.Free); r.Free -= r.Standby;
            }
        }
        catch { }
        finally { Marshal.FreeHGlobal(b); }
        return r;
    }

    public class Result { public long UsedBefore, UsedAfter, CacheBefore, CacheAfter; public bool CacheOk, Ringan;
        public string Text { get {
            long u = UsedBefore - UsedAfter, c = CacheBefore - CacheAfter;
            if (Ringan) return c > 1 << 20 ? Sys.Size(c) + Tr(" cache lama dilepas.") : Tr("Tidak ada cache lama yang perlu dilepas.");
            var s = u > 1 << 20 ? Sys.Size(u) + Tr(" RAM dilepas dari aplikasi latar") : Tr("Tidak ada RAM aplikasi yang perlu dilepas");
            if (Edisi.Toko) return s + "."; if (!CacheOk) return s + Tr(". Cache tidak bisa dikosongkan di PC ini.");
            return s + (c > 1 << 20 ? ", " + Sys.Size(c) + Tr(" cache dikosongkan.") : "."); } } }

    // Pembersihan penuh, untuk tombol Bersihkan RAM dan tune up. Cache dikosongkan DULU, baru memori aplikasi latar dilepas.
    // Dengan urutan ini memori yang dilepas tetap ada di RAM sebagai cadangan, jadi aplikasi yang dibuka lagi tidak perlu membacanya ulang dari drive.
    public static Result Clean()
    {
        Priv(); var a = Read(); var r = new Result { UsedBefore = a.Used, CacheBefore = a.Standby }; int c = PurgeStandby; try { r.CacheOk = NtSetSystemInformation(ListInfo, ref c, 4) == 0; } catch { }
        r.CacheAfter = Read().Standby; int fg = ForegroundPid(); var games = new HashSet<int>(GameList.Running().SelectMany(x => x.Value));
        foreach (var p in Process.GetProcesses()) using (p)
        {
            try
            {
                if (p.Id <= 4 || p.Id == fg || games.Contains(p.Id)) continue;
                var h = OpenProcess(0x0500, false, p.Id); if (h == IntPtr.Zero) continue;
                EmptyWorkingSet(h); CloseHandle(h);
            }
            catch { }
        }
        Thread.Sleep(700); r.UsedAfter = Read().Used; Log.Write("RAM: " + r.Text); return r;
    }
    // Pembersihan ringan, untuk Mode Game dan pembersihan otomatis: hanya cache yang paling jarang dipakai. Memori aplikasi lain tidak disentuh.
    public static Result Light()
    {
        Priv(); var a = Read(); var r = new Result { UsedBefore = a.Used, UsedAfter = a.Used, CacheBefore = a.Standby, Ringan = true }; int c = PurgeLow; try { r.CacheOk = NtSetSystemInformation(ListInfo, ref c, 4) == 0; } catch { }
        r.CacheAfter = Read().Standby; Log.Write("RAM: " + r.Text); return r;
    }

    static long pi, pt;
    public static int Cpu()
    {
        long i, k, u; if (!GetSystemTimes(out i, out k, out u)) return 0;
        long di = i - pi, dt = k + u - pt; pi = i; pt = k + u;
        return dt <= 0 ? 0 : (int)Math.Max(0, Math.Min(100, 100 - di * 100 / dt));
    }
    // Gabungkan proses bernama sama (misalnya semua proses chrome.exe)
    public static List<KeyValuePair<string, long>> Top(int n)
    {
        var d = new Dictionary<string, long>();
        foreach (var p in Process.GetProcesses()) using (p) try
        { if (p.Id <= 4 || p.ProcessName == "Memory Compression") continue; long v; d.TryGetValue(p.ProcessName, out v); d[p.ProcessName] = v + p.WorkingSet64; } catch { }
        return d.OrderByDescending(x => x.Value).Take(n).ToList();
    }
}
