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
using Microsoft.Win32;

class RegVal
{
    public bool Machine; public string Path, Name; public object On, Off;   // Off = bawaan Windows bila nilai asli tidak tercatat (null = tidak ada)
    RegistryKey Root { get { return RegistryKey.OpenBaseKey(Machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64); } }
    public object Get() { using (var r = Root) using (var k = r.OpenSubKey(Path)) return k == null ? null : k.GetValue(Name); }
    public void Set(object v)
    {
        using (var r = Root)
        {
            if (v == null) { using (var k = r.OpenSubKey(Path, true)) if (k != null) k.DeleteValue(Name, false); }
            else using (var k = r.CreateSubKey(Path)) k.SetValue(Name, v, v is int ? RegistryValueKind.DWord : RegistryValueKind.String);
        }
    }
    public static string Pack(object v) { return v == null ? "" : v is int ? "d" + v : "s" + v; }
    public static object Unpack(string s) { int i; return string.IsNullOrEmpty(s) ? null : s[0] == 'd' && int.TryParse(s.Substring(1), out i) ? (object)i : s.Substring(1); }
}

class Tweak
{
    public string Id, Title, Note; public bool Recommended; public RegVal[] Vals; public Func<bool> Supported; public Action After;
    public bool Available { get { try { return Supported == null || Supported(); } catch { return false; } } }
    public bool On { get { return Vals.All(v => Equals(v.Get(), v.On)); } }
    public void Apply()
    {
        if (On) return;
        if (!Config.Cur.Backup.ContainsKey(Id)) { Config.Cur.Backup[Id] = Vals.Select(v => RegVal.Pack(v.Get())).ToList(); Config.Save(); }
        foreach (var v in Vals) v.Set(v.On);
        if (After != null) After(); Log.Write("Setelan aktif: " + Title);
    }
    public void Revert()
    {
        List<string> b; bool has = Config.Cur.Backup.TryGetValue(Id, out b) && b != null && b.Count == Vals.Length;
        for (int i = 0; i < Vals.Length; i++) Vals[i].Set(has ? RegVal.Unpack(b[i]) : Vals[i].Off);
        Config.Cur.Backup.Remove(Id); Config.Save(); if (After != null) After(); Log.Write("Setelan dikembalikan: " + Title);
    }
}

