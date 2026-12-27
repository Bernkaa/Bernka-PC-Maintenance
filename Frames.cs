// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using static Bahasa;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

class FrameStats { public int Frames, Stutters; public double Seconds, Fps, Low1, Median; }

// Kumpulan jarak antar-frame. Tidak menyentuh Windows, jadi bisa diuji dengan angka contoh.
class FrameSeries
{
    readonly int[] h = new int[10001]; long last; double sum; int n;   // keranjang 0,1 ms sampai 1 detik
    public int Count { get { return n; } }
    public void Add(long ticks, double perMs)
    {
        if (last != 0 && ticks > last) { double ms = (ticks - last) / perMs; if (ms <= 1000) { h[(int)(ms * 10)]++; sum += ms; n++; } }   // jeda di atas 1 detik = layar muat atau game diminimalkan
        last = ticks;
    }
    double At(double q) { long want = (long)Math.Ceiling(n * q), c = 0; for (int i = 0; i < h.Length; i++) { c += h[i]; if (c >= want) return (i + 0.5) / 10; } return 1000; }
    public FrameStats Stats()
    {
        if (n < 2) return null; double med = At(0.5), lim = Math.Max(50, med * 3); int st = 0; for (int i = (int)(lim * 10); i < h.Length; i++) st += h[i];
        return new FrameStats { Frames = n, Seconds = sum / 1000, Fps = 1000 * n / sum, Median = med, Low1 = 1000 / At(0.99), Stutters = st };
    }
}

