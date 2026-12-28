// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
// Hanya ikut di build uji (./build.sh TEST). Dijalankan sebagai admin di Windows oleh .github/workflows/test.yml
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static partial class SelfTest
{
    [System.Runtime.InteropServices.DllImport("user32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    // Potret layar sungguhan: dock di atas latar berwarna, tanpa dan dengan kaca
    static string KacaUji(string dir)
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) k.SetValue("EnableTransparency", 1);
        var scr = Screen.PrimaryScreen.Bounds; var os = Environment.OSVersion.Version.Build; var info = "Windows " + os + ", layar " + scr.Width + "x" + scr.Height;
        using (var f = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(0, scr.Height - 260, scr.Width, 250), ShowInTaskbar = false })
        {
            f.Paint += (s, e) => { using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(f.ClientRectangle, Color.MediumBlue, Color.OrangeRed, 0f)) e.Graphics.FillRectangle(b, f.ClientRectangle); for (int i = 0; i < 40; i++) using (var b = new SolidBrush(i % 2 == 0 ? Color.Gold : Color.White)) { e.Graphics.FillRectangle(b, i * 60, 0, 14, 250); e.Graphics.DrawString("Teks di belakang dock", f.Font, Brushes.White, i * 120, 190 + i % 3 * 18); } };
            f.Height = 260; f.Show(); Action<double> tunggu = d => { var e = DateTime.UtcNow.AddSeconds(d); while (DateTime.UtcNow < e) { Application.DoEvents(); Thread.Sleep(20); } }; tunggu(1);
            Action<string> foto = n => { using (var b = new Bitmap(scr.Width, 200)) { using (var g = Graphics.FromImage(b)) g.CopyFromScreen(0, scr.Height - 200, 0, 0, b.Size); b.Save(Path.Combine(dir, "kaca-" + os + "-" + n + ".png")); } };
            PixelPerch.SetDock(true); tunggu(5); var h = FindWindow("PixelPerchBar", null); info += ", dock " + IsWindowVisible(h); foto("asli");
            Kaca.Start(); tunggu(5); info += ", kaca " + Kaca.Shown + " cara " + Kaca.Mode + (Kaca.Running ? "" : " berhenti"); foto("kaca"); var ct = Path.Combine(Config.Dir, "catatan.log"); if (File.Exists(ct)) info += " " + string.Join(" ", File.ReadAllLines(ct).Where(x => x.Contains("Kaca")).Take(3)); int warna = Kaca.Shown;
            using (var z = new Form { WindowState = FormWindowState.Maximized, BackColor = Color.SeaGreen, Text = "Penuh" }) { z.Show(); tunggu(2); info += "; jendela penuh: " + Kaca.Shown; foto("penuh"); z.Close(); } tunggu(2); info += ", ditutup: " + Kaca.Shown; Kaca.Stop(); Is(!Kaca.Running, "tidak berhenti");
            if (os < 22000) Is(warna == 1 && Kaca.Mode > 0, info);
            PixelPerch.SetDock(false); tunggu(2);
        }
        return info;
    }
    static List<Vol> SampleVol() { return new List<Vol> { new Vol { Letter = "C:", Label = "Windows", Format = "NTFS", Size = 240L << 30, Free = 61L << 30, Ssd = true }, new Vol { Letter = "D:", Label = "Game", Format = "NTFS", Size = 931L << 30, Free = 212L << 30, Ssd = false, Frag = 27, Files = 4182, Pieces = 90211 }, new Vol { Letter = "E:", Label = "Data", Format = "NTFS", Size = 1863L << 30, Free = 190L << 30, Ssd = false, Frag = 3, Files = 214, Pieces = 903 } }; }
    static readonly StringBuilder o = new StringBuilder(); static int bad; static string tujuan;
    static void T(string n, Func<string> f) { string s; bool ok = true; try { s = f(); } catch (Exception e) { ok = false; s = e.GetType().Name + ": " + e.Message; } if (!ok) bad++; o.AppendLine((ok ? "LULUS  " : "GAGAL  ") + n + (string.IsNullOrEmpty(s) ? "" : "  -> " + s)); if (tujuan != null) try { File.WriteAllText(Path.Combine(tujuan, "hasil.txt"), o.ToString(), new UTF8Encoding(false)); } catch { } }   // ditulis terus, supaya terlihat berhenti di mana
    // Uji yang mengukur waktu. Mesin uji dipakai bersama dan kadang tersendat, jadi diulang sampai tiga kali. Kegagalan sebelumnya tetap ditulis; yang benar-benar rusak gagal di ketiganya.
    static void Ulang(string n, Func<string> f)
    {
        T(n, () => { string lalu = ""; for (int i = 1; ; i++) try { var s = f(); return i == 1 ? s : "percobaan ke-" + i + " (sebelumnya " + lalu + ") " + s; } catch (Exception e) { if (i == 3) throw; lalu += (lalu == "" ? "" : "; ") + e.Message; GameMode.Stop(); Config.Cur.Games.Clear(); Config.Cur.Ringan.Clear(); Thread.Sleep(5000); } });
    }
    static void Is(bool b, string m) { if (!b) throw new Exception(m); }
    static string Snap() { return string.Join("|", Tweaks.All().SelectMany(t => t.Vals).Select(v => RegVal.Pack(v.Get()))); }
    static string Svc() { return string.Join(",", GameMode.ServiceList.Select(n => { try { using (var s = new ServiceController(n)) return n + "=" + s.Status; } catch { return n + "=tidak ada"; } })); }

    // Meniru susunan folder Steam dengan dua pustaka
    static string SteamPalsu(string dir)
    {
        string root = Path.Combine(dir, "Steam"), lib = Path.Combine(dir, "Pustaka Dua"); Action<string, string, string, string, int> app = (l, id, nama, folder, st) => { Directory.CreateDirectory(Path.Combine(l, @"steamapps\common", folder)); File.WriteAllText(Path.Combine(l, @"steamapps\appmanifest_" + id + ".acf"), "\"AppState\"\n{\n\t\"appid\"\t\t\"" + id + "\"\n\t\"name\"\t\t\"" + nama.Replace("\"", "\\\"") + "\"\n\t\"StateFlags\"\t\t\"" + st + "\"\n\t\"installdir\"\t\t\"" + folder + "\"\n}\n"); };
        app(root, "10", "Contoh Balap", "Balap", 4); app(root, "228980", "Steamworks Common Redistributables", "Steamworks Shared", 4); app(lib, "20", "Contoh \"Kutip\" é", "Kutip", 6); app(lib, "30", "Contoh Petualangan", "Petualangan", 4); app(lib, "40", "Belum Terpasang", "Belum", 1026); app(lib, "60", "Wallpaper Engine", "wallpaper_engine", 4); app(lib, "50", "Nakal", @"..\\..\\..", 4);
        File.WriteAllText(Path.Combine(root, @"steamapps\libraryfolders.vdf"), "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + root.Replace("\\", "\\\\") + "\"\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + lib.Replace("\\", "\\\\") + "\"\n\t}\n}\n"); return root;
    }
    // Alamat internet mesin uji dipakai bersama, jadi kadang dibatasi GitHub. Kesalahan lain tetap dianggap gagal.
    static Release Terbaru(out bool batas, string repo = AppInfo.Repo) { batas = false; try { return Updater.Latest(repo); } catch (Exception e) { if (!e.Message.Contains("membatasi")) throw; batas = true; return null; } }
    static List<GameGrafis> SampleBoost()
    {
        var a = new UeGame { G = new GameEntry { Name = "Contoh Game A" }, Ini = @"C:\a.ini" }; Config.Cur.Grafis[a.Ini] = new List<string> { "seimbang" }; var b = new UeGame { G = new GameEntry { Name = "Contoh Game B" }, Ini = @"C:\b.ini" };
        return new List<GameGrafis> { new GameGrafis { U = a, Hasil = Bahasa.Tr("Setelan asli ") + "64" + Bahasa.Tr(" FPS, sekarang ") + "88 FPS (+38%)." }, new GameGrafis { U = b, Hasil = Bahasa.Tr("Pilih tingkat, lalu mainkan seperti biasa. Hasilnya dibandingkan otomatis.") } };
    }
    static List<Temuan> SampleTemuan()
    {
        return new List<Temuan> { new Temuan { Id = "xmp", Judul = Bahasa.Tr("RAM berjalan di bawah kecepatannya"), Isi = Bahasa.Tr("Sekarang ") + 2133 + Bahasa.Tr(" MT/s, padahal kepingnya untuk ") + 3200 + Bahasa.Tr(" MT/s. Nyalakan XMP, DOCP, atau A-XMP di BIOS. Di game yang tertahan prosesor, uji di Ryzen menunjukkan kenaikan sekitar 7 sampai 10%.") },
            new Temuan { Id = "hdd", Judul = "Contoh Game A" + Bahasa.Tr(" ada di hard disk"), Isi = Bahasa.Tr("Ini penyebab utama gambar lambat muncul. ") + Bahasa.Tr("SSD ") + "C:" + Bahasa.Tr(" punya ruang ") + Sys.Size(91L << 30) + ". " + Bahasa.Tr("Pindahkan lewat Steam: Properties, Installed Files, Move install folder."), Tombol = Bahasa.Tr("Buka di Steam") },
            new Temuan { Id = "hvci", Judul = Bahasa.Tr("Integritas memori Windows menyala"), Isi = Bahasa.Tr("Pengaman ini bisa menurunkan FPS, terutama di prosesor sebelum Ryzen 3000 dan Intel generasi 7. Mematikannya membuat PC lebih rentan, jadi keputusannya di tangan Anda."), Tombol = Bahasa.Tr("Buka Keamanan Windows") } };
    }
    static List<Perf.Impact> SamplePerf()
    {
        Func<int, double, double, Perf.Side> s = (n, f, l) => new Perf.Side { Sessions = n, Fps = f, Low1 = l, Min = f - 1, Max = f + 1 };
        return new List<Perf.Impact> { new Perf.Impact { Game = "Contoh Game A", Off = s(4, 58, 39), On = s(4, 63, 47), Delta = 8.6, Verdict = "lebih_baik", Text = Bahasa.Tr("Lebih lancar dengan Mode Game"), Limit = GpuMeter.Advice(97, 60, 70, 0) }, new Perf.Impact { Game = "Contoh Game B", Off = s(3, 142, 101), On = s(3, 143, 104), Delta = 0.7, Verdict = "sama", Text = Bahasa.Tr("Tidak ada beda berarti") }, new Perf.Impact { Game = "Contoh Game C", On = s(1, 88, 60), Verdict = "kurang_data", Text = "Belum diukur. Nyalakan Mode Game lalu main sekitar 7 menit" } };
    }
    // Data contoh untuk gambar layar
    static List<Drive> Sample()
    {
        var a = new Drive { Number = 0, Model = "Contoh SSD NVMe 1TB", Nvme = true, Ssd = true, HasSmart = true, BusType = 17, Size = 1000204886016, Letters = "C:", Temp = 43, UsedPercent = 6, Spare = 100, SpareLimit = 10, Critical = 0, Hours = 5120, Cycles = 874, Written = 21400000000000, MediaErrors = 0, Unsafe = 31, WindowsHealth = 0 };
        var b = new Drive { Number = 1, Model = "Contoh Hard Disk 2TB", Ssd = false, HasSmart = true, BusType = 11, Size = 2000398934016, Letters = "D: E:", Temp = 38, Hours = 31240, Cycles = 2210, Reallocated = 8, Pending = 2, Uncorrectable = 0, WindowsHealth = 0 };
        a.UsedSource = Bahasa.Tr("laporan resmi drive (NVMe Percentage Used)"); var u = new Drive { Number = 2, Model = "Contoh Drive USB", BusType = 7, Size = 500107862016, Letters = "F:", WindowsHealth = 0 };
        var l = new List<Drive> { a, b, u }; foreach (var d in l) Smart.Judge(d); return l;
    }

    public static int Run(string dir)
    {
        Directory.CreateDirectory(dir); Config.Dir = Path.Combine(dir, "config");
        tujuan = dir; T("Hak admin", () => { Is(Sys.IsAdmin, "bukan admin"); return Environment.OSVersion.VersionString + ", 64-bit: " + Environment.Is64BitProcess; });
        T("Baca RAM", () => { var m = Ram.Read(); Is(m.Total > 1L << 30 && m.Used > 0 && m.Used < m.Total, "angka tidak masuk akal"); Is(m.Standby > 0, "cache tidak terbaca"); Is(Math.Abs(m.Used + m.Standby + m.Free - m.Total) < 1 << 20, "jumlah tidak cocok"); return Sys.Size(m.Used) + " dipakai, " + Sys.Size(m.Standby) + " cache, " + Sys.Size(m.Free) + " kosong"; });
        T("Bersihkan RAM", () => { var r = Ram.Clean(); Is(r.CacheOk, "purge ditolak"); Is(r.CacheAfter < r.CacheBefore, "cache tidak turun"); return r.Text; });
        T("RAM: aplikasi lain tetap siap pakai", () =>
        {
            // Aplikasi tiruan yang mengisi 400 MB lalu, tiap ada perintah, menyentuh semuanya lagi dan melaporkan lamanya
            var si = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"$b = New-Object byte[] 419430400; (New-Object Random).NextBytes($b); $h = [Security.Cryptography.SHA256]::Create(); 'siap'; while ($l = [Console]::ReadLine()) { $w = [Diagnostics.Stopwatch]::StartNew(); $null = $h.ComputeHash($b); $w.ElapsedMilliseconds }\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true };
            using (var p = Process.Start(si)) try
            {
                Is(p.StandardOutput.ReadLine() == "siap", "tiruan tidak siap"); Func<int> pakai = () => { p.StandardInput.WriteLine("x"); return int.Parse(p.StandardOutput.ReadLine()); }; pakai(); int awal = pakai(); p.Refresh(); long w0 = p.WorkingSet64; Is(w0 > 400L << 20, "ukuran " + (w0 >> 20));
                var r = Ram.Light(); p.Refresh(); Is(r.CacheOk, "pembersihan ringan ditolak"); Is(p.WorkingSet64 > w0 * 95 / 100, "pembersihan ringan menyentuh aplikasi lain"); int ringan = pakai();
                Ram.Clean(); p.Refresh(); Is(p.WorkingSet64 < w0 / 2, "tidak dilepas"); int penuh = pakai(); Is(penuh < awal * 2 + 1000, "lambat setelah dibersihkan: " + awal + " > " + penuh + " ms"); return "400 MB dipakai lagi: awal " + awal + " ms, setelah ringan " + ringan + " ms, setelah penuh " + penuh + " ms";
            }
            finally { try { p.Kill(); } catch { } }
        });
        T("Proses terbesar", () => { var l = Ram.Top(4); Is(l.Count == 4 && l[0].Value >= l[3].Value, "urutan salah"); return l[0].Key; });

        T("Hapus file: umur, file terkunci, junction", () =>
        {
            var a = Path.Combine(dir, "sampah"); var luar = Path.Combine(dir, "luar"); Directory.CreateDirectory(a + @"\sub"); Directory.CreateDirectory(luar); var old = DateTime.UtcNow.AddDays(-3);
            foreach (var f in new[] { a + @"\lama.tmp", a + @"\sub\lama2.tmp", a + @"\kunci.tmp", a + @"\ro.tmp", luar + @"\penting.txt" }) { File.WriteAllText(f, "isi"); File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); }
            File.SetAttributes(a + @"\ro.tmp", FileAttributes.ReadOnly); File.WriteAllText(a + @"\baru.tmp", "isi"); Process.Start(new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + a + "\\tautan\" \"" + luar + "\"") { UseShellExecute = false }).WaitForExit();
            Is(Directory.Exists(a + @"\tautan"), "junction gagal dibuat"); int sk; long n;
            using (File.Open(a + @"\kunci.tmp", FileMode.Open, FileAccess.Read, FileShare.None)) n = Cleaner.Delete(new[] { a }, TimeSpan.FromHours(24), () => false, out sk);
            Is(File.Exists(luar + @"\penting.txt"), "ISI JUNCTION TERHAPUS"); Is(File.Exists(a + @"\baru.tmp"), "file baru terhapus"); Is(File.Exists(a + @"\kunci.tmp") && sk == 1, "file terkunci"); Is(!File.Exists(a + @"\lama.tmp") && !File.Exists(a + @"\sub\lama2.tmp") && !File.Exists(a + @"\ro.tmp"), "file lama tersisa"); Is(n == 9, "ukuran " + n);
            Is(Cleaner.Delete(new[] { a + @"\tautan" }, TimeSpan.Zero, () => false, out sk) == 0 && File.Exists(luar + @"\penting.txt"), "akar junction ditelusuri"); return "";
        });
        T("Jenis drive", () => { var s = Cleaner.IsSsd(); return s == null ? "tidak diketahui" : s.Value ? "SSD" : "HDD"; });
        T("Drive: log NVMe contoh", () =>
        {
            var b = new byte[512]; b[1] = 0x3B; b[2] = 0x01; b[3] = 100; b[4] = 10; b[5] = 7; BitConverter.GetBytes(20000000L).CopyTo(b, 32); BitConverter.GetBytes(10000000L).CopyTo(b, 48); BitConverter.GetBytes(321L).CopyTo(b, 112); BitConverter.GetBytes(4321L).CopyTo(b, 128); BitConverter.GetBytes(12L).CopyTo(b, 144);
            var d = new Drive { BusType = 17, WindowsHealth = 0 }; Is(Smart.Nvme(d, b), "ditolak"); Smart.Judge(d); Is(d.Temp == 42 && d.UsedPercent == 7 && d.Spare == 100 && d.Written == 5120000000000L && d.Read == 10240000000000L && d.Cycles == 321 && d.Hours == 4321 && d.Unsafe == 12 && d.MediaErrors == 0, "nilai salah"); Is(d.Status == Health.Good, "status " + d.Status);
            b[160] = 3; d = new Drive(); Smart.Nvme(d, b); Smart.Judge(d); Is(d.Status == Health.Watch, "media error"); b[0] = 4; d = new Drive(); Smart.Nvme(d, b); Smart.Judge(d); Is(d.Status == Health.Bad, "critical warning"); Is(!Smart.Nvme(new Drive(), new byte[512]), "log kosong diterima"); return "";
        });
        T("Drive: SMART ATA contoh", () =>
        {
            Func<int[][], bool, byte[]> mk = (rows, lim) => { var b = new byte[512]; b[0] = 16; int o = 2; foreach (var r in rows) { b[o] = (byte)r[0]; if (lim) b[o + 1] = (byte)r[1]; else { b[o + 1] = (byte)r[1]; b[o + 3] = (byte)r[2]; b[o + 4] = (byte)r[2]; BitConverter.GetBytes(r[3]).CopyTo(b, o + 5); } o += 12; } int s = 0; for (int i = 0; i < 511; i++) s += b[i]; b[511] = (byte)(256 - s % 256); return b; };
            var th = mk(new[] { new[] { 5, 36 }, new[] { 9, 0 }, new[] { 194, 0 }, new[] { 197, 0 }, new[] { 199, 0 } }, true); Func<int, int, int, Drive> run = (val, realloc, pend) => { var d = new Drive { Ssd = false }; Is(Smart.Attributes(d, mk(new[] { new[] { 5, 0x33, val, realloc }, new[] { 9, 0x32, 90, 9876 }, new[] { 194, 0x22, 36, 36 | 21 << 16 }, new[] { 197, 0x12, 100, pend }, new[] { 199, 0x3E, 200, 2 } }, false), th), "ditolak"); Smart.Judge(d); return d; };
            var a = run(100, 0, 0); Is(a.Status == Health.Good && a.Hours == 9876 && a.Temp == 36 && a.Attrs.Count == 5 && a.Attrs[0].Threshold == 36, "drive baik salah"); Is(a.Infos.Count == 1, "info CRC"); Is(run(98, 8, 0).Status == Health.Watch, "realokasi"); Is(run(100, 0, 1).Status == Health.Watch, "pending"); Is(run(30, 2000, 0).Status == Health.Bad, "ambang prefail");
            var x = mk(new[] { new[] { 5, 0x33, 100, 0 } }, false); x[20] ^= 1; var e = new Drive(); Is(!Smart.Attributes(e, x, th) && e.BadChecksum, "checksum rusak diterima"); Smart.Judge(e); Is(e.Status == Health.Unknown, "checksum rusak dinilai");
            var p = new byte[512]; p[2] = 7; p[8] = 93; p[15] = 0xC0; a.Ssd = true; Smart.Statistics(a, 7, p, 512); Smart.Judge(a); Is(a.UsedPercent == 93 && a.Status == Health.Watch, "statistik umur"); p[15] = 0x80; var q = new Drive(); Smart.Statistics(q, 7, p, 512); Is(q.UsedPercent == null, "statistik tidak sah diterima");
            var s1 = new Drive { Ssd = true, Model = "Samsung SSD 870" }; Smart.Attributes(s1, mk(new[] { new[] { 177, 0x13, 88, 200 } }, false), null); Smart.VendorWear(s1); Is(s1.UsedPercent == 12, "Samsung"); s1 = new Drive { Ssd = true, Model = "Merek Lain" }; Smart.Attributes(s1, mk(new[] { new[] { 177, 0x13, 88, 200 } }, false), null); Smart.VendorWear(s1); Is(s1.UsedPercent == null, "merek tak dikenal ditebak"); return "";
        });
        T("Drive: persentase kesehatan", () =>
        {
            Func<Action<Drive>, Drive> mk = f => { var d = new Drive { HasSmart = true, WindowsHealth = 0 }; f(d); Smart.Judge(d); return d; };
            var s = mk(d => { d.Ssd = true; d.UsedPercent = 7; d.UsedSource = "x"; }); Is(s.Percent == 93 && s.HealthFrom.StartsWith("Sisa umur"), "SSD " + s.Percent);
            Is(mk(d => { d.Ssd = true; d.UsedPercent = 130; d.UsedSource = "x"; }).Percent == 0, "umur habis"); var se = mk(d => { d.Ssd = true; d.UsedPercent = 3; d.MediaErrors = 10; }); Is(se.Percent == 75 && se.HealthFrom.Contains("97%"), "SSD error " + se.Percent);
            var h0 = mk(d => { d.Ssd = false; d.Reallocated = 0; d.Pending = 0; }); Is(h0.Percent == 100 && h0.HealthFrom.Contains("bukan angka dari pabrik"), "HDD sehat");
            int last = 100; foreach (var n in new long[] { 1, 10, 100, 1000, 100000 }) { var h = mk(d => { d.Ssd = false; d.Reallocated = n; d.Pending = n; }); Is(h.Percent < last || last <= 10, "tidak menurun di " + n); Is(h.Percent >= 1 && h.Status == Health.Watch, "HDD " + n); last = h.Percent.Value; }
            Is(mk(d => { d.Ssd = false; d.Reallocated = 0; d.SelfFail = true; }).Percent == 10, "gagal SMART"); Is(mk(d => { d.HasSmart = false; }).Percent == null, "tanpa SMART"); Is(mk(d => { d.HasSmart = false; d.WindowsHealth = 2; }).Percent == 10, "Windows tidak sehat");
            Is(mk(d => { d.Ssd = false; }).Percent == null, "data kurang tetap dihitung"); Is(mk(d => { d.Nvme = true; d.Cycles = 0; d.Hours = 0; d.Written = 0; d.UsedPercent = 0; d.MediaErrors = 0; }).Percent == null, "drive nol dihitung"); return "";
        });
        T("Drive: baca perangkat asli", () => { var l = Disks.All(); Is(l.Count > 0, "tidak ada drive"); Is(l.Any(d => d.Letters.Contains("C:")), "drive C: tidak dikenali"); Is(l.All(d => d.HasSmart || d.Status == Health.Unknown || d.WindowsHealth > 0), "drive tanpa SMART dinilai baik"); Disks.Compare(l); Is(Disks.Compare(l).Count == 0, "kabar berulang"); return string.Join("; ", l.Select(d => "[" + d.Number + "] " + d.Model + ", " + d.Kind + " " + d.Bus + ", " + Disks.Big(d.Size) + ", " + d.Letters + ", " + Disks.StatusText(d.Status) + ", " + string.Join(", ", Disks.Stats(d).Select(x => x[0] + "=" + x[1])))); });
        T("Drive: uji baca", () => { var d = Disks.All().First(x => x.Letters.Contains("C:")); var r = Disks.ReadTest(d, 200, x => { }, () => false); Is(r.Done == 200 && r.Errors == 0, r.Done + " titik, " + r.Errors + " error"); return r.Avg.ToString("0.0") + " ms per MB"; });
        // Cache shader tiruan di semua lokasi umum, berumur 10 hari, harus utuh setelah seluruh perawatan dijalankan
        var la = Sys.Local; var tua = DateTime.UtcNow.AddDays(-10); var shader = new[] { @"D3DSCache\uji\a.lock", @"NVIDIA\DXCache\uji.nvph", @"NVIDIA\GLCache\uji\a.bin", @"AMD\DxCache\uji.parc", @"AMD\DxcCache\uji.parc", @"Intel\ShaderCache\uji", @"Temp\NVIDIA Corporation\NV_Cache\uji.toc", @"Temp\GameUji\ShaderCache\a.bin", @"Temp\GameUji\a_PCD3D_SM6.upipelinecache", @"Temp\GameUji\x.dxvk-cache", @"Google\Chrome\User Data\Default\GPUCache\data_0" }.Select(x => Path.Combine(la, x)).ToArray(); var biasa = Path.Combine(la, @"Temp\GameUji\sampah.tmp");
        foreach (var x in shader.Concat(new[] { biasa })) { Directory.CreateDirectory(Path.GetDirectoryName(x)); File.WriteAllText(x, "uji"); File.SetCreationTimeUtc(x, tua); File.SetLastWriteTimeUtc(x, tua); }
        foreach (var t in Cleaner.All().Where(x => x.Default || x.Id == "wu" || x.Id == "bin")) { var tt = t; T("Perawatan " + t.Id, () => { long m = tt.Measure == null ? 0 : tt.Measure(); var s = tt.Run(() => false); Is(!s.StartsWith("Tidak berhasil"), s); return (tt.Measure == null ? "" : "terukur " + Sys.Size(m) + ", ") + s; }); }

        T("Setelan: terapkan lalu kembalikan", () =>
        {
            var before = Snap(); int n = 0; foreach (var t in Tweaks.All().Where(t => t.Available)) { t.Apply(); Is(t.On, t.Id + " tidak aktif"); n++; }
            Is(Snap() != before, "tidak ada perubahan"); Tweaks.RestoreAll(); Is(Snap() == before, "nilai asli tidak pulih:\n" + before + "\n" + Snap()); Is(Config.Cur.Backup.Count == 0, "cadangan tersisa"); return n + " setelan";
        });
        T("Cache shader tidak tersentuh", () =>
        {
            Is(!File.Exists(biasa), "file sementara biasa tidak dibersihkan"); var hilang = shader.Where(x => !File.Exists(x)).ToArray(); Is(hilang.Length == 0, "terhapus: " + string.Join(", ", hilang)); Is(!Cleaner.All().Any(x => x.Id == "shader"), "pilihannya masih ada");
            int sk; foreach (var x in shader) Cleaner.Delete(new[] { Path.GetDirectoryName(x) }, TimeSpan.Zero, () => false, out sk); Is(shader.All(File.Exists), "terhapus saat foldernya dituju langsung"); return shader.Length + " lokasi utuh";
        });
        Ulang("Mode Game: nyala lalu pulih", () =>
        {
            foreach (var n in GameMode.ServiceList) Sys.Run("sc.exe", "config " + n + " start= demand");   // di mesin uji layanan ini dinonaktifkan
            foreach (var n in GameMode.ServiceList) try { using (var s = new ServiceController(n)) if (s.Status == ServiceControllerStatus.Stopped) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); } } catch { }
            var bal = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e"); Sys.Run("powercfg.exe", "/setactive " + bal); var p0 = GameMode.Plan(); var s0 = Svc(); var jam = Stopwatch.StartNew(); var r = GameMode.Start(); var cepat = jam.ElapsedMilliseconds; GameMode.Settle(); var tuntas = jam.ElapsedMilliseconds; Is(cepat < 4000, "menyala " + cepat + " ms"); var p1 = GameMode.Plan(); var s1 = Svc(); Is(s0.Contains("Running"), "tidak ada layanan berjalan untuk diuji: " + s0); Is(s1.Contains("SysMain=Running") != (Cleaner.IsSsd() == true), "SysMain keliru: " + s1); Is(!s1.Contains("WSearch=Running"), "layanan tidak berhenti: " + s1); Is(p1 != p0, "paket daya tidak berubah"); Is(GameMode.Active, "tidak aktif");
            Is(File.ReadAllText(Path.Combine(Config.Dir, "config.json")).Contains("\"GameActive\":true"), "keadaan tidak tersimpan"); Is(GameMode.Stop(), "Stop melaporkan gagal"); Is(GameMode.Plan() == p0, "paket daya tidak pulih"); Is(Svc() == s0, "layanan tidak pulih: " + s0 + " / " + Svc());
            return "menyala " + cepat + " ms, layanan tuntas " + tuntas + " ms; " + r.Count + " langkah; daya " + p0.ToString().Substring(0, 8) + " > " + p1.ToString().Substring(0, 8) + " > pulih; " + s0 + " > " + s1 + " > pulih";
        });
        T("Mode Game ringan untuk game yang terukur lebih lambat", () =>
        {
            Sys.Run("powercfg.exe", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e"); var g = Path.Combine(dir, "GameRingan.exe"); File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), g, true); Config.Cur.Games.Add(g); var p0 = GameMode.Plan(); var s0 = Svc();
            using (var p = Process.Start(new ProcessStartInfo(g, "-n 60 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) try
            {
                Thread.Sleep(800); var awal = p.PriorityClass; Config.Cur.Ringan.Add("GameRingan"); GameMode.Start(); GameMode.Settle(); Is(GameMode.Light && GameMode.Active && !GameMode.CanPause, "tidak ringan"); Is(GameMode.Plan() == p0 && Svc() == s0, "tetap mengubah Windows: " + Svc()); GameMode.Running(true); p.Refresh(); Is(p.PriorityClass == awal, "prioritas " + awal + " > " + p.PriorityClass); Is(GameMode.Stop() && !GameMode.Light, "berhenti");
                Config.Cur.Ringan.Clear(); GameMode.Start(); GameMode.Settle(); Is(GameMode.Plan() != p0, "mode penuh"); Config.Cur.Ringan.Add("GameRingan"); GameMode.Running(true); Is(GameMode.Light && GameMode.Plan() == p0, "tidak beralih ke ringan"); Config.Cur.Ringan.Clear(); GameMode.Running(true); Is(!GameMode.Light && GameMode.Plan() != p0, "tidak kembali penuh"); Is(GameMode.Stop() && GameMode.Plan() == p0, "pulih"); return "Windows tidak disentuh";
            }
            finally { GameMode.Stop(); Config.Cur.Ringan.Clear(); Config.Cur.Games.Clear(); try { p.Kill(); } catch { } }
        });
        T("Naikkan FPS: setelan Unreal diubah dan kembali utuh", () =>
        {
            var root = Path.Combine(dir, "GameUnreal"); Directory.CreateDirectory(root + @"\Balap\Binaries\Win64"); Directory.CreateDirectory(root + @"\Balap\Content"); File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), root + @"\Balap\Binaries\Win64\BalapUji-Win64-Shipping.exe", true);
            var lokal = Path.Combine(dir, "Lokal"); var cfg = lokal + @"\BalapUji\Saved\Config\WindowsNoEditor"; Directory.CreateDirectory(cfg); var ini = cfg + @"\GameUserSettings.ini"; File.WriteAllText(cfg + @"\Engine.ini", "[Core]\r\n");
            var isi = "[ScalabilityGroups]\r\nsg.ResolutionQuality=100.000000\r\nsg.ViewDistanceQuality=3\r\nsg.AntiAliasingQuality=3\r\nsg.ShadowQuality=3\r\nsg.PostProcessQuality=0\r\nsg.TextureQuality=3\r\nsg.EffectsQuality=3\r\n\r\n[/Script/Balap.Setelan]\r\nbUseVSync=True\r\nResolutionSizeX=1920\r\nFrameRateLimit=60.000000\r\nNama=\u65e5\u672c = sg.ShadowQuality\r\n";
            var ge = new GameEntry { Name = "BalapUji-Win64-Shipping", Exe = root + @"\Balap\Binaries\Win64\BalapUji-Win64-Shipping.exe" }; Config.Cur.Games.Add(ge.Exe);
            try
            {
                foreach (var enc in new Encoding[] { new UTF8Encoding(false), new UTF8Encoding(true), Encoding.Unicode })
                {
                    File.WriteAllText(ini, isi, enc); var asli = File.ReadAllBytes(ini); var u = Unreal.Find(ge, lokal); Is(u != null && u.Ini == ini && u.Level == "", "tidak ditemukan"); Unreal.Apply(u, "tertinggi", 144, true, false); var t = File.ReadAllText(ini, enc); Is(File.ReadAllBytes(ini).Take(enc.GetPreamble().Length).SequenceEqual(enc.GetPreamble()), "pengodean");
                    foreach (var x in new[] { "sg.ShadowQuality=0\r", "sg.EffectsQuality=0\r", "sg.ViewDistanceQuality=1\r", "sg.PostProcessQuality=0\r", "sg.TextureQuality=3\r", "sg.ResolutionQuality=75.000000\r", "FrameRateLimit=144.000000\r", "bUseVSync=False\r", "ResolutionSizeX=1920\r", "Nama=\u65e5\u672c = sg.ShadowQuality\r" }) Is(t.Contains(x), "isi: " + x + " / " + t);
                    u = Unreal.Find(ge, lokal); Is(u.Level == "tertinggi" && !Unreal.Rejected(u) && Unreal.LevelOf(ge.Name) == "tertinggi", "tingkat"); Unreal.Apply(u, "seimbang", 144, false, false); t = File.ReadAllText(ini, enc); Is(t.Contains("sg.ShadowQuality=1\r") && t.Contains("sg.ResolutionQuality=100.000000\r") && t.Contains("bUseVSync=True\r"), "ganti tingkat: " + t);
                    Unreal.Apply(u, "", 144, false, false); Is(File.ReadAllBytes(ini).SequenceEqual(asli) && Config.Cur.Grafis.Count == 0, "tidak kembali utuh");
                }
                File.WriteAllText(ini, isi); var v = Unreal.Find(ge, lokal); Unreal.Apply(v, "tertinggi", 60, false, false); File.WriteAllText(ini, File.ReadAllText(ini).Replace("sg.ShadowQuality=0", "sg.ShadowQuality=2")); Unreal.Apply(v, "", 60, false, false); Is(File.ReadAllText(ini) == isi.Replace("sg.ShadowQuality=3", "sg.ShadowQuality=2"), "pilihan orangnya tertimpa");
                Unreal.Apply(v, "tertinggi", 60, false, false); File.WriteAllText(ini, isi); Is(Unreal.Rejected(Unreal.Find(ge, lokal)), "penolakan game tidak dikenali"); Unreal.Apply(v, "", 60, false, false);
                File.SetAttributes(ini, FileAttributes.ReadOnly); bool tolak = false; try { Unreal.Apply(v, "seimbang", 60, false, false); } catch { tolak = true; } File.SetAttributes(ini, FileAttributes.Normal); Is(tolak && File.ReadAllText(ini) == isi, "hanya-baca diabaikan");
                using (var p = Process.Start(new ProcessStartInfo(ge.Exe, "-n 60 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { Thread.Sleep(800); tolak = false; try { Unreal.Apply(v, "seimbang", 60, false, false); } catch { tolak = true; } p.Kill(); p.WaitForExit(); Is(tolak && File.ReadAllText(ini) == isi, "diubah saat game berjalan"); }
                Is(File.ReadAllText(cfg + @"\Engine.ini") == "[Core]\r\n", "Engine.ini tersentuh"); return "3 pengodean, kembali sama persis";
            }
            finally { Config.Cur.Games.Clear(); Config.Cur.Grafis.Clear(); Config.Cur.GrafisSejak.Clear(); }
        });
        T("Naikkan FPS: periksa PC", () =>
        {
            foreach (var x in new Dictionary<string, int> { { "HX426C16FB3/8", 2666 }, { "KF3200C16D4/8GX", 3200 }, { "KF432C16BB/8", 3200 }, { "CMK16GX4M2B3200C16", 3200 }, { "F4-3000C16-8GVRB", 3000 }, { "BL8G32C16U4B.8FE", 3200 }, { "AX4U32008G16A", 3200 }, { "M378A1K43CB2-CRC", 0 }, { "", 0 } }) Is(Diagnosa.RatedSpeed(x.Key) == x.Value, x.Key + " = " + Diagnosa.RatedSpeed(x.Key));
            var t = Diagnosa.Semua(); Is(t.All(x => x.Judul != "" && x.Isi != "" && (x.Tombol == "") == (x.Aksi == null)), "isi temuan"); Is(Diagnosa.Hz >= 24, "Hz " + Diagnosa.Hz); return "layar " + Diagnosa.Hz + " Hz, RAM " + Diagnosa.RamNow + ", temuan: " + string.Join(", ", t.Select(x => x.Id));
        });
        T("Naikkan FPS: hasil dibandingkan per tingkat", () =>
        {
            Func<string, string, double, Dictionary<string, object>> z = (t, g, fps) => Perf.R("e", "sesi_game", "t", t, "game", "X", "grafis", g, "mode", true, "fps", fps, "low1", fps / 2, "sendat_per_menit", 1); var l = new List<Dictionary<string, object>> { z("2026-12-01T00:00:00Z", "", 60), z("2026-12-02T00:00:00Z", "", 64), z("2026-12-04T00:00:00Z", "tertinggi", 90) };
            Is(Perf.ByLevel(l, "X", "").Fps == 62 && Perf.ByLevel(l, "X", "tertinggi").Fps == 90 && Perf.ByLevel(l, "X", "seimbang").Sessions == 0, "per tingkat"); Config.Cur.GrafisSejak["X"] = "2026-12-03T00:00:00Z|tertinggi"; try { Is(Perf.Impacts(l).Single().On.Sessions == 1, "hasil lama tercampur"); } finally { Config.Cur.GrafisSejak.Clear(); } return "";
        });
        Ulang("Bagian file game yang dibaca dari RAM", () =>
        {
            var g = Path.Combine(dir, "GameRam"); Directory.CreateDirectory(g); var b = new byte[160 << 20]; new Random(5).NextBytes(b); using (var fs = new FileStream(g + @"\a.pak", FileMode.Create)) { fs.Write(b, 0, b.Length); fs.Flush(true); } b = null; var rinci = new List<string>(); Func<int> baca = () => { using (var m = new FileMeter(g + "\\")) { m.Identify(() => false); Sys.Run("cmd.exe", "/c copy /b /y \"" + g + "\\a.pak\" nul"); Sys.Run("cmd.exe", "/c copy /b /y \"" + g + "\\a.pak\" \"" + dir + "\\salin.bin\""); Thread.Sleep(2500); rinci.Add(m.Uji); return m.RamPercent; } };
            Ram.Clean(); int dingin = baca(), hangat = baca(); File.Delete(Path.Combine(dir, "salin.bin")); Directory.Delete(g, true); Is(hangat >= 90 && dingin < hangat - 30, "dingin " + dingin + "%, hangat " + hangat + "%; " + string.Join(" | ", rinci)); return "dingin " + dingin + "%, sudah disiapkan " + hangat + "%";
        });
        T("Deteksi game dan prioritas", () =>
        {
            var g = Path.Combine(dir, "GameUji.exe"); File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), g, true); Config.Cur.Games.Add(g); Is(GameMode.Running(false) == null, "terdeteksi sebelum jalan");
            using (var p = Process.Start(new ProcessStartInfo(g, "-n 20 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { Thread.Sleep(800); Is(GameMode.Running(true) == "GameUji", "tidak terdeteksi"); p.Refresh(); var c = p.PriorityClass; GameMode.Running(false); p.Refresh(); var c2 = p.PriorityClass; p.Kill(); Is(c2 == ProcessPriorityClass.Normal, "prioritas tidak kembali: " + c2); Config.Cur.Games.Clear(); Is(c == ProcessPriorityClass.AboveNormal, c.ToString()); return c.ToString(); }
        });
        T("Steam: daftar dan deteksi", () =>
        {
            var root = SteamPalsu(dir); GameList.Refresh(root); var a = GameList.All(); Is(string.Join(",", a.Select(x => x.Name)) == "Contoh Balap,Contoh \"Kutip\" é,Contoh Petualangan" || a.Count == 3 && a.All(x => x.Steam), "daftar: " + string.Join(", ", a.Select(x => x.Name))); Is(a.Any(x => x.Name == "Contoh \"Kutip\" é"), "nama khusus"); Is(!a.Any(x => x.Name.Contains("Steamworks") || x.Name.Contains("Belum") || x.Name.Contains("Wallpaper")), "bukan game ikut masuk");
            var balap = a.Single(x => x.Id == "10"); var exe = Path.Combine(balap.Folder, @"bin\balap.exe"); var bantu = Path.Combine(balap.Folder, "UnityCrashHandler64.exe"); foreach (var x in new[] { exe, bantu }) { Directory.CreateDirectory(Path.GetDirectoryName(x)); File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), x, true); }
            Func<string, Process> run = x => Process.Start(new ProcessStartInfo(x, "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }); using (var h = run(bantu)) { Thread.Sleep(600); Is(GameMode.Running(false) == null, "program pendamping dianggap game"); using (var p = run(exe)) { Thread.Sleep(600); int[] ids; Is(GameMode.Running(true, out ids) == "Contoh Balap" && ids.Length == 1 && ids[0] == p.Id, "tidak terdeteksi"); p.Refresh(); Is(p.PriorityClass == ProcessPriorityClass.AboveNormal, "prioritas"); Config.Cur.SteamOff.Add("10"); Is(GameMode.Running(false) == null, "yang diabaikan tetap terdeteksi"); Config.Cur.SteamOff.Clear(); p.Kill(); } h.Kill(); }
            Config.Cur.Games.Add(exe); Is(GameList.All().Count == 3, "tampil dua kali"); Config.Cur.Games.Clear(); Config.Cur.SteamGames = false; Is(GameList.All().Count == 0, "tetap tampil saat dimatikan"); Config.Cur.SteamGames = true; var w = Stopwatch.StartNew(); for (int i = 0; i < 20; i++) GameList.Running(); var ms = w.ElapsedMilliseconds / 20.0; GameList.Refresh(Path.Combine(dir, "tidak-ada")); Is(GameList.All().Count == 0, "folder tidak ada"); return "3 game, satu pengecekan " + ms.ToString("0.0") + " ms";
        });
        Ulang("Siapkan file: pelajari lalu muat", () =>
        {
            var g = Path.Combine(dir, @"GameMuat\Proyek"); Directory.CreateDirectory(g + @"\Content"); Directory.CreateDirectory(g + @"\Binaries\Win64"); var rnd = new Random(5); var isi = new byte[64 << 20]; rnd.NextBytes(isi); for (int i = 0; i < 4; i++) using (var f = File.Create(g + @"\Content\data" + i + ".pak")) for (int k = 0; k < 6; k++) { isi[k] = (byte)(i * 7 + k); f.Write(isi, 0, isi.Length); }
            var ex = new GameEntry { Name = "Proyek", Exe = g + @"\Binaries\Win64\Proyek.exe" }; var root = Muat.RootOf(ex); Is(root == g + "\\", "folder utama " + root); Is(Muat.RootOf(new GameEntry { Exe = @"C:\x.exe" }) == null && Muat.RootOf(new GameEntry { Exe = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) + @"\x.exe" }) == null, "folder umum diterima");
            // Game tiruan: membaca 2400 potongan 128 KB yang tersebar di 4 file, selalu tempat yang sama
            var ps1 = Path.Combine(dir, "baca.ps1"); File.WriteAllText(ps1, "param($d)\n$r = New-Object Random 9; $b = New-Object byte[] 131072; $s = 0..3 | % { New-Object IO.FileStream (Join-Path $d \"Content\\data$_.pak\"), 'Open', 'Read', 'ReadWrite', 1 }\n'siap'; $null = [Console]::ReadLine(); $w = [Diagnostics.Stopwatch]::StartNew()\nfor ($i = 0; $i -lt 2400; $i++) { $f = $s[$r.Next(4)]; $f.Position = [long]$r.Next(1500) * 262144; $null = $f.Read($b, 0, 131072) }\n$w.ElapsedMilliseconds");
            Func<Action, int> main = tengah => { using (var p = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + ps1 + "\" \"" + g + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true })) { Is(p.StandardOutput.ReadLine() == "siap", "tiruan"); if (tengah != null) tengah(); p.StandardInput.WriteLine(); var ms = int.Parse(p.StandardOutput.ReadLine()); p.WaitForExit(); return ms; } };
            Thread.Sleep(3000); Ram.Clean(); MuatProfil pr; string info; using (var m = new FileMeter(root)) { main(() => m.Identify(() => false)); Thread.Sleep(2500); pr = m.Merge(null); info = "dikenali " + m.Known + " file, " + (m.Bytes >> 20) + " MB, langsung " + m.DirectPercent + "%"; }
            long blok = 0; for (int i = 2; i < pr.Blok.Count; i += 3) blok += pr.Blok[i]; int benar; { var r = new Random(9); var h = new HashSet<int>(); for (int i = 0; i < 2400; i++) { int f = r.Next(4); h.Add(f * 10000 + r.Next(1500)); } int kena = 0; for (int i = 0; i < pr.Blok.Count; i += 3) { int f = int.Parse(pr.File[pr.Blok[i]].F.Substring(12, 1)); for (int k = 0; k < pr.Blok[i + 2]; k++) if (h.Contains(f * 10000 + pr.Blok[i + 1] + k)) kena++; } benar = kena * 100 / h.Count; } info += ", tepat " + benar + "% dari bacaan, total " + blok + " blok"; Is(benar >= 98, info);
            Muat.Save(root, pr); pr = Muat.Load(root); Is(pr != null && Muat.Load(@"C:\lain\") == null, "simpan"); Ram.Clean(); int dingin = main(null); Ram.Clean(); var w = Stopwatch.StartNew(); long siap = Muat.Warm(root, pr, () => false, null); var lama = w.ElapsedMilliseconds; int hangat = main(null); info += "; tanpa disiapkan " + dingin + " ms, disiapkan " + hangat + " ms (" + (siap >> 20) + " MB dalam " + lama + " ms)"; Is(hangat < dingin * .6, info);
            // Setelah game diperbarui, file yang berubah tidak dipakai
            File.SetLastWriteTimeUtc(g + @"\Content\data0.pak", DateTime.UtcNow.AddMinutes(1)); Is(Muat.Warm(root, pr, () => false, null) < siap * 9 / 10, "file berubah tetap dibaca"); File.WriteAllText(Directory.GetFiles(Path.Combine(Config.Dir, "muat"))[0], "{\"V\":1,\"File\":[{\"F\":\"..\\\\x\"}],\"Blok\":[]}"); Is(Muat.Load(root) == null, "lokasi di luar folder game diterima");
            // Alur lengkap: game Unreal dengan .exe pembuka, sesi pertama belajar, sesi kedua menyiapkan
            Directory.Delete(Path.Combine(Config.Dir, "muat"), true); var buka = Path.Combine(dir, @"GameMuat\Pembuka.exe"); var asli = g + @"\Binaries\Win64\Proyek-Win64-Shipping.exe"; foreach (var x in new[] { buka, asli }) File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), x, true); Config.Cur.Games.Clear(); Config.Cur.Games.Add(buka); var st = new List<string>();
            for (int sesi = 0; sesi < 2; sesi++) { using (var p = Process.Start(new ProcessStartInfo(asli, "-n 60 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { var z = DateTime.UtcNow.AddSeconds(20); bool dibaca = false; while (DateTime.UtcNow < z) { int[] ids; var x = GameMode.Running(false, out ids); Is(x == "Pembuka" && ids.Contains(p.Id), "game Unreal tidak dikenali: " + x); Muat.Update(x, true); if (!dibaca && (sesi == 1 || Muat.Status.StartsWith("Mempelajari"))) { dibaca = true; if (sesi == 0) { Thread.Sleep(1500); Ram.Clean(); } main(null); z = DateTime.UtcNow.AddSeconds(6); } if (Muat.Status != "" && (st.Count == 0 || st.Last() != Muat.Status)) st.Add(Muat.Status); Thread.Sleep(200); } p.Kill(); } Muat.Update(null, true); Muat.Stop(); }
            Is(st.Any(x => x.StartsWith("Mempelajari")) && st.Last().Contains("siap di RAM"), "status: " + string.Join(" | ", st.Take(3)) + " ... " + st.LastOrDefault() + " / " + string.Join(" ", Perf.Read(1).Where(x => Perf.S(x, "e") == "siap_file" || Perf.S(x, "e") == "galat").Select(x => string.Join(",", x.Select(y => y.Key + "=" + y.Value))))); Config.Cur.Games.Clear(); Directory.Delete(Path.Combine(dir, "GameMuat"), true); return info;
        });
        T("Tenangkan aplikasi lain", () =>
        {
            Func<string, string, Process> run = (n, a) => { var x = Path.Combine(dir, n + ".exe"); if (!File.Exists(x)) File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), x); return Process.Start(new ProcessStartInfo(x, a) { UseShellExecute = false, CreateNoWindow = true }); }; Func<Process, ProcessPriorityClass> pr = p => { p.Refresh(); return p.PriorityClass; }; var N = ProcessPriorityClass.Normal; var B = ProcessPriorityClass.BelowNormal;
            var latar = run("LatarUji", "-n 90 127.0.0.1"); var game = run("GameTenang", "-n 90 127.0.0.1"); var dc = run("Discord", "-n 90 127.0.0.1"); var rendah = run("RendahUji", "-n 90 127.0.0.1"); string awal = Process.GetCurrentProcess().PriorityClass.ToString(); foreach (var p in new[] { latar, game, dc }) p.PriorityClass = N; rendah.PriorityClass = B;   // proses baru mewarisi prioritas pembukanya
            try
            {
                Thread.Sleep(300); int n = Tenang.Lower(new[] { game.Id }); Is(pr(latar) == B, "latar " + pr(latar)); Is(pr(game) == N, "game ikut turun"); Is(pr(dc) == N, "Discord ikut turun"); Is(File.ReadAllText(Path.Combine(Config.Dir, "config.json")).Contains(latar.Id + ":"), "tidak tersimpan");
                Tenang.Restore(); Is(pr(latar) == N && pr(rendah) == B && Tenang.Count == 0, "pulih: " + pr(latar) + ", " + pr(rendah));
                // Prosesor penuh: berapa pekerjaan yang diselesaikan game dengan dan tanpa aplikasi latar mengalah
                Func<string, Process> ps = c => Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"" + c + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); var sibuk = Enumerable.Range(0, Environment.ProcessorCount * 2).Select(_ => ps("while($true){}")).ToList(); var hasil = new[] { new List<long>(), new List<long>() };
                try { Thread.Sleep(4000); for (int i = 0; i < 6; i++) { bool on = i % 4 == 1 || i % 4 == 2; using (var g = ps("$w=[Diagnostics.Stopwatch]::StartNew();while($w.ElapsedMilliseconds -lt 3000){};$n=0;$w.Restart();while($w.ElapsedMilliseconds -lt 4000){$n++};$n")) { g.PriorityClass = N; foreach (var p in sibuk) p.PriorityClass = N; if (on) Tenang.Lower(new[] { g.Id }); hasil[on ? 1 : 0].Add(long.Parse(g.StandardOutput.ReadToEnd().Trim())); } Tenang.Restore(); } } finally { foreach (var p in sibuk) { try { p.Kill(); } catch { } p.Dispose(); } }
                double naik = (hasil[1].Average() / hasil[0].Average() - 1) * 100; Is(naik > 20, "tidak membantu: " + naik.ToString("0") + "%"); return "aplikasi uji " + awal + ", " + n + " aplikasi mengalah; saat prosesor penuh game menyelesaikan " + naik.ToString("0") + "% lebih banyak";
            }
            finally { Tenang.Restore(); foreach (var p in new[] { latar, game, dc, rendah }) { try { p.Kill(); } catch { } p.Dispose(); } }
        });
        T("Siapkan file: ikon kecil ikut dipelajari", () =>
        {
            var g = Path.Combine(dir, "GameIkon"); Directory.CreateDirectory(g + @"\ikon"); var b = new byte[20000]; var r = new Random(3); for (int i = 0; i < 1200; i++) { r.NextBytes(b); File.WriteAllBytes(g + @"\ikon\i" + i + ".png", b); }
            using (var m = new FileMeter(g + "\\")) { m.Identify(() => false); Sys.Run("cmd.exe", "/c copy /b /y \"" + g + "\\ikon\\*.png\" \"" + dir + "\\gabung.bin\""); Thread.Sleep(2500); var p = m.Merge(null); Is(p.File.Count >= 1150, "hanya " + p.File.Count + " dari 1200"); long s = Muat.Warm(g + "\\", p, () => false, null); Is(s == p.File.Count * 20000L, "dimuat " + s); return p.File.Count + " dari 1200 ikon, " + (s >> 20) + " MB"; }
        });
        T("Penahan FPS", () =>
        {
            Is(GpuMeter.Advice(97, 40, 50, 0).StartsWith("Kartu grafis bekerja penuh"), "gpu"); Is(GpuMeter.Advice(60, 95, 50, 0).StartsWith("Prosesor penuh"), "cpu"); Is(GpuMeter.Advice(97, 40, 96, 60).StartsWith("Memori"), "vram"); Is(GpuMeter.Advice(50, 30, 40, 60).Contains("tertahan di 60"), "batas"); Is(GpuMeter.Advice(-1, -1, -1, 0) == "", "tanpa data"); Is(Updater.Older("1.5.0", "1.6.0") && !Updater.Older("1.6.0", "1.6.0"), "versi");
            using (var m = new GpuMeter(new int[0], @"\Processor(*)\% Processor Time")) { for (int i = 0; i < 3; i++) { Thread.Sleep(300); m.Sample(); } Is(m.Use.Count >= 2 && m.Use.All(x => x >= 0 && x <= 100) && m.Use.Any(x => x > 0), "penghitung: " + string.Join(", ", m.Use)); }
            using (var m = new GpuMeter(new[] { Process.GetCurrentProcess().Id })) { for (int i = 0; i < 3; i++) { Thread.Sleep(300); m.Sample(); } return "GPU " + m.Use.Count + " sampel, memori " + m.Mem.Count + " sampel, total " + Sys.Size(GpuMeter.TotalMemory()); }
        });
        T("Defrag: hard disk tiruan yang terpecah", () =>
        {
            var vhd = Path.Combine(dir, "defrag.vhd"); var sc = Path.Combine(dir, "dp.txt"); Func<string, string> dp = x => { File.WriteAllText(sc, x); string o; int c = Sys.Run("diskpart.exe", "/s \"" + sc + "\"", 120000, out o); Is(c == 0, "diskpart " + c + ": " + o); return o; };
            dp("create vdisk file=\"" + vhd + "\" maximum=1024 type=fixed\r\nselect vdisk file=\"" + vhd + "\"\r\nattach vdisk\r\ncreate partition primary\r\nformat fs=ntfs quick label=UJI\r\nassign letter=Q\r\n");
            try
            {
                // Dipenuhi file kecil, tiap file kedua dihapus, lalu file besar terpaksa mengisi celahnya
                var r = new Random(4); var b = new byte[64 << 10]; r.NextBytes(b); int n = 0; try { for (; n < 20000; n++) File.WriteAllBytes(@"Q:\k" + n, b); } catch (IOException) { } for (int i = 0; i < n; i += 2) File.Delete(@"Q:\k" + i);
                using (var h = System.Security.Cryptography.SHA256.Create())
                {
                    using (var f = File.Create(@"Q:\besar.bin")) for (int i = 0; i < 3200; i++) { r.NextBytes(b); f.Write(b, 0, b.Length); } for (int i = 1; i < n; i += 4) File.Delete(@"Q:\k" + i); Func<string> sidik = () => { using (var f = File.OpenRead(@"Q:\besar.bin")) return BitConverter.ToString(h.ComputeHash(f)); }; var s0 = sidik();
                    var v = Defrag.Volumes(null).Single(x => x.Letter == "Q:"); var asli = v.Kind; Is(v.Can && v.Label == "UJI", "drive"); Defrag.Check(v); Is(v.Error == "", v.Error); int awal = v.Frag ?? -1; long pecah = v.Pieces; Is(awal >= 10 && pecah > 500, "tidak terbaca terpecah: " + awal + "%, " + pecah);
                    v.Ssd = false; string hasil = "?"; var kerja = new Thread(() => hasil = Defrag.Run(v, null)); kerja.Start(); Thread.Sleep(1200); bool sibuk = Defrag.Busy; Is(!sibuk || Defrag.Run(v, null).Contains("masih"), "berjalan dua kali"); Defrag.Stop(); var w = Stopwatch.StartNew(); kerja.Join(40000); var henti = w.ElapsedMilliseconds; Is(!sibuk || hasil == "", "berhenti: " + hasil); Is(sidik() == s0, "isi berubah setelah dihentikan");
                    var pc = new List<int>(); w.Restart(); var e = Defrag.Run(v, x => pc.Add(x)); Is(e == null, "gagal: " + e); var lama = w.ElapsedMilliseconds; Is(sidik() == s0, "isi berubah"); Is(v.Frag < 10 && v.Pieces < pecah / 5, "tidak rapi: " + v.Frag + "%, " + v.Pieces + " setelah " + Defrag.Passes + " putaran, " + lama + " ms");
                    return "dikenali " + asli + "; " + awal + "% > " + v.Frag + "%, potongan " + pecah + " > " + v.Pieces + ", " + lama + " ms, " + Defrag.Passes + " putaran, kemajuan " + pc.Count + " kali; dihentikan " + (sibuk ? henti + " ms" : "sudah selesai lebih dulu") + "; isi file utuh";
                }
            }
            finally { dp("select vdisk file=\"" + vhd + "\"\r\ndetach vdisk\r\n"); File.Delete(vhd); }
        });
        T("Defrag: TRIM dan Mode Game", () =>
        {
            var v = Defrag.Volumes(null).First(x => x.Letter == "C:"); v.Ssd = true; Config.Cur.GameActive = true; try { Is(Defrag.Run(v, null).StartsWith("Matikan Mode Game"), "berjalan saat main"); } finally { Config.Cur.GameActive = false; } var e = Defrag.Run(v, null); return "TRIM C: " + (e ?? "selesai");
        });
        T("Dynamic Island: mengubah satu baris pengaturan dock", () =>
        {
            Is(PixelPerch.ReadDock("") == null && PixelPerch.WriteDock("", true) == "[taskbar]\nenabled = true\n", "kosong"); var a = "# milik saya\r\n[island]\r\nenabled = false\r\n\r\n[ \"taskbar\" ] # dock\r\nshape = \"notch\"\r\n  enabled = false   # nanti\r\n[popups]\r\nenabled = false\r\n"; Is(PixelPerch.ReadDock(a) == false, "baca");
            Is(PixelPerch.WriteDock(a, true) == a.Replace("  enabled = false   # nanti", "  enabled = true   # nanti"), "ganti"); var b = "[taskbar]\nshape = \"notch\"\n# enabled = true\n[popups]\nenabled = true\n"; Is(PixelPerch.ReadDock(b) == null, "komentar terbaca"); var c = PixelPerch.WriteDock(b, true); Is(c == b.Replace("[taskbar]\n", "[taskbar]\nenabled = true\n") && PixelPerch.ReadDock(c) == true, "sisip: " + c);
            var d = PixelPerch.WriteDock("[general]\nupdates = true", true); Is(d == "[general]\nupdates = true\n\n[taskbar]\nenabled = true\n", "tambah: " + d); Is(PixelPerch.ReadDock(PixelPerch.WriteDock("[taskbar]", true)) == true && PixelPerch.ReadDock("[[taskbar]]\nenabled = true") == null, "tepi"); return "";
        });
        T("Dynamic Island: pasang, nyala, dan mati", () =>
        {
            Is(PixelPerch.Supported && !PixelPerch.Installed && !PixelPerch.Running, "keadaan awal"); using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { }   // di mesin uji baru kunci ini kadang belum ada
            Func<string, int> ikon = n => { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings")) { if (k == null) return -1; int c = 0; foreach (var x in k.GetSubKeyNames()) using (var y = k.OpenSubKey(x)) if (((y.GetValue("ExecutablePath") as string) ?? "").EndsWith(n, StringComparison.OrdinalIgnoreCase)) c++; return c; } };
            // Seperti pengguna versi 1.4.0 sampai 1.8.0: PixelPerch asli terpasang, menyala, ber-dock, dan punya data
            var asal = Path.Combine(dir, "PixelPerch-Setup.exe"); bool arm = "ARM64" == Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432") || "ARM64" == Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE"); Updater.Fetch("https://github.com/Rover1218/PixelPerch/releases/download/v1.4.0/PixelPerch-Setup" + (arm ? "-arm64" : "") + ".exe", asal, 0, x => { }); var ld = Path.Combine(Sys.Local, @"Programs\PixelPerch");
            using (var p = Process.Start(new ProcessStartInfo(asal, "--install-to \"" + ld + "\"") { UseShellExecute = false })) p.WaitForExit(60000); var tl = DateTime.UtcNow.AddSeconds(30); while (DateTime.UtcNow < tl && !PixelPerch.Running) Thread.Sleep(300); Is(PixelPerch.Running && PixelPerch.Installed, "PixelPerch asli tidak terbuka"); Thread.Sleep(4000); File.WriteAllText(Path.Combine(ld, @"data\catatan-uji.txt"), "milik pengguna"); var cl = Path.Combine(ld, @"data\config.toml"); File.WriteAllText(cl, (File.Exists(cl) ? File.ReadAllText(cl) : "") + "\n[general]\nshow_tray_icon = true\n"); Thread.Sleep(1500); int ikonLama = ikon("pixelperch.exe");
            var jam = Stopwatch.StartNew(); PixelPerch.Ensure(); var pindah = jam.ElapsedMilliseconds; Thread.Sleep(5000); var d = Path.Combine(Sys.Local, @"Programs\Bernka Dynamic Island"); Is(PixelPerch.Exe == Path.Combine(d, "BernkaIsland.exe") && File.Exists(PixelPerch.Exe), "mesin tidak ada");
            Is(PixelPerch.Running && Process.GetProcessesByName("pixelperch").Length == 0 && Process.GetProcessesByName("BernkaIsland").Length >= 1, "mesin lama masih jalan"); Is(!Directory.Exists(ld), "folder lama tersisa: " + (Directory.Exists(ld) ? string.Join(", ", Directory.GetFileSystemEntries(ld, "*", SearchOption.AllDirectories).Take(5)) : "")); Is(File.ReadAllText(Path.Combine(d, @"data\catatan-uji.txt")) == "milik pengguna", "data hilang"); Is(File.ReadAllText(Path.Combine(d, @"data\config.toml")).Contains("show_tray_icon = false"), "ikon tidak dimatikan");
            var vi = FileVersionInfo.GetVersionInfo(PixelPerch.Exe); Is(vi.FileDescription == AppInfo.Name && vi.FileVersion == PixelPerch.Version && vi.LegalCopyright.Contains("Rover1218"), "identitas: " + vi.FileDescription + " " + vi.FileVersion); PixelPerch.SyncLang(); Is(File.ReadAllText(Path.Combine(d, @"data\config.toml")).Contains("language = \"id\"") && Config.Cur.IslandLang == "id", "bahasa tidak diteruskan"); Is(File.ReadAllText(Path.Combine(d, "LISENSI.txt")).Contains("Copyright (c) 2026 Rover1218"), "lisensi"); int ikonBaru = ikon("BernkaIsland.exe"); Is(ikonBaru <= 0, "ikon muncul di dekat jam"); int pid0 = Process.GetProcessesByName("BernkaIsland").Min(x => x.Id); var tulis0 = File.GetLastWriteTimeUtc(PixelPerch.Exe); jam.Restart(); PixelPerch.Ensure(); var ulang = jam.ElapsedMilliseconds; Is(File.GetLastWriteTimeUtc(PixelPerch.Exe) == tulis0 && Process.GetProcessesByName("BernkaIsland").Any(x => x.Id == pid0), "dipasang ulang tanpa perlu, " + ulang + " ms");
            Func<bool?> masuk = () => { var i = Startup.List().FirstOrDefault(x => x.Name == "Bernka Dynamic Island"); return i == null ? (bool?)null : i.Enabled; }; Is(!Startup.List().Any(x => x.Name == "PixelPerch"), "startup lama tersisa"); var info = "pindah " + pindah + " ms, cek ulang " + ulang + " ms, nama proses " + vi.FileDescription + ", ikon tray lama " + ikonLama + " baru " + ikonBaru;
            using (var t = new Bitmap(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height)) { Process.Start(new ProcessStartInfo(PixelPerch.Exe, "--settings") { UseShellExecute = false }); Thread.Sleep(5000); using (var g = Graphics.FromImage(t)) g.CopyFromScreen(0, 0, 0, 0, t.Size); t.Save(Path.Combine(dir, "kaca-" + Environment.OSVersion.Version.Build + "-setelan.png")); }
            for (int i = 0; i < 2; i++)
            {
                var w = Stopwatch.StartNew(); PixelPerch.Set(false); var a1 = w.ElapsedMilliseconds; Thread.Sleep(1000); Is(!PixelPerch.Running && masuk() != true && !PixelPerch.AtSignIn, "tidak mati, saat masuk: " + masuk()); w.Restart(); PixelPerch.Set(true); var b1 = w.ElapsedMilliseconds; var tg = DateTime.UtcNow.AddSeconds(20); while (DateTime.UtcNow < tg && masuk() == null) Thread.Sleep(300); Thread.Sleep(1500);
                Is(PixelPerch.Running && masuk() == true && PixelPerch.AtSignIn, "tidak nyala: " + PixelPerch.Running + ", saat masuk: " + masuk() + ", " + info); info += "; mati " + a1 + " ms, nyala " + b1 + " ms";
            }
            // Dock: taskbar Windows tersembunyi saat menyala, dan kembali saat dimatikan atau saat pulau ditutup
            Func<string> tb = () => { var h = FindWindow("Shell_TrayWnd", null); return h == IntPtr.Zero ? "tidak ada" : IsWindowVisible(h) ? "tampil" : "tersembunyi"; }; Func<bool> dok = () => { var h = FindWindow("PixelPerchBar", null); return h != IntPtr.Zero && IsWindowVisible(h); }; Func<string, bool, string> tunggu = (t, dd) => { var e = DateTime.UtcNow.AddSeconds(12); while (DateTime.UtcNow < e && !(tb() == t && dok() == dd)) Thread.Sleep(200); return tb() + "/" + dok(); };
            Is(PixelPerch.Dock != true, "dock awal " + PixelPerch.Dock); var t0 = tb(); PixelPerch.SetDock(true); var t1 = tunggu("tersembunyi", true); Is(PixelPerch.Dock == true, "dock tidak tersimpan"); PixelPerch.SetDock(false); var t2 = tunggu("tampil", false); PixelPerch.SetDock(true); var t3 = tunggu("tersembunyi", true); PixelPerch.Set(false); var t4 = tunggu("tampil", false);
            info += "; taskbar/dock: awal " + t0 + ", dock nyala " + t1 + ", dock mati " + t2 + ", nyala lagi " + t3 + ", pulau dimatikan " + t4; Is(t0 != "tampil" || t1 == "tersembunyi/True" && t2 == "tampil/False" && t3 == t1 && t4 == t2, info); PixelPerch.SetDock(false); PixelPerch.Set(true); Thread.Sleep(2000);
            Is(Process.GetProcessesByName("BernkaIsland").Length >= 1, "proses"); PixelPerch.Set(false); Thread.Sleep(1500); Is(Process.GetProcessesByName("BernkaIsland").Length == 0, "proses tersisa"); return info;
        });
        T("Startup: matikan lalu nyalakan", () =>
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.SetValue("RinganUji", "\"" + Path.Combine(Environment.SystemDirectory, "notepad.exe") + "\" /x");
            try { var i = Startup.List().Single(x => x.Name == "RinganUji"); Is(i.Enabled, "awal"); i.Enabled = false; Is(!Startup.List().Single(x => x.Name == "RinganUji").Enabled, "mati"); i.Enabled = true; Is(i.Enabled, "nyala"); return i.Desc + "; total " + Startup.List().Count; }
            finally { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.DeleteValue("RinganUji"); }
        });
        T("Mulai bersama Windows", () => { Is(!Startup.SelfOn, "sudah ada"); Startup.SelfSet(true); Is(Startup.SelfOn, "tidak terdaftar"); Startup.SelfSet(false); Is(!Startup.SelfOn, "tidak terhapus"); return ""; });
        T("FPS: hitungan frame", () =>
        {
            var s = new FrameSeries(); long t = 1000; for (int i = 0; i < 1000; i++) { s.Add(t, 10); t += i % 100 == 99 ? 1000 : 100; } var x = s.Stats(); Is(Math.Abs(x.Fps - 1000 * 999 / (990 * 10.0 + 9 * 100)) < 0.2, "fps " + x.Fps); Is(x.Stutters == 9 && Math.Abs(x.Median - 10) < .1, "sendat " + x.Stutters + " median " + x.Median);
            s.Add(t + 50000, 10); Is(s.Count == 999, "jeda panjang ikut dihitung"); Is(new FrameSeries().Stats() == null, "kosong"); return x.Fps.ToString("0.0") + " FPS, 1% low " + x.Low1.ToString("0.0");
        });
        Ulang("FPS: bandingkan dengan program DirectX", () =>
        {
            using (var m = new FrameMeter()) { double el; m.Pids = new int[0]; Dx.Run(1.5, 16.6667, null, out el); Thread.Sleep(5000);   // catatan Windows bisa datang terlambat di mesin uji yang lambat
                 Is(m.Stats() == null, "proses lain ikut tercatat"); m.Pids = new[] { Process.GetCurrentProcess().Id }; int n = Dx.Run(10, 16.6667, null, out el); FrameStats s = null; for (int i = 0; i < 60 && (s == null || s.Frames < n); i++) { Thread.Sleep(250); s = m.Stats(); } Is(s != null, "tidak ada frame yang tercatat");
                Is(Math.Abs(s.Frames - n) <= Math.Max(3, n * .01), "tercatat " + s.Frames + " dari " + n); double real = n / el; Is(Math.Abs(s.Fps / real - 1) < .02, "terukur " + s.Fps + ", sebenarnya " + real); Is(s.Stutters >= 3 && s.Stutters <= 8, "sendatan " + s.Stutters); return s.Frames + " dari " + n + " frame, " + s.Fps.ToString("0.0") + " FPS (sebenarnya " + real.ToString("0.0") + "), " + s.Stutters + " sendatan, 1% low " + s.Low1.ToString("0.0"); }
        });
        Ulang("Performa: sesi game dipecah per Mode Game", () =>
        {
            File.Delete(Perf.FilePath); Config.Cur.AutoMeasure = false; Tracker.WarmSeconds = 1; Tracker.MinSeconds = 3; int me = Process.GetCurrentProcess().Id; double el; bool mode = false; var w = Stopwatch.StartNew(); Dx.Run(14, 16.6667, () => { if (w.Elapsed.TotalSeconds > 7) mode = true; Tracker.Update("Uji", new[] { me }, mode, 20, 50); }, out el); Tracker.Stop(); Tracker.WarmSeconds = 45; Tracker.MinSeconds = 120;
            var l = Perf.Read(1).Where(x => Perf.S(x, "e") == "sesi_game").ToList(); Is(l.Count == 2 && !Perf.B(l[0], "mode") && Perf.B(l[1], "mode"), l.Count + " sesi"); Is(l.All(x => Perf.N(x, "fps") > 50 && Perf.N(x, "fps") < 61), "fps " + string.Join(", ", l.Select(x => Perf.S(x, "fps")))); return string.Join(" dan ", l.Select(x => Perf.S(x, "fps") + " FPS"));
        });
        T("Uji satu sesi: urutan, pindah jendela, dan kesimpulan", () =>
        {
            double t = 0, fps = 100; bool jeda = false; int ganti = 0; double mulai = 0; bool rusak = false; Func<FrameStats> st = () => rusak ? null : new FrameStats { Fps = fps * (jeda ? .9 : 1) * (1 + t / 5000), Low1 = 50, Seconds = t - mulai, Frames = 3000 };
            Func<Banding> baru = () => new Banding(() => t, st, () => mulai = t, p => { jeda = p; ganti++; t += 3; return true; }); var b = baru(); var w0 = t; while (!b.Ended) { b.Step(true); t += 2; } double lama = t - w0; Is(!jeda && ganti == 6, "pergantian " + ganti); double m; var h = b.Result(); var v = Banding.Verdict((double[])h["pasangan"], out m); Is(v == "lebih_baik" && Math.Abs(m - 11.1) < .3, v + " " + m); Is(lama < 400, "lama " + lama);
            b = baru(); while (!jeda) { b.Step(true); t += 2; } for (int i = 0; i < 40; i++) { b.Step(false); t += 2; } Is(!jeda, "dibiarkan terjeda saat pindah jendela"); while (!b.Ended) { b.Step(true); t += 2; } v = Banding.Verdict((double[])b.Result()["pasangan"], out m); Is(v == "lebih_baik", "setelah kembali " + v + " " + m);
            rusak = true; ganti = 0; b = baru(); while (!b.Ended) { b.Step(true); t += 2; } Is(ganti == 0 && b.Result() == null, "game tak terbaca tetap dijeda"); rusak = false; b = baru(); while (!jeda) { b.Step(true); t += 2; } b.End(); Is(!jeda && b.Result() == null, "berhenti di tengah");
            Is(Banding.Verdict(new[] { .2, -.3, .1, 0 }, out m) == "sama" && Banding.Verdict(new[] { 20.0, -12, 15, -3 }, out m) == "belum_pasti" && Banding.Verdict(new[] { -8.0, -9, -7, -8 }, out m) == "lebih_buruk" && Banding.Verdict(new[] { 9.0, 9 }, out m) == "kurang_data", "kesimpulan"); return "pengukuran " + (int)lama + " detik, 2 kali jeda";
        });
        T("Tampilan tidak menunggu drive yang sibuk", () =>
        {
            var st = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static; var kunci = new[] { typeof(Config).GetField("io", st).GetValue(null), typeof(Perf).GetField("gate", st).GetValue(null), typeof(Log).GetField("gate", st).GetValue(null) }; var siap = new ManualResetEvent(false);
            var th = new Thread(() => { foreach (var x in kunci) Monitor.Enter(x); siap.Set(); Thread.Sleep(3000); foreach (var x in kunci) Monitor.Exit(x); }); th.Start(); siap.WaitOne(); var w = Stopwatch.StartNew(); long ms;
            try { Latar.OnUi = true; Config.Cur.LastTune = "antre"; for (int i = 0; i < 20; i++) { Config.Save(); Perf.Write("uji_antre", Perf.R("i", i)); Perf.SetBusy(""); Log.Write("antre " + i); } ms = w.ElapsedMilliseconds; Latar.Drain(10000); } finally { Latar.OnUi = false; }
            Is(ms < 500, "tampilan menunggu " + ms + " ms"); Is(File.ReadAllText(Path.Combine(Config.Dir, "config.json")).Contains("\"LastTune\":\"antre\""), "pengaturan tidak tersimpan"); var l = Perf.Read(1).Where(x => Perf.S(x, "e") == "uji_antre").Select(x => (int)Perf.N(x, "i")).ToList(); Is(l.SequenceEqual(Enumerable.Range(0, 20)), "catatan hilang atau tertukar"); File.Delete(Path.Combine(Config.Dir, "sesi.json")); Config.Cur.LastTune = ""; Config.Save(); return "drive terkunci 3 detik, tampilan hanya " + ms + " ms";
        });
        T("Uji satu sesi: Mode Game dijeda di Windows", () =>
        {
            foreach (var n in GameMode.ServiceList) try { using (var s = new ServiceController(n)) if (s.Status == ServiceControllerStatus.Stopped) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); } } catch { }
            Sys.Run("powercfg.exe", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e"); var p0 = GameMode.Plan(); var s0 = Svc(); GameMode.Start(); GameMode.Settle(); var p1 = GameMode.Plan(); var s1 = Svc(); Is(p1 != p0 && s1 != s0, "tidak ada yang berubah"); Is(GameMode.Pause(true) && GameMode.Paused && GameMode.Active, "jeda"); Is(GameMode.Plan() == p0 && Svc() == s0, "jeda tidak seperti semula: " + Svc());
            Is(GameMode.Pause(false) && GameMode.Plan() == p1 && Svc() == s1, "tidak lanjut: " + Svc()); GameMode.Pause(true); Is(GameMode.Stop() && !GameMode.Paused && GameMode.Plan() == p0 && Svc() == s0, "mati saat terjeda: " + Svc()); Is(!GameMode.Pause(true) && GameMode.Plan() == p0, "jeda saat mati"); return "";
        });
        Ulang("Uji satu sesi: dengan program DirectX", () =>
        {
            File.Delete(Perf.FilePath); Config.Cur.AutoMeasure = true; double w = Tracker.WarmSeconds, a = Banding.Segment, b = Banding.Settle, el; var pf = Tracker.Pauser; var ff = Tracker.Focused; int me = Process.GetCurrentProcess().Id; string hasil = null; var seen = new HashSet<string>();
            try { Tracker.WarmSeconds = 1; Banding.Segment = 4; Banding.Settle = 1.5; Tracker.Focused = x => true; Tracker.Pauser = p => { Dx.Extra = p ? 3.3333 : 0; return true; }; Dx.Run(96, 16.6667, () => { Tracker.Update("Uji", new[] { me }, true, 20, 50); seen.Add(Tracker.Status); }, out el); hasil = Tracker.TakeResult(); }
            finally { Tracker.Stop(); Tracker.WarmSeconds = w; Banding.Segment = a; Banding.Settle = b; Tracker.Pauser = pf; Tracker.Focused = ff; Dx.Extra = 0; }
            var i = Perf.Impacts(Perf.Read(1)).Single(); Is(hasil != null, "tidak ada hasil"); Is(i.Verdict == "lebih_baik" && i.Runs == 1 && i.Delta > 12 && i.Delta < 24, i.Verdict + " " + i.Delta); Is(!Perf.NeedMeasure("Uji"), "diukur lagi padahal sudah jelas"); Config.Cur.MeasureAfter = "2999"; Is(Perf.NeedMeasure("Uji"), "Ukur ulang tidak berlaku"); Config.Cur.MeasureAfter = ""; Is(seen.Count >= 9, "status " + seen.Count); return hasil.Replace("\n", ": ") + " Selisih " + i.Delta + "% (sebenarnya sekitar 18%)";
        });
        T("Performa: kesimpulan dampak", () =>
        {
            Func<string, bool, double, Dictionary<string, object>> g = (n, m, f) => Perf.R("e", "sesi_game", "game", n, "mode", m, "fps", f, "low1", f * .7); var log = new List<Dictionary<string, object>>(); Action<string, double[], double[]> add = (n, off, on) => { foreach (var v in off) log.Add(g(n, false, v)); foreach (var v in on) log.Add(g(n, true, v)); };
            add("baik", new[] { 60.0, 61 }, new[] { 66.0, 67 }); add("buruk", new[] { 60.0, 61 }, new[] { 50.0, 51 }); add("sama", new[] { 60.0, 61 }, new[] { 61.0, 60 }); add("goyang", new[] { 50.0, 70 }, new[] { 60.0, 72 }); add("kurang", new[] { 60.0 }, new[] { 90.0, 91 }); var r = Perf.Impacts(log).ToDictionary(x => x.Game, x => x.Verdict);
            Is(r["baik"] == "lebih_baik" && r["buruk"] == "lebih_buruk" && r["sama"] == "sama" && r["goyang"] == "belum_pasti" && r["kurang"] == "kurang_data", string.Join(", ", r.Select(x => x.Key + "=" + x.Value))); return "";
        });
        T("Performa: berhenti mendadak dan galat", () =>
        {
            File.Delete(Perf.FilePath); Perf.Begin(500); Perf.SetBusy("perawatan_uji"); Perf.Begin(400); try { Perf.Time<int>("uji", () => { throw new InvalidOperationException(@"gagal di C:\Users\Budi Santoso\Documents\x.txt oleh budi@contoh.test"); }); } catch (InvalidOperationException) { } Perf.Time("uji", () => 1); Perf.SelfSample(Perf.Clock + 600); Perf.End("pengguna"); Perf.Begin(300); Perf.End("pengguna");
            var l = Perf.Read(1); var st = l.Where(x => Perf.S(x, "e") == "berhenti_mendadak").ToList(); Is(st.Count == 1 && Perf.S(st[0], "sebab") == "aplikasi" && Perf.S(st[0], "sedang") == "perawatan_uji", "berhenti: " + st.Count); var s = Perf.Summary(l, 30); Is((int)Perf.N(s, "berhenti_mendadak") == 1 && (int)Perf.N(s, "sesi") == 3, "ringkasan"); var k = ((Dictionary<string, object>[])s["kerja"]).Single(x => Perf.S(x, "nama") == "uji"); Is(Perf.N(k, "n") == 2 && Perf.N(k, "gagal") == 1, "kerja");
            var txt = File.ReadAllText(Perf.FilePath); Is(!txt.Contains("Budi") && !txt.Contains("budi@"), "data pribadi di log"); Is(Perf.S(((Dictionary<string, object>[])s["galat"])[0], "jejak").Contains("SelfTest"), "jejak kosong"); return "";
        });
        T("Performa: laporan dan file log", () =>
        {
            var dr = Disks.All(); foreach (var d in dr) d.Serial = "SERIRAHASIA"; Config.Cur.Games.Clear(); Config.Cur.Games.Add(@"D:\Main\GameRahasia.exe"); for (int i = 0; i < 4; i++) Perf.Write("sesi_game", Perf.R("game", "GameRahasia", "mode", i % 2 == 0, "fps", 60 + i, "low1", 40, "sendat_per_menit", 0)); Log.Write("Contoh GameRahasia " + Environment.UserName + " di " + Environment.MachineName);
            var rep = Perf.Report(30, false, dr); var t = Perf.Scrub(Perf.Pretty(rep)); var back = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(t) as Dictionary<string, object>; Is(back != null && Perf.N(back, "skema") == 1, "JSON tidak sah"); var f = Perf.SaveZip(dir, rep, 30, false); File.WriteAllText(Path.Combine(dir, "laporan.json"), t, new UTF8Encoding(false));
            var all = t; using (var z = new System.IO.Compression.ZipArchive(File.OpenRead(f))) { Is(z.Entries.Count == 3, "isi zip " + z.Entries.Count); foreach (var e in z.Entries) using (var rd = new StreamReader(e.Open())) all += rd.ReadToEnd(); }
            foreach (var x in new[] { "SERIRAHASIA", "GameRahasia", Environment.UserName, Environment.MachineName }) Is(all.IndexOf(x, StringComparison.OrdinalIgnoreCase) < 0, "bocor: " + x); Is(FeedbackForm.Url(1).Contains("jenis=Performa%20atau%20Mode%20Game"), FeedbackForm.Url(1)); Config.Cur.Games.Clear(); return t.Length + " karakter, zip " + new FileInfo(f).Length + " byte";
        });
        T("Pembaruan: baca rilis", () =>
        {
            var h = new string('a', 64); var r = Updater.Read("{\"tag_name\":\"v9.1.0\",\"body\":\"## Baru\\n- **A**\",\"assets\":[{\"name\":\"Bernka-PC-Maintenance-Setup.exe\",\"size\":5,\"digest\":\"sha256:" + h + "\",\"browser_download_url\":\"https://contoh.test/x.exe\"}]}");
            Is(r.Version == "9.1.0" && r.Sha256 == h && Updater.Newer(r) && r.Notes == "Baru\n  •  A", "terbaca salah"); try { Updater.Download(r, x => { }); } catch (Exception e) { Is(e.Message.Contains("repo resmi"), e.Message); return "alamat asing ditolak"; } throw new Exception("alamat asing diterima");
        });
        T("Pembaruan otomatis: percobaan dan tanda tangan", () =>
        {
            var d = new DateTime(2026, 12, 27); Is(Updater.MayTry("", "2.0.0", d), "pertama"); var t = Updater.NextTry("", "2.0.0", d); Is(t == "2.0.0|2026-12-27|1" && !Updater.MayTry(t, "2.0.0", d) && Updater.MayTry(t, "2.0.0", d.AddDays(1)) && Updater.MayTry(t, "2.0.1", d), "harian"); t = Updater.NextTry(Updater.NextTry(t, "2.0.0", d.AddDays(1)), "2.0.0", d.AddDays(2)); Is(!Updater.MayTry(t, "2.0.0", d.AddDays(9)), "batas tiga kali");
            string a = Path.Combine(dir, "ttd-a.exe"), b = Path.Combine(dir, "ttd-b.exe"), c = Path.Combine(dir, "ttd-c.exe"), u = Path.Combine(dir, "ttd-u.exe"); foreach (var x in new[] { a, b, c, u }) File.Copy(Sys.Exe, x, true);
            var ps = Path.Combine(dir, "ttd.ps1"); File.WriteAllText(ps, "$env:PSModulePath = \"$PSHOME\\Modules\"\nfunction B($n) { New-SelfSignedCertificate -Type CodeSigningCert -Subject \"CN=$n\" -CertStoreLocation Cert:\\CurrentUser\\My }\n$x = B 'Uji Satu'; $y = B 'Uji Dua'\nSet-AuthenticodeSignature '" + a + "' $x | Out-Null; Set-AuthenticodeSignature '" + c + "' $x | Out-Null; Set-AuthenticodeSignature '" + b + "' $y | Out-Null\n$x, $y | Remove-Item\n");
            Sys.Run(@"WindowsPowerShell\v1.0\powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + ps + "\""); string sa = Updater.Signer(a), sb = Updater.Signer(b); Is(sa != null && sb != null && sa != sb, "sidik jari " + sa + " / " + sb); Is(Updater.Signer(u) == null, "tanpa tanda tangan dianggap sah"); Updater.SameSigner(c, a);
            Func<string, bool> tolak = f => { try { Updater.SameSigner(f, a); return false; } catch { return true; } }; Is(tolak(b), "penanda tangan lain diterima"); Is(tolak(u), "tanpa tanda tangan diterima"); using (var s = File.Open(c, FileMode.Open)) { s.Position = 5000; int v = s.ReadByte(); s.Position = 5000; s.WriteByte((byte)(v ^ 255)); } Is(tolak(c), "file yang diubah diterima"); Updater.SameSigner(b, u);
            foreach (var x in new[] { a, b, c, u, ps }) File.Delete(x); Is(Sys.IdleSeconds >= 0, "waktu diam"); return "diam " + (int)Sys.IdleSeconds + " detik, layar penuh " + Sys.FullScreen;
        });
        T("Pembaruan: hubungi GitHub", () => { bool batas; var r = Terbaru(out batas); if (batas) return "dilewati, GitHub membatasi mesin uji"; var lama = Terbaru(out batas, "Bernkaa/RinganPC"); if (batas) return "dilewati, GitHub membatasi mesin uji"; Is((lama == null) == (r == null) && (r == null || lama.Version == r.Version && lama.Url == r.Url), "alamat repo lama tidak dialihkan"); return r == null ? "belum ada rilis" : r.Version + (r.Sha256 != null ? ", ada hash" : ", tanpa hash"); });
        T("Dock: kaca buram di Windows 10", () => { PixelPerch.Set(true); Thread.Sleep(2000); try { return KacaUji(dir); } finally { PixelPerch.SetDock(false); PixelPerch.Set(false); } });
        T("Dynamic Island: dihapus", () => { PixelPerch.Set(true); Thread.Sleep(1500); PixelPerch.Remove(); Is(!PixelPerch.Installed && !PixelPerch.Running, "tersisa"); Is(File.Exists(Path.Combine(Sys.Local, @"Programs\Bernka Dynamic Island\data\catatan-uji.txt")), "data pengguna ikut terhapus"); Is(!Startup.List().Any(x => x.Name == "Bernka Dynamic Island"), "startup tersisa"); return ""; });
        T("Bahasa: terjemahan lengkap dan rapi", () =>
        {
            int n = 0; foreach (var x in Bahasa.Semua) { n++; Is(x.Value != "", "kosong: " + x.Key); Is(x.Key.EndsWith(" ") == x.Value.EndsWith(" "), "spasi akhir: " + x.Key); Is(x.Key.Count(c => c == '\n') == x.Value.Count(c => c == '\n'), "baris baru: " + x.Key); }
            Is(!Bahasa.English && Bahasa.Tr("Simpan") == "Simpan" && Config.Cur.Lang == "id", "bawaan bukan Indonesia"); Bahasa.Pakai(true); try { Is(Bahasa.Tr("Simpan") == "Save" && Sys.Size(3L << 29) == "1.5 GB" && Updater.Bagian("- satu\n\n## English\n- one\n") == "- one", "Inggris"); Is(Disks.StatusId(Health.Watch) == "Perlu diawasi" && Disks.StatusText(Health.Watch) == "Keep an eye on it", "status laporan"); Is(Bahasa.Jml(1, " kali") == "1 time" && Bahasa.Jml(2, " kali") == "2 times", "tunggal"); } finally { Bahasa.Pakai(false); }
            Is(Sys.Size(3L << 29) == "1,5 GB" && Updater.Bagian("- satu\n\n## English\n- one\n") == "- satu" && Updater.Bagian("- satu") == "- satu", "Indonesia");
            Is(PixelPerch.WriteLang("", "id") == "[general]\nlanguage = \"id\"\n", "tulis 1"); Is(PixelPerch.WriteLang("[general]\r\nupdates = false\r\nlanguage = \"system\"\r\n[taskbar]\r\nenabled = true\r\n", "en") == "[general]\r\nupdates = false\r\nlanguage = \"en\"\r\n[taskbar]\r\nenabled = true\r\n", "tulis 2"); Is(PixelPerch.WriteLang("[taskbar]\nenabled = true\n[general]\n", "en") == "[taskbar]\nenabled = true\n[general]\nlanguage = \"en\"\n", "tulis 3"); Is(PixelPerch.WriteLang("[general]", "en") == "[general]\nlanguage = \"en\"\n", "tulis 4"); return n + " teks";
        });
        T("Tampilan semua halaman", () =>
        {
            Ui.K = 1; Config.Cur.Theme = "gelap"; Ui.Apply(true); Config.Cur.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Config.Cur.LastSeen = AppInfo.Version; Config.Cur.Games.Add(@"C:\Games\Contoh Game.exe");
            using (var ev2 = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var f = new Main_(false, ev, ev2))
            {
                Config.Cur.IslandAsked = Config.Cur.DockAsked = true;
                f.Show(); for (int i = 0; i < 13; i++) { f.Go(i); if (i == 12) { var lb = DateTime.UtcNow.AddSeconds(6); while (DateTime.UtcNow < lb) { Application.DoEvents(); Thread.Sleep(20); } f.ShowBoost(SampleBoost(), SampleTemuan()); } if (i == 11) { var lv = DateTime.UtcNow.AddSeconds(15); while (DateTime.UtcNow < lv) { Application.DoEvents(); Thread.Sleep(20); } Config.Cur.Defrags["E:"] = "Terakhir dirapikan 20 Des 2026, data terpecah dari 18% menjadi 3%."; f.ShowVols(SampleVol()); } if (i == 2) { var ld = DateTime.UtcNow.AddSeconds(4); while (DateTime.UtcNow < ld) { Application.DoEvents(); Thread.Sleep(20); } f.ShowDrives(Sample()); } if (i == 7) { var lp = DateTime.UtcNow.AddSeconds(2); while (DateTime.UtcNow < lp) { Application.DoEvents(); Thread.Sleep(20); } f.ShowPerf(SamplePerf(), Perf.Summary(Perf.Read(30), 30)); } var end = DateTime.UtcNow.AddSeconds(i == 0 ? 7 : 2); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "hal" + i + ".png")); if (i == 9 && PixelPerch.Old) b.Save(Path.Combine(dir, "kaca-halaman.png")); } }
                // Pembaruan otomatis: rilis resmi diunduh sendiri di latar. Pemasangannya tidak dijalankan di sini.
                var fi = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; bool bt; var rl = Terbaru(out bt); if (rl != null && rl.Url != null && rl.Sha256 != null)
                {
                    Action<double> au = d => { var e = DateTime.UtcNow.AddSeconds(d); while (DateTime.UtcNow < e && typeof(Main_).GetField("siap", fi).GetValue(f) == null) { Application.DoEvents(); Thread.Sleep(20); } }; var ai = typeof(Main_).GetMethod("AutoInstall", fi); typeof(Main_).GetField("found", fi).SetValue(f, rl);
                    Config.Cur.AutoInstall = false; ai.Invoke(f, null); au(1); Is(typeof(Main_).GetField("siap", fi).GetValue(f) == null && !(bool)typeof(Main_).GetField("updBusy", fi).GetValue(f), "tetap mengunduh saat dimatikan"); Config.Cur.AutoInstall = true; ai.Invoke(f, null); Config.Cur.AutoInstall = false; au(60);
                    var sp = (string)typeof(Main_).GetField("siap", fi).GetValue(f); typeof(Main_).GetField("found", fi).SetValue(f, null); Is(sp != null && Updater.Hash(sp) == rl.Sha256, "unduhan otomatis: " + sp + " " + Config.Cur.AutoTry); File.Delete(sp); Config.Cur.AutoInstall = true;
                }
                // Ganti tema saat jendela terbuka, lalu kembali: tidak boleh ada warna yang tertinggal
                Func<HashSet<int>> warna = () => { var h = new HashSet<int>(); Action<Control> jalan = null; jalan = c => { if (!(c is Btn) && !(c is TextBoxBase)) { h.Add(c.BackColor.ToArgb()); h.Add(c.ForeColor.ToArgb()); } foreach (Control x in c.Controls) jalan(x); }; jalan(f); return h; }; var w0 = warna(); Config.Cur.Theme = "terang"; Ui.Retheme(f, Ui.WantDark()); Is(!Ui.Dark_, "tema terang"); var w1 = warna(); w1.ExceptWith(new[] { Color.Transparent.ToArgb() }); var sisa = w1.Where(x => w0.Contains(x)).ToList(); Is(sisa.Count == 0, "warna gelap tertinggal: " + string.Join(",", sisa.Select(x => x.ToString("X"))));
                foreach (var i in new[] { 0, 1, 2, 3, 7, 8, 9, 11, 12 }) { f.Go(i); if (i == 12) { var lb = DateTime.UtcNow.AddSeconds(6); while (DateTime.UtcNow < lb) { Application.DoEvents(); Thread.Sleep(20); } f.ShowBoost(SampleBoost(), SampleTemuan()); } if (i == 7) { var lp = DateTime.UtcNow.AddSeconds(2); while (DateTime.UtcNow < lp) { Application.DoEvents(); Thread.Sleep(20); } f.ShowPerf(SamplePerf(), Perf.Summary(Perf.Read(30), 30)); } var et = DateTime.UtcNow.AddSeconds(1); while (DateTime.UtcNow < et) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "terang" + i + ".png")); } }
                Config.Cur.Theme = "gelap"; Ui.Retheme(f, Ui.WantDark()); Is(warna().SetEquals(w0), "tema tidak kembali utuh");
                Perf.Step = "uji_tidur"; Thread.Sleep(9000); var tm = DateTime.UtcNow.AddSeconds(4); while (DateTime.UtcNow < tm) { Application.DoEvents(); Thread.Sleep(20); } Latar.Drain(3000); var mc = Perf.Read(1).LastOrDefault(x => Perf.S(x, "e") == "macet"); Is(mc != null && Perf.S(mc, "langkah") == "uji_tidur" && Perf.S(mc, "keadaan").StartsWith("Wait"), "macet tidak tercatat: " + (mc == null ? "" : string.Join(",", mc.Select(x => x.Key + "=" + x.Value))));
                var st = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static; var tt = typeof(Tracker); tt.GetField("game", st).SetValue(null, "Uji"); tt.GetField("ab", st).SetValue(null, new Banding(() => Perf.Clock, () => null, () => { }, z => true)); var info = (Label)typeof(Main_).GetField("pInfo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(f); bool tampil = false; var ti = DateTime.UtcNow.AddSeconds(10); while (DateTime.UtcNow < ti && !tampil) { Application.DoEvents(); Thread.Sleep(20); tampil = info.Text.StartsWith("Mengukur Uji: bagian 1 dari 12"); } tt.GetField("ab", st).SetValue(null, null); tt.GetField("game", st).SetValue(null, null); Is(tampil, "kemajuan pengukuran tidak tampil: " + info.Text);
                // Potret layar sungguhan setelah game ditambah saat halaman terbuka
                f.TopMost = true; f.Go(3); var gm = typeof(Main_).GetMethod("Games", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); Action<string> foto = nm => { var e2 = DateTime.UtcNow.AddSeconds(1.5); while (DateTime.UtcNow < e2) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(f.Width, f.Height)) { using (var g2 = Graphics.FromImage(b)) g2.CopyFromScreen(f.Location, Point.Empty, b.Size); b.Save(Path.Combine(dir, nm)); } };
                Config.Cur.Games.Clear(); gm.Invoke(f, null); foto("layar0.png"); Config.Cur.Games.Add(@"C:\Games\Valorant-Win64-Shipping.exe"); gm.Invoke(f, null); foto("layar1.png"); Config.Cur.Games.Add(@"C:\Games\b.exe"); gm.Invoke(f, null); foto("layar2.png"); f.Hide(); f.Show(); f.Go(0); f.Go(3); foto("layar3.png"); Config.Cur.Games.Clear(); GameList.Refresh(SteamPalsu(dir)); Config.Cur.SteamOff.Add("30"); Config.Cur.Games.Add(@"D:\Emulator\Contoh Game Lain.exe"); gm.Invoke(f, null); foto("layar-steam.png"); Config.Cur.SteamOff.Clear(); f.Go(7); foto("layar4.png");
                var tumpuk = new List<string>(); Action<Control> cek = null; cek = c => { if (c is TextBoxBase || c is UpDownBase || c is ListControl) return; var l = c.Controls.Cast<Control>().Where(x => !(x is Label) || x.Text != "").ToList(); if (c != f) for (int a = 0; a < l.Count; a++) for (int b = a + 1; b < l.Count; b++) { var ia = Rectangle.Intersect(l[a].Bounds, l[b].Bounds); if (ia.Width > 2 && ia.Height > 6) tumpuk.Add(l[a].GetType().Name + " " + l[a].Text + " / " + l[b].GetType().Name + " " + l[b].Text); } foreach (Control x in l) cek(x); }; cek(f); Is(tumpuk.Count == 0, "kontrol bertumpuk: " + string.Join("; ", tumpuk.Take(8)));
                Is(f.Controls.OfType<Panel>().SelectMany(x => x.Controls.OfType<Toggle>()).All(x => x.Enabled), "ada tombol geser yang macet nonaktif"); Is(Config.Cur.CloseToTray, "bawaan tombol X"); f.Close(); Application.DoEvents(); Is(!f.IsDisposed && !f.Visible, "tombol X tidak menyembunyikan ke tray");
                ev.Set(); var tw = DateTime.UtcNow.AddSeconds(3); while (DateTime.UtcNow < tw && !f.Visible) { Application.DoEvents(); Thread.Sleep(20); } Is(f.Visible, "tidak terbuka lagi dari tray"); Config.Cur.CloseToTray = false; f.Close(); Is(f.IsDisposed || !f.IsHandleCreated, "tidak menutup saat pilihan dimatikan");
            }
            using (var s = new FeedbackForm(Perf.Report(30, true, Sample()), Perf.Report(30, false, Sample()))) { s.Show(); Application.DoEvents(); using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "masukan.png")); } }
            using (var s = new SayForm("Isi Recycle Bin akan dihapus permanen dan tidak bisa dikembalikan.\n\nTetap rapikan PC?", "Rapikan", "Batal")) { s.Show(); Application.DoEvents(); using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "tanya.png")); } }
            using (var s = new IslandForm()) { s.Show(); var ti = DateTime.UtcNow.AddSeconds(1.5); while (DateTime.UtcNow < ti) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "pulau.png")); } }
            using (var s = new DockForm()) { s.Show(); var ti = DateTime.UtcNow.AddSeconds(1.5); while (DateTime.UtcNow < ti) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "dock.png")); } }
            using (var s = new SetupForm()) { s.Show(); Application.DoEvents(); using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "pasang.png")); } }
            // Bahasa Inggris: tidak boleh ada teks Indonesia yang tersisa atau teks yang terpotong
            Bahasa.Pakai(true); Config.Cur.Lang = "en"; Config.Cur.Theme = "gelap"; Ui.Apply(true); var kata = new System.Text.RegularExpressions.Regex(@"\b(yang|dan|tidak|belum|untuk|dengan|aplikasi|sudah|bisa|saat|dari|akan|atau|hapus|selesai|menyala|mati|versi|semua|gagal|kosong|dibuka|dipakai|pilih|kali|jam|berjalan|membaca|setelan|terakhir|buka|tutup|simpan|batal|tanpa|menit|hari)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase); var salah = new List<string>();
            Action<Control, string> periksa = null; periksa = (c, hl) =>
            {
                if (!(c is TextBoxBase)) foreach (var t in new[] { c.Text, c.AccessibleName ?? "", c.AccessibleDescription ?? "" }) if (kata.IsMatch(t) && !t.Contains("Laporan aplikasi") && !t.Contains("Bahasa") && !t.Contains("Contoh")) salah.Add(hl + ": " + t); if (c is TextBoxBase && hl != "masukan" && kata.IsMatch(c.Text)) salah.Add(hl + " (isi): " + kata.Match(c.Text).Value);
                if (c is Label && c.Text != "" && c.Width > 0 && !c.Text.Contains("Contoh")) { var u = TextRenderer.MeasureText(c.Text, c.Font, new Size(c.Width, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix); if (u.Height > c.Height + 5) salah.Add(hl + " terpotong " + u.Height + ">" + c.Height + ": " + c.Text); } if (c is Btn && !((Btn)c).Nav && c.Text != "" && TextRenderer.MeasureText(c.Text, c.Font).Width > c.Width - 4) salah.Add(hl + " tombol terpotong: " + c.Text);
                foreach (Control x in c.Controls) periksa(x, hl);
            };
            Action<Form, string> bidik = (z, nm) => { using (var b = new Bitmap(z.Width, z.Height)) { z.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, nm + ".png")); } }; Action<double> diam = d => { var e = DateTime.UtcNow.AddSeconds(d); while (DateTime.UtcNow < e) { Application.DoEvents(); Thread.Sleep(20); } };
            try
            {
                using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var ev2 = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var f = new Main_(false, ev, ev2))
                {
                    f.Show(); diam(5); for (int i = 0; i < 13; i++) { f.Go(i); diam(i == 11 ? 12 : i == 12 ? 6 : 1.2); if (i == 12) f.ShowBoost(SampleBoost(), SampleTemuan()); if (i == 2) f.ShowDrives(Sample()); if (i == 11) { Config.Cur.Defrags.Clear(); f.ShowVols(SampleVol()); } if (i == 7) f.ShowPerf(SamplePerf(), Perf.Summary(Perf.Read(30), 30)); diam(.3); bidik(f, "en" + i); var pg = (Panel[])typeof(Main_).GetField("pages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(f); periksa(pg[i], "hal" + i); if (i == 0) foreach (Control c in f.Controls) if (!pg.Contains(c)) periksa(c, "menu"); }
                    Config.Cur.CloseToTray = false; f.Close();
                }
                foreach (var z in new Form[] { new IslandForm(), new DockForm(), new SetupForm(), new FeedbackForm(Perf.Report(30, true, Sample()), Perf.Report(30, false, Sample())) }) using (z) { z.Show(); diam(.5); bidik(z, "en-" + z.GetType().Name); periksa(z, z is FeedbackForm ? "masukan" : z.GetType().Name); }
                foreach (var t in Cleaner.All()) foreach (var y in new[] { t.Title, t.Note ?? "" }) if (kata.IsMatch(y)) salah.Add("perawatan: " + y); foreach (var t in Tweaks.All()) foreach (var y in new[] { t.Title, t.Note ?? "" }) if (kata.IsMatch(y)) salah.Add("setelan: " + y); if (kata.IsMatch(Disks.Report(Sample()[0]))) salah.Add("laporan drive: " + kata.Match(Disks.Report(Sample()[0])).Value);
            }
            finally { Bahasa.Pakai(false); Config.Cur.Lang = "id"; }
            Is(salah.Count == 0, salah.Count + " teks Inggris: " + string.Join(" | ", salah.Distinct().Take(25)));
            return "13 halaman, dua tema, dua bahasa";
        });
        o.AppendLine(bad == 0 ? "SEMUA LULUS" : bad + " GAGAL"); File.WriteAllText(Path.Combine(dir, "hasil.txt"), o.ToString(), new UTF8Encoding(false)); return bad;
    }
}