static class Tweaks
{
    [DllImport("user32")] static extern bool SystemParametersInfo(int a, int p, int[] v, int f);
    static RegVal U(string p, string n, object on, object off) { return new RegVal { Path = p, Name = n, On = on, Off = off }; }
    static RegVal M(string p, string n, object on, object off) { return new RegVal { Machine = true, Path = p, Name = n, On = on, Off = off }; }
    static int I(object o, int d) { int i; return int.TryParse(Convert.ToString(o), out i) ? i : d; }
    static int Build { get { return I(M(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", null, null).Get(), 0); } }

    public static List<Tweak> All()
    {
        const string mouse = @"Control Panel\Mouse", cdm = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", gd = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", wm = @"Control Panel\Desktop\WindowMetrics";
        return new List<Tweak>
        {
            new Tweak { Id = "gamemode", Title = Tr("Dahulukan game di Windows"), Recommended = true, Note = Tr("Windows mendahulukan game dan menahan pembaruan driver saat bermain."),
                Vals = new[] { U(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, null) } },
            new Tweak { Id = "dvr", Title = Tr("Tanpa perekaman latar Xbox"), Recommended = true, Note = Tr("Perekaman Game Bar di latar memakai GPU terus-menerus. Jangan nyalakan bila Anda merekam dengan Win+Alt+R."),
                Vals = new[] { U(@"System\GameConfigStore", "GameDVR_Enabled", 0, 1), U(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, 1) } },
            new Tweak { Id = "hags", Title = Tr("Penjadwalan GPU oleh perangkat keras"), Note = Tr("Diperlukan DLSS Frame Generation dan bisa menurunkan latensi. Hasilnya berbeda per GPU. Perlu restart."),
                Vals = new[] { M(gd, "HwSchMode", 2, 1) }, Supported = () => M(gd, "HwSchMode", null, null).Get() != null },
            new Tweak { Id = "mouse", Title = Tr("Gerakan mouse apa adanya"), Note = Tr("Akselerasi dimatikan, jadi kursor mengikuti tangan. Cocok untuk game tembak-tembakan, tetapi kursor desktop terasa berbeda."),
                Vals = new[] { U(mouse, "MouseSpeed", "0", "1"), U(mouse, "MouseThreshold1", "0", "6"), U(mouse, "MouseThreshold2", "0", "10") },
                After = () => SystemParametersInfo(4, 0, new[] { I(U(mouse, "MouseThreshold1", null, null).Get(), 6), I(U(mouse, "MouseThreshold2", null, null).Get(), 10), I(U(mouse, "MouseSpeed", null, null).Get(), 1) }, 0) },
            new Tweak { Id = "transp", Title = Tr("Tanpa efek transparan"), Note = Tr("Meringankan GPU terintegrasi atau lama."),
                Vals = new[] { U(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, 1) } },
            new Tweak { Id = "anim", Title = Tr("Tanpa animasi jendela"), Note = Tr("Jendela langsung muncul tanpa animasi saat dibuka dan dikecilkan."),
                Vals = new[] { U(wm, "MinAnimate", "0", "1") },
                After = () => SystemParametersInfo(0x49, 8, new[] { 8, I(U(wm, "MinAnimate", null, null).Get(), 1) }, 0) },
            new Tweak { Id = "bgapps", Title = Tr("Tanpa aplikasi Store di latar"), Note = Tr("Khusus Windows 10. Aplikasi Store tidak lagi memberi notifikasi saat tertutup."),
                Vals = new[] { U(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, 0) }, Supported = () => Build < 22000 },
            new Tweak { Id = "ads", Title = Tr("Tanpa saran dan aplikasi promosi"), Recommended = true, Note = Tr("Windows berhenti menampilkan saran di Start dan memasang aplikasi promosi diam-diam."),
                Vals = new[] { U(cdm, "SilentInstalledAppsEnabled", 0, 1), U(cdm, "SystemPaneSuggestionsEnabled", 0, 1), U(cdm, "SoftLandingEnabled", 0, 1), U(cdm, "SubscribedContent-338388Enabled", 0, 1), U(cdm, "SubscribedContent-338389Enabled", 0, 1) } },
        };
    }
    // Mengembalikan semua setelan yang pernah diubah aplikasi ini ke nilai aslinya
    public static int RestoreAll() { int n = 0; foreach (var t in All()) if (Config.Cur.Backup.ContainsKey(t.Id)) { t.Revert(); n++; } return n; }
}

class StartupItem
{
    public string Name, Command, Approved, Key, Desc; public bool Machine;
    RegistryKey Open(bool w)
    {
        using (var r = RegistryKey.OpenBaseKey(Machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64))
        { var p = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" + Approved; return w ? r.CreateSubKey(p) : r.OpenSubKey(p); }
    }
    // Catatan yang sama dengan Task Manager: byte pertama ganjil berarti dimatikan
    public bool Enabled
    {
        get { using (var k = Open(false)) { var b = k == null ? null : k.GetValue(Key) as byte[]; return b == null || b.Length == 0 || (b[0] & 1) == 0; } }
        set
        {
            var b = new byte[12]; b[0] = (byte)(value ? 2 : 3); if (!value) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4);
            using (var k = Open(true)) k.SetValue(Key, b, RegistryValueKind.Binary); Log.Write("Startup " + Name + (value ? " dinyalakan" : " dimatikan"));
        }
    }
}

static class Startup
{
    static void FromRun(List<StartupItem> l, bool machine, string path, string approved)
    {
        try
        {
            using (var r = RegistryKey.OpenBaseKey(machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64)) using (var k = r.OpenSubKey(path))
                if (k != null) foreach (var n in k.GetValueNames())
                {
                    var c = Convert.ToString(k.GetValue(n)); if (n == "" || c == "") continue;
                    var m = Regex.Match(c, "^\\s*\"([^\"]+)\"|^\\s*(.+?\\.exe)", RegexOptions.IgnoreCase); var f = m.Success ? (m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value : "";
                    var d = ""; try { if (File.Exists(f)) { var v = FileVersionInfo.GetVersionInfo(f); d = (v.FileDescription ?? "").Trim(); if (!string.IsNullOrWhiteSpace(v.CompanyName)) d += (d == "" ? "" : ", ") + v.CompanyName.Trim(); } } catch { }
                    l.Add(new StartupItem { Name = n, Key = n, Command = c, Machine = machine, Approved = approved, Desc = d == "" ? c : d });
                }
        }
        catch (Exception e) { Log.Write("Startup: " + e.Message); }
    }
    static void FromFolder(List<StartupItem> l, bool machine, Environment.SpecialFolder f)
    {
        try
        {
            var d = Environment.GetFolderPath(f); if (d == "" || !Directory.Exists(d)) return;
            foreach (var x in Directory.GetFiles(d)) if (!x.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase))
                l.Add(new StartupItem { Name = Path.GetFileNameWithoutExtension(x), Key = Path.GetFileName(x), Command = x, Machine = machine, Approved = "StartupFolder", Desc = Tr("Pintasan di folder Startup") });
        }
        catch (Exception e) { Log.Write("Startup: " + e.Message); }
    }
    public static List<StartupItem> List()
    {
        var l = new List<StartupItem>(); const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        FromRun(l, false, run, "Run"); FromRun(l, true, run, "Run"); FromRun(l, true, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32");
        FromFolder(l, false, Environment.SpecialFolder.Startup); FromFolder(l, true, Environment.SpecialFolder.CommonStartup);
        return l.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    // Aplikasi ini butuh hak admin, jadi mulai otomatisnya lewat Task Scheduler (tanpa jendela UAC setiap login)
    const string Task = "\"Bernka PC Utility\"", OldTask = "\"Bernka PC Maintenance\"";
    public static bool OldOn { get { try { return Sys.Run("schtasks.exe", "/query /tn " + OldTask) == 0; } catch { return false; } } }
    public static void OldOff() { Sys.Run("schtasks.exe", "/delete /f /tn " + OldTask); }
    public static bool SelfOn { get { try { return Sys.Run("schtasks.exe", "/query /tn " + Task) == 0; } catch { return false; } } }
    public static void SelfSet(bool on, string exe = null)
    {
        if (!on) { if (SelfOn) Sys.Run("schtasks.exe", "/delete /f /tn " + Task); return; }
        var u = System.Security.SecurityElement.Escape(System.Security.Principal.WindowsIdentity.GetCurrent().User.Value);
        var xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + u + "</UserId></LogonTrigger></Triggers>"
            + "<Principals><Principal id=\"A\"><UserId>" + u + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"
            + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>7</Priority></Settings>"
            + "<Actions Context=\"A\"><Exec><Command>" + System.Security.SecurityElement.Escape(exe ?? Sys.Exe) + "</Command><Arguments>--tray</Arguments></Exec></Actions></Task>";
        var f = Path.Combine(Sys.SafeDir(), "task.xml"); File.WriteAllText(f, xml, Encoding.Unicode);
        try { string o; if (Sys.Run("schtasks.exe", "/create /f /tn " + Task + " /xml \"" + f + "\"", 60000, out o) != 0) throw new Exception(Tr("Task Scheduler menolak: ") + o.Trim()); } finally { File.Delete(f); }
    }
}