// Mendengarkan catatan kejadian Windows (ETW) secara langsung. Tidak menyentuh proses mana pun.
abstract class Etw : IDisposable
{
    delegate void Callback(IntPtr rec);
    [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern int StartTrace(out ulong h, string name, IntPtr props);
    [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern int ControlTrace(ulong h, string name, IntPtr props, int code);
    [DllImport("advapi32")] static extern int EnableTraceEx2(ulong h, ref Guid id, int code, byte level, ulong any, ulong all, int timeout, IntPtr param);
    [DllImport("advapi32", CharSet = CharSet.Unicode, SetLastError = true)] static extern ulong OpenTrace(IntPtr log);
    [DllImport("advapi32")] static extern int ProcessTrace(ulong[] h, int n, IntPtr a, IntPtr b);
    [DllImport("advapi32")] static extern int CloseTrace(ulong h);
    readonly string Name; readonly int buffers; ulong session, reader = ulong.MaxValue; Callback cb; IntPtr logName; Thread th;
    protected Etw(string name, int buffers) { Name = name; this.buffers = buffers; }
    protected abstract void OnEvent(int pid, int id, int ver, long time, IntPtr data, int len);

    IntPtr Props()
    {
        var b = Marshal.AllocHGlobal(1024); for (int i = 0; i < 1024; i += 4) Marshal.WriteInt32(b, i, 0);
        Marshal.WriteInt32(b, 0, 1024); Marshal.WriteInt32(b, 40, 1); Marshal.WriteInt32(b, 44, 0x20000);   // jam QPC, WNODE_FLAG_TRACED_GUID
        Marshal.WriteInt32(b, 48, 64); Marshal.WriteInt32(b, 52, 4); Marshal.WriteInt32(b, 56, buffers); Marshal.WriteInt32(b, 64, 0x100); Marshal.WriteInt32(b, 68, 1); Marshal.WriteInt32(b, 116, 120); return b;   // waktu nyata, kirim tiap detik
    }
    void StopNamed() { var p = Props(); try { ControlTrace(0, Name, p, 1); } finally { Marshal.FreeHGlobal(p); } }
    protected void Enable(Guid id, ulong keyword, params ushort[] events)
    {
        // Minta hanya kejadian "frame ditampilkan" supaya bebannya sangat kecil
        var ids = Marshal.AllocHGlobal(4 + events.Length * 2); var desc = Marshal.AllocHGlobal(16); var par = Marshal.AllocHGlobal(48);
        try
        {
            Marshal.WriteInt16(ids, 0, 1); Marshal.WriteInt16(ids, 2, (short)events.Length); for (int i = 0; i < events.Length; i++) Marshal.WriteInt16(ids, 4 + i * 2, (short)events[i]);
            Marshal.WriteInt64(desc, 0, ids.ToInt64()); Marshal.WriteInt32(desc, 8, 4 + events.Length * 2); Marshal.WriteInt32(desc, 12, unchecked((int)0x80000200));
            for (int i = 0; i < 48; i += 4) Marshal.WriteInt32(par, i, 0); Marshal.WriteInt32(par, 0, 2); Marshal.WriteInt64(par, 32, desc.ToInt64()); Marshal.WriteInt32(par, 40, 1);
            int e = EnableTraceEx2(session, ref id, 1, 5, keyword, 0, 0, par); if (e != 0) Log.Write(Name + " " + id + Tr(": kode ") + e);
        }
        finally { Marshal.FreeHGlobal(ids); Marshal.FreeHGlobal(desc); Marshal.FreeHGlobal(par); }
    }
    protected void Begin(Action enable)
    {
        if (!Environment.Is64BitProcess) throw new NotSupportedException(Tr("Butuh Windows 64-bit."));
        var p = Props(); int e; try { e = StartTrace(out session, Name, p); if (e == 183) { StopNamed(); Marshal.FreeHGlobal(p); p = Props(); e = StartTrace(out session, Name, p); } } finally { Marshal.FreeHGlobal(p); }
        if (e != 0) throw new Exception(Tr("Pencatat frame tidak bisa dimulai (kode ") + e + ").");
        enable();
        cb = Raw; logName = Marshal.StringToHGlobalUni(Name); var lf = Marshal.AllocHGlobal(448);
        try
        {
            for (int i = 0; i < 448; i += 4) Marshal.WriteInt32(lf, i, 0); Marshal.WriteInt64(lf, 8, logName.ToInt64()); Marshal.WriteInt32(lf, 28, 0x100 | 0x10000000 | 0x1000); Marshal.WriteInt64(lf, 424, Marshal.GetFunctionPointerForDelegate(cb).ToInt64());
            reader = OpenTrace(lf);
        }
        finally { Marshal.FreeHGlobal(lf); }
        if (reader == ulong.MaxValue) { int x = Marshal.GetLastWin32Error(); StopNamed(); throw new Exception(Tr("Pencatat frame tidak bisa dibaca (kode ") + x + ")."); }
        th = new Thread(() => { try { ProcessTrace(new[] { reader }, 1, IntPtr.Zero, IntPtr.Zero); } catch { } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start();
    }
    void Raw(IntPtr r) { try { OnEvent(Marshal.ReadInt32(r, 12), (ushort)Marshal.ReadInt16(r, 40), Marshal.ReadByte(r, 42), Marshal.ReadInt64(r, 16), Marshal.ReadIntPtr(r, 96), (ushort)Marshal.ReadInt16(r, 86)); } catch { } }
    public void Dispose() { StopNamed(); if (reader != ulong.MaxValue) CloseTrace(reader); reader = ulong.MaxValue; if (th != null) th.Join(5000); if (logName != IntPtr.Zero) Marshal.FreeHGlobal(logName); logName = IntPtr.Zero; GC.KeepAlive(cb); }
}

// Mengukur FPS setiap kali sebuah program menampilkan frame lewat DirectX 9 sampai 12.
// Tidak menyentuh atau menyuntikkan apa pun ke proses game. Game Vulkan dan OpenGL tidak tercatat di sini.
class FrameMeter : Etw
{
    static readonly Guid Dxgi = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"), D3d9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    [DllImport("kernel32")] static extern bool QueryPerformanceFrequency(out long f);
    readonly double perMs; readonly object gate = new object(); volatile HashSet<int> pids = new HashSet<int>(); Dictionary<long, FrameSeries> chains = new Dictionary<long, FrameSeries>();
    // Windows mengirim catatannya terlambat sampai beberapa detik. Frame dari sebelum pengukuran dimulai tidak boleh ikut terhitung.
    [DllImport("kernel32")] static extern bool QueryPerformanceCounter(out long t); long since; static long Now { get { long t; QueryPerformanceCounter(out t); return t; } }
    public int[] Pids { set { if (pids.SetEquals(value)) return; lock (gate) since = Now; pids = new HashSet<int>(value); } }
    public FrameMeter() : base("BernkaPC-Frame", 32) { long f; QueryPerformanceFrequency(out f); perMs = f / 1000.0; Begin(() => { Enable(Dxgi, 0, 42, 55); Enable(D3d9, 0, 1); }); }
    protected override void OnEvent(int pid, int id, int ver, long t, IntPtr data, int len)
    {
        if (!pids.Contains(pid) || id != 42 && id != 55 && id != 1) return; long chain = 0; if (len >= 8 && data != IntPtr.Zero) chain = Marshal.ReadInt64(data); chain ^= (long)pid << 48;
        lock (gate) { FrameSeries s; if (t < since) return; if (!chains.TryGetValue(chain, out s)) { if (chains.Count >= 16) return; chains[chain] = s = new FrameSeries(); } s.Add(t, perMs); }
    }
    public void Reset() { lock (gate) { since = Now; chains = new Dictionary<long, FrameSeries>(); } }
    // Game bisa punya beberapa permukaan gambar (misalnya overlay). Yang dipakai adalah yang paling banyak frame-nya.
    public FrameStats Stats() { lock (gate) { var s = chains.Values.OrderByDescending(x => x.Count).FirstOrDefault(); return s == null ? null : s.Stats(); } }
}
