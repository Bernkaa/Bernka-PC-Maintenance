// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Saat bermain, aplikasi latar diberi giliran prosesor setelah game. Aplikasinya tetap berjalan, hanya mengalah ketika prosesor penuh.
static class Tenang
{
    // Tidak disentuh: bagian Windows, suara, obrolan dan perekam, driver grafis, anti-cheat, Steam, dan aplikasi ini
    static readonly Regex keep = new Regex(@"^(idle|system|registry|csrss|winlogon|dwm|explorer|ctfmon|audiodg|fontdrvhost|sihost|taskhostw|svchost|services|lsass|smss|wininit|conhost|dllhost|runtimebroker|taskmgr|shellexperiencehost|startmenuexperiencehost|textinputhost|applicationframehost|lockapp|logonui|consent|bernka|pixelperch|discord|teamspeak|ts3client|mumble|guilded|obs|streamlabs|xsplit|medal|nv|amd|radeon|rtss|msiafterburner|igfx|intel|steam|eac|easyanticheat|be(service|daisy)|battleye|vgc|vgtray|faceit|ace|sguard|epic|riot|battle\.net|agent|upc|uplay|ubisoft|ea(desktop|background|launcher)|origin|gog|galaxy|rockstar|hoyo|launcher)", RegexOptions.IgnoreCase);
    static readonly object gate = new object();
    [DllImport("ntdll")] static extern int NtQueryInformationProcess(IntPtr h, int cls, IntPtr[] b, int len, out int got);
    static int Parent(Process p) { var b = new IntPtr[6]; int got; return NtQueryInformationProcess(p.Handle, 0, b, IntPtr.Size * 6, out got) == 0 ? b[5].ToInt32() : 0; }
    static string Key(Process p) { return p.Id + ":" + p.StartTime.ToFileTimeUtc(); }
    public static int Count { get { return Config.Cur.Lowered.Count; } }

    // Dipanggil berkala, supaya aplikasi yang baru dibuka ikut mengalah
    public static int Lower(ICollection<int> game)
    {
        lock (gate)
        {
            var c = Config.Cur; int sesi, me; using (var p = Process.GetCurrentProcess()) { sesi = p.SessionId; me = p.Id; } int fg = Ram.ForegroundPid(), n = 0; var list = new HashSet<string>(c.Lowered); var alive = new HashSet<string>();
            foreach (var p in Process.GetProcesses()) using (p) try
            {
                if (p.Id <= 4 || p.SessionId != sesi) continue; if (list.Count > 0 && list.Contains(Key(p))) { alive.Add(Key(p)); continue; }
                if (p.Id == me || p.Id == fg || game.Contains(p.Id) || keep.IsMatch(p.ProcessName)) continue; var now = p.PriorityClass;
                // Aplikasi yang dibuka oleh aplikasi yang sedang mengalah ikut mewarisi prioritasnya, jadi ikut dicatat untuk dipulihkan
                if (now == ProcessPriorityClass.BelowNormal && list.Count > 0) { var par = Parent(p) + ":"; if (list.Any(x => x.StartsWith(par))) alive.Add(Key(p)); continue; }
                if (now != ProcessPriorityClass.Normal) continue;
                var k = Key(p); p.PriorityClass = ProcessPriorityClass.BelowNormal; alive.Add(k); n++;
            }
            catch { }   // proses yang menolak atau sudah selesai
            if (n > 0 || alive.Count != c.Lowered.Count) { c.Lowered = alive.ToList(); Config.Save(); } return alive.Count;
        }
    }
    // Nomor proses bisa dipakai ulang, jadi waktu mulainya ikut dicocokkan
    public static void Restore()
    {
        lock (gate)
        {
            var c = Config.Cur; if (c.Lowered.Count == 0) return;
            foreach (var k in c.Lowered) try { using (var p = Process.GetProcessById(int.Parse(k.Split(':')[0]))) if (Key(p) == k && p.PriorityClass == ProcessPriorityClass.BelowNormal) p.PriorityClass = ProcessPriorityClass.Normal; } catch { }
            c.Lowered = new List<string>(); Config.Save();
        }
    }
}

