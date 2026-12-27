// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
    public const string StoreUrl = "ms-windows-store://pdp/?ProductId=9P2959VB9726", SiteUrl = "https://github.com/Rover1218/PixelPerch";
    public static bool Supported { get { return Environment.OSVersion.Version.Build >= 19041; } }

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
    static void Launch() { var e = Exe; if (e == null && !FromStore) throw new Exception("PixelPerch belum terpasang."); Open(e ?? @"shell:AppsFolder\" + Family + "!PixelPerch"); }
    public static void Get(string url) { Open(url); }
    public static void OpenSettings() { Launch(); }   // dibuka saat sudah berjalan berarti menampilkan pengaturannya

    // Versi yang diunduh dikunci beserta sidik jarinya. Setelah terpasang, PixelPerch memperbarui dirinya sendiri.
    public const string Version = "1.4.0"; const string HashX64 = "b670a45898d5eb151ce22671685125fc7ecfed6b5e36475b9a1c5bceb818c7fd", HashArm = "b5cacb3f0c35920cc4e1c48b450c1de088e586edef3319efe53772ba0ed95cef";
    static bool Arm { get { using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = r.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager\Environment")) return k != null && "ARM64".Equals(k.GetValue("PROCESSOR_ARCHITECTURE") as string, StringComparison.OrdinalIgnoreCase); } }
    public static void Install(Action<int> progress)
    {
        bool arm = Arm; string file = Path.Combine(Sys.SafeDir(), "PixelPerch-Setup.exe"), link = Path.Combine(Sys.SafeDir(), "PixelPerch.lnk");
        try
        {
            Updater.Fetch(SiteUrl + "/releases/download/v" + Version + "/PixelPerch-Setup" + (arm ? "-arm64" : "") + ".exe", file, 0, progress); if (Updater.Hash(file) != (arm ? HashArm : HashX64)) throw new Exception("File PixelPerch tidak cocok dengan sidik jari resminya, jadi dibatalkan dan dihapus.");
            // Lewat pintasan yang dibuka Explorer, supaya installernya berjalan dengan hak biasa
            progress(100); Setup.Shortcut(link, file, "--install-to \"" + Path.Combine(Sys.Local, @"Programs\PixelPerch") + "\""); Open(link);
            var end = DateTime.UtcNow.AddSeconds(60); while (DateTime.UtcNow < end && !(Exe != null && Running)) Thread.Sleep(300); if (Exe == null) throw new Exception("PixelPerch tidak jadi terpasang. Mungkin diblokir Windows. Coba pasang dari Microsoft Store lewat menu Dynamic Island."); Log.Write("PixelPerch " + Version + " terpasang");
        }
        finally { foreach (var f in new[] { link, file }) for (int i = 0; i < 10; i++) try { File.Delete(f); break; } catch { Thread.Sleep(300); } }
    }

    // Nyala atau mati sekarang, dan juga saat masuk Windows berikutnya
    public static bool Set(bool on)
    {
        if (on) { SignIn(true); if (!Running) Launch(); if (!Wait(true, 20)) throw new Exception("PixelPerch tidak mau terbuka. Coba buka sekali dari Start Menu."); }
        else
        {
            SignIn(false); int pid; var w = Window(out pid); if (w != IntPtr.Zero) { PostMessage(w, Quit, IntPtr.Zero, IntPtr.Zero); if (!Wait(false, 8)) { w = Window(out pid); if (w != IntPtr.Zero) PostMessage(w, EndSession, (IntPtr)1, (IntPtr)1); if (!Wait(false, 8)) throw new Exception("PixelPerch tidak mau tertutup. Tutup lewat menu klik kanan ikonnya."); } }
        }
        Log.Write("PixelPerch " + (on ? "dinyalakan" : "dimatikan")); return on;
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
