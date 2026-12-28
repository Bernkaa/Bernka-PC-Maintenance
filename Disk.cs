// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;

enum Health { Unknown, Good, Watch, Bad }

class SmartAttr { public int Id, Flags, Value, Worst, Threshold; public long Raw; public bool Prefail { get { return (Flags & 1) != 0; } } }

class Drive
{
    public int Number, BusType = -1, WindowsHealth = -1; public string Model = "", Serial = "", Firmware = "", Letters = "", Source = "";
    public long Size; public bool? Ssd; public int Rpm; public bool Removable, Nvme;
    // null berarti drive tidak melaporkannya. Tidak pernah diisi tebakan.
    public int? Temp, UsedPercent, Spare, SpareLimit, Critical; public string UsedSource = "";
    public long? Hours, Cycles, Written, Read, Reallocated, Pending, Uncorrectable, Reported, Crc, SpinRetry, MediaErrors, Unsafe;
    public bool? SelfFail; public bool HasSmart, BadChecksum, SmartOff; public List<SmartAttr> Attrs = new List<SmartAttr>();
    // 0 sampai 100, atau null bila datanya tidak cukup. HealthFrom menjelaskan asal angkanya.
    public int? Percent; public string HealthFrom = "";
    public Health Status = Health.Unknown; public List<string> Reasons = new List<string>(), Infos = new List<string>();
    public string Key { get { return Model + "|" + Serial; } }
    public string Kind { get { return Nvme ? "SSD NVMe" : Ssd == true ? "SSD" : Ssd == false ? "Hard disk" : "Drive"; } }
    public string Bus { get { switch (BusType) { case 3: return "ATA"; case 7: return "USB"; case 8: return "RAID"; case 10: return "SAS"; case 11: return "SATA"; case 17: return "NVMe"; case 14: case 15: return "virtual"; case 16: return "Storage Spaces"; case 12: case 13: return Tr("kartu memori"); default: return ""; } } }
}

// Penerjemah data mentah. Tidak menyentuh perangkat, jadi bisa diuji dengan data contoh.
static class Smart
{
    static long L(byte[] b, int o, int n) { ulong v = 0; for (int i = n - 1; i >= 0; i--) v = v << 8 | b[o + i]; return v > long.MaxValue ? long.MaxValue : (long)v; }
    static int W(byte[] b, int i) { return b[i * 2] | b[i * 2 + 1] << 8; }
    static string Ascii(byte[] b, int w, int n) { var s = new StringBuilder(); for (int i = w; i < w + n; i++) { s.Append((char)b[i * 2 + 1]); s.Append((char)b[i * 2]); } return s.ToString().Replace("\0", " ").Trim(); }
    public static bool Sum(byte[] b) { int s = 0; for (int i = 0; i < 512; i++) s += b[i]; return (s & 255) == 0; }

    // NVMe Base Specification, SMART / Health Information (log 02h)
    public static bool Nvme(Drive d, byte[] b)
    {
        int k = b[1] | b[2] << 8; if (b.Take(512).All(x => x == 0)) return false;
        d.Nvme = d.HasSmart = true; d.Ssd = true; d.Source = Tr("log kesehatan NVMe"); d.Critical = b[0]; if (k > 0) d.Temp = k - 273; d.Spare = b[3]; d.SpareLimit = b[4];
        d.UsedPercent = b[5]; d.UsedSource = Tr("laporan resmi drive (NVMe Percentage Used)");
        d.Read = Units(L(b, 32, 8)); d.Written = Units(L(b, 48, 8)); d.Cycles = L(b, 112, 8); d.Hours = L(b, 128, 8); d.Unsafe = L(b, 144, 8); d.MediaErrors = L(b, 160, 8); return true;
    }
    static long Units(long u) { return u > long.MaxValue / 512000 ? long.MaxValue : u * 512000; }

