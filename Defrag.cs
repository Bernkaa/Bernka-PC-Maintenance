// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class Vol
{
    public string Letter = "", Label = "", Format = ""; public long Size, Free; public bool? Ssd; public bool Risky;   // Risky: drive ini dinilai berisiko rusak
    public int? Frag; public long Files, Pieces; public string Error = "";
    public bool Can { get { return Format == "NTFS"; } }
    public string Kind { get { return Ssd == true ? "SSD" : Ssd == false ? "Hard disk" : Tr("Jenis drive tidak dikenali"); } }
}

// Merapikan hard disk memakai mesin defrag bawaan Windows, yang memindahkan data tanpa risiko rusak bila terhenti. SSD tidak pernah di-defrag, hanya diberi TRIM.
static class Defrag
{
    static volatile bool stop, busy; public static bool Busy { get { return busy; } }
    public static void Stop() { stop = true; }

    public static List<Vol> Volumes(List<Drive> drives)
    {
        var r = new List<Vol>();
        foreach (var d in DriveInfo.GetDrives()) try
        {
            if (d.DriveType != DriveType.Fixed || !d.IsReady) continue; var v = new Vol { Letter = d.Name.Substring(0, 2), Label = d.VolumeLabel, Format = d.DriveFormat, Size = d.TotalSize, Free = d.TotalFreeSpace };
            var p = drives == null ? null : drives.FirstOrDefault(x => x.Letters.Contains(v.Letter)); v.Ssd = Cleaner.IsSsd(v.Letter); v.Risky = p != null && p.Status == Health.Bad;
            // Cukup satu sumber yang menyebut SSD untuk tidak menjalankan defrag. Kotak USB kadang melaporkan SSD sebagai hard disk.
            if (p != null && p.Ssd == true) v.Ssd = true; r.Add(v);
        }
        catch { }
        return r;
    }
    // Hanya membaca. Angkanya dari Windows, sama dengan yang dipakai alat Optimize Drives.
    public static void Check(Vol v)
    {
        v.Frag = null; v.Error = "";
        try
        {
            using (var s = new ManagementObjectSearcher("SELECT * FROM Win32_Volume WHERE DriveLetter='" + v.Letter + "'")) foreach (ManagementObject o in s.Get()) using (o)
            {
                using (var m = o.InvokeMethod("DefragAnalysis", null, new InvokeMethodOptions { Timeout = TimeSpan.FromMinutes(15) }))
                {
                    int code = Convert.ToInt32(m["ReturnValue"]); var a = m["DefragAnalysis"] as ManagementBaseObject; if (code != 0 || a == null) { v.Error = Why(code); return; }
                    v.Frag = Math.Min(100, Convert.ToInt32(a["FilePercentFragmentation"])); v.Files = Convert.ToInt64(a["TotalFragmentedFiles"]); v.Pieces = Convert.ToInt64(a["TotalExcessFragments"]); return;
                }
            }
            v.Error = Tr("Drive tidak ditemukan.");
        }
        catch (Exception e) { Log.Write("Periksa fragmentasi " + v.Letter + ": " + e.Message); v.Error = Tr("Tidak bisa diperiksa: ") + e.Message; }
    }
    static string Why(int c) { return c == 2 ? Tr("Drive ini tidak mendukung defrag.") : c == 3 || c == 5 ? Tr("Ada kesalahan sistem file. Jalankan chkdsk dulu.") : c == 4 ? Tr("Ruang kosong terlalu sedikit.") : c == 7 || c == 8 ? Tr("Windows sedang merapikan drive ini. Coba lagi nanti.") : Tr("Tidak bisa diperiksa (kode ") + c + ")."; }

