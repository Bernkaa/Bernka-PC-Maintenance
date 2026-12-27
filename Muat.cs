// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

// Bagian file yang dibaca sebuah game di awal permainan, berurutan sejak pertama kali dibaca
class MuatProfil { public int V = 1, Sesi, Langsung; public string Waktu = ""; public List<MuatFile> File = new List<MuatFile>(); public List<int> Blok = new List<int>(); }   // Blok: nomor file, blok awal, jumlah blok, berulang
class MuatFile { public string F; public long U, W; }

// Mempelajari bagian file mana yang dibaca game, dengan mendengarkan catatan Windows (ETW). Proses game tidak disentuh.
class FileMeter : Etw
{
    static readonly Guid KernelDisk = new Guid("C7BDE69A-E1E0-4177-B6EF-283AD1525271"), KernelFile = new Guid("EDD08927-9CC4-4E65-B970-C2560FB5C289");
    public const int Block = 256 << 10; const int MaxFiles = 60000, MinSize = 4 << 10, MaxOpen = 800;   // file kecil ikut dicatat, karena ikon dan gambar inventory sering berupa file kecil
    // Windows mencatat nomor, bukan nama. obj = nomor file yang dibuka setelah pencatatan dimulai (-1 = bukan file game), keys = nomor file yang sudah terbuka sebelumnya.
    readonly object gate = new object(); readonly int me = Process.GetCurrentProcess().Id; readonly Dictionary<long, int> obj = new Dictionary<long, int>(), keys = new Dictionary<long, int>(); readonly Dictionary<string, int> names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); readonly List<long[]> pending = new List<long[]>(); bool named;
    readonly HashSet<long> seen = new HashSet<long>(); readonly List<long> order = new List<long>(); long direct, total, askBytes, diskBytes; readonly Dictionary<long, int> read = new Dictionary<long, int>(); public readonly List<string> Files = new List<string>(); public readonly string Root;
    public long Bytes { get { lock (gate) return (long)order.Count * Block; } }
    public int DirectPercent { get { lock (gate) return total == 0 ? 0 : (int)(direct * 100 / total); } }
#if TEST
    int disk; long diskAll; public string Uji { get { lock (gate) return "diminta " + (askBytes >> 20) + " MB, dari drive " + (diskBytes >> 20) + " MB, " + disk + " kejadian drive " + (diskAll >> 20) + " MB, file dikenal " + obj.Values.Count(x => x >= 0); } }