    public class Id { public string Model, Serial, Firmware; public int Rpm; public bool? Ssd; public bool Supported, Enabled, Logs; public int Sector = 512; }
    // ATA/ATAPI Command Set, IDENTIFY DEVICE
    public static Id Identify(byte[] b)
    {
        var i = new Id { Model = Ascii(b, 27, 20), Serial = Ascii(b, 10, 10), Firmware = Ascii(b, 23, 4) }; if (i.Model == "" || (W(b, 0) & 0x8000) != 0) return null;
        int r = W(b, 217); if (r == 1) i.Ssd = true; else if (r >= 0x401 && r < 0xFFFF) { i.Ssd = false; i.Rpm = r; }
        bool v = (W(b, 83) & 0xC000) == 0x4000; i.Supported = v && (W(b, 82) & 1) != 0; i.Enabled = (W(b, 87) & 0xC000) == 0x4000 && (W(b, 85) & 1) != 0; i.Logs = v && (W(b, 84) & 0xC020) == 0x4020;
        if ((W(b, 106) & 0xD000) == 0x5000) { long w = W(b, 117) + W(b, 118) * 65536L; if (w >= 256 && w <= 4096) i.Sector = (int)w * 2; }
        return i;
    }
    public static bool Attributes(Drive d, byte[] data, byte[] limit)
    {
        if (!Sum(data)) { d.BadChecksum = true; return false; } bool lim = limit != null && Sum(limit); var th = new Dictionary<int, int>();
        if (lim) for (int i = 0; i < 30; i++) { int o = 2 + i * 12; if (limit[o] != 0) th[limit[o]] = limit[o + 1]; }
        for (int i = 0; i < 30; i++)
        {
            int o = 2 + i * 12; if (data[o] == 0) continue; int t; th.TryGetValue(data[o], out t);
            d.Attrs.Add(new SmartAttr { Id = data[o], Flags = data[o + 1] | data[o + 2] << 8, Value = data[o + 3], Worst = data[o + 4], Raw = L(data, o + 5, 6), Threshold = t });
        }
        if (d.Attrs.Count == 0) return false; d.HasSmart = true; d.Source = "SMART";
        // Bagian atas nilai mentah sering dipakai pabrikan untuk hal lain, jadi penghitung dibaca 32 bit terbawah
        d.Reallocated = Raw(d, 5); d.SpinRetry = Raw(d, 10); d.Reported = Raw(d, 187); d.Pending = Raw(d, 197); d.Uncorrectable = Raw(d, 198); d.Crc = Raw(d, 199); d.Cycles = Raw(d, 12); d.Hours = Raw(d, 9);
        foreach (var id in new[] { 194, 190 }) { var a = d.Attrs.FirstOrDefault(x => x.Id == id); int c = a == null ? 0 : (int)(a.Raw & 255); if (c > 0 && c < 100) { d.Temp = c; break; } }
        return true;
    }
    static long? Raw(Drive d, int id) { var a = d.Attrs.FirstOrDefault(x => x.Id == id); return a == null ? (long?)null : a.Raw & 0xFFFFFFFFL; }

    // Device Statistics (log 04h): satuannya baku untuk semua merek, jadi didahulukan dari atribut pabrikan
    static bool Stat(byte[] p, int o, int n, out long v) { v = 0; if ((p[o + 7] & 0xC0) != 0xC0) return false; v = L(p, o, n); return true; }
    public static void Statistics(Drive d, int page, byte[] p, int sector)
    {
        if (p == null || p[2] != page) return; long v;
        if (page == 1) { if (Stat(p, 8, 4, out v)) d.Cycles = v; if (Stat(p, 16, 4, out v)) d.Hours = v; if (Stat(p, 24, 6, out v)) d.Written = v * sector; if (Stat(p, 40, 6, out v)) d.Read = v * sector; }
        if (page == 5 && Stat(p, 8, 1, out v)) { int c = (sbyte)v; if (c > 0 && c < 100) d.Temp = c; }
        if (page == 7 && Stat(p, 8, 1, out v)) { d.UsedPercent = (int)v; d.UsedSource = Tr("laporan resmi drive (ATA Device Statistics)"); }
    }
    // Cadangan bila statistik baku tidak ada. Hanya atribut yang artinya diketahui untuk merek itu.
    public static void VendorWear(Drive d)
    {
        if (d.UsedPercent != null || d.Ssd != true) return; var m = d.Model.ToUpperInvariant(); int id = 0;
        if (m.StartsWith("SAMSUNG")) id = 177; else if (m.StartsWith("CT") || m.StartsWith("CRUCIAL") || m.StartsWith("MICRON")) id = 202; else if (m.StartsWith("INTEL")) id = 233; else if (m.StartsWith("KINGSTON")) id = 231;
        var a = d.Attrs.FirstOrDefault(x => x.Id == id); if (a == null || a.Value < 1 || a.Value > 100) return;
        d.UsedPercent = 100 - a.Value; d.UsedSource = Tr("atribut ") + id + Tr(" dari pabrikan");
    }