    // null = selesai, "" = dihentikan, selain itu alasan gagal
    public static string Run(Vol v, Action<int> progress)
    {
        if (busy) return Tr("Drive lain masih dirapikan."); busy = true; stop = false;
        try
        {
            if (v.Ssd == true) return Once(v, progress); if (v.Frag == null) Check(v);
            // Windows kadang menyatakan selesai padahal data masih terpecah. Hasilnya diperiksa, lalu diulang selama masih ada kemajuan.
            for (Passes = 1; ; Passes++)
            {
                long before = v.Pieces; int? f = v.Frag; var w = Stopwatch.StartNew(); var r = Once(v, progress); if (r != null) return r; Check(v); Log.Write("Defrag " + v.Letter + " putaran " + Passes + ": " + f + "% > " + v.Frag + "%, potongan " + before + " > " + v.Pieces + ", " + w.ElapsedMilliseconds + " ms");
                if (stop) return ""; if (v.Frag == null || v.Frag < 10 || Passes >= 4 || v.Pieces > before * 9 / 10) return null;
            }
        }
        finally { busy = false; }
    }
    public static int Passes;
    static string Once(Vol v, Action<int> progress)
    {
        if (GameMode.Active) return Tr("Matikan Mode Game dulu, supaya game tidak berebut drive.");
        var args = v.Letter + (v.Ssd == true ? " /L" : v.Ssd == false ? " /D /U" : " /O /U");   // jenis tidak dikenali: Windows yang memilih caranya
        using (var p = new Process { StartInfo = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "defrag.exe"), args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } })
        {
            p.Start(); var baca = new Thread(() => Read(p.StandardOutput.BaseStream, progress)) { IsBackground = true }; baca.Start(); p.ErrorDataReceived += (s, e) => { }; p.BeginErrorReadLine();
            while (!p.WaitForExit(300)) if (stop || GameMode.Active)
            {
                bool g = GameMode.Active; try { p.Kill(); } catch { } p.WaitForExit(5000);
                // Pekerjaannya dilakukan layanan Windows, jadi layanannya ikut dihentikan
                try { using (var s = new ServiceController("defragsvc")) if (s.Status != ServiceControllerStatus.Stopped) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); } } catch (Exception e) { Log.Write("Hentikan defrag: " + e.Message); }
                return g ? Tr("Dihentikan karena Mode Game menyala. Lanjutkan setelah selesai bermain.") : "";
            }
            baca.Join(2000); int c = p.ExitCode; return c == 0 ? null : v.Ssd == true ? Tr("SSD ini tidak mendukung TRIM (kode ") + c + ")." : Tr("Windows tidak bisa merapikan drive ini (kode ") + c + ").";
        }
    }
    // Yang diambil hanya angka sebelum tanda persen, jadi tidak tergantung bahasa Windows
    static void Read(Stream s, Action<int> progress)
    {
        var num = new StringBuilder(); int b, last = -1; try { while ((b = s.ReadByte()) >= 0) { char c = (char)b; if (c == '\0' || c == ' ') continue; if (char.IsDigit(c)) { num.Append(c); if (num.Length > 6) num.Clear(); continue; } int n; if (c == '%' && int.TryParse(num.ToString(), out n) && n <= 100 && n != last) { last = n; if (progress != null) progress(n); } num.Clear(); } } catch { }
    }
}