#endif
    // Bagian permintaan baca game yang dijawab dari RAM tanpa menunggu drive; -1 = terlalu sedikit data
    public int RamPercent { get { lock (gate) return askBytes < 32 << 20 ? -1 : (int)(Math.Max(0, askBytes - diskBytes) * 100 / askBytes); } }
    public int Known { get { lock (gate) return keys.Count; } }

    public FileMeter(string root) : base("BernkaPC-File", 64)
    {
        Root = root; foreach (var f in Walk(Root, 0).OrderByDescending(x => x.Length).Take(MaxFiles)) { names[f.FullName.Substring(2)] = Files.Count; Files.Add(f.FullName); } Begin(() => { Enable(KernelFile, 0x1A0, 12, 13, 14, 15); Enable(KernelDisk, 0, 10); });
    }
    // Untuk file yang sudah dibuka game sebelum pencatatan dimulai: dibuka lalu ditutup tanpa dibaca, supaya nomornya muncul di catatan
    public void Identify(Func<bool> stop)
    {
        for (int i = 0; i < Files.Count && i < MaxOpen && !stop(); i++) try { using (new FileStream(Files[i], FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1)) { } } catch { }
        for (int i = 0; i < 25 && !stop(); i++) Thread.Sleep(100);
        lock (gate) { named = true; foreach (var p in pending) { int f; if (keys.TryGetValue(p[0], out f)) Hit(f, p[1], p[2]); } pending.Clear(); }
    }
    static IEnumerable<FileInfo> Walk(string dir, int depth)
    {
        if (depth > 12) yield break; FileInfo[] fs = new FileInfo[0]; DirectoryInfo[] ds = new DirectoryInfo[0]; try { var d = new DirectoryInfo(dir); if (depth > 0 && (d.Attributes & FileAttributes.ReparsePoint) != 0) yield break; fs = d.GetFiles(); ds = d.GetDirectories(); } catch { }
        foreach (var f in fs) if (f.Length >= MinSize) yield return f; foreach (var d in ds) foreach (var f in Walk(d.FullName, depth + 1)) yield return f;
    }
    void Hit(int f, long off, long size)
    {
        if (off < 0 || size <= 0 || size > 64 << 20) return;
        for (long b = off / Block; b <= (off + size - 1) / Block; b++) { long id = (long)f << 32 | b; if (seen.Add(id)) order.Add(id); }
    }
    protected override void OnEvent(int pid, int id, int ver, long time, IntPtr d, int len)
    {
        bool v1 = ver >= 1; int f;
        if (id == 10)   // drive benar-benar membaca. Windows mencatat nomor isi filenya, sama dengan "key" di kejadian baca.
        {
            if (len < 32) return; long fo10 = Marshal.ReadInt64(d, 24);
#if TEST
            disk++; diskAll += (uint)Marshal.ReadInt32(d, 8);
#endif
            lock (gate) if (!Muat.Loading && read.ContainsKey(fo10)) diskBytes += (uint)Marshal.ReadInt32(d, 8); return;
        }
        if (id == 12)
        {
            int at = v1 ? 32 : 36; if (len <= at + 2) return; var n = Marshal.PtrToStringUni(IntPtr.Add(d, at), (len - at) / 2).TrimEnd('\0'); int cut = n.StartsWith(@"\Device\", StringComparison.OrdinalIgnoreCase) ? n.IndexOf('\\', 8) : -1; if (cut < 0 || !names.TryGetValue(n.Substring(cut), out f)) f = -1;
            lock (gate) obj[Marshal.ReadInt64(d, v1 ? 8 : 16)] = f; return;
        }
        if (id == 13 || id == 14)
        {
            if (len < (v1 ? 28 : 32)) return; long o = Marshal.ReadInt64(d, v1 ? 8 : 16); lock (gate) { if (pid == me && !named && obj.TryGetValue(o, out f) && f >= 0) keys[Marshal.ReadInt64(d, v1 ? 16 : 24)] = f; if (id == 14) obj.Remove(o); } return;
        }
        if (id != 15 || len < (v1 ? 44 : 48) || pid == me) return; long off = Marshal.ReadInt64(d), fo = Marshal.ReadInt64(d, v1 ? 16 : 24), key = Marshal.ReadInt64(d, v1 ? 24 : 32); int size = Marshal.ReadInt32(d, v1 ? 36 : 40), flags = Marshal.ReadInt32(d, v1 ? 40 : 44);
        lock (gate)
        {
            if (!obj.TryGetValue(fo, out f) && !keys.TryGetValue(key, out f)) { if (!named && pending.Count < 300000) pending.Add(new[] { key, off, (long)size }); return; }
            if (f < 0) return; total++; read[key] = f; if ((flags & 0x42) == 0 && !Muat.Loading) askBytes += size; if ((flags & 1) != 0 && (flags & 0x42) == 0) direct++;   // dibaca langsung dari drive, melewati cache Windows
            Hit(f, off, size);
        }
    }
    // Menggabungkan dengan hasil sesi sebelumnya. File yang berubah karena pembaruan game dipelajari dari awal.
    public MuatProfil Merge(MuatProfil old)
    {
        var p = new MuatProfil { Sesi = (old == null ? 0 : old.Sesi) + 1, Langsung = DirectPercent, Waktu = DateTime.UtcNow.ToString("o") }; var idx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); var have = new HashSet<long>(); long cap = Muat.MaxBytes / Block;
        Action<string, long> add = (rel, b) =>
        {
            int f; if (!idx.TryGetValue(rel, out f)) { FileInfo i; try { i = new FileInfo(Path.Combine(Root, rel)); if (!i.Exists) return; } catch { return; } f = p.File.Count; p.File.Add(new MuatFile { F = rel, U = i.Length, W = i.LastWriteTimeUtc.Ticks }); idx[rel] = f; }
            if (b * Block >= p.File[f].U || have.Count >= cap || !have.Add((long)f << 32 | b)) return; int n = p.Blok.Count; if (n > 0 && p.Blok[n - 3] == f && p.Blok[n - 2] + p.Blok[n - 1] == b) p.Blok[n - 1]++; else { p.Blok.Add(f); p.Blok.Add((int)b); p.Blok.Add(1); }
        };
        if (old != null) for (int i = 0; i + 2 < old.Blok.Count; i += 3) { var f = old.File[old.Blok[i]]; if (Muat.Same(Root, f)) for (int k = 0; k < old.Blok[i + 2]; k++) add(f.F, old.Blok[i + 1] + k); }
        lock (gate) foreach (var o in order) add(Files[(int)(o >> 32)].Substring(Root.Length), o & 0xffffffff); return p;
    }
}