    // Persentase kesehatan. SSD: sisa umur tulis yang dilaporkan drive. Lalu dikurangi tanda kerusakan, untuk semua jenis drive.
    // Hard disk tidak melaporkan persentase apa pun, jadi angkanya murni hitungan aplikasi dari penghitung error.
    static double Cut(long? n, double first, double perTen, double max) { return n > 0 ? Math.Min(max, first + perTen * Math.Log10(n.Value)) : 0; }
    static void Score(Drive d, bool windowsWarn, int limits)
    {
        d.Percent = null; d.HealthFrom = Tr("Data drive tidak cukup untuk dihitung.");
        if (d.Status == Health.Unknown || !d.HasSmart) { if (d.Status == Health.Bad) { d.Percent = 10; d.HealthFrom = Tr("Berdasarkan penilaian Windows, karena SMART tidak terbaca."); } return; }
        if (d.UsedPercent == null && d.Reallocated == null && d.Pending == null && d.MediaErrors == null && d.Status != Health.Bad) return;
        double cut = Cut(d.Reallocated, 5, 10, 40) + Cut(d.Pending, 10, 15, 50) + Cut(d.Uncorrectable, 10, 15, 50) + Cut(d.Reported, 5, 10, 30) + Cut(d.MediaErrors, 10, 15, 50) + (d.Ssd == false ? Cut(d.SpinRetry, 10, 10, 30) : 0) + limits * 15 + (windowsWarn ? 30 : 0);
        double errors = Math.Max(1, 100 - cut); int life = d.UsedPercent == null ? 100 : Math.Max(0, 100 - d.UsedPercent.Value); double p = Math.Min(life, errors); bool capped = d.Status == Health.Bad && p > 10; if (capped) p = 10;
        d.Percent = (int)Math.Floor(p);
        d.HealthFrom = capped ? Tr("Dibatasi 10% karena drive berisiko rusak.") : d.UsedPercent != null && life <= errors ? Tr("Sisa umur tulis, ") + d.UsedSource + "." : d.UsedPercent != null ? Tr("Diturunkan dari sisa umur tulis ") + life + Tr("% karena ada error.") : d.Ssd == true ? Tr("Dihitung aplikasi dari error. Drive tidak melaporkan sisa umur tulis.") : Tr("Dihitung aplikasi dari sektor rusak dan error, bukan angka dari pabrik.");
    }

