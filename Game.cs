// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

static class GameMode
{
    [DllImport("powrprof")] static extern uint PowerGetActiveScheme(IntPtr k, out IntPtr g);
    [DllImport("powrprof")] static extern uint PowerSetActiveScheme(IntPtr k, ref Guid g);
    [DllImport("kernel32")] static extern IntPtr LocalFree(IntPtr p);
    static readonly Guid HighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    // Pengindeks pencarian, prapemuat aplikasi, dan telemetri: semuanya aman dihentikan sementara
    public static readonly string[] ServiceList = { "WSearch", "SysMain", "DiagTrack" };
    // SysMain menyiapkan aplikasi di RAM sebelum dibuka. Di hard disk, menghentikannya membuat aplikasi lain lambat dibuka, jadi hanya dijeda di SSD.
    // Begitu juga bila ada game di hard disk: justru di sana prapemuatnya paling berguna.
    public static IEnumerable<string> ToPause { get { bool ssd = Cleaner.IsSsd() == true && !GameList.Active().Select(x => Muat.RootOf(x)).Where(x => x != null).Select(x => x.Substring(0, 2).ToUpperInvariant()).Distinct().Any(x => Cleaner.IsSsd(x) == false); return ServiceList.Where(s => s != "SysMain" || ssd); } }
    static readonly object gate = new object();