partial class Main_
{
    Panel fList; Label fInfo; Btn fCheck; bool fLoaded, fBusy; Vol fRun;
    void DefragPage(Panel p)
    {
        fCheck = Ui.Button(p, Tr("Periksa ulang"), 652, 30, 140, () => LoadVols(), false, 38); fInfo = Ui.Lbl(p, "", 33, 70, 600, 22, 10, false, Ui.Muted); fList = Ui.Scroll(p, 32, 104, 784, 528);
        Ui.Lbl(p, Tr("PC tetap bisa dipakai saat defrag berjalan, hanya terasa lebih lambat. Aman dihentikan kapan saja."), 33, 644, 740, 22, 9.5, false, Ui.Muted);
    }
    void LoadVols()
    {
        if (fBusy) return; fBusy = fLoaded = true; fCheck.Enabled = false; fInfo.Text = Tr("Memeriksa hard disk. Bisa beberapa menit di drive yang penuh...");
        Bg(() => { var l = Defrag.Volumes(lastDrives); foreach (var v in l) if (v.Can && v.Ssd != true) Defrag.Check(v); return l; }, l => { fBusy = false; fCheck.Enabled = true; ShowVols(l); }, x => { fBusy = false; fCheck.Enabled = true; fInfo.Text = Tr("Drive tidak bisa dibaca: ") + x.Message; });
    }
    public void ShowVols(List<Vol> l)
    {
        foreach (Control c in fList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0; int perlu = l.Count(v => v.Frag >= 10); bool hdd = l.Any(v => v.Ssd != true);
        fInfo.Text = l.Count == 0 ? Tr("Tidak ada drive yang bisa dirapikan.") : perlu > 0 ? Jml(perlu, " drive perlu dirapikan.") : hdd ? Tr("Belum ada yang perlu dirapikan.") : Tr("Semua drive di PC ini SSD, jadi tidak perlu defrag.");
        foreach (var x in l)
        {
            var v = x; bool ssd = v.Ssd == true; var c = Ui.CardAt(fList, 0, y, 760, 162); y += 174; string last; Config.Cur.Defrags.TryGetValue(v.Letter, out last);
            Ui.Lbl(c, "Drive " + v.Letter + (v.Label == "" ? "" : " " + v.Label), 24, 16, 480, 28, 13, true).AutoEllipsis = true; Ui.Lbl(c, v.Kind + ", " + Sys.Size(v.Free) + Tr(" kosong dari ") + Sys.Size(v.Size), 24, 44, 520, 20, 9.5, false, Ui.Muted);
            bool perluIni = v.Frag >= 10; var big = Ui.Lbl(c, v.Frag == null ? "" : v.Frag + "%", 24, 74, 84, 34, 18, true, perluIni ? Ui.Warn : Ui.Good); int tx = v.Frag == null ? 24 : 112; var bar = Ui.At(new Meter { Value = v.Frag ?? 0, AccessibleName = Tr("Data terpecah") }, 112, 82, 624, 12); if (v.Frag != null) c.Controls.Add(bar);
            string t = !v.Can ? Tr("Format ") + v.Format + Tr(" tidak didukung defrag Windows.") : ssd ? Tr("SSD tidak perlu defrag, karena justru bisa memperpendek umurnya. Optimalkan memberi tahu SSD bagian mana yang sudah kosong (TRIM).") : v.Error != "" ? v.Error : v.Frag == null ? "" : (perluIni ? Tr("Data terpecah. Merapikannya membuat file dan game lebih cepat dimuat.") : v.Frag == 0 ? Tr("Datanya sudah rapi.") : Tr("Masih rapi, belum perlu defrag.")) + (v.Files > 0 ? " " + Jml(v.Files.ToString("N0", Bahasa.Budaya), " file terpecah.") : "") + (v.Free < v.Size * 15 / 100 ? Tr(" Ruang kosong di bawah 15%, jadi hasilnya mungkin tidak maksimal.") : "");
            var info = Ui.Lbl(c, t, tx, v.Frag == null ? 76 : 98, 736 - tx, 38, 9.5, false, Ui.Text); info.AutoEllipsis = true; if (last != null) Ui.Lbl(c, last, 24, 134, 540, 20, 9, false, Ui.Muted).AutoEllipsis = true;
            if (!v.Can) continue; Btn b = null; b = Ui.Button(c, ssd ? Tr("Optimalkan") : Tr("Defrag"), 606, 20, 130, () => RunDefrag(v, b, big, bar, info), perluIni, 36);
        }
    }
    void RunDefrag(Vol v, Btn b, Label big, Meter bar, Label info)
    {
        if (Defrag.Busy && fRun == v) { b.Enabled = false; info.Text = Tr("Menghentikan..."); Defrag.Stop(); return; } if (fBusy) { Ui.Info(this, Tr("Tunggu sampai pekerjaan yang sedang berjalan selesai.")); return; } bool ssd = v.Ssd == true;
        if (!ssd)
        {
            var q = v.Risky ? Tr("Drive ini berisiko rusak. Cadangkan data penting dulu, karena defrag banyak membaca dan menulis.") : v.Frag < 10 ? "Drive " + v.Letter + Tr(" masih rapi, jadi defrag tidak akan banyak terasa.") : Tr("Defrag bisa memakan waktu dari beberapa menit sampai berjam-jam, tergantung ukuran dan isi drive.");
            if (SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline) q += Tr("\n\nLaptop sedang memakai baterai. Sebaiknya sambungkan charger."); if (!Ui.Ask(this, q + Tr("\n\nMulai sekarang?"), Tr("Mulai defrag"))) return; if (fBusy) return;
        }
        fBusy = true; fRun = v; fCheck.Enabled = false; b.Text = Tr("Hentikan"); big.Text = ""; bar.Value = 0; int awal = v.Frag ?? -1; info.Text = ssd ? Tr("Mengoptimalkan...") : Tr("Merapikan..."); var mulai = DateTime.Now; Log.Write((ssd ? "TRIM " : "Defrag ") + v.Letter + " dimulai");
        Bg(() => { var r = Defrag.Run(v, pc => Post(() => { if (info.IsDisposed || !Defrag.Busy) return; if (bar.Parent == null) { info.SetBounds(Ui.S(112), Ui.S(98), Ui.S(624), Ui.S(38)); info.Parent.Controls.Add(bar); } big.Text = pc + "%"; bar.Value = pc; })); if (!ssd && r != null) Defrag.Check(v); return r; }, r =>
        {
            fBusy = false; fRun = null; fCheck.Enabled = true; if (r == null) { Config.Cur.Defrags[v.Letter] = (ssd ? Tr("Terakhir dioptimalkan ") : Tr("Terakhir di-defrag ")) + DateTime.Now.ToString("d MMM yyyy", Bahasa.Budaya) + (!ssd && awal >= 0 && v.Frag != null ? Tr(", data terpecah dari ") + awal + Tr("% menjadi ") + v.Frag + "%" : "") + "."; Config.Save(); }
            Log.Write((ssd ? "TRIM " : "Defrag ") + v.Letter + ": " + (r == null ? "selesai" : r == "" ? "dihentikan" : r)); if (quit) return; fBusy = true; Bg(() => { var l = Defrag.Volumes(lastDrives); foreach (var z in l) { if (z.Letter == v.Letter) { z.Frag = v.Frag; z.Files = v.Files; z.Pieces = v.Pieces; z.Error = v.Error; } else if (z.Can && z.Ssd != true) Defrag.Check(z); } return l; }, l => { fBusy = false; ShowVols(l); fInfo.Text = "Drive " + v.Letter + ": " + (r == null ? v.Frag >= 10 ? Tr("selesai, tetapi sebagian file tidak bisa dirapikan Windows.") : Tr("selesai.") : r == "" ? Tr("dihentikan. Data tetap aman.") : r); }, x => { fBusy = false; });
            if (r == null && DateTime.Now - mulai > TimeSpan.FromMinutes(1)) Balon(8000, Tr("Defrag selesai"), "Drive " + v.Letter + Tr(" sudah dirapikan."), ToolTipIcon.Info);
        }, x => { fBusy = false; fRun = null; fCheck.Enabled = true; b.Enabled = true; b.Text = ssd ? Tr("Optimalkan") : Tr("Defrag"); info.Text = x.Message; });
    }
}