    public static void Judge(Drive d)
    {
        int limits = d.Attrs.Count(a => !a.Prefail && a.Threshold > 0 && a.Threshold < 254 && a.Value > 0 && a.Value < 254 && a.Value <= a.Threshold && a.Id != 190 && a.Id != 194 && a.Id != 9);
        Status(d); Score(d, d.WindowsHealth == 1, limits);
    }
    static void Status(Drive d)
    {
        var bad = new List<string>(); var watch = new List<string>(); d.Infos.Clear();
        if (d.WindowsHealth == 2) bad.Add(Tr("Windows menandai drive ini tidak sehat.")); if (d.WindowsHealth == 1) watch.Add(Tr("Windows memberi peringatan untuk drive ini."));
        if (d.SelfFail == true) bad.Add(Tr("Drive melaporkan dirinya akan rusak (SMART gagal)."));
        if (d.Critical != null)
        {
            int c = d.Critical.Value; if ((c & 1) != 0 || d.SpareLimit > 0 && d.Spare < d.SpareLimit) bad.Add(Tr("Blok cadangan SSD hampir habis (") + d.Spare + Tr("%, batas ") + d.SpareLimit + "%)."); if ((c & 2) != 0) watch.Add(Tr("Suhu di luar batas yang ditetapkan pabrik."));
            if ((c & 4) != 0) bad.Add(Tr("Keandalan SSD menurun karena banyak error.")); if ((c & 8) != 0) bad.Add(Tr("SSD terkunci menjadi hanya-baca.")); if ((c & 16) != 0) bad.Add(Tr("Pelindung data saat listrik padam di SSD rusak."));
        }
        foreach (var a in d.Attrs) if (a.Threshold > 0 && a.Threshold < 254 && a.Value > 0 && a.Value < 254 && a.Value <= a.Threshold) (a.Prefail ? bad : watch).Add(Tr("Atribut ") + a.Id + " (" + Name(a.Id) + Tr(") melewati batas pabrik."));
        if (d.Pending > 0) watch.Add(d.Pending + Tr(" sektor sulit dibaca dan menunggu dialihkan.")); if (d.Uncorrectable > 0) watch.Add(d.Uncorrectable + Tr(" sektor tidak bisa diperbaiki.")); if (d.Reallocated > 0) watch.Add(d.Reallocated + Tr(" sektor rusak sudah dialihkan ke cadangan."));
        if (d.Reported > 0) watch.Add(d.Reported + Tr(" error baca/tulis yang tidak bisa dikoreksi pernah terjadi.")); if (d.MediaErrors > 0) watch.Add(d.MediaErrors + Tr(" error integritas data tercatat.")); if (d.Ssd == false && d.SpinRetry > 0) watch.Add(Tr("Motor hard disk pernah gagal berputar (") + d.SpinRetry + Tr(" kali)."));
        if (d.UsedPercent >= 100) watch.Add(Tr("Umur tulis SSD menurut pabrik sudah habis. SSD bisa masih bekerja, tetapi siapkan pengganti.")); else if (d.UsedPercent >= 90) watch.Add(Tr("Sisa umur tulis SSD tinggal ") + (100 - d.UsedPercent) + "%.");
        if (d.Temp != null && (d.Critical == null || (d.Critical & 2) == 0) && d.Temp >= (d.Nvme ? 80 : d.Ssd == true ? 70 : 60)) watch.Add(Tr("Suhu tinggi: ") + d.Temp + " °C.");
        if (d.Crc > 0) d.Infos.Add(d.Crc + Tr(" error kabel (CRC) sepanjang umur drive. Bila angkanya terus naik, ganti kabel SATA.")); if (d.BadChecksum) d.Infos.Add(Tr("Data SMART rusak saat dibaca, jadi tidak dinilai.")); if (d.SmartOff) d.Infos.Add(Tr("SMART dimatikan di drive ini, biasanya bisa dinyalakan dari BIOS."));
        d.Reasons = bad.Concat(watch).ToList();
        if (bad.Count > 0) d.Status = Health.Bad; else if (watch.Count > 0) d.Status = Health.Watch;
        // Status "sehat" dari Windows saja tidak cukup untuk menyatakan baik tanpa data dari drive itu sendiri
        // SSD nyata pasti pernah dinyalakan. Log yang isinya nol semua berasal dari drive virtual atau kontroler yang tidak melapor.
        else if (d.Nvme && d.Cycles == 0 && d.Hours == 0 && d.Written == 0) { d.Status = Health.Unknown; d.UsedPercent = null; d.Reasons.Add(Tr("Drive ini hanya melaporkan angka nol, jadi kondisinya tidak bisa dinilai.")); }
        else if (d.HasSmart) { d.Status = Health.Good; d.Reasons.Add(Tr("Tidak ada tanda kerusakan di data yang dilaporkan drive.")); }
        else if (Edisi.Toko && d.BusType != 7 && d.BusType != 14 && d.BusType != 15 && (d.WindowsHealth == 0 || d.SelfFail == false)) { d.Status = Health.Good; d.Reasons.Add(Tr("Windows tidak melihat tanda kerusakan. Ini penilaian ringkas dari Windows, bukan pemeriksaan SMART lengkap.")); }
        else if (Edisi.Toko && d.BusType != 14 && d.BusType != 15) { d.Status = Health.Unknown; d.Reasons.Add(Tr("Windows tidak memberikan penilaian untuk drive ini.")); }
        else { d.Status = Health.Unknown; d.Reasons.Add(d.BusType == 7 ? Tr("Kotak USB ini tidak meneruskan data SMART. Sambungkan drive langsung ke PC untuk memeriksanya.") : d.BusType == 14 || d.BusType == 15 ? Tr("Ini drive virtual, jadi tidak punya data kesehatan fisik.") : Tr("Drive atau drivernya tidak memberikan data SMART.")); }
    }
    static Dictionary<int, string> names { get { return new Dictionary<int, string> { { 1, Tr("tingkat error baca") }, { 3, Tr("waktu berputar") }, { 4, Tr("jumlah start/stop") }, { 5, Tr("sektor dialihkan") }, { 7, Tr("tingkat error cari") }, { 9, Tr("jam menyala") }, { 10, Tr("gagal berputar") }, { 12, Tr("jumlah dinyalakan") }, { 177, Tr("keausan sel") }, { 184, Tr("error ujung ke ujung") }, { 187, Tr("error tidak terkoreksi") }, { 188, Tr("perintah kehabisan waktu") }, { 190, Tr("suhu aliran udara") }, { 192, Tr("mati mendadak") }, { 193, Tr("siklus parkir head") }, { 194, Tr("suhu") }, { 196, Tr("kejadian pengalihan") }, { 197, Tr("sektor menunggu") }, { 198, Tr("sektor tidak terbaca") }, { 199, Tr("error kabel (CRC)") }, { 200, Tr("error tulis") }, { 241, Tr("total ditulis") }, { 242, Tr("total dibaca") } }; } }
    public static string Name(int id) { string s; return names.TryGetValue(id, out s) ? s : Tr("khusus pabrikan"); }
}

