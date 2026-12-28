using static Bahasa;
// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

class Temuan { public string Id, Judul, Isi, Tombol = ""; public Action Aksi; }

// Mencari penahan FPS dan pemuatan yang nyata di PC ini. Hanya membaca; perubahan baru terjadi bila tombolnya diklik.
static class Diagnosa
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DevMode { [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Dev; public short Spec, Drv, Size, Extra; public int Fields, X, Y, Orient, FixedOut; public short Color, Duplex, YRes, TT, Collate; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form; public short Log; public int Bpp, W, H, Flags, Hz, a, b, c, d, e, f, g, i; }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int n, ref DevMode m);
    static bool Mode(int n, out DevMode m) { m = new DevMode(); m.Size = (short)Marshal.SizeOf(typeof(DevMode)); return EnumDisplaySettings(null, n, ref m); }
    public static int Hz { get { DevMode m; int h = Mode(-1, out m) && m.Hz > 1 ? m.Hz : 60; return new[] { 59, 74, 119, 143, 164, 239 }.Contains(h) ? h + 1 : h; } }   // 59,94 Hz dilaporkan sebagai 59
    public static int MaxHz { get { DevMode c, m; if (!Mode(-1, out c)) return 0; int best = c.Hz; for (int i = 0; Mode(i, out m); i++) if (m.W == c.W && m.H == c.H && m.Bpp == c.Bpp && m.Hz > best) best = m.Hz; return best; } }

    // Kecepatan yang tertulis di nomor seri keping RAM, atau 0
    public static int RatedSpeed(string part)
    {
        part = (part ?? "").ToUpperInvariant(); var m = Regex.Match(part, @"^(?:HX|KF)\d(\d{2})C"); if (m.Success) { int v = int.Parse(m.Groups[1].Value); return v == 26 ? 2666 : v == 21 ? 2133 : v == 18 ? 1866 : v == 29 ? 2933 : v * 100; }
        m = Regex.Match(part, @"G(24|26|30|32|36|40|44)C\d{2}"); if (m.Success) { int v = int.Parse(m.Groups[1].Value); return v == 26 ? 2666 : v * 100; } m = Regex.Match(part, @"^AX[45]U(\d{4})"); if (m.Success) return int.Parse(m.Groups[1].Value);
        m = Regex.Match(part, @"(?<!\d)(2133|2400|2666|2800|2933|3000|3200|3333|3400|3466|3600|3733|3800|4000|4133|4266|4400|4800|5200|5600|6000|6200|6400|6600|6800|7200|7600|8000)(?!\d)"); return m.Success ? int.Parse(m.Value) : 0;
    }
    class Keping { public int Now, Rated; public long Size; }
    static List<Keping> Rams()
    {
        var l = new List<Keping>(); try
        {
            using (var s = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory")) foreach (ManagementObject o in s.Get()) using (o)
            {
                int spd = Convert.ToInt32(o["Speed"] ?? 0), now = Convert.ToInt32(o["ConfiguredClockSpeed"] ?? 0), type = Convert.ToInt32(o["SMBIOSMemoryType"] ?? 0); if (type >= 26 && now > 0 && now < 1800) now *= 2;   // sebagian BIOS melaporkan setengahnya
                l.Add(new Keping { Now = now, Rated = Math.Max(spd, RatedSpeed(Convert.ToString(o["PartNumber"]))), Size = Convert.ToInt64(o["Capacity"] ?? 0L) });
            }
        }
        catch (Exception e) { Log.Write("RAM tidak terbaca: " + e.Message); } return l;
    }
    public static int RamNow { get { var l = Rams(); return l.Count == 0 ? 0 : l.Min(x => x.Now); } }
    static bool Integrity() { try { using (var s = new ManagementObjectSearcher(@"root\Microsoft\Windows\DeviceGuard", "SELECT * FROM Win32_DeviceGuard")) foreach (ManagementObject o in s.Get()) using (o) { var a = o["SecurityServicesRunning"] as Array; if (a != null) foreach (var x in a) if (Convert.ToInt32(x) == 2) return true; } } catch { } return false; }
    public static void Buka(string what) { Process.Start(new ProcessStartInfo(Path.Combine(Sys.WinDir, "explorer.exe"), "\"" + what + "\"") { UseShellExecute = false }); }

    public static List<Temuan> Semua()
    {
        var r = new List<Temuan>(); var ram = Rams();
        if (ram.Count > 0)
        {
            int now = ram.Min(x => x.Now), rated = ram.Min(x => x.Rated);
            if (now > 0 && rated >= now * 1.08) r.Add(new Temuan { Id = "xmp", Judul = Tr("RAM berjalan di bawah kecepatannya"), Isi = Tr("Sekarang ") + now + Tr(" MT/s, padahal kepingnya untuk ") + rated + Tr(" MT/s. Nyalakan XMP, DOCP, atau A-XMP di BIOS. Di game yang tertahan prosesor, uji di Ryzen menunjukkan kenaikan sekitar 7 sampai 10%.") });
            if (ram.Count == 1) r.Add(new Temuan { Id = "satu_ram", Judul = Tr("RAM hanya satu keping"), Isi = Tr("Dengan dua keping yang sama, data RAM mengalir lewat dua jalur. Uji Kingston mencatat selisih FPS rata-rata sekitar 17%.") });
        }
        int hz = Hz, max = MaxHz; if (max >= hz + 10) r.Add(new Temuan { Id = "hz", Judul = Tr("Monitor berjalan di ") + hz + Tr(" Hz, padahal bisa ") + max + " Hz", Isi = Tr("Game yang mengikuti monitor (VSync) akan tertahan di ") + hz + Tr(" FPS. Naikkan di setelan layar Windows."), Tombol = Tr("Buka setelan layar"), Aksi = () => Buka("ms-settings:display-advanced") });
        // Game di hard disk, sementara ada SSD yang cukup lega
        try
        {
            var ssd = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady && Cleaner.IsSsd(d.Name.Substring(0, 2)) == true).OrderByDescending(d => d.AvailableFreeSpace).FirstOrDefault();
            foreach (var g in GameList.Active().OrderByDescending(x => Config.Cur.RecentGames.Contains(x.Name)))
            {
                var root = Muat.RootOf(g); if (root == null || Cleaner.IsSsd(root.Substring(0, 2)) != false) continue; if (r.Count(x => x.Id == "hdd") >= 3) break; long free = ssd == null ? 0 : ssd.AvailableFreeSpace; bool steam = g.Steam && !string.IsNullOrEmpty(g.Id) && g.Id.All(char.IsDigit); var id = g.Id;
                r.Add(new Temuan { Id = "hdd", Judul = g.Name + Tr(" ada di hard disk"), Isi = Tr("Ini penyebab utama gambar lambat muncul. ") + (free > 40L << 30 ? Tr("SSD ") + ssd.Name.Substring(0, 2) + Tr(" punya ruang ") + Sys.Size(free) + ". " : "") + (steam ? Tr("Pindahkan lewat Steam: Properties, Installed Files, Move install folder.") : Tr("Pasang ulang gamenya di SSD bila ruangnya cukup.")), Tombol = steam ? Tr("Buka di Steam") : "", Aksi = steam ? (Action)(() => Buka("steam://gameproperties/" + id)) : null });
            }
        }
        catch (Exception e) { Log.Write("Periksa drive game: " + e.Message); }
        var dvr = Tweaks.All().FirstOrDefault(t => t.Id == "dvr"); if (dvr != null && dvr.Available && !dvr.On && Recording()) r.Add(new Temuan { Id = "dvr", Judul = Tr("Xbox Game Bar merekam di latar"), Isi = Tr("Perekaman terus-menerus memakai kartu grafis dan prosesor selama Anda bermain."), Tombol = Edisi.Toko ? Tr("Buka setelan") : Tr("Matikan"), Aksi = Edisi.Toko ? (Action)(() => Buka("ms-settings:gaming-gamedvr")) : dvr.Apply });
        foreach (var b in Hogs().Take(3)) { var n = b.Key; r.Add(new Temuan { Id = "beban", Judul = n + Tr(" memakai prosesor saat Anda bermain"), Isi = Tr("Rata-rata ") + b.Value.ToString("0", Bahasa.Budaya) + Tr("% dari seluruh prosesor selama game berjalan. Mode Game bisa memintanya menutup saat game dibuka."), Tombol = Tr("Tutup saat bermain"), Aksi = () => { if (!Config.Cur.CloseApps.Contains(n, StringComparer.OrdinalIgnoreCase)) { Config.Cur.CloseApps.Add(n); Config.Save(); } } }); }
        // Pengaman Windows: hanya diberitahukan beserta risikonya, tidak pernah diubah dari sini
        if (!Edisi.Toko && Integrity()) r.Add(new Temuan { Id = "hvci", Judul = Tr("Integritas memori Windows menyala"), Isi = Tr("Pengaman ini bisa menurunkan FPS, terutama di prosesor sebelum Ryzen 3000 dan Intel generasi 7. Mematikannya membuat PC lebih rentan, jadi keputusannya di tangan Anda."), Tombol = Tr("Buka Keamanan Windows"), Aksi = () => Buka("windowsdefender://coreisolation") }); return r;
    }
    static bool Recording() { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR")) { var v = k == null ? null : k.GetValue("HistoricalCaptureEnabled"); return v is int && (int)v == 1; } } catch { return false; } }
    // Aplikasi latar yang tercatat memakai prosesor saat bermain, dari sesi 14 hari terakhir
    static List<KeyValuePair<string, double>> Hogs()
    {
        var d = new Dictionary<string, List<double>>(StringComparer.OrdinalIgnoreCase); foreach (var x in Perf.Read(14).Where(x => Perf.S(x, "e") == "beban_latar")) { double v = Perf.N(x, "cpu"); List<double> l; if (!d.TryGetValue(Perf.S(x, "nama"), out l)) d[Perf.S(x, "nama")] = l = new List<double>(); l.Add(v); }
        return d.Where(x => x.Key != "" && !Config.Cur.CloseApps.Contains(x.Key, StringComparer.OrdinalIgnoreCase)).Select(x => new KeyValuePair<string, double>(x.Key, x.Value.Average())).Where(x => x.Value >= 5).OrderByDescending(x => x.Value).ToList();
    }
}

