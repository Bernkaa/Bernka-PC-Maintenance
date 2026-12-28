// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
// Uji edisi Microsoft Store, dijalankan sebagai pengguna biasa tanpa hak administrator
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class SelfTest
{
    static List<GameGrafis> ContohToko(bool en)
    {
        var l = SampleBoost(); l[0].U.G.Name = en ? "Sample game 1" : "Contoh game 1"; l[1].U.G.Name = en ? "Sample game 2" : "Contoh game 2";
        l[0].Hasil = Bahasa.Tr("Tingkat ini aktif. Pilih Asli untuk mengembalikannya."); l[1].Hasil = Bahasa.Tr("Pilih tingkat, lalu bandingkan FPS di dalam game sebelum dan sesudahnya."); return l;
    }
    public static int RunToko(string dir)
    {
        Directory.CreateDirectory(dir); tujuan = dir; Config.Dir = Path.Combine(dir, "data"); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Ui.Init(Main_.W, Main_.H); Latar.OnUi = false;
        T("Tanpa hak administrator", () => { Is(!Sys.IsAdmin, "dijalankan sebagai administrator, jadi tidak membuktikan apa pun"); return Environment.UserName; });
        T("Yang butuh hak administrator tidak ditawarkan", () => { var id = string.Join(",", Cleaner.All().Select(x => x.Id)); Is(id == "temp,wer,browser,ram,bin", id); var c = Config.Cur; Is(!c.GameServices && !c.GameRam && !c.Preload && !c.AutoMeasure && !c.AutoUpdate && !c.AutoInstall && c.IslandAsked, "pengaturan"); return id; });
        T("Rapikan: file sementara", () => { var d = Path.Combine(Sys.Local, "Temp", "bernka-uji"); Directory.CreateDirectory(d); string a = Path.Combine(d, "lama.tmp"), b = Path.Combine(d, "baru.tmp"); foreach (var f in new[] { a, b }) File.WriteAllBytes(f, new byte[4096]); File.SetCreationTimeUtc(a, DateTime.UtcNow.AddDays(-3)); File.SetLastWriteTimeUtc(a, DateTime.UtcNow.AddDays(-3)); var s = Cleaner.All().First(x => x.Id == "temp").Run(() => false); Is(!File.Exists(a) && File.Exists(b), s); File.Delete(b); return s; });
        T("Bersihkan RAM", () => { var r = Ram.Clean(); Is(r.Text.EndsWith(".") && !r.Text.Contains("ache"), r.Text); return r.Text; });
        T("Mode Game: nyala lalu pulih", () => { var p = GameMode.Plan(); var r = GameMode.Start(); GameMode.Settle(); var q = GameMode.Plan(); bool ok = GameMode.Stop(); Is(ok && GameMode.Plan() == p, "tidak pulih"); bool server = Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\ProductOptions", "ProductType", "")) != "WinNT"; if (server && q == p) return "Windows Server tidak mengizinkan pengguna biasa mengganti paket daya; dilewati dengan rapi"; Is(q != p, "paket daya tidak berubah: " + string.Join("; ", r)); return string.Join("; ", r); });
        T("Periksa PC", () => { var t = Diagnosa.Semua(); Is(t.All(x => x.Id != "hvci"), "hvci"); return "temuan: " + string.Join(", ", t.Select(x => x.Id)); });
        T("Tampilan semua halaman", () =>
        {
            var salah = new List<string>(); var id = new Regex(@"\b(yang|dan|tidak|belum|untuk|dengan|aplikasi|sudah|bisa|saat|dari|akan|atau|semua|pilih|setelan|buka|tanpa)\b", RegexOptions.IgnoreCase); var luar = new Regex(@"Dynamic Island|Administrator|taskbar|DISM|Defrag", RegexOptions.IgnoreCase); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (var en in new[] { false, true })
            {
                Bahasa.Pakai(en); Config.Cur.Lang = en ? "en" : "id"; Config.Cur.Theme = en ? "terang" : "gelap"; Ui.Apply(!en); Action<double> diam = d => { var e = DateTime.UtcNow.AddSeconds(d); while (DateTime.UtcNow < e) { Application.DoEvents(); Thread.Sleep(20); } };
                using (var ev = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var ev2 = new EventWaitHandle(false, EventResetMode.AutoReset)) using (var f = new Main_(false, ev, ev2))
                {
                    f.Show(); diam(4); var pg = (Panel[])typeof(Main_).GetField("pages", bf).GetValue(f); var nav = (Btn[])typeof(Main_).GetField("nav", bf).GetValue(f); Is(nav.Length == 4, "menu " + nav.Length);
                    Action<Control, string> lihat = null; lihat = (c, h) =>
                    {
                        if (luar.IsMatch(c.Text)) salah.Add(h + " fitur di luar edisi ini: " + c.Text); if (en && !(c is TextBoxBase) && id.IsMatch(c.Text) && !c.Text.Contains("Bahasa") && !c.Text.Contains("Contoh")) salah.Add(h + ": " + c.Text);
                        if (c is Label && c.Text != "" && c.Width > 0 && !c.Text.Contains("Contoh")) { var u = TextRenderer.MeasureText(c.Text, c.Font, new Size(c.Width, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix); if (u.Height > c.Height + 5) salah.Add(h + " terpotong: " + c.Text); }
                        if (c is Btn && !((Btn)c).Nav && c.Text != "" && TextRenderer.MeasureText(c.Text, c.Font).Width > c.Width - 4) salah.Add(h + " tombol terpotong: " + c.Text);
                        var k = c.Controls.Cast<Control>().Where(x => x.Visible && x.Width > 0 && (x is Btn || x is Label && x.Text != "" || x is Toggle)).ToList(); for (int i = 0; i < k.Count; i++) for (int j = i + 1; j < k.Count; j++) if ((k[i] is Btn || k[j] is Btn) && k[i].Bounds.IntersectsWith(k[j].Bounds)) salah.Add(h + " bertumpuk: " + k[i].Text + " / " + k[j].Text); foreach (Control x in c.Controls) lihat(x, h);
                    };
                    foreach (var n in new[] { 0, 1, 3, 12, 8, 10 }) { f.Go(n); diam(n == 12 ? 6 : 1.5); if (n == 12) f.ShowBoost(ContohToko(en), SampleTemuan().Where(x => x.Id != "hvci").Select(x => { x.Judul = x.Judul.Replace("Contoh Game A", en ? "Sample game 1" : "Contoh game 1"); return x; }).ToList()); diam(.3); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); b.Save(Path.Combine(dir, "toko-" + (en ? "en" : "id") + n + ".png")); } lihat(pg[n], "hal" + n); }
                    foreach (Control c in f.Controls) if (!pg.Contains(c)) lihat(c, "menu"); Config.Cur.CloseToTray = false; f.Close();
                }
            }
            Bahasa.Pakai(false); Is(salah.Count == 0, string.Join(" | ", salah.Distinct().Take(20))); return "6 halaman, dua bahasa";
        });
        o.AppendLine(bad == 0 ? "SEMUA LULUS" : bad + " GAGAL"); File.WriteAllText(Path.Combine(dir, "hasil.txt"), o.ToString(), new UTF8Encoding(false)); return bad;
    }
}