static class Disks
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string n, uint a, int s, IntPtr x, int c, uint f, IntPtr t);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32", SetLastError = true)] static extern bool DeviceIoControl(IntPtr h, uint code, byte[] i, int il, byte[] o, int ol, out int ret, IntPtr ov);
    [DllImport("kernel32", SetLastError = true)] static extern bool ReadFile(IntPtr h, IntPtr b, int n, out int got, IntPtr ov);
    [DllImport("kernel32", SetLastError = true)] static extern bool SetFilePointerEx(IntPtr h, long pos, IntPtr np, int m);
    [DllImport("kernel32")] static extern IntPtr VirtualAlloc(IntPtr a, IntPtr n, int t, int p);
    [DllImport("kernel32")] static extern bool VirtualFree(IntPtr a, IntPtr n, int t);
    const uint RW = 0xC0000000, R = 0x80000000;
    static IntPtr Open(int n, uint access, uint flags = 0) { var h = CreateFile(@"\\.\PhysicalDrive" + n, access, 3, IntPtr.Zero, 3, flags, IntPtr.Zero); return h == new IntPtr(-1) ? IntPtr.Zero : h; }
    static void Put(byte[] b, int o, int v) { BitConverter.GetBytes(v).CopyTo(b, o); }
    static int I(byte[] b, int o) { return BitConverter.ToInt32(b, o); }
    static byte[] Query(IntPtr h, int prop, int size) { var i = new byte[12]; Put(i, 0, prop); var o = new byte[size]; int r; return DeviceIoControl(h, 0x2D1400, i, 12, o, size, out r, IntPtr.Zero) && r >= 8 ? o : null; }
    static string Str(byte[] b, int o) { if (o <= 0 || o >= b.Length) return ""; int e = Array.IndexOf(b, (byte)0, o); return Encoding.ASCII.GetString(b, o, (e < 0 ? b.Length : e) - o).Trim(); }

    static byte[] NvmeHealth(IntPtr h)
    {
        foreach (var prop in new[] { 50, 49 })
        {
            var b = new byte[8 + 40 + 512]; Put(b, 0, prop); Put(b, 8, 3); Put(b, 12, 2); Put(b, 16, 2); Put(b, 24, 40); Put(b, 28, 512); int r;   // ProtocolTypeNvme, NVMeDataTypeLogPage, log 02h
            if (DeviceIoControl(h, 0x2D1400, b, b.Length, b, b.Length, out r, IntPtr.Zero) && r >= b.Length && I(b, 28) >= 512) { int o = 8 + I(b, 24); if (o >= 48 && o + 512 <= b.Length) return b.Skip(o).Take(512).ToArray(); }
        }
        return null;
    }

    // Mengirim perintah ATA baca saja. tf: features, count, lba low/mid/high, device, command. Hasil: register keluaran.
    class Ata
    {
        public IntPtr H; public bool Scsi;
        public byte[] Do(byte[] tf, byte[] hi, bool data, out byte[] regs) { return Scsi ? Sat(tf, hi, data, out regs) : Direct(tf, hi, data, out regs); }
        byte[] Direct(byte[] tf, byte[] hi, bool data, out byte[] regs)
        {
            regs = null; int n = data ? 512 : 0; var b = new byte[48 + 512]; b[0] = 48; b[2] = (byte)(1 | (data ? 2 : 0) | (hi != null ? 8 : 0)); Put(b, 8, n); Put(b, 12, 10); if (data) Put(b, 24, 48);
            if (hi != null) hi.CopyTo(b, 32); tf.CopyTo(b, 40); int r;
            if (!DeviceIoControl(H, 0x4D02C, b, 48 + n, b, 48 + n, out r, IntPtr.Zero) || (b[46] & 0x21) != 0) return null;   // bit ERR atau DF di register status
            regs = b.Skip(40).Take(7).ToArray(); return data ? r >= 560 ? b.Skip(48).ToArray() : null : new byte[0];
        }
        // SCSI/ATA Translation, dipakai kotak USB dan sebagian kontroler
        byte[] Sat(byte[] tf, byte[] hi, bool data, out byte[] regs)
        {
            regs = null; const int sense = 56, off = 96; int n = data ? 512 : 0; var b = new byte[off + 512]; b[0] = 56; b[6] = 16; b[7] = 32; b[8] = (byte)(data ? 1 : 2); Put(b, 12, n); Put(b, 16, 10); if (data) Put(b, 24, off); Put(b, 32, sense);
            int c = 36; b[c] = 0x85; b[c + 1] = (byte)((data ? 8 : 6) | (hi != null ? 1 : 0)); b[c + 2] = (byte)(data ? 0x0E : 0x20);
            for (int i = 0; i < 5; i++) { if (hi != null) b[c + 3 + i * 2] = hi[i]; b[c + 4 + i * 2] = tf[i]; } b[c + 13] = tf[5]; b[c + 14] = tf[6]; int r;
            if (!DeviceIoControl(H, 0x4D004, b, off + n, b, off + n, out r, IntPtr.Zero)) return null;
            if (data) return b[2] == 0 && r >= off + 512 ? b.Skip(off).Take(512).ToArray() : null;
            if ((b[sense] & 0x7F) != 0x72 || b[sense + 8] != 9) return null; regs = new[] { b[sense + 11], b[sense + 13], b[sense + 15], b[sense + 17], b[sense + 19], b[sense + 20], b[sense + 21] }; return new byte[0];
        }
        public byte[] SmartCmd(byte feature, out byte[] regs) { return Do(new byte[] { feature, (byte)(feature == 0xDA ? 0 : 1), 0, 0x4F, 0xC2, 0xA0, 0xB0, 0 }, null, feature != 0xDA, out regs); }
        public byte[] Log(byte log, byte page) { byte[] x; return Do(new byte[] { 0, 1, log, page, 0, 0x40, 0x2F, 0 }, new byte[8], true, out x); }
    }

    static bool ReadAta(Drive d, IntPtr h, bool scsi)
    {
        var a = new Ata { H = h, Scsi = scsi }; byte[] x; var raw = a.Do(new byte[] { 0, 1, 0, 0, 0, 0xA0, 0xEC, 0 }, null, true, out x); var id = raw == null ? null : Smart.Identify(raw); if (id == null) return false;
        d.Model = id.Model; d.Serial = id.Serial; d.Firmware = id.Firmware; d.Rpm = id.Rpm; if (id.Ssd != null) d.Ssd = id.Ssd;
        if (!id.Supported) return true; if (!id.Enabled) { d.SmartOff = true; return true; }
        var data = a.SmartCmd(0xD0, out x); if (data == null) return true;
        if (!Smart.Attributes(d, data, a.SmartCmd(0xD1, out x))) return true;
        byte[] regs; if (a.SmartCmd(0xDA, out regs) != null && regs != null) d.SelfFail = regs[3] == 0xF4 && regs[4] == 0x2C ? true : regs[3] == 0x4F && regs[4] == 0xC2 ? false : (bool?)null;
        if (id.Logs)
        {
            var dir = a.Log(0, 0); if (dir != null && dir[0] == 1 && dir[8] > 0)   // direktori log: jumlah halaman log 04h
            { var list = a.Log(4, 0); if (list != null) for (int i = 0; i < Math.Min((int)list[8], 100); i++) { int p = list[9 + i]; if (p == 1 || p == 5 || p == 7) Smart.Statistics(d, p, a.Log(4, (byte)p), id.Sector); } }
        }
        Smart.VendorWear(d); return true;
    }

    static Dictionary<int, string> LetterMap()
    {
        var m = new Dictionary<int, string>();
        foreach (var v in DriveInfo.GetDrives()) try
        {
            if (v.DriveType != DriveType.Fixed && v.DriveType != DriveType.Removable) continue; var l = v.Name.Substring(0, 2); var h = CreateFile(@"\\.\" + l, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h == new IntPtr(-1)) continue;
            var o = new byte[8 + 24 * 16]; int r; if (DeviceIoControl(h, 0x560000, null, 0, o, o.Length, out r, IntPtr.Zero)) for (int i = 0; i < Math.Min(16, I(o, 0)); i++) { int n = I(o, 8 + i * 24); string s; m.TryGetValue(n, out s); if (s == null || !s.Contains(l)) m[n] = s == null ? l : s + " " + l; }
            CloseHandle(h);
        }
        catch { }
        return m;
    }
    // Yang bisa ditanyakan ke Windows tanpa hak administrator: ukuran, jenis, dan peringatan akan rusak dari drivernya
    static void Ringkas(Drive d, IntPtr h)
    {
        int r; var g = new byte[256]; if (DeviceIoControl(h, 0x700A0, null, 0, g, 256, out r, IntPtr.Zero) && r >= 32) d.Size = BitConverter.ToInt64(g, 24);
        var q = Query(h, 7, 16); if (q != null) d.Ssd = q[8] == 0;
        var p = new byte[516]; if (DeviceIoControl(h, 0x2D1100, null, 0, p, 516, out r, IntPtr.Zero) && r >= 4) d.SelfFail = I(p, 0) != 0;
    }
    static Dictionary<int, int[]> WindowsView()
    {
        var m = new Dictionary<int, int[]>();
        try { using (var s = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT DeviceId, HealthStatus, MediaType FROM MSFT_PhysicalDisk")) foreach (ManagementObject o in s.Get()) { int n; if (int.TryParse(Convert.ToString(o["DeviceId"]), out n)) m[n] = new[] { Convert.ToInt32(o["HealthStatus"] ?? -1), Convert.ToInt32(o["MediaType"] ?? 0) }; } }
        catch (Exception e) { Log.Write("Status drive dari Windows tidak terbaca: " + e.Message); }
        return m;
    }

    public static List<Drive> All()
    {
        var list = new List<Drive>(); var letters = LetterMap(); var win = WindowsView();
        for (int n = 0; n < 32; n++)
        {
            var h = Edisi.Toko ? Open(n, 0) : Open(n, RW); if (h == IntPtr.Zero && !Edisi.Toko) h = Open(n, R); if (h == IntPtr.Zero) continue;
            try
            {
                var d = new Drive { Number = n }; letters.TryGetValue(n, out d.Letters); d.Letters = d.Letters ?? "";
                var q = Query(h, 0, 1024); if (q != null) { d.Model = (Str(q, I(q, 12)) + " " + Str(q, I(q, 16))).Trim(); d.Firmware = Str(q, I(q, 20)); d.Serial = Str(q, I(q, 24)); d.BusType = I(q, 28); d.Removable = q[10] != 0; }
                var sz = new byte[8]; int r; if (DeviceIoControl(h, 0x7405C, null, 0, sz, 8, out r, IntPtr.Zero)) d.Size = BitConverter.ToInt64(sz, 0); if (Edisi.Toko) Ringkas(d, h); if (d.Size == 0) continue;   // pembaca kartu kosong
                int[] w; if (win.TryGetValue(n, out w)) { d.WindowsHealth = w[0]; if (w[1] == 4) d.Ssd = true; if (w[1] == 3) d.Ssd = false; }
                try
                {
                    byte[] nv = d.BusType == 17 || d.BusType == 8 ? NvmeHealth(h) : null;
                    if ((nv == null || !Smart.Nvme(d, nv)) && !Edisi.Toko) { bool ata = d.BusType == 3 || d.BusType == 11 || d.BusType == 8; if (ata && ReadAta(d, h, false)) { } else if (ata || d.BusType == 7 && !d.Removable) ReadAta(d, h, true); }
                }
                catch (Exception e) { Log.Write("SMART drive " + n + ": " + e); }
                Smart.Judge(d); list.Add(d);
            }
            finally { CloseHandle(h); }
        }
        return list;
    }

    public class ReadResult { public int Done, Errors, Slow; public double Avg, Max; public bool Cancelled; public List<long> At = new List<long>(); }
    // Membaca contoh yang tersebar rata dari awal sampai akhir drive, melewati cache Windows. Tidak menulis apa pun.
    public static ReadResult ReadTest(Drive d, int samples, Action<int> progress, Func<bool> cancel)
    {
        const int block = 1 << 20; var r = new ReadResult(); var h = Open(d.Number, R, 0x20000000); if (h == IntPtr.Zero) throw new Exception(Tr("Drive tidak bisa dibuka untuk dibaca.")); var buf = VirtualAlloc(IntPtr.Zero, new IntPtr(block), 0x3000, 4);
        try
        {
            if (buf == IntPtr.Zero) throw new OutOfMemoryException(); double sum = 0; long span = Math.Max(0, d.Size - block); int ok = 0; samples = (int)Math.Max(1, Math.Min(samples, d.Size / block));
            for (int i = 0; i < samples && !cancel(); i++)
            {
                long pos = samples == 1 ? 0 : (long)((decimal)span * i / (samples - 1)) / block * block; int got; var w = System.Diagnostics.Stopwatch.StartNew(); bool good = SetFilePointerEx(h, pos, IntPtr.Zero, 0) && ReadFile(h, buf, block, out got, IntPtr.Zero) && got == block; int err = good ? 0 : Marshal.GetLastWin32Error(); double ms = w.Elapsed.TotalMilliseconds;
                if (!good) { if (err == 2 || err == 21 || err == 433 || err == 1167) throw new Exception(Tr("Drive terputus saat diuji.")); r.Errors++; r.At.Add(pos); if (r.Errors >= 10) { r.Done++; break; } } else { ok++; sum += ms; if (ms > r.Max) r.Max = ms; if (ms > 1000) r.Slow++; }
                r.Done++; progress(r.Done * 100 / samples);
            }
            r.Cancelled = cancel(); r.Avg = ok > 0 ? sum / ok : 0; return r;
        }
        finally { if (buf != IntPtr.Zero) VirtualFree(buf, IntPtr.Zero, 0x8000); CloseHandle(h); }
    }

    static string Num(long v) { return v.ToString("N0", Bahasa.Budaya); }
    public static string Big(long b) { double t = b / 1e12; var c = Bahasa.Budaya; return t >= 1 ? t.ToString("0.0", c) + " TB" : (b / 1e9).ToString("0", c) + " GB"; }   // satuan desimal, sama dengan label pabrik
    public static List<string[]> Stats(Drive d)
    {
        var l = new List<string[]>(); Action<string, string> A = (k, v) => l.Add(new[] { k, v });
        if (d.UsedPercent != null) A(Tr("Sisa umur tulis"), Math.Max(0, 100 - d.UsedPercent.Value) + "%"); if (d.Temp != null) A(Tr("Suhu"), d.Temp + " °C"); if (d.Hours != null) A(Tr("Total menyala"), Jml(Num(d.Hours.Value), " jam")); if (d.Written != null) A(Tr("Total ditulis"), Big(d.Written.Value));
        if (d.Nvme) { A(Tr("Blok cadangan"), d.Spare + "%"); A(Tr("Error data"), Num(d.MediaErrors ?? 0)); A(Tr("Mati mendadak"), Num(d.Unsafe ?? 0)); }
        else { if (d.Reallocated != null) A(Tr("Sektor dialihkan"), Num(d.Reallocated.Value)); if (d.Pending != null) A(Tr("Sektor menunggu"), Num(d.Pending.Value)); if (d.Uncorrectable != null) A(Tr("Tidak terbaca"), Num(d.Uncorrectable.Value)); }
        if (d.Cycles != null) A(Tr("Dinyalakan"), Jml(Num(d.Cycles.Value), " kali")); return l;
    }
    // Untuk laporan GitHub: tetap sama apa pun bahasanya, karena dibaca alat/analisis.py
    public static string StatusId(Health h) { return h == Health.Good ? "Baik" : h == Health.Watch ? "Perlu diawasi" : h == Health.Bad ? "Berisiko rusak" : "Tidak diketahui"; }
    public static string StatusText(Health h) { return h == Health.Good ? Tr("Baik") : h == Health.Watch ? Tr("Perlu diawasi") : h == Health.Bad ? Tr("Berisiko rusak") : Tr("Tidak diketahui"); }
    public static string Report(Drive d)
    {
        var s = new StringBuilder(); s.AppendLine("Status: " + StatusText(d.Status)); s.AppendLine(Tr("Kesehatan: ") + (d.Percent == null ? Tr("tidak bisa dihitung") : d.Percent + "%") + " (" + d.HealthFrom.TrimEnd('.') + ")"); foreach (var x in d.Reasons.Concat(d.Infos)) s.AppendLine("  •  " + x);
        s.AppendLine().AppendLine("Model: " + d.Model).AppendLine(Tr("Nomor seri: ") + d.Serial).AppendLine("Firmware: " + d.Firmware).AppendLine(Tr("Jenis: ") + d.Kind + (d.Rpm > 0 ? ", " + Num(d.Rpm) + " rpm" : "") + (d.Bus != "" ? ", " + d.Bus : "")).AppendLine(Tr("Kapasitas: ") + Big(d.Size)).AppendLine(Tr("Sumber data: ") + (d.Source == "" ? Tr("tidak ada") : d.Source));
        s.AppendLine(Tr("Penilaian Windows: ") + (d.WindowsHealth == 0 ? Tr("sehat") : d.WindowsHealth == 1 ? Tr("peringatan") : d.WindowsHealth == 2 ? Tr("tidak sehat") : Tr("tidak tersedia"))); if (d.SelfFail != null) s.AppendLine(Tr("Penilaian drive sendiri: ") + (d.SelfFail.Value ? Tr("GAGAL") : Tr("lulus"))); s.AppendLine();
        foreach (var x in Stats(d)) s.AppendLine(x[0] + ": " + x[1]); if (d.Read != null) s.AppendLine(Tr("Total dibaca: ") + Big(d.Read.Value)); if (d.UsedPercent != null) s.AppendLine(Tr("Sisa umur dihitung dari: ") + d.UsedSource);
        if (d.Attrs.Count > 0) { s.AppendLine().AppendLine(Tr("Atribut SMART (nilai / terburuk / batas / mentah)")); foreach (var a in d.Attrs) s.AppendLine(a.Id + "  " + Smart.Name(a.Id) + ":  " + a.Value + " / " + a.Worst + " / " + a.Threshold + " / " + a.Raw); }
        return s.ToString().TrimEnd();
    }
    // Penghitung kerusakan yang tidak boleh bertambah
    static long Damage(Drive d) { return (d.Reallocated ?? 0) + (d.Pending ?? 0) + (d.Uncorrectable ?? 0) + (d.Reported ?? 0) + (d.MediaErrors ?? 0); }
    // Dibandingkan dengan pemeriksaan sebelumnya. Mengembalikan kabar yang perlu disampaikan.
    public static List<string> Compare(List<Drive> l)
    {
        var news = new List<string>(); var c = Config.Cur;
        foreach (var d in l.Where(x => x.HasSmart && x.Serial != ""))
        {
            string old; c.Drives.TryGetValue(d.Key, out old); var p = (old ?? "").Split('|'); int st; long dm; bool known = p.Length == 2 & int.TryParse(p[0], out st) & long.TryParse(p.Length == 2 ? p[1] : "", out dm); long now = Damage(d);
            if (known && now > dm) { var t = Tr("Error bertambah ") + Num(now - dm) + Tr(" sejak pemeriksaan sebelumnya."); d.Reasons.Insert(0, t); news.Add(d.Model + ": " + t + Tr(" Segera cadangkan data.")); }
            else if (d.Status >= Health.Watch && (!known || (int)d.Status > st)) news.Add(d.Model + ": " + StatusText(d.Status) + ". " + d.Reasons[0]);
            c.Drives[d.Key] = (int)d.Status + "|" + now;
        }
        Config.Save(); return news;
    }
}
