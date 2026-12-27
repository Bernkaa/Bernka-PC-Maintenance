// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Aplikasi ini memasang dirinya sendiri. File yang sama menjadi installer, aplikasi, dan uninstaller.
static class Setup
{
    const string Reg = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BernkaPCUtility";
    public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppInfo.Name); } }
    public static string Target { get { return Path.Combine(Dir, "BernkaPC.exe"); } }
    public static bool IsSetupFile { get { return Path.GetFileName(Sys.Exe).IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0; } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), AppInfo.Name + ".lnk"); } }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), AppInfo.Name + ".lnk"); } }

    static void Shortcut(string file) { Shortcut(file, Target, ""); }
    public static void Shortcut(string file, string target, string args)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { file }); var lt = l.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { target }); lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, l, new object[] { args }); lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Path.GetDirectoryName(target) }); lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    static bool Free(string f) { if (!File.Exists(f)) return true; try { using (File.Open(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return true; } catch (IOException) { return false; } }
    // Minta aplikasi yang sedang berjalan menutup dengan rapi (Mode Game ikut dikembalikan), lalu tunggu
    public static bool CloseRunning(int seconds)
    {
        try { using (var e = EventWaitHandle.OpenExisting(Program.CloseEvent)) e.Set(); } catch (WaitHandleCannotBeOpenedException) { }
        for (int i = 0; i < seconds * 4; i++) { if (Free(Target) && Free(OldTarget)) return true; Thread.Sleep(250); } return Free(Target) && Free(OldTarget);
    }
    public static void Install(bool desktop)
    {
        if (!CloseRunning(60)) throw new Exception(Tr("Aplikasi yang lama masih terbuka. Tutup dulu, lalu coba lagi.")); Directory.CreateDirectory(Dir);
        var n = Target + ".baru"; File.Copy(Sys.Exe, n, true); if (File.Exists(Target)) File.Delete(Target); File.Move(n, Target);
        File.WriteAllText(Path.Combine(Dir, "LICENSE.txt"), (AppInfo.License + "\n\n" + AppInfo.IslandLicense).Replace("\n", "\r\n")); Shortcut(Menu); if (desktop) Shortcut(Desk);
        using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (var k = r.CreateSubKey(Reg))
        {
            k.SetValue("DisplayName", AppInfo.Name); k.SetValue("DisplayVersion", AppInfo.Version); k.SetValue("Publisher", "Alvian William Yudhistira"); k.SetValue("DisplayIcon", Target); k.SetValue("InstallLocation", Dir);
            k.SetValue("UninstallString", "\"" + Target + "\" --hapus"); k.SetValue("QuietUninstallString", "\"" + Target + "\" --hapus --diam"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Target).Length / 1024));
        }
        RemoveOld(); RemoveMaintenance();
    }
    // Versi 1.1.0 sampai 1.8.0 bernama Bernka - PC Maintenance. Folder pengaturannya tetap dipakai, jadi hanya programnya yang dipindahkan.
    const string OldName = "Bernka - PC Maintenance"; static string OldDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), OldName); } } static string OldTarget { get { return Path.Combine(OldDir, "BernkaPC.exe"); } }
    static void RemoveMaintenance()
    {
        try
        {
            if (!Directory.Exists(OldDir)) return; foreach (var f in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.CommonDesktopDirectory }) { var l = Path.Combine(Environment.GetFolderPath(f), OldName + ".lnk"); if (File.Exists(l)) { File.Delete(l); if (f == Environment.SpecialFolder.CommonDesktopDirectory) Shortcut(Desk); } }
            using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) r.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BernkaPCMaintenance", false);
            if (Startup.OldOn) { Startup.SelfSet(true, Target); Startup.OldOff(); }
            // Pembaruan dijalankan dari folder data lama, jadi file yang sedang dipakai dibuang saat Windows dinyalakan berikutnya
            foreach (var f in Directory.GetFiles(OldDir, "*", SearchOption.AllDirectories)) try { File.Delete(f); } catch { MoveFileEx(f, null, 4); } foreach (var d in new[] { Path.Combine(OldDir, "data"), OldDir }) if (Directory.Exists(d)) try { Directory.Delete(d); } catch { MoveFileEx(d, null, 4); }
        }
        catch (Exception e) { Log.Write("Sisa versi lama tidak terhapus semua: " + e.Message); }
    }
    [System.Runtime.InteropServices.DllImport("kernel32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool MoveFileEx(string a, string b, int f);
    // Versi 1.0.0 bernama RinganPC. Pengaturannya sudah dipindahkan oleh Config, jadi programnya tinggal dibersihkan.
    static void RemoveOld()
    {
        try
        {
            var d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "RinganPC"); if (!File.Exists(Path.Combine(d, "RinganPC.exe"))) return;
            foreach (var p in Process.GetProcessesByName("RinganPC")) using (p) try { p.Kill(); p.WaitForExit(5000); } catch { }
            foreach (var f in new[] { "RinganPC.exe", "LICENSE.txt", "Uninstall.exe", @"data\RinganPC-Setup.exe" }) if (File.Exists(Path.Combine(d, f))) File.Delete(Path.Combine(d, f)); foreach (var x in new[] { Path.Combine(d, "data"), d }) if (Directory.Exists(x) && !Directory.EnumerateFileSystemEntries(x).Any()) Directory.Delete(x);
            foreach (var f in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.CommonDesktopDirectory }) File.Delete(Path.Combine(Environment.GetFolderPath(f), "RinganPC.lnk"));
            using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) r.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\RinganPC", false);
            if (Sys.Run("schtasks.exe", "/query /tn RinganPC") == 0) { Sys.Run("schtasks.exe", "/delete /f /tn RinganPC"); Startup.SelfSet(true, Target); }
        }
        catch (Exception e) { Log.Write("Sisa RinganPC tidak terhapus semua: " + e.Message); }
    }
    public static void Launch(bool tray = false) { Process.Start(new ProcessStartInfo(Target, tray ? "--tray" : "") { UseShellExecute = false, WorkingDirectory = Dir }); }

    public static int Uninstall(bool quiet)
    {
        bool restore = true;
        if (!quiet) { var a = MessageBox.Show(Tr("Hapus ") + AppInfo.Name + Tr("?\n\nPilih Yes untuk menghapus dan mengembalikan setelan Windows yang pernah diubah ke nilai aslinya.\nPilih No untuk menghapus tetapi membiarkan setelannya."), AppInfo.Name, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question); if (a == DialogResult.Cancel) return 2; restore = a == DialogResult.Yes; }
        try { using (var e = EventWaitHandle.OpenExisting(Program.CloseEvent)) e.Set(); } catch (WaitHandleCannotBeOpenedException) { }
        for (int i = 0; i < 80 && Process.GetProcessesByName("BernkaPC").Length > 1; i++) Thread.Sleep(250);
        PixelPerch.Remove(); GameMode.Stop(); if (restore) Tweaks.RestoreAll(); try { Startup.SelfSet(false); } catch (Exception e) { Log.Write(e.Message); }
        File.Delete(Menu); File.Delete(Desk); File.Delete(Path.Combine(Dir, "LICENSE.txt")); var data = Path.Combine(Dir, "data"); if (Directory.Exists(data)) Directory.Delete(data, true);
        using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) r.DeleteSubKeyTree(Reg, false);
        // .exe yang sedang berjalan tidak bisa menghapus dirinya, jadi cmd menghapusnya sesaat setelah proses ini selesai
        if (Sys.Exe.Equals(Target, StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c \"ping -n 4 127.0.0.1 >nul & del /f /q \"" + Target + "\" & rd \"" + Dir + "\"\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory });
        if (!quiet) MessageBox.Show(AppInfo.Name + Tr(" sudah dihapus."), AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); return 0;
    }
}