// Pemakaian kartu grafis oleh sebuah game, dari penghitung bawaan Windows (sama dengan Task Manager)
class GpuMeter : IDisposable
{
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhOpenQuery(string s, IntPtr u, out IntPtr q);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounter(IntPtr q, string path, IntPtr u, out IntPtr c);
    [DllImport("pdh")] static extern int PdhCollectQueryData(IntPtr q);
    [DllImport("pdh", CharSet = CharSet.Unicode)] static extern int PdhGetFormattedCounterArray(IntPtr c, int fmt, ref int size, out int count, IntPtr buf);
    [DllImport("pdh")] static extern int PdhCloseQuery(IntPtr q);
    IntPtr q; readonly List<IntPtr> use = new List<IntPtr>(), mem = new List<IntPtr>(); public readonly List<double> Use = new List<double>(), Mem = new List<double>();
    public GpuMeter(int[] pids, string extra = null)
    {
        if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) { q = IntPtr.Zero; return; } IntPtr c; if (extra != null && PdhAddEnglishCounter(q, extra, IntPtr.Zero, out c) == 0) use.Add(c);
        foreach (var p in pids.Take(4)) { if (PdhAddEnglishCounter(q, @"\GPU Engine(pid_" + p + @"_*)\Utilization Percentage", IntPtr.Zero, out c) == 0) use.Add(c); if (PdhAddEnglishCounter(q, @"\GPU Process Memory(pid_" + p + @"_*)\Dedicated Usage", IntPtr.Zero, out c) == 0) mem.Add(c); } PdhCollectQueryData(q);
    }
    static List<double> Read(IntPtr c)
    {
        var r = new List<double>(); int size = 0, n; if (PdhGetFormattedCounterArray(c, 0x200, ref size, out n, IntPtr.Zero) != unchecked((int)0x800007D2) || size <= 0) return r;
        var b = Marshal.AllocHGlobal(size); try { if (PdhGetFormattedCounterArray(c, 0x200, ref size, out n, b) == 0) for (int i = 0; i < n; i++) { int st = Marshal.ReadInt32(b, i * 24 + 8); if (st == 0 || st == 1) r.Add(BitConverter.Int64BitsToDouble(Marshal.ReadInt64(b, i * 24 + 16))); } } finally { Marshal.FreeHGlobal(b); } return r;
    }
    public void Sample()
    {
        if (q == IntPtr.Zero || PdhCollectQueryData(q) != 0) return; var u = use.SelectMany(Read).ToList(); if (u.Count > 0) Use.Add(Math.Min(100, u.Max())); var m = mem.SelectMany(Read).ToList(); if (m.Count > 0) Mem.Add(m.Sum());
    }
    public void Dispose() { if (q != IntPtr.Zero) PdhCloseQuery(q); q = IntPtr.Zero; }
    // Memori kartu grafis terbesar di PC ini, atau 0
    public static long TotalMemory()
    {
        long best = 0; try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}")) foreach (var n in k.GetSubKeyNames().Where(x => x.Length == 4)) try { using (var s = k.OpenSubKey(n)) { var v = s.GetValue("HardwareInformation.qwMemorySize"); if (v is long) best = Math.Max(best, (long)v); } } catch { } } catch { } return best;
    }
    // Apa yang menahan FPS, dan apa yang bisa dilakukan. Angka negatif berarti tidak terbaca.
    public static string Advice(double gpu, double cpu, double vram, int cap)
    {
        if (vram >= 92) return Tr("Memori kartu grafis hampir penuh (") + (int)vram + Tr("%). Turunkan kualitas tekstur supaya gambar lebih cepat muncul.");
        if (cap > 0 && gpu < 90) return Tr("FPS tertahan di ") + cap + Tr(". Matikan VSync atau naikkan batas FPS di pengaturan game."); if (gpu < 0) return "";
        if (gpu >= 92) return Tr("Kartu grafis bekerja penuh (") + (int)gpu + Tr("%). Turunkan resolusi, bayangan, atau efek di game untuk menaikkan FPS.");
        if (cpu >= 85) return Tr("Prosesor penuh (") + (int)cpu + Tr("%). Tutup aplikasi lain, atau turunkan jarak pandang dan jumlah objek di game.");
        if (gpu < 75) return Tr("Kartu grafis baru terpakai ") + (int)gpu + Tr("%. FPS tertahan prosesor atau batas FPS di game."); return "";
    }
}
