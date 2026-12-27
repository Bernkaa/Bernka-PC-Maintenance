// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Linq;

// Membandingkan dengan dan tanpa Mode Game di dalam satu sesi bermain, tanpa langkah apa pun dari pengguna.
// Urutannya A B B A diulang tiga kali (A = Mode Game jalan, B = dijeda), supaya perubahan adegan game yang perlahan saling meniadakan.
class Banding
{
    public const string Plan = "ABBAABBAABBA";
    public static double Segment = 20, Tail = 2, Settle = 10, AwaySeconds = 60, MaxSeconds = 1500;
    readonly Func<double> clock; readonly Func<FrameStats> stats; readonly Action reset; readonly Func<bool, bool> pause; readonly List<FrameStats> done = new List<FrameStats>();
    double begun, until, start, away = -1; bool measuring; int retry;
    public bool Paused { get; private set; }
    public bool Ended { get; private set; }
    public int Part { get { return Math.Min(done.Count + 1, Plan.Length); } }
    public Banding(Func<double> clock, Func<FrameStats> stats, Action reset, Func<bool, bool> pause) { this.clock = clock; this.stats = stats; this.reset = reset; this.pause = pause; begun = clock(); until = begun; }

    // Dipanggil berkala selama game berjalan. focus = game sedang di layar depan.
    public void Step(bool focus)
    {
        if (Ended) return; double now = clock(); if (now - begun > MaxSeconds) { End(); return; }
        if (!focus)
        {
            // Pindah jendela membuat FPS tidak wajar: bagian ini diulang nanti, dan Mode Game tidak dibiarkan terjeda lama
            measuring = false; if (away < 0) away = now; if (Paused && now - away > AwaySeconds) Set(false); return;
        }
        if (away >= 0) { away = -1; until = now + Settle; }
        bool want = Plan[done.Count] == 'B'; if (want != Paused) { measuring = false; if (!Set(want)) { End(); return; } until = clock() + Settle; return; }
        if (!measuring) { if (now >= until) { reset(); start = now; measuring = true; } return; }
        if (now - start < Segment + Tail) return;   // catatan frame dari Windows datang terlambat 1 sampai 2 detik
        var s = stats(); measuring = false; until = now;
        // Frame yang bolong berarti layar muat, atau game yang tidak terbaca (Vulkan, OpenGL)
        if (s == null || s.Frames < 60 || s.Seconds < Segment * .7) { if (++retry >= 4) End(); return; }
        done.Add(s); if (done.Count == Plan.Length) { End(); return; }
        if (Plan[done.Count] == Plan[done.Count - 1]) { reset(); start = now; measuring = true; }
    }
    bool Set(bool p) { bool ok = pause(p); Paused = p; return ok; }
    public void End() { if (Ended) return; Ended = true; if (Paused) Set(false); }

    // Tiap pasangan berisi dua bagian bersebelahan. Bagian terakhir yang belum berpasangan dibuang.
    public Dictionary<string, object> Result()
    {
        int n = done.Count / 2; if (n < 2) return null; var on = new List<FrameStats>(); var off = new List<FrameStats>(); for (int i = 0; i < n * 2; i++) (Plan[i] == 'A' ? on : off).Add(done[i]);
        var f = new double[n]; var l = new double[n]; for (int i = 0; i < n; i++) { var a = done[i * 2]; var b = done[i * 2 + 1]; if (Plan[i * 2] == 'B') { var t = a; a = b; b = t; } f[i] = Math.Round((a.Fps / b.Fps - 1) * 100, 2); l[i] = Math.Round((a.Low1 / b.Low1 - 1) * 100, 2); }
        return Perf.R("dengan", Side(on), "tanpa", Side(off), "pasangan", f, "pasangan_low1", l);
    }
    static Dictionary<string, object> Side(List<FrameStats> l) { return Perf.R("fps", Math.Round(l.Average(x => x.Fps), 1), "low1", Math.Round(l.Average(x => x.Low1), 1), "sendat_per_menit", Math.Round(l.Sum(x => x.Stutters) / l.Sum(x => x.Seconds) * 60, 2)); }

    // Batas t dua sisi 95%, supaya naik turunnya adegan game tidak disangka pengaruh Mode Game
    static readonly double[] T95 = { 0, 12.71, 4.30, 3.18, 2.78, 2.57, 2.45, 2.36, 2.31, 2.26, 2.23, 2.20 };
    public static string Verdict(double[] p, out double mean)
    {
        mean = p.Length == 0 ? 0 : p.Average(); if (p.Length < 4) return "kurang_data"; double m = mean, half = Math.Sqrt(p.Sum(x => (x - m) * (x - m)) / (p.Length - 1) / p.Length) * T95[Math.Min(p.Length - 1, T95.Length - 1)];
        if (Math.Abs(m) >= 3 && Math.Abs(m) - half > 0) return m > 0 ? "lebih_baik" : "lebih_buruk"; return Math.Abs(m) + half <= 5 ? "sama" : "belum_pasti";
    }
}
