// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

static class GameMode
{
    [DllImport("powrprof")] static extern uint PowerGetActiveScheme(IntPtr k, out IntPtr g);
    [DllImport("powrprof")] static extern uint PowerSetActiveScheme(IntPtr k, ref Guid g);
    [DllImport("kernel32")] static extern IntPtr LocalFree(IntPtr p);
    static readonly Guid HighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    // Pengindeks pencarian, prapemuat aplikasi, dan telemetri: semuanya aman dihentikan sementara
    public static readonly string[] ServiceList = { "WSearch", "SysMain", "DiagTrack" };
    static readonly object gate = new object();

    public static bool Active { get { return Config.Cur.GameActive; } }
    public static Guid Plan() { IntPtr p; if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0) return Guid.Empty; var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); LocalFree(p); return g; }

    public static List<string> Start()
    {
        lock (gate)
        {
            var c = Config.Cur; var r = new List<string>(); if (c.GameActive) return r;
            c.GameActive = true; c.OldPlan = ""; c.StoppedServices.Clear(); Config.Save();
            if (c.GamePower) try
            {
                var old = Plan(); var hp = HighPerf;
                if (old == HighPerf) r.Add("Paket daya sudah High performance.");
                else
                {
                    c.OldPlan = old == Guid.Empty ? "" : old.ToString(); Config.Save();
                    if (old != Guid.Empty && PowerSetActiveScheme(IntPtr.Zero, ref hp) == 0) r.Add("Paket daya: High performance.");
                    else { c.OldPlan = ""; r.Add("Paket daya High performance tidak tersedia di PC ini, dilewati."); }
                }
            }
            catch (Exception e) { r.Add("Paket daya tidak bisa diubah: " + e.Message); }
            if (c.CloseApps.Count > 0)
            {
                int n = 0;
                foreach (var a in c.CloseApps) foreach (var p in Process.GetProcessesByName(a)) using (p) try { if (p.CloseMainWindow()) n++; } catch { }
                r.Add(n > 0 ? n + " aplikasi latar diminta menutup." : "Tidak ada aplikasi pilihan yang sedang terbuka.");
            }
            if (c.GameServices)
            {
                var s = Services.Stop(ServiceList, n => { c.StoppedServices.Add(n); Config.Save(); });
                r.Add(s.Count > 0 ? s.Count + " layanan latar dijeda." : "Tidak ada layanan latar yang perlu dijeda.");
            }
            if (c.GameRam) r.Add(Ram.Clean(true).Text);
            Config.Save(); Log.Write("Mode Game aktif: " + string.Join(" ", r)); return r;
        }
    }
    public static bool Stop()
    {
        lock (gate)
        {
            var c = Config.Cur; if (!c.GameActive) return true; bool ok = true; Guid g;
            // Bila paket daya sudah diganti orangnya sendiri di tengah jalan, pilihan itu dibiarkan
            if (Guid.TryParse(c.OldPlan, out g) && Plan() == HighPerf) ok = PowerSetActiveScheme(IntPtr.Zero, ref g) == 0;
            ok &= Services.Start(c.StoppedServices.Where(s => ServiceList.Contains(s)).ToList());
            c.GameActive = false; c.OldPlan = ""; c.StoppedServices.Clear(); Config.Save(); Log.Write("Mode Game dimatikan" + (ok ? "" : ", sebagian tidak pulih")); return ok;
        }
    }

    public static int[] Pids(string name) { var ps = Process.GetProcessesByName(name); var r = ps.Select(p => p.Id).ToArray(); foreach (var p in ps) p.Dispose(); return r; }
    // Nama game yang sedang berjalan, atau null. Sekalian menaikkan prioritasnya bila diminta.
    public static string Running(bool boost)
    {
        foreach (var g in Config.Cur.Games.ToArray())
        {
            var ps = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(g)); bool any = ps.Length > 0;
            foreach (var p in ps) using (p)
                if (boost) try { if (p.PriorityClass == ProcessPriorityClass.Normal || p.PriorityClass == ProcessPriorityClass.BelowNormal) p.PriorityClass = ProcessPriorityClass.AboveNormal; } catch { } // game dengan anti-cheat menolak: biarkan
            if (any) return Path.GetFileNameWithoutExtension(g);
        }
        return null;
    }
}