// Menyiapkan file game di RAM sebelum dibutuhkan, supaya gambar karakter, senjata, dan peta tidak menunggu drive.
// Yang diisi adalah cache Windows, jadi memorinya langsung dilepas lagi bila game atau aplikasi lain membutuhkannya.
static class Muat
{
    [DllImport("kernel32", SetLastError = true)] static extern bool SetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle h, int cls, ref int v, int len);
    public const long MaxBytes = 8L << 30; const long Reserve = 2L << 30; public static double LearnSeconds = 7200;   // sepanjang sesi, supaya menu dan inventory ikut dipelajari
    static readonly object gate = new object(); static string game; static volatile bool stop, loading; static volatile string status = ""; static Thread th; static bool warmed, early, earlyDone; static readonly double born = Perf.Clock; public static double EarlySeconds = 90;
    public static bool Loading { get { return loading; } }
    public static string Status { get { return status; } }

    // Folder utama game. Untuk game yang ditambahkan sendiri, naik dari folder seperti Binaries\Win64.
    public static string RootOf(GameEntry g)
    {
        if (g.Steam) return g.Folder; string d; try { d = Path.GetDirectoryName(Path.GetFullPath(g.Exe)); } catch { return null; } if (d == null) return null;
        for (int i = 0; i < 3 && Regex.IsMatch(Path.GetFileName(d), @"^(win(64|32|dows|gdk)|x64|x86|bin|binaries)$", RegexOptions.IgnoreCase); i++) { var up = Path.GetDirectoryName(d); if (up == null) return null; d = up; }
        d = d.TrimEnd('\\') + "\\"; if (d.Length <= 3 || !Directory.Exists(d)) return null; Func<Environment.SpecialFolder, string> sf = x => Environment.GetFolderPath(x).TrimEnd('\\') + "\\"; var user = sf(Environment.SpecialFolder.UserProfile);
        foreach (var x in new[] { user, user + "Downloads\\", sf(Environment.SpecialFolder.DesktopDirectory), sf(Environment.SpecialFolder.MyDocuments), sf(Environment.SpecialFolder.ProgramFiles), sf(Environment.SpecialFolder.ProgramFilesX86), sf(Environment.SpecialFolder.LocalApplicationData), sf(Environment.SpecialFolder.ApplicationData) }) if (d.Equals(x, StringComparison.OrdinalIgnoreCase)) return null;
        return d.StartsWith(Sys.WinDir + "\\", StringComparison.OrdinalIgnoreCase) ? null : d;
    }
    static string FileOf(string root) { using (var h = System.Security.Cryptography.SHA256.Create()) return Path.Combine(Config.Dir, "muat", BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(root.ToLowerInvariant())), 0, 8).Replace("-", "").ToLowerInvariant() + ".json"); }
    static JavaScriptSerializer J { get { return new JavaScriptSerializer { MaxJsonLength = 32 << 20 }; } }
    public static MuatProfil Load(string root)
    {
        try
        {
            var f = FileOf(root); if (!File.Exists(f)) return null; var p = J.Deserialize<MuatProfil>(File.ReadAllText(f)); if (p == null || p.V != 1 || p.File == null || p.Blok == null || p.Blok.Count % 3 != 0) return null;
            foreach (var x in p.File) if (string.IsNullOrEmpty(x.F) || x.F.Contains("..") || x.F.Contains(":") || x.F.StartsWith("\\") || x.F.StartsWith("/")) return null;
            for (int i = 0; i < p.Blok.Count; i += 3) if (p.Blok[i] < 0 || p.Blok[i] >= p.File.Count || p.Blok[i + 1] < 0 || p.Blok[i + 2] < 1 || p.Blok[i + 2] > MaxBytes / FileMeter.Block) return null; return p;
        }
        catch { return null; }
    }
    public static void Save(string root, MuatProfil p) { var f = FileOf(root); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f + ".tmp", J.Serialize(p)); if (File.Exists(f)) File.Delete(f); File.Move(f + ".tmp", f); }
    public static bool Same(string root, MuatFile f) { try { var i = new FileInfo(Path.Combine(root, f.F)); return i.Exists && i.Length == f.U && i.LastWriteTimeUtc.Ticks == f.W; } catch { return false; } }

    static long Room() { var m = Ram.Read(); return m.Free + m.Standby - Reserve; }
    // Membaca bagian yang sudah dipelajari, dengan prioritas drive rendah supaya tidak berebut dengan game. Mengembalikan jumlah byte.
    public static long Warm(string root, MuatProfil p, Func<bool> cancel, Action<long, long> progress, long used = 0)
    {
        long budget = Math.Min(MaxBytes, Room() * 65 / 100) - used; if (budget < 128 << 20) return 0; var pick = new List<long[]>(); long want = 0; var ok = p.File.Select(f => Same(root, f)).ToArray();
        for (int i = 0; i < p.Blok.Count && want < budget; i += 3) if (ok[p.Blok[i]]) { long n = Math.Min(Math.Min((long)p.Blok[i + 2] * FileMeter.Block, p.File[p.Blok[i]].U - (long)p.Blok[i + 1] * FileMeter.Block), budget - want); if (n <= 0) continue; pick.Add(new[] { p.Blok[i], (long)p.Blok[i + 1] * FileMeter.Block, n }); want += n; }
        long done = 0, check = 256 << 20; var buf = new byte[1 << 20]; int hint = Cleaner.IsSsd(root.Substring(0, 2)) == true ? 1 : 0;
        foreach (var g in pick.GroupBy(x => x[0]))
        {
            if (cancel()) break;
            try
            {
                using (var s = new FileStream(Path.Combine(root, p.File[(int)g.Key].F), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1))
                {
                    int h = hint; SetFileInformationByHandle(s.SafeFileHandle, 12, ref h, 4);
                    foreach (var r in g.OrderBy(x => x[1]))
                    {
                        s.Position = r[1]; long left = r[2]; while (left > 0 && !cancel()) { int n = s.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n <= 0) break; left -= n; done += n; if (progress != null) progress(done, want); if (done > check) { check += 256 << 20; if (Room() < 0) return done; } }
                    }
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        return done;
    }

    // Dipanggil berkala. name = game yang sedang berjalan, atau null.
    public static void Update(string name, bool mode)
    {
        lock (gate)
        {
            if (!Config.Cur.Preload || !mode)
            {
                // Sekali setelah aplikasi berjalan sebentar: siapkan game terakhir selagi PC santai, supaya tidak berebut drive saat game dibuka
                if (Config.Cur.Preload && Config.Cur.AutoGame && name == null && !earlyDone && System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus != System.Windows.Forms.PowerLineStatus.Offline && Perf.Clock - born > EarlySeconds) { earlyDone = early = true; if (Config.Cur.LastGame != "") Run(Config.Cur.LastGame, false, true); return; }
                if (early && name == null && Config.Cur.Preload && th != null && th.IsAlive) return; early = false; warmed = false; Halt(); return;
            }
            early = false;
            if (name == null)
            {
                if (game != null) { Halt(); return; } if (warmed) return; warmed = true;
                // Mode Game dinyalakan sebelum game dibuka: siapkan game yang terakhir dimainkan
                var last = Config.Cur.LastGame; if (last != "") Run(last, false); return;
            }
            if (game == name) return; Halt(); if (th != null && th.IsAlive) return; warmed = true; game = name; if (Config.Cur.LastGame != name || !Config.Cur.RecentGames.Contains(name)) { var c = Config.Cur; c.LastGame = name; c.RecentGames = new[] { name }.Concat(c.RecentGames.Where(x => x != name)).Take(3).ToList(); Config.Save(); } Run(name, true);
        }
    }
    static void Halt() { game = null; stop = true; }
    public static void Stop() { Thread t; lock (gate) { Halt(); t = th; } if (t != null) t.Join(8000); }
    static void Run(string name, bool learn, bool others = false)
    {
        if (th != null && th.IsAlive) { stop = true; return; } var e = GameList.Active().FirstOrDefault(x => x.Name == name); var root = e == null ? null : RootOf(e); if (root == null) return; stop = false; loading = true;
        th = new Thread(() => { try { Work(name, root, learn); if (others) Others(name); } catch (Exception x) { Perf.Fault("siapkan_file", x); } finally { loading = false; if (stop) status = ""; } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start();
    }
    // Selagi PC santai: game lain yang baru dimainkan ikut disiapkan, tanpa menggeser game terakhir
    static void Others(string name)
    {
        long used = last; foreach (var n in Config.Cur.RecentGames.Where(x => x != name).ToList()) { if (stop) return; var e = GameList.Active().FirstOrDefault(x => x.Name == n); var root = e == null ? null : RootOf(e); var p = root == null ? null : Load(root); if (p == null || p.Blok.Count == 0 || p.Langsung >= 50) continue; loading = true; used += Warm(root, p, () => stop, null, used); }
    }
    static long last;
    static string Gb(long b) { return Sys.Size(b); }
    static void Work(string name, string root, bool learn)
    {
        var p = Load(root); DateTime at; bool due = learn && (p == null || p.Sesi < 8 || !DateTime.TryParse(p.Waktu, null, System.Globalization.DateTimeStyles.RoundtripKind, out at) || DateTime.UtcNow - at > TimeSpan.FromDays(7) || p.File.Any(f => !Same(root, f))); FileMeter m = null; Thread kenal = null; double t0 = Perf.Clock; long ready = 0; double sec = 0;
        try
        {
            if (due) try { m = new FileMeter(root); var mm = m; kenal = new Thread(() => { try { mm.Identify(() => stop); } catch (Exception x) { Perf.Fault("pelajari_file", x); } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; kenal.Start(); } catch (Exception x) { Perf.Fault("pelajari_file", x); }
            if (p != null && p.Blok.Count > 0 && p.Langsung < 50)
            {
                double w = Perf.Clock; ready = Warm(root, p, () => stop, (a, b) => status = Tr("Menyiapkan gambar dan file ") + name + Tr(" di RAM: ") + Gb(a) + Tr(" dari ") + Gb(b) + "."); sec = Perf.Clock - w; last = ready; if (ready > 0 && !stop) status = Tr("File ") + name + Tr(" siap di RAM (") + Gb(ready) + ").";
            }
            else if (p != null && p.Langsung >= 50) status = name + Tr(" membaca langsung dari drive, jadi filenya tidak bisa disiapkan lebih dulu.");
            else if (m != null) status = Tr("Mempelajari file yang dibaca ") + name + Tr(". Di sesi berikutnya file ini disiapkan lebih dulu.");
            loading = false; if (m != null) { double save = Perf.Clock + 600, baru = Perf.Clock; long lihat = 0; while (!stop && Perf.Clock - t0 < LearnSeconds) { Thread.Sleep(500); long kini = m.Bytes; if (kini - lihat > 32 << 20) { lihat = kini; baru = Perf.Clock; } if (Perf.Clock - baru > 1500) break;   // 25 menit tanpa file baru: berhenti mencatat supaya game tidak terbebani
                if (Perf.Clock > save) { save = Perf.Clock + 600; if (m.Bytes > 0) Save(root, m.Merge(p)); } } }
        }
        finally
        {
            long got = 0; int dariRam = -1; int direct = p == null ? 0 : p.Langsung; if (m != null) { Thread.Sleep(1200); if (kenal != null) kenal.Join(3000); m.Dispose(); got = m.Bytes; direct = m.DirectPercent; dariRam = m.RamPercent; if (got > 0) Save(root, m.Merge(p)); }
            if (ready > 0 || got > 0) Perf.Write("siap_file", Perf.R("game", name, "siap_mb", ready >> 20, "detik", Math.Round(sec, 1), "dipelajari_mb", got >> 20, "langsung_persen", direct, "dari_ram_persen", dariRam < 0 ? null : (object)dariRam));
        }
    }
}