// Contoh pemakaian prosesor aplikasi lain selama bermain, tiap menit supaya nyaris tanpa beban
class LatarMeter
{
    readonly Dictionary<string, double> sum = new Dictionary<string, double>(); Dictionary<int, KeyValuePair<string, double>> last; double at = -1, total;
    public void Sample(int[] game)
    {
        double now = Perf.Clock; if (at >= 0 && now - at < 60) return; var cur = new Dictionary<int, KeyValuePair<string, double>>(); int me; using (var m = Process.GetCurrentProcess()) me = m.Id;
        foreach (var p in Process.GetProcesses()) using (p) try { if (p.Id > 4 && p.Id != me && !game.Contains(p.Id) && p.SessionId != 0 && !Regex.IsMatch(p.ProcessName, "^(dwm|csrss|explorer|bernka)", RegexOptions.IgnoreCase)) cur[p.Id] = new KeyValuePair<string, double>(p.ProcessName, p.TotalProcessorTime.TotalSeconds); } catch { }
        if (last != null) { foreach (var c in cur) { KeyValuePair<string, double> o; if (last.TryGetValue(c.Key, out o) && o.Key == c.Value.Key && c.Value.Value > o.Value) { double v; sum.TryGetValue(o.Key, out v); sum[o.Key] = v + c.Value.Value - o.Value; } } total += now - at; } last = cur; at = now;
    }
    public void Write() { if (total < 100) return; foreach (var x in sum.Select(x => new KeyValuePair<string, double>(x.Key, x.Value * 100 / total / Environment.ProcessorCount)).Where(x => x.Value >= 3).OrderByDescending(x => x.Value).Take(3)) Perf.Write("beban_latar", Perf.R("nama", x.Key, "cpu", Math.Round(x.Value, 1))); }
}
