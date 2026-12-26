// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
// Program gambar DirectX 11 kecil dengan kecepatan yang diketahui, untuk menguji akurasi pengukur FPS
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[ComImport, Guid("310d36a0-d2e7-4c0a-aa04-6a9d23b8886a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISwapChain { void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent(); void GetDevice(); [PreserveSig] int Present(int sync, int flags); }

static class Dx
{
    [StructLayout(LayoutKind.Sequential)] struct Desc { public int Width, Height, RateNum, RateDen, Format, Scan, Scaling, Samples, Quality, Usage, Buffers; public IntPtr Window; public int Windowed, Effect, Flags; }
    [DllImport("d3d11")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr a, int type, IntPtr sw, int flags, IntPtr lv, int n, int sdk, ref Desc d, out ISwapChain s, out IntPtr dev, out int level, out IntPtr ctx);
    public static double Extra;   // tambahan ms per frame, untuk meniru PC yang lebih lambat
    // Menampilkan frame setiap ms milidetik; tiap 2 detik ada satu frame yang sengaja telat 150 ms. Mengembalikan jumlah frame.
    public static int Run(double seconds, double ms, Action tick, out double elapsed)
    {
        using (var f = new Form { Width = 320, Height = 240, Text = "Uji frame" })
        {
            f.Show(); var d = new Desc { Width = 300, Height = 200, Format = 28, Samples = 1, Usage = 0x20, Buffers = 1, Window = f.Handle, Windowed = 1 }; ISwapChain s; IntPtr dev, ctx; int lv, h = D3D11CreateDeviceAndSwapChain(IntPtr.Zero, 5, IntPtr.Zero, 0, IntPtr.Zero, 0, 7, ref d, out s, out dev, out lv, out ctx); if (h != 0) throw new Exception("D3D11: 0x" + h.ToString("X"));
            var w = Stopwatch.StartNew(); double next = 0, slow = 2000, tk = 0; int n = 0;
            while (w.Elapsed.TotalSeconds < seconds)
            {
                while (w.Elapsed.TotalMilliseconds < next) { if (next - w.Elapsed.TotalMilliseconds > 3) Thread.Sleep(1); else Thread.SpinWait(50); } s.Present(0, 0); n++; double t = w.Elapsed.TotalMilliseconds; next = Math.Max(next + ms + Extra, t - ms); if (t > slow) { slow += 2000; next = t + 150; } if (t > tk) { tk += 250; Application.DoEvents(); if (tick != null) tick(); }
            }
            elapsed = w.Elapsed.TotalSeconds; Marshal.ReleaseComObject(s); Marshal.Release(dev); Marshal.Release(ctx); return n;
        }
    }
}