    // Layanan seperti pengindeks bisa butuh belasan detik untuk berhenti. Mode Game tidak menunggunya; yang perlu kepastian memanggil Settle.
    static List<Thread> stopping = new List<Thread>(); public static void Settle() { foreach (var t in stopping) t.Join(35000); stopping = new List<Thread>(); }
    // Paket daya bawaan pabrik yang sudah menjaga inti tetap siap, dan prosesor yang justru butuh inti diparkir saat bermain (dua kepingan, satu ber-V-Cache)
    static readonly Guid RyzenBalanced = new Guid("9897998c-92de-4669-853f-b7cd3ecb2790");
    static bool? parks; static bool NeedsParking { get { if (parks == null) try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) parks = System.Text.RegularExpressions.Regex.IsMatch(Convert.ToString(k.GetValue("ProcessorNameString")), @"\b(79[05]0|99[05]0)X3D"); } catch { parks = false; } return parks.Value; } }
    // Game yang terukur lebih lambat dengan Mode Game: hanya penyiapan file yang dijalankan
    static volatile bool light; public static bool Light { get { return light; } } static bool IsLight(string game) { return game != null && Config.Cur.Ringan.Contains(game); }
    // Di prosesor 4 thread atau kurang, game berprioritas tinggi bisa menghabiskan giliran Steam, suara, dan aplikasi lain
    public static bool CanBoost { get { return Config.Cur.GamePriority && Environment.ProcessorCount > 4; } }
    public static bool Active { get { return Config.Cur.GameActive; } }
    static readonly HashSet<int> boosted = new HashSet<int>(); static volatile bool paused;
    public static bool Paused { get { return paused; } }
    // Ada sesuatu yang berubah saat Mode Game menyala, jadi ada yang bisa dibandingkan
    public static bool CanPause { get { var c = Config.Cur; return c.GameActive && !light && (c.OldPlan != "" || c.StoppedServices.Count > 0 || CanBoost || c.GameQuiet); } }
    // Menjeda sementara untuk pengukuran. Catatan keadaan asli tetap tersimpan, jadi Stop tetap bisa memulihkan semuanya.
    public static bool Pause(bool on)
    {
        lock (gate)
        {
            var c = Config.Cur; if (!c.GameActive) { paused = false; return !on; } if (paused == on) return true; bool ok = true; Guid old; Settle();
            if (Guid.TryParse(c.OldPlan, out old)) { var hp = HighPerf; var now = Plan(); if (on && now == hp) ok = PowerSetActiveScheme(IntPtr.Zero, ref old) == 0; else if (!on && now == old) ok = PowerSetActiveScheme(IntPtr.Zero, ref hp) == 0; }
            if (on) ok &= Services.Start(c.StoppedServices.Where(s => ServiceList.Contains(s)).ToList()); else foreach (var t in Services.StopAll(c.StoppedServices.Where(s => ServiceList.Contains(s)).ToList())) t.Join(35000);
            if (c.GamePriority) lock (boosted) foreach (var id in boosted) try { using (var p = Process.GetProcessById(id)) if (p.PriorityClass == (on ? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.Normal)) p.PriorityClass = on ? ProcessPriorityClass.Normal : ProcessPriorityClass.AboveNormal; } catch { }
            if (on) Tenang.Restore(); else if (c.GameQuiet) Tenang.Lower(GameList.Running().SelectMany(x => x.Value).ToList()); paused = on; return ok;
        }
    }
    public static Guid Plan() { IntPtr p; if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) return Guid.Empty; var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); LocalFree(p); return g; }

    public static List<string> Start()
    {
        lock (gate)
        {
            var c = Config.Cur; var r = new List<string>(); if (c.GameActive) return r;
            c.GameActive = true; c.OldPlan = ""; c.StoppedServices.Clear(); Config.Save(); var jalan = GameList.Running(); var game = jalan.Keys.FirstOrDefault(); light = paused = IsLight(game);
            if (light) r.Add(game + Tr(" terukur lebih lambat dengan Mode Game, jadi hanya filenya yang disiapkan."));
            if (c.GamePower && !light) try
            {
                var old = Plan(); var hp = HighPerf;
                if (old == HighPerf) r.Add(Tr("Paket daya sudah High performance."));
                else if (old == RyzenBalanced) r.Add(Tr("Paket daya Ryzen Balanced sudah tepat, dibiarkan."));
                else if (NeedsParking) r.Add(Tr("Paket daya dibiarkan, karena prosesor ini mengatur intinya sendiri untuk game."));
                else
                {
                    c.OldPlan = old == Guid.Empty ? "" : old.ToString(); Config.Save();
                    if (old != Guid.Empty && PowerSetActiveScheme(IntPtr.Zero, ref hp) == 0) r.Add(Tr("Paket daya: High performance."));
                    else { c.OldPlan = ""; r.Add(Tr("Paket daya High performance tidak tersedia di PC ini, dilewati.")); }
                }
            }
            catch (Exception e) { r.Add(Tr("Paket daya tidak bisa diubah: ") + e.Message); }
            if (c.CloseApps.Count > 0)
            {
                int n = 0;
                foreach (var a in c.CloseApps) foreach (var p in Process.GetProcessesByName(a)) using (p) try { if (p.CloseMainWindow()) n++; } catch { }
                r.Add(n > 0 ? Jml(n, " aplikasi latar diminta menutup.") : Tr("Tidak ada aplikasi pilihan yang sedang terbuka."));
            }
            if (c.GameServices && !light)
            {
                // Dicatat dulu, baru dihentikan, supaya tetap bisa dipulihkan bila aplikasi mati mendadak
                var s = ToPause.Where(Services.CanPause).ToList(); if (s.Count > 0) { c.StoppedServices.AddRange(s); Config.Save(); stopping = Services.StopAll(s); }
                r.Add(s.Count > 0 ? Jml(s.Count, " layanan latar dijeda.") : Tr("Tidak ada layanan latar yang perlu dijeda."));
            }
            if (c.GamePriority && !CanBoost && !light) r.Add(Tr("Prioritas game dibiarkan normal karena prosesor hanya ") + Environment.ProcessorCount + Tr(" thread."));
            if (c.GameQuiet && !light) { int n = Tenang.Lower(jalan.SelectMany(x => x.Value).ToList()); if (n > 0) r.Add(Jml(n, " aplikasi latar mengalah.")); }
            // Cache Windows dipakai ulang sendiri saat dibutuhkan, jadi hanya dilepas bila RAM kosong hampir habis
            if (c.GameRam && !light) { var m = Ram.Read(); if (m.Free < m.Total / 20) r.Add(Ram.Light().Text); else r.Add(Tr("RAM masih lega, cache dibiarkan.")); }
            Config.Save(); Log.Write("Mode Game aktif: " + string.Join(" ", r)); return r;
        }
    }
    public static bool Stop()
    {
        lock (gate)
        {
            paused = light = false; var c = Config.Cur; if (!c.GameActive) return true; bool ok = true; Guid g;
            // Bila paket daya sudah diganti orangnya sendiri di tengah jalan, pilihan itu dibiarkan
            if (Guid.TryParse(c.OldPlan, out g) && Plan() == HighPerf) ok = PowerSetActiveScheme(IntPtr.Zero, ref g) == 0;
            Tenang.Restore(); Settle(); ok &= Services.Start(c.StoppedServices.Where(s => ServiceList.Contains(s)).ToList());
            c.GameActive = false; c.OldPlan = ""; c.StoppedServices.Clear(); Config.Save(); Log.Write("Mode Game dimatikan" + (ok ? "" : ", sebagian tidak pulih")); return ok;
        }
    }

    // Nama game yang sedang berjalan, atau null, beserta nomor prosesnya. Sekalian menaikkan prioritasnya bila diminta.
    public static string Running(bool boost, out int[] pids)
    {
        var g = GameList.Running().FirstOrDefault(); pids = g.Key == null ? new int[0] : g.Value.ToArray();
        lock (boosted)
        {
            if (!boost) { foreach (var id in boosted) try { using (var p = Process.GetProcessById(id)) if (p.PriorityClass == ProcessPriorityClass.AboveNormal) p.PriorityClass = ProcessPriorityClass.Normal; } catch { } boosted.Clear(); }
            boosted.IntersectWith(pids);
        }
        if (Active && g.Key != null && IsLight(g.Key) != light) { bool l = IsLight(g.Key); if (l != paused) Pause(l); light = l; }
        // Aplikasi yang baru dibuka ikut mengalah. Game sendiri selalu dikecualikan.
        if (Active && !paused && Config.Cur.GameQuiet && g.Key != null && Perf.Clock - quietAt > 10) { quietAt = Perf.Clock; lock (gate) if (Active && !paused) { Unlower(pids); Tenang.Lower(pids); } }
        if (boost && !paused) foreach (var id in pids) try { using (var p = Process.GetProcessById(id)) if (p.PriorityClass == ProcessPriorityClass.Normal || p.PriorityClass == ProcessPriorityClass.BelowNormal) { p.PriorityClass = ProcessPriorityClass.AboveNormal; lock (boosted) boosted.Add(id); } } catch { } // game dengan anti-cheat menolak: biarkan
        return g.Key;
    }
    static double quietAt;
    // Bila game sudah berjalan sebelum dikenali, prioritasnya mungkin sempat ikut diturunkan
    static void Unlower(int[] pids) { foreach (var id in pids) try { using (var p = Process.GetProcessById(id)) if (p.PriorityClass == ProcessPriorityClass.BelowNormal) p.PriorityClass = ProcessPriorityClass.Normal; } catch { } }
    public static string Running(bool boost) { int[] p; return Running(boost, out p); }
}
