// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Dict = System.Collections.Generic.Dictionary<string, object>;

// Satu-satunya tempat nomor versi. build.sh dan workflow rilis membacanya dari sini.
static class AppInfo
{
    public const string Version = "1.13.0";
#if STORE
    public const string Name = "Bernka PC Utility";   // harus sama dengan nama yang dipesan di Partner Center
#else
    public const string Name = "Bernka - PC Utility";
#endif
    public const string Repo = "Bernkaa/Bernka-PC-Maintenance";
    public const string License = "MIT License\n\nCopyright (c) 2026 Alvian William Yudhistira\n\nPermission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software, and to permit persons to whom the Software is\nfurnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all\ncopies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR\nIMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,\nFITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE\nAUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER\nLIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,\nOUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE\nSOFTWARE.\n";
    // Dynamic Island dibuat dari PixelPerch. Lisensi MIT mewajibkan hak cipta pembuatnya tetap disertakan.
    public static string IslandLicense { get { return Bahasa.Sebutan("Dynamic Island") + "\n\nBased on PixelPerch " + PixelPerch.Version + " (https://github.com/Rover1218/PixelPerch), modified for " + Name + ".\nBrand logos inside it belong to their owners.\n\n" + License.Replace("Alvian William Yudhistira", "Rover1218"); } }
    public static string LicenseText { get { return Regex.Replace(License + "\n\n" + IslandLicense, @"(?<!\n)\n(?!\n)", " "); } }
    static readonly string[][] NotesEn =
    {
        new[] { "1.13.0", "December 28, 2026",
            "Dynamic Island no longer asks you to rate the project it is based on",
            "The clock in the Dynamic Island preview is readable in the light theme" },
        new[] { "1.12.1", "December 27, 2026",
            "More accurate FPS measuring: frames from before a measurement no longer count" },
        new[] { "1.12.0", "December 27, 2026",
            "Automatic updates: new versions download and install while the PC is idle, never while you play",
            "Checks for a new version every 3 hours. Turn it off in Settings, Updates",
            "If an update fails, the old version opens again" },
        new[] { "1.11.0", "December 27, 2026",
            "New Raise FPS page: lighten Unreal Engine game graphics in one click, undo it anytime, and compare the results",
            "Finds what limits FPS on the PC: RAM speed, games on a hard disk, monitor refresh rate, and apps that load the processor",
            "Game Mode avoids unneeded changes, and switches to a light mode if a game measures slower",
            "The last three games are prepared in RAM, not just one",
            "FPS measuring is more precise and no longer adds load only to the Game Mode side" },
        new[] { "1.10.0", "December 27, 2026",
            "Two languages: Indonesian and English. Choose in Settings, General, or while installing",
            "Dynamic Island is now available in Indonesian and follows the app's language" },
        new[] { "1.9.0", "December 27, 2026",
            "New name: Bernka - PC Utility (formerly Bernka - PC Maintenance). Your settings are kept.",
            "Dynamic Island is now part of this app: it appears as Bernka - PC Utility in Task Manager, with no icon near the clock",
            "Dynamic Island no longer needs a separate download, and your old settings are moved over",
            "Based on PixelPerch 1.4.1, which fixes two security problems" },
        new[] { "1.8.0", "December 27, 2026",
            "Windows 10: what's behind the Dynamic Island dock is now blurred, like on Windows 11",
            "Windows 10: how to install the Windows 11 fonts and icons for the dock, in the Dynamic Island menu" },
        new[] { "1.7.0", "December 27, 2026",
            "New Defragment menu: see how fragmented your hard disks are, then defragment them",
            "SSDs are never defragmented. They get an Optimize button (TRIM) instead" },
        new[] { "1.6.0", "December 27, 2026",
            "Game Mode makes browsers and background apps give way, so the processor puts the game first",
            "Inventory, menu, and icon images are prepared in RAM too",
            "FPS results tell you what is holding FPS back" },
        new[] { "1.5.0", "December 27, 2026",
            "A new look across the whole app, with light and dark themes" },
    };
    public static readonly string[][] Notes =
    {
        new[] { "1.13.0", "28 Desember 2026",
            "Dynamic Island tidak lagi meminta penilaian untuk proyek asalnya",
            "Jam di gambar contoh Dynamic Island terbaca di tema terang" },
        new[] { "1.12.1", "27 Desember 2026",
            "Pengukuran FPS lebih akurat: frame dari sebelum pengukuran tidak lagi ikut terhitung" },
        new[] { "1.12.0", "27 Desember 2026",
            "Pembaruan otomatis: versi baru diunduh dan dipasang sendiri saat PC tidak dipakai, tidak pernah saat bermain",
            "Versi baru dicek tiap 3 jam. Bisa dimatikan di Pengaturan, Pembaruan",
            "Bila pembaruan gagal, versi lama dibuka lagi" },
        new[] { "1.11.0", "27 Desember 2026",
            "Halaman baru Naikkan FPS: meringankan grafis game Unreal Engine dengan satu klik, bisa dikembalikan, dan hasilnya dibandingkan",
            "Mencari penahan FPS di PC: kecepatan RAM, game di hard disk, refresh rate monitor, dan aplikasi yang membebani prosesor",
            "Mode Game menghindari perubahan yang tidak perlu, dan beralih ke mode ringan bila sebuah game terukur lebih lambat",
            "Tiga game terakhir disiapkan di RAM, bukan hanya satu",
            "Pengukuran FPS lebih teliti, dan tidak lagi membebani hanya sisi Mode Game" },
        new[] { "1.10.0", "27 Desember 2026",
            "Dua bahasa: Indonesia dan Inggris. Pilih di Pengaturan, Umum, atau saat memasang",
            "Dynamic Island kini berbahasa Indonesia, dan mengikuti bahasa aplikasi" },
        new[] { "1.9.0", "27 Desember 2026",
            "Nama baru: Bernka - PC Utility (sebelumnya Bernka - PC Maintenance). Pengaturan lama tetap dipakai.",
            "Dynamic Island kini bagian dari aplikasi ini: tampil sebagai Bernka - PC Utility di Task Manager, dan tanpa ikon di dekat jam",
            "Dynamic Island tidak perlu diunduh terpisah, dan pengaturan yang lama ikut dipindahkan",
            "Berdasarkan PixelPerch 1.4.1, yang memperbaiki dua masalah keamanan" },
        new[] { "1.8.0", "27 Desember 2026",
            "Windows 10: latar di belakang dock Dynamic Island kini buram seperti di Windows 11",
            "Windows 10: petunjuk memasang huruf dan ikon Windows 11 untuk dock, di menu Dynamic Island",
            "Penahan FPS tidak lagi menyebut kartu grafis 0% saat pemakaiannya tidak terbaca" },
        new[] { "1.7.0", "27 Desember 2026",
            "Menu baru Defragment: melihat seberapa terpecah data di hard disk, lalu merapikannya",
            "SSD tidak pernah di-defrag. Sebagai gantinya ada tombol Optimalkan (TRIM)",
            "Defrag bisa dihentikan kapan saja, dan berhenti sendiri saat Mode Game menyala" },
        new[] { "1.6.0", "27 Desember 2026",
            "Mode Game kini membuat browser dan aplikasi latar mengalah, jadi prosesor mendahulukan game",
            "Gambar inventory, menu, dan ikon ikut disiapkan di RAM, bukan hanya yang muncul di awal permainan",
            "Game terakhir disiapkan sejak PC menyala, sebelum game dibuka",
            "Hasil FPS memberi tahu apa yang menahan FPS di PC Anda dan apa yang bisa diubah" },
        new[] { "1.5.0", "27 Desember 2026",
            "Tampilan baru di seluruh aplikasi, dengan tema terang dan gelap yang mengikuti Windows.",
            "Sepuluh menu diringkas menjadi tujuh. Mode Game dan Hasil FPS kini satu tempat, begitu juga setelan Windows dan aplikasi saat dinyalakan.",
            "Beranda menunjukkan keadaan PC dan satu tombol utama: Rapikan PC.",
            "Istilah teknis diganti bahasa sehari-hari." },
        new[] { "1.4.1", "27 Desember 2026",
            "Dynamic Island Mode kini lengkap dengan dock pengganti taskbar, menyala secara bawaan. Taskbar Windows bisa dikembalikan dari menu Dynamic Island.",
            "Bila dock sudah pernah Anda atur sendiri, pilihan itu tidak diubah.",
            "Halaman Dynamic Island lebih ringkas." },
        new[] { "1.4.0", "27 Desember 2026",
            "Dynamic Island Mode: pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip. Dijalankan oleh PixelPerch buatan Rover1218, dan bisa dinyalakan atau dimatikan dari Beranda.",
            "Beranda baru: kondisi PC terlihat dalam satu kalimat, dan yang paling sering dipakai ada di depan.",
            "Menu disusun ulang menurut seringnya dipakai, dan kini berikon." },
        new[] { "1.3.1", "27 Desember 2026",
            "Mode Game menyala jauh lebih cepat: layanan latar dihentikan bersamaan di latar, tanpa ditunggu.",
            "Tampilan tidak lagi menunggu drive saat menyimpan pengaturan dan catatan.",
            "Di prosesor 4 thread atau kurang, prioritas game tidak dinaikkan supaya Steam dan aplikasi lain tetap merespons.",
            "Bila tampilan tetap macet, penyebabnya ikut tercatat di laporan." },
        new[] { "1.3.0", "26 Desember 2026",
            "Mode Game menyiapkan gambar dan file game di RAM. Sesi pertama dipakai untuk belajar, sesi berikutnya filenya dimuat lebih dulu.",
            "Game Unreal Engine yang ditambahkan lewat .exe pembukanya kini dikenali dengan benar." },
        new[] { "1.2.6", "26 Desember 2026",
            "Cache shader game tidak pernah dihapus lagi. Pilihan Cache shader DirectX dihilangkan, dan pembersihan file sementara melewati semua cache shader.",
            "Perbaikan kemajuan pengukuran FPS yang tidak tampil di versi 1.2.5." },
        new[] { "1.2.5", "26 Desember 2026",
            "Mode Game tidak lagi mengosongkan memori aplikasi lain, yang bisa membuat Steam dan aplikasi lain tidak merespons.",
            "Bersihkan RAM lebih ringan: aplikasi yang dibuka lagi tidak perlu dibaca ulang dari drive.",
            "Di hard disk, layanan SysMain tetap berjalan supaya aplikasi lain tidak lambat dibuka.",
            "Prioritas game kembali normal saat prosesor penuh." },
        new[] { "1.2.4", "26 Desember 2026",
            "Dampak Mode Game diukur sendiri dalam satu sesi: nyalakan Mode Game, main sekitar 7 menit, lalu lihat perbandingannya.",
            "Game Steam yang terpasang masuk ke daftar game secara otomatis, dan bisa diabaikan satu per satu.",
            "Perbaikan nama game yang tertutup di menu Mode Game." },
        new[] { "1.2.2", "26 Desember 2026",
            "Perbaikan judul kolom yang tertutup di menu Performa." },
        new[] { "1.2.1", "26 Desember 2026",
            "Menu Performa: dampak Mode Game pada FPS, keandalan aplikasi, dan bebannya sendiri.",
            "Uji banding otomatis yang menyelingi sesi bermain dengan dan tanpa Mode Game.",
            "Kirim masukan ke GitHub dengan laporan yang bisa dibaca dulu dan datanya sudah disamarkan." },
        new[] { "1.2.0", "26 Desember 2026",
            "Kesehatan Drive menampilkan bar persentase untuk setiap drive, lengkap dengan asal angkanya.",
            "Tombol X menyembunyikan aplikasi ke dekat jam. Bisa dimatikan di Pengaturan." },
        new[] { "1.1.2", "26 Desember 2026",
            "File aplikasi ditandatangani dengan sertifikat pengembang yang dibuat sendiri." },
        new[] { "1.1.1", "26 Desember 2026",
            "Pemeriksaan pembaruan otomatis bisa dimatikan di Pengaturan.",
            "Setiap rilis punya bukti asal-usul build dari GitHub." },
        new[] { "1.1.0", "26 Desember 2026",
            "Nama baru: Bernka - PC Maintenance (sebelumnya RinganPC). Pengaturan lama tetap dipakai.",
            "Kesehatan Drive: membaca SMART hard disk dan SSD langsung dari drive, termasuk NVMe dan sebagian drive USB.",
            "Uji baca drive dan pemberitahuan bila kondisi drive memburuk.",
            "Installer dan uninstaller buatan sendiri, tanpa program pihak ketiga." },
        new[] { "1.0.0", "26 Desember 2026",
            "Pembersih RAM manual dan otomatis.",
            "Tune up 1 klik: file sementara, cache browser, laporan error, DNS, TRIM SSD, dan RAM.",
            "Mode Game yang aktif sendiri saat game terdaftar dibuka, lalu mengembalikan semuanya setelah selesai.",
            "Setelan Windows untuk bermain, masing-masing bisa dikembalikan ke nilai asli.",
            "Pengatur aplikasi yang ikut berjalan saat Windows dinyalakan.",
            "Pembaruan langsung dari GitHub dengan pemeriksaan SHA-256." },
    };
    public static string NotesText()
    {
        var sb = new StringBuilder();
        foreach (var n in Bahasa.English ? NotesEn : Notes) { sb.AppendLine(Tr("Versi ") + n[0] + "  (" + n[1] + ")"); for (int i = 2; i < n.Length; i++) sb.AppendLine("  •  " + n[i]); sb.AppendLine(); }
        return sb.ToString().TrimEnd();
    }
    public static Version Parse(string v)
    {
        var m = Regex.Match(v ?? "", @"(\d{1,6})\.(\d{1,6})(?:\.(\d{1,6}))?");
        return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0) : new Version(0, 0, 0);
    }
}

