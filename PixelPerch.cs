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
using Microsoft.Win32;

// Menyalakan dan mematikan mesin Dynamic Island. Mesinnya dibangun dari PixelPerch buatan Rover1218 (MIT, https://github.com/Rover1218/PixelPerch),
// disesuaikan oleh dynamic-island/ubah.py, lalu disertakan di dalam .exe ini. Ia tetap proses tersendiri dengan hak biasa.
static class PixelPerch
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("user32")] static extern bool PostMessage(IntPtr w, uint m, IntPtr a, IntPtr b);
    const uint Quit = 0x8000 + 11, EndSession = 0x16;   // pesan keluar yang juga dipakai installer PixelPerch, dan pesan tutup baku Windows sebagai cadangan
    const string Family = "Rover1218.PixelPerch_307vtpx71x2z8", TaskKey = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\" + Family + @"\PixelPerch";
    public static bool Supported { get { return Environment.OSVersion.Version.Build >= 19041; } }

    public static bool Old { get { return Environment.OSVersion.Version.Build < 22000; } }   // Windows 10
    // Mesin Dynamic Island dibuat dari kode PixelPerch (dynamic-island/ubah.py), tersimpan di dalam .exe ini, dan memakai identitas Bernka PC
    static string Home { get { return Edisi.Toko ? AppDomain.CurrentDomain.BaseDirectory : Path.Combine(Sys.Local, @"Programs\Bernka Dynamic Island"); } }
    public static string Exe { get { return Path.Combine(Home, "BernkaIsland.exe"); } }
    // Salinan PixelPerch asli yang dipasang versi 1.4.0 sampai 1.8.0, atau null
    static string OldExe
    {
        get
        {
            string d = null; try { using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(OldKey)) d = k == null ? null : k.GetValue("InstallLocation") as string; } catch { }
            foreach (var x in new[] { d, Path.Combine(Sys.Local, @"Programs\PixelPerch") }) try { if (!string.IsNullOrEmpty(x) && Path.IsPathRooted(x)) { var f = Path.Combine(x, "pixelperch.exe"); if (File.Exists(f)) return f; } } catch (ArgumentException) { }
            return null;
        }
    }
    const string OldKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PixelPerch", RunName = "Bernka Dynamic Island";
    static bool FromStore { get { return Directory.Exists(Path.Combine(Sys.Local, "Packages", Family)); } }
    // Di edisi Store mesinnya selalu ada di paket, jadi yang dihitung adalah pengguna sudah pernah mengaktifkannya
    public static bool Installed { get { return Edisi.Toko ? File.Exists(Exe) && File.Exists(Path.Combine(DataDir, "config.toml")) : File.Exists(Exe) || OldExe != null || FromStore; } }

    static readonly object gate = new object(); static byte[] engine;
    static byte[] Engine
    {
        get
        {
            if (engine != null) return engine; using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("pulau.gz")) { if (s == null) return null; using (var z = new System.IO.Compression.GZipStream(s, System.IO.Compression.CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); return engine = m.ToArray(); } }
        }
    }
    // File yang sedang dipegang antivirus tidak langsung dianggap berbeda, supaya mesinnya tidak dipasang ulang tanpa perlu
    static bool Current
    {
        get
        {
            var e = Engine; if (e == null) return File.Exists(Exe); var f = new FileInfo(Exe); if (!f.Exists || f.Length != e.Length) return false;
            for (int i = 0; i < 10; i++) try { using (var s = new FileStream(Exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray().SequenceEqual(e); } } catch (IOException) { Thread.Sleep(200); } catch (UnauthorizedAccessException) { Thread.Sleep(200); } return true;
        }
    }

    // Memasang atau memperbarui mesinnya, dan memindahkan pengaturan dari PixelPerch asli. Yang sedang menyala dinyalakan lagi.
    public static void Ensure()
    {
        if (Edisi.Toko) { if (!File.Exists(Exe)) throw new Exception(Tr("Mesin Dynamic Island tidak ada di versi ini.")); return; }
        lock (gate)
        {
            bool punya = File.Exists(Exe); var lama = OldExe; bool toko = !punya && FromStore; if (Current && lama == null && !toko) return; var isi = Engine; if (isi == null) throw new Exception(Tr("Mesin Dynamic Island tidak ada di versi ini.")); bool nyala = Running, masuk = nyala || AtSignIn; Close();
            Directory.CreateDirectory(Home); if ((File.GetAttributes(Home) & FileAttributes.ReparsePoint) != 0) throw new Exception(Tr("Folder Dynamic Island tidak seperti biasanya, jadi tidak diubah.")); var data = Path.Combine(Home, "data");
            if (!Directory.Exists(data)) try
            {
                var dari = lama != null ? Path.Combine(Path.GetDirectoryName(lama), "data") : null; if (dari != null && Directory.Exists(dari)) { var tmp = data + ".baru"; if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Copy(dari, tmp); Directory.Move(tmp, data); }
                else if (toko) { var c = Path.Combine(Sys.Local, "Packages", Family, @"LocalState\config.toml"); if (File.Exists(c)) { Directory.CreateDirectory(data); File.Copy(c, Path.Combine(data, "config.toml")); } }   // catatan versi Store terenkripsi untuk aplikasinya sendiri
                var cf = Path.Combine(data, "config.toml"); if (File.Exists(cf)) File.WriteAllText(cf, HideTray(File.ReadAllText(cf)), new UTF8Encoding(false));
            }
            catch (Exception e) { throw new Exception(Tr("Pengaturan Dynamic Island yang lama tidak bisa dipindahkan: ") + e.Message); }
            var baru = Exe + ".baru"; File.WriteAllBytes(baru, isi); for (int i = 0; ; i++) try { if (File.Exists(Exe)) File.Delete(Exe); File.Move(baru, Exe); break; } catch (Exception e) { if (i >= 30 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(200); }
            File.WriteAllText(Path.Combine(Home, "LISENSI.txt"), AppInfo.IslandLicense.Replace("\n", "\r\n")); if (lama != null) RemoveOld(lama); if (toko) StoreOff();
            Log.Write("Mesin Dynamic Island " + Version + (lama != null || toko ? " menggantikan PixelPerch" : " siap")); if (nyala) { Launch(); Wait(true, 20); } else if (masuk) try { using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.SetValue(RunName, "\"" + Exe + "\" --startup"); } catch (Exception e) { Log.Write(e.Message); }
        }
    }
    // Bahasa aplikasi diteruskan sekali tiap kali berganti, jadi pilihan sendiri di pengaturan Dynamic Island tidak ditimpa
    public static void SyncLang()
    {
        var c = Config.Cur; if (c.IslandLang == c.Lang || !File.Exists(Exe)) return; var d = DataDir; Directory.CreateDirectory(d); var f = Path.Combine(d, "config.toml"); bool ada = File.Exists(f); if (ada && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) return;
        var tmp = f + ".bernka"; File.WriteAllText(tmp, WriteLang(ada ? File.ReadAllText(f) : "", c.Lang), new UTF8Encoding(false)); if (ada) File.Replace(tmp, f, null); else File.Move(tmp, f); c.IslandLang = c.Lang; Config.Save();
    }
    public static string WriteLang(string t, string lang)
    {
        string nl = t.Contains("\r\n") ? "\r\n" : "\n", baris = "language = \"" + lang + "\""; var l = t.Split('\n').ToList(); int g = l.FindIndex(x => Regex.IsMatch(x, @"^\s*\[\s*[""']?general[""']?\s*\]")); if (g < 0) return t + (t == "" || t.EndsWith("\n") ? "" : nl) + (t.Trim() == "" ? "" : nl) + "[general]" + nl + baris + nl;
        for (int i = g + 1; i < l.Count && !l[i].TrimStart().StartsWith("["); i++) if (Regex.IsMatch(l[i], @"^\s*[""']?language[""']?\s*=")) { l[i] = baris + (l[i].EndsWith("\r") ? "\r" : ""); return string.Join("\n", l); }
        if (g == l.Count - 1) { l[g] += nl == "\n" ? "" : "\r"; l.Add(baris + nl); } else l.Insert(g + 1, baris + (nl == "\n" ? "" : "\r")); return string.Join("\n", l);
    }
    public static string HideTray(string t) { return Regex.Replace(t, @"^(\s*show_tray_icon\s*=\s*)true\b", "$1false", RegexOptions.Multiline); }
    static void Copy(string a, string b) { Directory.CreateDirectory(b); foreach (var f in Directory.GetFiles(a)) File.Copy(f, Path.Combine(b, Path.GetFileName(f)), true); foreach (var d in Directory.GetDirectories(a)) if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0) Copy(d, Path.Combine(b, Path.GetFileName(d))); }
    // Hanya file dan catatan milik PixelPerch. Datanya sudah disalin, jadi folder lamanya ikut dibuang.
    static void RemoveOld(string exe)
    {
        try
        {
            var d = Path.GetDirectoryName(exe); foreach (var f in new[] { "pixelperch.exe", "pixelperch.old", "pixelperch.new" }) for (int i = 0; i < 25; i++) try { File.Delete(Path.Combine(d, f)); break; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(200); }
            if (Path.GetFileName(d).Equals("PixelPerch", StringComparison.OrdinalIgnoreCase) && Directory.Exists(Path.Combine(d, "data")) && Directory.Exists(Path.Combine(Home, "data"))) Directory.Delete(Path.Combine(d, "data"), true); if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) { r.DeleteSubKeyTree(OldKey, false); foreach (var x in new[] { "Run", @"Explorer\StartupApproved\Run" }) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\" + x, true)) if (k != null) k.DeleteValue("PixelPerch", false); }
            File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "PixelPerch.lnk"));
        }
        catch (Exception e) { Log.Write("Sisa PixelPerch tidak terhapus semua: " + e.Message); }
    }
    // Saat Bernka PC dihapus. Catatan dan riwayat milik pengguna di folder data dibiarkan.
    public static void Remove()
    {
        try { if (!File.Exists(Exe)) return; SignIn(false); Close(); using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) foreach (var x in new[] { "Run", @"Explorer\StartupApproved\Run" }) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\" + x, true)) if (k != null) k.DeleteValue(RunName, false); for (int i = 0; i < 25; i++) try { File.Delete(Exe); break; } catch { Thread.Sleep(200); } File.Delete(Path.Combine(Home, "LISENSI.txt")); if (!Directory.EnumerateFileSystemEntries(Home).Any()) Directory.Delete(Home); } catch (Exception e) { Log.Write("Dynamic Island: " + e.Message); }
    }

    static IntPtr Window(out int pid)
    {
        pid = 0; var w = FindWindow("PixelPerchOverlay", null); if (w == IntPtr.Zero) return w; GetWindowThreadProcessId(w, out pid);
        try { using (var p = Process.GetProcessById(pid)) if (p.ProcessName.Equals("pixelperch", StringComparison.OrdinalIgnoreCase) || p.ProcessName.Equals("BernkaIsland", StringComparison.OrdinalIgnoreCase)) return !Edisi.Toko || p.MainModule.FileName.Equals(Exe, StringComparison.OrdinalIgnoreCase) ? w : IntPtr.Zero; } catch { } return IntPtr.Zero;
    }
    public static bool Running { get { int p; return Window(out p) != IntPtr.Zero; } }

    // Dibuka lewat Explorer supaya berjalan dengan hak biasa. Bernka PC berjalan sebagai Administrator, dan hak itu tidak boleh ikut ke aplikasi lain.
    static void Open(string what) { using (Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + what + "\"") { UseShellExecute = false })) { } }
    static void Launch() { if (!File.Exists(Exe)) throw new Exception(Tr("Dynamic Island belum terpasang."));
        // Edisi Store sudah berhak biasa. Dibuka langsung supaya mesinnya mendapat identitas dan folder data paket yang sama.
        if (Edisi.Toko) using (Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false })) { } else Open(Exe);
    }
    public static void OpenSettings() { Launch(); }   // dibuka saat sudah berjalan berarti menampilkan pengaturannya

    public const string Version = "1.4.1";   // versi PixelPerch yang menjadi dasarnya, lihat dynamic-island/VERSI

    // Nyala atau mati sekarang, dan juga saat masuk Windows berikutnya
    public static bool Set(bool on)
    {
        if (on && Edisi.Toko && !Running && FindWindow("PixelPerchOverlay", null) != IntPtr.Zero) throw new Exception(Tr("Pulau dari aplikasi lain sedang berjalan. Tutup dulu, lalu coba lagi."));
        if (on) { Ensure(); SyncLang(); SignIn(true); if (!Running) Launch(); if (!Wait(true, 20)) throw new Exception(Tr("Dynamic Island tidak mau terbuka. Coba mulai ulang PC.")); }
        else { SignIn(false); Close(); }
        Log.Write("Dynamic Island " + (on ? "dinyalakan" : "dimatikan")); return on;
    }
    static void Close()
    {
        int pid; var w = Window(out pid); if (w == IntPtr.Zero) return; PostMessage(w, Quit, IntPtr.Zero, IntPtr.Zero); if (Wait(false, 8)) return;
        w = Window(out pid); if (w != IntPtr.Zero) PostMessage(w, EndSession, (IntPtr)1, (IntPtr)1); if (!Wait(false, 8)) throw new Exception(Tr("Dynamic Island tidak mau tertutup. Tutup lewat Task Manager, lalu coba lagi."));
    }
    // ---------- Dock pengganti taskbar: satu baris di file pengaturan PixelPerch, yang dibacanya lagi begitu berubah
    static string DataDir { get { if (Edisi.Toko) return Edisi.Folder(); if (File.Exists(Exe)) return Path.Combine(Home, "data"); var e = OldExe; return e != null ? Path.Combine(Path.GetDirectoryName(e), "data") : FromStore ? Path.Combine(Sys.Local, "Packages", Family, "LocalState") : null; } }
    static readonly Regex head = new Regex(@"^\s*\[\s*(?:""([^""]*)""|'([^']*)'|([^\]""'\[]*?))\s*\]\s*(#.*)?$"), entry = new Regex(@"^(\s*(?:enabled|""enabled""|'enabled')\s*=\s*)(true|false)\b");
    // Nomor baris judul [taskbar] dan baris enabled di bawahnya, atau -1
    static void Find(string[] l, out int title, out int line)
    {
        title = line = -1; for (int i = 0; i < l.Length; i++)
        {
            if (l[i].TrimStart().StartsWith("[")) { if (title >= 0) return; var m = head.Match(l[i]); if (m.Success && m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value == "taskbar") title = i; }
            else if (title >= 0 && entry.IsMatch(l[i])) { line = i; return; }
        }
    }
    public static bool? ReadDock(string text) { int t, n; var l = text.Split('\n'); Find(l, out t, out n); return n < 0 ? (bool?)null : entry.Match(l[n]).Groups[2].Value == "true"; }
    // Hanya baris itu yang diubah. Komentar, urutan, dan pilihan lain dibiarkan.
    public static string WriteDock(string text, bool on)
    {
        string nl = text.Contains("\r\n") ? "\r\n" : "\n", v = on ? "true" : "false"; int t, n; var l = text.Split('\n'); Find(l, out t, out n);
        if (n >= 0) { l[n] = entry.Replace(l[n], m => m.Groups[1].Value + v); return string.Join("\n", l); }
        if (t >= 0) { var a = l.ToList(); if (t == a.Count - 1) { a[t] += nl == "\n" ? "" : "\r"; a.Add("enabled = " + v + nl); return string.Join("\n", a); } a.Insert(t + 1, "enabled = " + v + (nl == "\n" ? "" : "\r")); return string.Join("\n", a); }
        return text + (text == "" || text.EndsWith("\n") ? "" : nl) + (text.Trim() == "" ? "" : nl) + "[taskbar]" + nl + "enabled = " + v + nl;
    }
    // Bentuk dock dan apakah selebar layar, dibaca dari pengaturan PixelPerch
    public static KeyValuePair<string, bool> DockShape { get { try { var f = Path.Combine(DataDir ?? "", "config.toml"); if (DataDir != null && File.Exists(f)) return ReadShape(File.ReadAllText(f)); } catch { } return new KeyValuePair<string, bool>("notch", false); } }
    public static KeyValuePair<string, bool> ReadShape(string text)
    {
        string shape = "notch", width = "fit"; int t, n; var l = text.Split('\n'); Find(l, out t, out n); for (int i = t + 1; t >= 0 && i < l.Length && !l[i].TrimStart().StartsWith("["); i++) { var m = Regex.Match(l[i], @"^\s*(shape|width)\s*=\s*[""'](\w+)[""']"); if (m.Success) if (m.Groups[1].Value == "shape") shape = m.Groups[2].Value; else width = m.Groups[2].Value; }
        return new KeyValuePair<string, bool>(shape, width != "fit");
    }
    // null berarti belum pernah diatur, dan bawaan PixelPerch adalah mati
    public static bool? Dock { get { try { var f = Path.Combine(DataDir ?? "", "config.toml"); return DataDir != null && File.Exists(f) ? ReadDock(File.ReadAllText(f)) : null; } catch { return null; } } }
    public static void SetDock(bool on)
    {
        Ensure(); var d = DataDir; if (d == null) throw new Exception(Tr("Dynamic Island belum terpasang.")); Directory.CreateDirectory(d); var f = Path.Combine(d, "config.toml"); bool ada = File.Exists(f);
        if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0 || ada && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) throw new Exception(Tr("Folder pengaturan Dynamic Island tidak seperti biasanya, jadi tidak diubah."));
        var baru = WriteDock(ada ? File.ReadAllText(f) : "", on); var tmp = f + ".bernka"; File.WriteAllText(tmp, baru, new UTF8Encoding(false)); if (ada) File.Replace(tmp, f, null); else File.Move(tmp, f); Log.Write("Dock Dynamic Island " + (on ? "menggantikan taskbar" : "dimatikan"));
    }
    static bool Wait(bool want, int sec) { var end = DateTime.UtcNow.AddSeconds(sec); while (DateTime.UtcNow < end) { if (Running == want) return true; Thread.Sleep(200); } return Running == want; }
    // Keadaan sebenarnya di Windows, karena pengguna juga bisa mengubahnya dari pengaturan PixelPerch atau Task Manager
    public static bool AtSignIn
    {
        get
        {
            try
            {
                using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                {
                    if (Edisi.Toko) using (var k = r.OpenSubKey(TaskKey.Replace(Family + @"\PixelPerch", Path.GetFileName(Path.GetDirectoryName(Edisi.Folder())) + @"\" + Tugas))) { var s = k == null ? null : k.GetValue("State"); return s is int && ((int)s == 2 || (int)s == 4); }
                    foreach (var nama in new[] { RunName, "PixelPerch" }) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) if (k != null && k.GetValue(nama) != null) return new StartupItem { Key = nama, Approved = "Run" }.Enabled;
                    using (var k = r.OpenSubKey(TaskKey)) { var s = k == null ? null : k.GetValue("State"); return s is int && ((int)s == 2 || (int)s == 4); }
                }
            }
            catch { return false; }
        }
    }
    // Catatan yang sama dengan halaman Startup di Task Manager
    static void SignIn(bool on)
    {
        // Saat dinyalakan, mesinnya sendiri yang mendaftar ke Windows
        if (Edisi.Toko) { if (!on) try { TugasMati(); } catch (Exception e) { Log.Write("Startup Island: " + e.Message); } return; }
        try
        {
            foreach (var nama in new[] { RunName, "PixelPerch" }) using (var a = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var b = a.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) if (b != null && b.GetValue(nama) != null) new StartupItem { Name = nama, Key = nama, Approved = "Run" }.Enabled = on;
            using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(TaskKey, true)) if (k != null && k.GetValue("State") is int) k.SetValue("State", 1, RegistryValueKind.DWord);   // salinan dari Store tidak ikut terbuka, karena hanya satu yang bisa berjalan
        }
        catch (Exception e) { Log.Write("Startup Dynamic Island: " + e.Message); }
    }
    // StartupTask milik Windows, dipanggil lewat refleksi karena kompilernya tidak mengenal WinRT. Isi registri paket tidak dibaca Windows, jadi harus lewat sini.
    const string Tugas = "BernkaIsland";
    static void TugasMati()
    {
        var t = Type.GetType("Windows.ApplicationModel.StartupTask, Windows.ApplicationModel, ContentType=WindowsRuntime", true); var get = t.GetMethod("GetAsync"); var op = get.Invoke(null, new object[] { Tugas });
        var st = Type.GetType("Windows.Foundation.IAsyncInfo, Windows.Foundation, ContentType=WindowsRuntime", true).GetProperty("Status"); for (int i = 0; i < 100 && Convert.ToInt32(st.GetValue(op, null)) == 0; i++) Thread.Sleep(50);
        t.GetMethod("Disable").Invoke(get.ReturnType.GetMethod("GetResults").Invoke(op, null), null);
    }
    static void StoreOff() { try { using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(TaskKey, true)) if (k != null && k.GetValue("State") is int) k.SetValue("State", 1, RegistryValueKind.DWord); } catch (Exception e) { Log.Write(e.Message); } }
}
