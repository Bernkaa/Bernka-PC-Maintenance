// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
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

// Menyalakan dan mematikan PixelPerch, aplikasi terpisah buatan Rover1218 (MIT, https://github.com/Rover1218/PixelPerch).
// Tidak ada kode atau file PixelPerch di sini. Bila pengguna setuju, installer resminya diunduh dari GitHub pembuatnya.
static class PixelPerch
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr w, out int pid);
    [DllImport("user32")] static extern bool PostMessage(IntPtr w, uint m, IntPtr a, IntPtr b);
    const uint Quit = 0x8000 + 11, EndSession = 0x16;   // pesan keluar yang juga dipakai installer PixelPerch, dan pesan tutup baku Windows sebagai cadangan
    const string Family = "Rover1218.PixelPerch_307vtpx71x2z8", TaskKey = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\" + Family + @"\PixelPerch";
    const string SiteUrl = "https://github.com/Rover1218/PixelPerch";
    public static bool Supported { get { return Environment.OSVersion.Version.Build >= 19041; } }

    public static bool Old { get { return Environment.OSVersion.Version.Build < 22000; } }   // Windows 10
    // Lokasi salinan dari GitHub, atau null
    public static string Exe
    {
        get
        {
            string d = null; try { using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PixelPerch")) d = k == null ? null : k.GetValue("InstallLocation") as string; } catch { }
            foreach (var x in new[] { d, Path.Combine(Sys.Local, @"Programs\PixelPerch") }) try { if (!string.IsNullOrEmpty(x) && Path.IsPathRooted(x)) { var f = Path.Combine(x, "pixelperch.exe"); if (File.Exists(f)) return f; } } catch (ArgumentException) { }
            return null;
        }
    }
    public static bool FromStore { get { return Directory.Exists(Path.Combine(Sys.Local, "Packages", Family)); } }
    public static bool Installed { get { return Exe != null || FromStore; } }

    static IntPtr Window(out int pid)
    {
        pid = 0; var w = FindWindow("PixelPerchOverlay", null); if (w == IntPtr.Zero) return w; GetWindowThreadProcessId(w, out pid);
        try { using (var p = Process.GetProcessById(pid)) if (p.ProcessName.Equals("pixelperch", StringComparison.OrdinalIgnoreCase)) return w; } catch { } return IntPtr.Zero;
    }
    public static bool Running { get { int p; return Window(out p) != IntPtr.Zero; } }

    // Dibuka lewat Explorer supaya berjalan dengan hak biasa. Bernka PC berjalan sebagai Administrator, dan hak itu tidak boleh ikut ke aplikasi lain.
    static void Open(string what) { using (Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + what + "\"") { UseShellExecute = false })) { } }
    static void Launch() { var e = Exe; if (e == null && !FromStore) throw new Exception("Dynamic Island belum terpasang."); Open(e ?? @"shell:AppsFolder\" + Family + "!PixelPerch"); }
    public static void OpenSettings() { Launch(); }   // dibuka saat sudah berjalan berarti menampilkan pengaturannya

    // Versi yang diunduh dikunci beserta sidik jarinya. Setelah terpasang, PixelPerch memperbarui dirinya sendiri.
    public const string Version = "1.4.0"; const string HashX64 = "b670a45898d5eb151ce22671685125fc7ecfed6b5e36475b9a1c5bceb818c7fd", HashArm = "b5cacb3f0c35920cc4e1c48b450c1de088e586edef3319efe53772ba0ed95cef";
    static bool Arm { get { using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = r.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment")) return k != null && "ARM64".Equals(k.GetValue("PROCESSOR_ARCHITECTURE") as string, StringComparison.OrdinalIgnoreCase); } }
    public static void Install(Action<int> progress)
    {
        bool arm = Arm; string file = Path.Combine(Sys.SafeDir(), "PixelPerch-Setup.exe"), link = Path.Combine(Sys.SafeDir(), "PixelPerch.lnk");
        try
        {
            Updater.Fetch(SiteUrl + "/releases/download/v" + Version + "/PixelPerch-Setup" + (arm ? "-arm64" : "") + ".exe", file, 0, progress); if (Updater.Hash(file) != (arm ? HashArm : HashX64)) throw new Exception("File Dynamic Island tidak cocok dengan sidik jari resminya, jadi dibatalkan dan dihapus.");
            // Lewat pintasan yang dibuka Explorer, supaya installernya berjalan dengan hak biasa
            progress(100); Setup.Shortcut(link, file, "--install-to \"" + Path.Combine(Sys.Local, @"Programs\PixelPerch") + "\""); Open(link);
            var end = DateTime.UtcNow.AddSeconds(60); while (DateTime.UtcNow < end && !(Exe != null && Running)) Thread.Sleep(300); if (Exe == null) throw new Exception("Dynamic Island tidak jadi terpasang. Mungkin diblokir Windows atau antivirus."); Log.Write("PixelPerch " + Version + " terpasang");
        }
        finally { foreach (var f in new[] { link, file }) for (int i = 0; i < 10; i++) try { File.Delete(f); break; } catch { Thread.Sleep(300); } }
    }

    // Nyala atau mati sekarang, dan juga saat masuk Windows berikutnya
    public static bool Set(bool on)
    {
        if (on) { SignIn(true); if (!Running) Launch(); if (!Wait(true, 20)) throw new Exception("Dynamic Island tidak mau terbuka. Coba buka PixelPerch sekali dari Start Menu."); }
        else
        {
            SignIn(false); int pid; var w = Window(out pid); if (w != IntPtr.Zero) { PostMessage(w, Quit, IntPtr.Zero, IntPtr.Zero); if (!Wait(false, 8)) { w = Window(out pid); if (w != IntPtr.Zero) PostMessage(w, EndSession, (IntPtr)1, (IntPtr)1); if (!Wait(false, 8)) throw new Exception("Dynamic Island tidak mau tertutup. Tutup lewat menu klik kanan ikonnya."); } }
        }
        Log.Write("PixelPerch " + (on ? "dinyalakan" : "dimatikan")); return on;
    }
    // ---------- Dock pengganti taskbar: satu baris di file pengaturan PixelPerch, yang dibacanya lagi begitu berubah
    static string DataDir { get { var e = Exe; return e != null ? Path.Combine(Path.GetDirectoryName(e), "data") : FromStore ? Path.Combine(Sys.Local, "Packages", Family, "LocalState") : null; } }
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
        var d = DataDir; if (d == null) throw new Exception("Dynamic Island belum terpasang."); Directory.CreateDirectory(d); var f = Path.Combine(d, "config.toml"); bool ada = File.Exists(f);
        if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0 || ada && (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) throw new Exception("Folder pengaturan Dynamic Island tidak seperti biasanya, jadi tidak diubah.");
        var baru = WriteDock(ada ? File.ReadAllText(f) : "", on); var tmp = f + ".bernka"; File.WriteAllText(tmp, baru, new UTF8Encoding(false)); if (ada) File.Replace(tmp, f, null); else File.Move(tmp, f); Log.Write("Dock PixelPerch " + (on ? "menggantikan taskbar" : "dimatikan"));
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
                    if (Exe != null) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) if (k != null && k.GetValue("PixelPerch") != null) return new StartupItem { Key = "PixelPerch", Approved = "Run" }.Enabled;
                    using (var k = r.OpenSubKey(TaskKey)) { var s = k == null ? null : k.GetValue("State"); return s is int && ((int)s == 2 || (int)s == 4); }
                }
            }
            catch { return false; }
        }
    }
    // Catatan yang sama dengan halaman Startup di Task Manager
    static void SignIn(bool on)
    {
        try
        {
            if (Exe != null) new StartupItem { Name = "PixelPerch", Key = "PixelPerch", Approved = "Run" }.Enabled = on;
            using (var r = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(TaskKey, true)) if (k != null && k.GetValue("State") is int) k.SetValue("State", on ? 2 : 1, RegistryValueKind.DWord);
        }
        catch (Exception e) { Log.Write("Startup PixelPerch: " + e.Message); }
    }
}
