// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;

class CleanTask
{
    public string Id, Title, Note; public bool Default;
    public Func<long> Measure;                  // null = bukan pembersihan file
    public Func<Func<bool>, string> Run;        // argumen: apakah dibatalkan; hasil: keterangan singkat
    public long Freed;
    public bool On { get { bool v; return Config.Cur.Clean.TryGetValue(Id, out v) ? v : Default; } set { Config.Cur.Clean[Id] = value; } }
}

static class Cleaner
{
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr h, string root, int flags);
    [StructLayout(LayoutKind.Sequential)] struct RB { public int cb; public long size, items; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref RB i);
    [DllImport("dnsapi")] static extern bool DnsFlushResolverCache();
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string n, uint a, int s, IntPtr x, int c, int f, IntPtr t);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] static extern bool DeviceIoControl(IntPtr h, int code, int[] i, int il, byte[] o, int ol, out int ret, IntPtr ov);

    // true = SSD, false = hard disk, null = tidak diketahui
    public static bool? IsSsd(string drive = null)
    {
        try
        {
            var h = CreateFile(@"\\.\" + (drive ?? Sys.WinDir.Substring(0, 2)), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h == new IntPtr(-1)) return null;
            var o = new byte[12]; int r; bool ok = DeviceIoControl(h, 0x2D1400, new[] { 7, 0, 0 }, 12, o, 12, out r, IntPtr.Zero); CloseHandle(h);
            return ok && r >= 9 ? (bool?)(o[8] == 0) : null;
        }
        catch { return null; }
    }

    // Menelusuri folder tanpa pernah masuk ke junction atau symlink, supaya tidak menghapus isi folder lain
    static bool Link(string d) { try { return (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0; } catch { return true; } }
    // Cache shader game tidak pernah dihapus oleh fungsi mana pun, supaya game tidak perlu menyusunnya ulang. Dicek di sini karena semua penghapusan file lewat Walk.
    static readonly System.Text.RegularExpressions.Regex keepDir = new System.Text.RegularExpressions.Regex(@"shader|pipeline_?cache|^D3DSCache$|^(DX|DXC|GL|OGL|VK|Vulkan|NV|GPU|PSO|DXVK)_?Cache$|^NVIDIA Corporation$|^AMD$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static readonly System.Text.RegularExpressions.Regex keepFile = new System.Text.RegularExpressions.Regex(@"shader|pipeline_?cache|pso_?cache|dxvk-cache|\.(cso|nvph|dxbc|dxil|spv)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static bool ShaderDir(string d) { return keepDir.IsMatch(Path.GetFileName(d.TrimEnd('\\'))); }
    // Untuk folder yang dituju langsung: folder induknya di dalam AppData ikut dicek
    static bool InShader(string d) { var l = Sys.Local.TrimEnd('\\') + "\\"; return d.StartsWith(l, StringComparison.OrdinalIgnoreCase) && d.Substring(l.Length).Split('\\').Any(x => x != "" && ShaderDir(x)); }
    static void Walk(string dir, DateTime before, Action<FileInfo> file, Action<string> after, Func<bool> cancel)
    {
        if (cancel() || !Directory.Exists(dir) || Link(dir) || ShaderDir(dir)) return;
        string[] fs = new string[0], ds = new string[0];
        try { fs = Directory.GetFiles(dir); ds = Directory.GetDirectories(dir); } catch { }
        foreach (var f in fs)
        {
            if (cancel()) return; if (keepFile.IsMatch(Path.GetFileName(f))) continue;
            try { var i = new FileInfo(f); if (i.LastWriteTimeUtc < before && i.CreationTimeUtc < before) file(i); } catch { }
        }
        foreach (var d in ds) { Walk(d, before, file, after, cancel); if (after != null && !Link(d) && !ShaderDir(d)) after(d); }
    }
    public static long Measure(IEnumerable<string> dirs, TimeSpan age)
    { long n = 0; foreach (var d in dirs.Where(x => !InShader(x))) Walk(d, DateTime.UtcNow - age, f => n += f.Length, null, () => false); return n; }
    public static long Delete(IEnumerable<string> dirs, TimeSpan age, Func<bool> cancel, out int skipped)
    {
        long n = 0; int sk = 0; var before = DateTime.UtcNow - age;
        foreach (var d in dirs.Where(x => !InShader(x))) Walk(d, before, f =>
        {
            long l = f.Length;
            try { if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); n += l; } catch { sk++; }   // sedang dipakai: lewati
        }, x => { try { if (Directory.GetLastWriteTimeUtc(x) < before || age == TimeSpan.Zero) Directory.Delete(x, false); } catch { } }, cancel);
        skipped = sk; return n;
    }

    static CleanTask Files(string id, string title, string note, bool def, double hours, Func<IEnumerable<string>> dirs, Func<string> blocked = null)
    {
        var t = new CleanTask { Id = id, Title = title, Note = note, Default = def }; var age = TimeSpan.FromHours(hours);
        t.Measure = () => Measure(dirs(), age);
        t.Run = c =>
        {
            var b = blocked == null ? null : blocked(); if (b != null) return b;
            int sk; t.Freed = Delete(dirs(), age, c, out sk);
            return Sys.Size(t.Freed) + Tr(" dibersihkan") + (sk > 0 ? ", " + sk + Tr(" file sedang dipakai dilewati") : "");
        };
        return t;
    }

    class Browser { public string Name, Proc, Root; public bool Firefox; }
    static readonly Browser[] Browsers = {
        new Browser { Name = "Chrome", Proc = "chrome", Root = @"Google\Chrome\User Data" }, new Browser { Name = "Edge", Proc = "msedge", Root = @"Microsoft\Edge\User Data" },
        new Browser { Name = "Brave", Proc = "brave", Root = @"BraveSoftware\Brave-Browser\User Data" }, new Browser { Name = "Firefox", Proc = "firefox", Root = @"Mozilla\Firefox\Profiles", Firefox = true } };
    static bool Running(string p) { var a = Process.GetProcessesByName(p); foreach (var x in a) x.Dispose(); return a.Length > 0; }
    static IEnumerable<string> BrowserDirs(bool closedOnly)
    {
        foreach (var b in Browsers)
        {
            var root = Path.Combine(Sys.Local, b.Root); if (!Directory.Exists(root) || closedOnly && Running(b.Proc)) continue;
            foreach (var prof in Directory.GetDirectories(root))
                foreach (var s in b.Firefox ? new[] { "cache2" } : new[] { "Cache", "Code Cache" })
                { var d = Path.Combine(prof, s); if (Directory.Exists(d)) yield return d; }
        }
    }

    public static List<CleanTask> All()
    {
        var w = Sys.WinDir; var l = Sys.Local; var pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData); var ssd = IsSsd();
        var L = new List<CleanTask>();
        L.Add(Files("temp", Tr("File sementara"), Tr("Folder Temp Windows dan aplikasi. File yang berumur kurang dari 24 jam tidak disentuh, begitu juga cache shader game."), true, 24, () => Edisi.Toko ? new[] { Path.Combine(l, "Temp") } : new[] { Path.Combine(l, "Temp"), Path.Combine(w, "Temp") }));
        L.Add(Files("wer", Tr("Laporan error lama"), Tr("Sisa laporan saat aplikasi atau Windows pernah berhenti mendadak."), true, 24, () => new[] { Path.Combine(l, "CrashDumps"), Path.Combine(l, @"Microsoft\Windows\WER"), Path.Combine(pd, @"Microsoft\Windows\WER\ReportArchive"), Path.Combine(pd, @"Microsoft\Windows\WER\ReportQueue"), Path.Combine(w, "Minidump") }));
        var br = Files("browser", Tr("Cache browser"), Tr("Chrome, Edge, Brave, Firefox. Kata sandi, riwayat, dan login tidak ikut terhapus. Browser yang terbuka dilewati."), true, 0, () => BrowserDirs(true));
        var run0 = br.Run; br.Run = c => { var open = Browsers.Where(b => Directory.Exists(Path.Combine(l, b.Root)) && Running(b.Proc)).Select(b => b.Name).ToArray(); return run0(c) + (open.Length > 0 ? ". " + string.Join(", ", open) + Tr(" sedang terbuka, dilewati") : ""); };
        L.Add(br);
        L.Add(new CleanTask { Id = "dns", Title = Tr("Segarkan alamat internet (DNS)"), Note = Tr("Membantu bila situs atau server game gagal dibuka setelah alamatnya berubah."), Default = true, Run = c => DnsFlushResolverCache() ? Tr("Selesai") : Tr("Tidak berhasil") });
        L.Add(new CleanTask { Id = "disk", Title = ssd == false ? Tr("Defrag hard disk sistem") : ssd == true ? Tr("Jaga kecepatan SSD") : Tr("Optimalkan drive sistem"), Default = ssd == true,
            Note = ssd == false ? Tr("Merapikan data di hard disk. Bisa memakan waktu berjam-jam, jalankan saat PC tidak dipakai.") : ssd == null ? Tr("Jenis drive tidak dikenali, jadi Windows yang memilih cara optimasinya.") : Tr("Memberi tahu SSD blok mana yang sudah kosong. Bukan defrag, tidak mengurangi umur SSD."),
            Run = c => { int x = Sys.Run("defrag.exe", w.Substring(0, 2) + (ssd == true ? " /L" : " /O"), 6 * 3600 * 1000); return x == 0 ? Tr("Selesai") : Tr("Drive ini tidak mendukung optimasi (kode ") + x + ")"; } });
        L.Add(new CleanTask { Id = "ram", Title = Tr("Bersihkan RAM"), Note = Tr("Melepas memori aplikasi latar dan mengosongkan cache."), Default = true, Run = c => Ram.Clean().Text.TrimEnd('.') });
        var bin = new CleanTask { Id = "bin", Title = Tr("Isi Recycle Bin"), Note = Tr("Dihapus permanen dan tidak bisa dikembalikan."), Default = false, Measure = BinSize };
        bin.Run = c => { long n = BinSize(); if (n == 0) return Tr("Sudah kosong"); int h = SHEmptyRecycleBin(IntPtr.Zero, null, 7); if (h != 0) return Tr("Tidak berhasil"); bin.Freed = n; return Sys.Size(n) + Tr(" dibersihkan"); };
        L.Add(bin);
        var wu = Files("wu", Tr("Unduhan Windows Update"), Tr("Sisa unduhan pembaruan. Pembaruan yang belum terpasang akan diunduh ulang."), false, 0, () => new[] { Path.Combine(w, @"SoftwareDistribution\Download") });
        var run1 = wu.Run; wu.Run = c => { var st = new List<string>(); try { Services.Stop(new[] { "wuauserv", "bits" }, st.Add); return run1(c); } finally { Services.Start(st); } };
        L.Add(wu);
        L.Add(new CleanTask { Id = "sfc", Title = Tr("Perbaiki file sistem Windows"), Note = Tr("Menjalankan DISM lalu SFC bawaan Windows. Biasanya 10 sampai 30 menit dan butuh internet."), Default = false,
            Run = c => { int d = Sys.Run("dism.exe", "/Online /Cleanup-Image /RestoreHealth", 3600 * 1000); if (c()) return Tr("DISM selesai (kode ") + d + Tr("), SFC dibatalkan"); int s = Sys.Run("sfc.exe", "/scannow", 3600 * 1000);
                return d == 0 && s == 0 ? Tr("File sistem sudah diperiksa dan baik") : Tr("Ada yang belum bisa diperbaiki (DISM ") + d + ", SFC " + s + Tr("). Rinciannya di C:\\Windows\\Logs\\CBS\\CBS.log"); } });
        if (Edisi.Toko) { L.RemoveAll(x => new[] { "dns", "disk", "wu", "sfc" }.Contains(x.Id)); L.First(x => x.Id == "ram").Note = Tr("Melepas memori aplikasi latar."); L.First(x => x.Id == "temp").Note = Tr("Folder Temp Anda. File yang berumur kurang dari 24 jam tidak disentuh, begitu juga cache shader game."); }
        return L;
    }
    static long BinSize() { try { var r = new RB { cb = Marshal.SizeOf(typeof(RB)) }; return SHQueryRecycleBin(null, ref r) == 0 ? r.size : 0; } catch { return 0; } }
}

