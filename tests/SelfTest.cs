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

static class SelfTest
{
    static readonly StringBuilder o = new StringBuilder(); static int bad;
    static void T(string n, Func<string> f) { string s; bool ok = true; try { s = f(); } catch (Exception e) { ok = false; s = e.GetType().Name + ": " + e.Message; } if (!ok) bad++; o.AppendLine((ok ? "LULUS  " : "GAGAL  ") + n + (string.IsNullOrEmpty(s) ? "" : "  -> " + s)); }
    static void Is(bool b, string m) { if (!b) throw new Exception(m); }
    static string Snap() { return string.Join("|", Tweaks.All().SelectMany(t => t.Vals).Select(v => RegVal.Pack(v.Get()))); }
    static string Svc() { return string.Join(",", GameMode.ServiceList.Select(n => { try { using (var s = new ServiceController(n)) return n + "=" + s.Status; } catch { return n + "=tidak ada"; } })); }

    public static int Run(string dir)
    {
        Directory.CreateDirectory(dir); Config.Dir = Path.Combine(dir, "config");
        T("Hak admin", () => { Is(Sys.IsAdmin, "bukan admin"); return Environment.OSVersion.VersionString + ", 64-bit: " + Environment.Is64BitProcess; });
        T("Baca RAM", () => { var m = Ram.Read(); Is(m.Total > 1L << 30 && m.Used > 0 && m.Used < m.Total, "angka tidak masuk akal"); Is(m.Standby > 0, "cache tidak terbaca"); Is(Math.Abs(m.Used + m.Standby + m.Free - m.Total) < 1 << 20, "jumlah tidak cocok"); return Sys.Size(m.Used) + " dipakai, " + Sys.Size(m.Standby) + " cache, " + Sys.Size(m.Free) + " kosong"; });
        T("Bersihkan RAM", () => { var r = Ram.Clean(true); Is(r.CacheOk, "purge ditolak"); Is(r.CacheAfter < r.CacheBefore, "cache tidak turun"); return r.Text; });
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
        foreach (var t in Cleaner.All().Where(x => x.Default || x.Id == "wu" || x.Id == "bin")) { var tt = t; T("Perawatan " + t.Id, () => { long m = tt.Measure == null ? 0 : tt.Measure(); var s = tt.Run(() => false); Is(!s.StartsWith("Tidak berhasil"), s); return (tt.Measure == null ? "" : "terukur " + Sys.Size(m) + ", ") + s; }); }

        T("Setelan: terapkan lalu kembalikan", () =>
        {
            var before = Snap(); int n = 0; foreach (var t in Tweaks.All().Where(t => t.Available)) { t.Apply(); Is(t.On, t.Id + " tidak aktif"); n++; }
            Is(Snap() != before, "tidak ada perubahan"); Tweaks.RestoreAll(); Is(Snap() == before, "nilai asli tidak pulih:\n" + before + "\n" + Snap()); Is(Config.Cur.Backup.Count == 0, "cadangan tersisa"); return n + " setelan";
        });
        T("Mode Game: nyala lalu pulih", () =>
        {
            foreach (var n in GameMode.ServiceList) Sys.Run("sc.exe", "config " + n + " start= demand");   // di mesin uji layanan ini dinonaktifkan
            foreach (var n in GameMode.ServiceList) try { using (var s = new ServiceController(n)) if (s.Status == ServiceControllerStatus.Stopped) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); } } catch { }
            var bal = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e"); Sys.Run("powercfg.exe", "/setactive " + bal); var p0 = GameMode.Plan(); var s0 = Svc(); var r = GameMode.Start(); var p1 = GameMode.Plan(); var s1 = Svc(); Is(s0.Contains("Running"), "tidak ada layanan berjalan untuk diuji: " + s0); Is(!s1.Contains("Running"), "layanan tidak berhenti: " + s1); Is(p1 != p0, "paket daya tidak berubah"); Is(GameMode.Active, "tidak aktif");
            Is(File.ReadAllText(Path.Combine(Config.Dir, "config.json")).Contains("\"GameActive\":true"), "keadaan tidak tersimpan"); Is(GameMode.Stop(), "Stop melaporkan gagal"); Is(GameMode.Plan() == p0, "paket daya tidak pulih"); Is(Svc() == s0, "layanan tidak pulih: " + s0 + " / " + Svc());
            return r.Count + " langkah; daya " + p0.ToString().Substring(0, 8) + " > " + p1.ToString().Substring(0, 8) + " > pulih; " + s0 + " > " + s1 + " > pulih";
        });
        T("Deteksi game dan prioritas", () =>
        {
            var g = Path.Combine(dir, "GameUji.exe"); File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), g, true); Config.Cur.Games.Add(g); Is(GameMode.Running(false) == null, "terdeteksi sebelum jalan");
            using (var p = Process.Start(new ProcessStartInfo(g, "-n 20 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true })) { Thread.Sleep(800); Is(GameMode.Running(true) == "GameUji", "tidak terdeteksi"); p.Refresh(); var c = p.PriorityClass; p.Kill(); Config.Cur.Games.Clear(); Is(c == ProcessPriorityClass.AboveNormal, c.ToString()); return c.ToString(); }
        });
        T("Startup: matikan lalu nyalakan", () =>
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.SetValue("RinganUji", "\"" + Path.Combine(Environment.SystemDirectory, "notepad.exe") + "\" /x");
            try { var i = Startup.List().Single(x => x.Name == "RinganUji"); Is(i.Enabled, "awal"); i.Enabled = false; Is(!Startup.List().Single(x => x.Name == "RinganUji").Enabled, "mati"); i.Enabled = true; Is(i.Enabled, "nyala"); return i.Desc + "; total " + Startup.List().Count; }
            finally { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.DeleteValue("RinganUji"); }
        });
        T("Mulai bersama Windows", () => { Is(!Startup.SelfOn, "sudah ada"); Startup.SelfSet(true); Is(Startup.SelfOn, "tidak terdaftar"); Startup.SelfSet(false); Is(!Startup.SelfOn, "tidak terhapus"); return ""; });
        T("Pembaruan: baca rilis", () =>
        {
            var h = new string('a', 64); var r = Updater.Read("{\"tag_name\":\"v9.1.0\",\"body\":\"## Baru\\n- **A**\",\"assets\":[{\"name\":\"RinganPC-Setup.exe\",\"size\":5,\"digest\":\"sha256:" + h + "\",\"browser_download_url\":\"https://contoh.test/x.exe\"}]}");
            Is(r.Version == "9.1.0" && r.Sha256 == h && Updater.Newer(r) && r.Notes == "Baru\n  •  A", "terbaca salah"); try { Updater.Download(r, x => { }); } catch (Exception e) { Is(e.Message.Contains("repo resmi"), e.Message); return "alamat asing ditolak"; } throw new Exception("alamat asing diterima");
        });
        T("Pembaruan: hubungi GitHub", () => { var r = Updater.Latest(); return r == null ? "belum ada rilis" : r.Version + (r.Sha256 != null ? ", ada hash" : ", tanpa hash"); });
        T("Tampilan semua halaman", () =>
        {
            Application.EnableVisualStyles(); Ui.Init(Main_.W, Main_.H); Ui.K = 1; Config.Cur.LastCheck = DateTime.Today.ToString("yyyy-MM-dd"); Config.Cur.LastSeen = AppInfo.Version; Config.Cur.Games.Add(@"C:\Games\Contoh Game.exe");
            using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var f = new Main_(false, ev))
            {
                f.Show(); for (int i = 0; i < 7; i++) { f.Go(i); var end = DateTime.UtcNow.AddSeconds(i == 0 ? 7 : 2); while (DateTime.UtcNow < end) { Application.DoEvents(); Thread.Sleep(20); } using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "hal" + i + ".png")); } }
                Is(f.Controls.OfType<Panel>().SelectMany(x => x.Controls.OfType<Toggle>()).All(x => x.Enabled), "ada tombol geser yang macet nonaktif"); Config.Cur.Tray = false; f.Close();
            }
            return "7 halaman";
        });
        o.AppendLine(bad == 0 ? "SEMUA LULUS" : bad + " GAGAL"); File.WriteAllText(Path.Combine(dir, "hasil.txt"), o.ToString(), new UTF8Encoding(false)); return bad;
    }
}