class SetupForm : Form
{
    public static bool Ulang;   // dibuka lagi dengan bahasa yang baru dipilih
    public SetupForm()
    {
        Text = AppInfo.Name; BackColor = Ui.Bg; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(Ui.S(500), Ui.S(330)); Ui.DarkTitle(this); try { Icon = Icon.ExtractAssociatedIcon(Sys.Exe); } catch { }
        Ui.Lbl(this, AppInfo.Name, 28, 22, 290, 38, 15, true); Ui.Lbl(this, Tr("Versi ") + AppInfo.Version + Tr(", lisensi MIT"), 30, 64, 440, 24, 10, false, Ui.Muted);
        Ui.Choice(this, 472, 22, new[] { "Indonesia", "English" }, Bahasa.English ? 1 : 0, i => { if (Bahasa.English == (i == 1)) return; Config.Cur.Lang = i == 1 ? "en" : "id"; Config.Save(); Bahasa.Pakai(i == 1); Ulang = true; Close(); }, 32);
        Ui.Lbl(this, Tr("Dipasang ke ") + Setup.Dir + Tr(". Pengaturan dari versi sebelumnya tetap dipakai."), 30, 100, 440, 48, 10);
        var g = Ui.At(new Toggle { Checked = true, AccessibleName = Tr("Pintasan di desktop") }, 30, 160, 50, 30); Controls.Add(g); Ui.Lbl(this, Tr("Buat pintasan di desktop"), 88, 165, 300, 24);
        var st = Ui.Lbl(this, "", 30, 208, 440, 44, 10, false, Ui.Muted); Btn go = null, lic = null;
        go = Ui.Button(this, Tr("Pasang"), 330, 268, 142, () =>
        {
            go.Enabled = lic.Enabled = g.Enabled = false; st.ForeColor = Ui.Muted; st.Text = Tr("Memasang..."); bool desk = g.Checked; Exception err = null;
            var th = new Thread(() => { try { Setup.Install(desk); } catch (Exception e) { err = e; Log.Write(e.ToString()); } BeginInvoke((Action)(() => { if (err == null) { Setup.Launch(); Close(); } else { go.Enabled = lic.Enabled = g.Enabled = true; st.ForeColor = Ui.Bad; st.Text = Tr("Tidak berhasil: ") + err.Message; } })); }); th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start();
        }, true, 42); AcceptButton = go;
        lic = Ui.Button(this, Tr("Baca lisensi"), 30, 268, 130, () => { using (var d = new NotesForm(Tr("Lisensi MIT"), AppInfo.LicenseText)) d.ShowDialog(this); }, false, 42);
    }
}