static class Services
{
    // Menghentikan sementara (tipe startup tidak diubah). Mengembalikan yang benar-benar dihentikan.
    public static List<string> Stop(IEnumerable<string> names, Action<string> before = null)
    {
        var done = new List<string>();
        foreach (var n in names) try
        {
            using (var s = new ServiceController(n))
            {
                if (s.Status != ServiceControllerStatus.Running || !s.CanStop || s.DependentServices.Any(d => d.Status == ServiceControllerStatus.Running)) continue;
                if (before != null) before(n);
                // Layanan yang baru mulai kadang menolak perintah pertama, jadi dicoba sekali lagi
                try { s.Stop(); } catch (InvalidOperationException) { Thread.Sleep(2000); s.Refresh(); if (s.Status == ServiceControllerStatus.Running) s.Stop(); }
                s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30)); done.Add(n);
            }
        }
        catch (Exception e) { Log.Write("Layanan " + n + Tr(" tidak bisa dihentikan: ") + e.Message); }
        return done;
    }
    public static bool CanPause(string n) { try { using (var s = new ServiceController(n)) return s.Status == ServiceControllerStatus.Running && s.CanStop && !s.DependentServices.Any(d => d.Status == ServiceControllerStatus.Running); } catch { return false; } }
    // Semua layanan diminta berhenti bersamaan, tanpa menunggu satu per satu
    public static List<Thread> StopAll(IEnumerable<string> names) { return names.Select(n => { var t = new Thread(() => Stop(new[] { n })) { IsBackground = true }; t.Start(); return t; }).ToList(); }
    public static bool Start(IEnumerable<string> names)
    {
        bool ok = true;
        foreach (var n in names) try
        {
            using (var s = new ServiceController(n))
            {
                if (s.Status == ServiceControllerStatus.StopPending) s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                if (s.Status == ServiceControllerStatus.Stopped) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); }
            }
        }
        catch (Exception e) { ok = false; Log.Write("Layanan " + n + Tr(" tidak bisa dijalankan lagi: ") + e.Message); }
        return ok;
    }
}