class Release { public string Version, Notes, Url, Sha256; public long Size; }

static class Updater
{
    static Updater() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
    static HttpWebRequest Req(string url)
    {
        var r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "BernkaPC/" + AppInfo.Version; r.Accept = "application/vnd.github+json"; r.Timeout = r.ReadWriteTimeout = 30000; return r;
    }
    // null = repo belum punya rilis
    public static Release Latest(string repo = AppInfo.Repo)
    {
        string text;
        try { using (var resp = Req("https://api.github.com/repos/" + repo + "/releases/latest").GetResponse()) using (var sr = new StreamReader(resp.GetResponseStream())) text = sr.ReadToEnd(); }
        catch (WebException e)
        {
            var h = e.Response as HttpWebResponse; int code = h == null ? 0 : (int)h.StatusCode;
            if (code == 404) return null;
            throw new Exception(code == 403 || code == 429 ? Tr("GitHub sedang membatasi permintaan. Coba lagi dalam satu jam.") : Tr("Tidak bisa menghubungi GitHub. Periksa koneksi internet."));
        }
        return Read(text);
    }
    public static Release Read(string json)
    {
        var d = new JavaScriptSerializer { MaxJsonLength = 8 << 20 }.DeserializeObject(json) as Dict; if (d == null) throw new Exception(Tr("Jawaban GitHub tidak terbaca."));
        var rel = new Release { Version = AppInfo.Parse(S(d, "tag_name")).ToString(3), Notes = Plain(Bagian(S(d, "body"))) };
        var assets = d.ContainsKey("assets") && d["assets"] is IEnumerable ? ((IEnumerable)d["assets"]).OfType<Dict>() : new Dict[0];
        var a = assets.FirstOrDefault(x => Regex.IsMatch(S(x, "name"), @"^Bernka-PC-(Utility|Maintenance)-Setup.*\.exe$", RegexOptions.IgnoreCase));
        if (a != null)
        {
            rel.Url = S(a, "browser_download_url"); rel.Size = a.ContainsKey("size") ? Convert.ToInt64(a["size"]) : 0;
            var m = Regex.Match(S(a, "digest"), "^sha256:([0-9a-fA-F]{64})$"); if (m.Success) rel.Sha256 = m.Groups[1].Value.ToLowerInvariant();
        }
        return rel;
    }
    // Catatan rilis berisi bahasa Indonesia, lalu bagian "## English"
    public static string Bagian(string md) { var m = Regex.Match(md, @"^##\s*English\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase); return !m.Success ? md : Bahasa.English ? md.Substring(m.Index + m.Length).Trim() : md.Substring(0, m.Index).Trim(); }
    static string S(Dict d, string k) { return d.ContainsKey(k) && d[k] != null ? Convert.ToString(d[k]) : ""; }
    // Rilis yang installer-nya belum dilampirkan dianggap belum siap
    public static bool Newer(Release r) { return r != null && !string.IsNullOrEmpty(r.Url) && AppInfo.Parse(r.Version) > AppInfo.Parse(AppInfo.Version); }

    public static bool Older(string a, string b) { return AppInfo.Parse(a) < AppInfo.Parse(b); }

    public static string Download(Release r, Action<int> progress)
    {
        if (!Regex.IsMatch(r.Url ?? "", "^https://github\\.com/Bernkaa/Bernka-PC-(Maintenance|Utility)/releases/download/", RegexOptions.IgnoreCase)) throw new Exception(Tr("Alamat unduhan tidak berasal dari repo resmi, jadi dibatalkan."));
        if (r.Sha256 == null) throw new Exception(Tr("GitHub tidak memberikan hash SHA-256 untuk rilis ini, jadi keasliannya tidak bisa diperiksa."));
        var file = Path.Combine(Sys.SafeDir(), "Bernka-PC-Utility-Setup.exe");
        Fetch(r.Url, file, r.Size, progress);
        if (Hash(file) != r.Sha256) { File.Delete(file); throw new Exception(Tr("File pembaruan tidak cocok dengan hash resmi, jadi dibatalkan dan dihapus.")); }
        return file;
    }
    public static void Fetch(string url, string file, long size, Action<int> progress)
    {
        using (var resp = Req(url).GetResponse()) using (var src = resp.GetResponseStream()) using (var dst = File.Create(file))
        {
            long total = resp.ContentLength > 0 ? resp.ContentLength : size, done = 0; var buf = new byte[81920]; int n, last = -1;
            while ((n = src.Read(buf, 0, buf.Length)) > 0) { dst.Write(buf, 0, n); done += n; int p = total > 0 ? (int)Math.Min(100, done * 100 / total) : 0; if (p != last) { last = p; progress(p); } }
        }
    }
    // Percobaan otomatis: sekali sehari, paling banyak tiga kali per versi, supaya pemasangan yang gagal tidak berulang terus
    public static bool MayTry(string last, string version, DateTime today) { var p = (last ?? "").Split('|'); int n; if (p.Length != 3 || p[0] != version) return true; int.TryParse(p[2], out n); return n < 3 && p[1] != today.ToString("yyyy-MM-dd"); }
    public static string NextTry(string last, string version, DateTime today) { var p = (last ?? "").Split('|'); int n = 0; if (p.Length == 3 && p[0] == version) int.TryParse(p[2], out n); return version + "|" + today.ToString("yyyy-MM-dd") + "|" + (n + 1); }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] class TrustFile { public int Size = Marshal.SizeOf(typeof(TrustFile)); public string Path; public IntPtr Handle, Known; }
    [StructLayout(LayoutKind.Sequential)] class TrustData { public int Size = Marshal.SizeOf(typeof(TrustData)); public IntPtr Policy, Sip; public int Ui = 2, Revoke = 0, Union = 1; public IntPtr File; public int State = 0; public IntPtr StateData, Url; public int Flags = 0x1010, Context = 0; public IntPtr Signature; }   // tanpa tampilan, tanpa internet
    [DllImport("wintrust")] static extern int WinVerifyTrust(IntPtr w, ref Guid action, TrustData d);
    // Sidik jari penanda tangan, atau null bila file tidak bertanda tangan atau isinya sudah berubah.
    // Sertifikat pengembang yang belum dikenal Windows tetap diterima di sini, karena yang dibandingkan adalah sidik jarinya.
    public static string Signer(string file)
    {
        var f = new TrustFile { Path = file }; var p = Marshal.AllocHGlobal(f.Size); Marshal.StructureToPtr(f, p, false);
        try { var g = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); int e = WinVerifyTrust(new IntPtr(-1), ref g, new TrustData { File = p }); if (e != 0 && e != unchecked((int)0x800B0109)) return null; return new X509Certificate2(X509Certificate.CreateFromSignedFile(file)).Thumbprint; }
        catch (CryptographicException) { return null; }
        finally { Marshal.DestroyStructure(p, typeof(TrustFile)); Marshal.FreeHGlobal(p); }
    }
    // Tanpa persetujuan orangnya, yang boleh dipasang hanya file dari penanda tangan yang sama dengan aplikasi ini
    public static void SameSigner(string file, string own = null) { var me = Signer(own ?? Sys.Exe); if (me != null && Signer(file) != me) throw new Exception(Tr("Tanda tangan versi baru berbeda, jadi tidak dipasang otomatis.")); }
    public static string Hash(string file) { using (var s = File.OpenRead(file)) using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    // Catatan rilis GitHub ditulis dalam Markdown; tampilkan sebagai teks biasa
    public static string Plain(string md)
    {
        md = Regex.Replace(md.Replace("\r", ""), @"(?m)^#{1,6}\s*", ""); md = Regex.Replace(md, @"(?m)^\s*[-*]\s+", "  •  ");
        md = Regex.Replace(md, @"\*\*(.+?)\*\*|`(.+?)`", m => m.Groups[1].Value + m.Groups[2].Value);
        return Regex.Replace(md, @"(?m)^SHA-?256\s*:.*$\n?", "").Trim();
    }
}
