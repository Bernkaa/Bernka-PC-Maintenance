// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Windows 10 tidak memburamkan latar di belakang dock Dynamic Island seperti Windows 11. Di sini sebuah jendela kaca buram diletakkan tepat di bawah dock.
// Jendela dock sendiri tidak diubah: hanya letak dan ukurannya yang dibaca.
static class Kaca
{
    struct Rc { public int L, T, R, B; public int W { get { return R - L; } } public int H { get { return B - T; } } }
    struct Pt { public int X, Y; }
    struct Mi { public int Size; public Rc Mon, Work; public int Flags; }
    struct Accent { public int State, Flags; public uint Color; public int Anim; }
    struct Attr { public int Id; public IntPtr Data; public IntPtr Size; }
    delegate bool Each(IntPtr w, IntPtr l);
    [DllImport("user32")] static extern bool EnumWindows(Each f, IntPtr l);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr w, StringBuilder b, int n);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32")] static extern bool IsZoomed(IntPtr w);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr w, out Rc r);
    [DllImport("user32")] static extern int GetWindowRgnBox(IntPtr w, out Rc r);
    [DllImport("user32")] static extern bool GetCursorPos(out Pt p);
    [DllImport("user32")] static extern IntPtr GetWindow(IntPtr w, int c);
    [DllImport("user32")] static extern IntPtr MonitorFromWindow(IntPtr w, int f);
    [DllImport("user32")] static extern bool GetMonitorInfo(IntPtr m, ref Mi i);
    [DllImport("shcore")] static extern int GetDpiForMonitor(IntPtr m, int t, out int x, out int y);
    [DllImport("user32")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, int f);
    [DllImport("user32")] static extern int SetWindowCompositionAttribute(IntPtr w, ref Attr a);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr w, int a, out int v, int n);

    [DllImport("coremessaging")] static extern int CreateDispatcherQueueController(Dq o, out IntPtr c);
    [DllImport("gdi32")] static extern uint GetPixel(IntPtr dc, int x, int y);
    struct Dq { public int Size, Thread, Apartment; }
    [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopInterop { void CreateDesktopWindowTarget(IntPtr w, bool top, out IntPtr target); }

    // Kelas bawaan Windows untuk menggambar kaca, dipanggil lewat nama supaya tidak butuh pustaka tambahan
    static Type W(string n) { return Type.GetType("Windows.UI.Composition." + n + ", Windows.UI.Composition, ContentType=WindowsRuntime", true); }
    static object Do(object o, string cls, string m, params object[] a) { return W(cls).GetMethods().First(x => x.Name == m && x.GetParameters().Length == a.Length).Invoke(o, a); }
    static void Set(object o, string cls, string p, object v) { W(cls).GetProperty(p).SetValue(o, v, null); }
    static void Set(object o, string cls, string p, float x, float y) { var q = W(cls).GetProperty(p); q.SetValue(o, Activator.CreateInstance(q.PropertyType, x, y), null); }

    static void SetAccent(IntPtr w, int state, uint color) { var a = new Accent { State = state, Color = color }; var p = Marshal.AllocHGlobal(Marshal.SizeOf(a)); try { Marshal.StructureToPtr(a, p, false); var d = new Attr { Id = 19, Data = p, Size = (IntPtr)Marshal.SizeOf(a) }; SetWindowCompositionAttribute(w, ref d); } finally { Marshal.FreeHGlobal(p); } }

    // Jendela polos: potongan akrilik, atau alas putih saat menguji
    class Slab : Form
    {
        readonly Color c; public Slab(Color x) { c = x; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x20 | 0x80 | 0x8 | 0x8000000; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; } base.WndProc(ref m); }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(c); }
        public void Put(IntPtr after, int x, int y, int w, int h) { SetWindowPos(Handle, after, x, y, w, h, 0x10 | 0x40 | 0x200); if (!Visible) { Visible = true; SetWindowPos(Handle, after, x, y, w, h, 0x10 | 0x40 | 0x200); } }
    }
    class Pane : Form
    {
        public int X, Y; public string Shape = ""; public bool On; public double Op; public IntPtr Last; object target, sprite, round; public readonly List<Slab> Cuts = new List<Slab>();
        public Pane() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; }
        // Tidak bisa diklik, tidak mengambil fokus, dan tidak muncul di Alt+Tab
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x20 | 0x80 | 0x8 | 0x8000000 | 0x200000; return c; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84) { m.Result = (IntPtr)(-1); return; } base.WndProc(ref m); }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void Dispose(bool d) { foreach (var c in Cuts) c.Dispose(); base.Dispose(d); }
        public void Glass(object comp)
        {
            SetAccent(Handle, 5, 0);
            IntPtr t; ((IDesktopInterop)comp).CreateDesktopWindowTarget(Handle, false, out t); try { target = Marshal.GetObjectForIUnknown(t); } finally { Marshal.Release(t); }
            sprite = Do(comp, "Compositor", "CreateSpriteVisual"); Set(sprite, "SpriteVisual", "Brush", Do(comp, "Compositor", "CreateHostBackdropBrush")); round = Do(comp, "Compositor", "CreateRoundedRectangleGeometry"); Set(sprite, "Visual", "Clip", Do(comp, "Compositor", "CreateGeometricClip", round)); Fade(0); Set(target, "CompositionTarget", "Root", sprite);
        }
        public void Fade(double o) { Op = Math.Max(0, Math.Min(1, o)); if (sprite != null) Set(sprite, "Visual", "Opacity", (float)Op); }
        public void Cut(int w, int h, float x, float y, float cw, float ch, float r) { Set(sprite, "Visual", "Size", w, h); Set(round, "CompositionRoundedRectangleGeometry", "Offset", x, y); Set(round, "CompositionRoundedRectangleGeometry", "Size", cw, ch); Set(round, "CompositionRoundedRectangleGeometry", "CornerRadius", r, r); }
    }
    static Thread th; static volatile bool stop, dead; static volatile string shape = "notch"; static volatile bool full; public static volatile int Shown; public static volatile int Mode;   // cara yang dipakai: 5 = kaca seperti Windows 11, 4 = akrilik Windows 10, 0 = tidak didukung
    public static bool Running { get { return th != null && th.IsAlive; } }
    static bool Transparency()
    {
        try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { var v = k == null ? null : k.GetValue("EnableTransparency"); return !(v is int) || (int)v != 0; } } catch { return true; }
    }

    // Dipanggil berkala. Kaca hanya dibutuhkan di Windows 10; Windows 11 memburamkan dock sendiri.
    public static void Want(bool on) { if (!on) { dead = false; if (th != null) Stop(); } else if (!dead && !Running) Start(); }
    public static bool Unsupported { get { return dead; } }
    public static void Start() { if (Running) return; stop = false; th = new Thread(Loop) { IsBackground = true, Name = "kaca" }; th.SetApartmentState(ApartmentState.STA); th.Start(); }
    public static void Stop() { stop = true; var t = th; if (t != null) t.Join(3000); th = null; }

    static void Loop()
    {
        try { SetThreadDpiAwarenessContext((IntPtr)(-4)); } catch (EntryPointNotFoundException) { }
        var panes = new Dictionary<IntPtr, Pane>(); object comp = null; double last = Perf.Clock, test = -1; Slab alas = null; Mode = 5; double slow = -10, seen = 0; bool clear = true; var bars = new List<IntPtr>();
        try
        {
            while (!stop)
            {
                double now = Perf.Clock, dt = now - last; last = now; bool near = false, busy = false;
                if (now - slow > .5) { slow = now; bars = Bars(); clear = Transparency(); Shape(); foreach (var k in panes.Keys.Where(k => !bars.Contains(k)).ToList()) { panes[k].Dispose(); panes.Remove(k); } }
                Pt c; GetCursorPos(out c); int n = 0;
                foreach (var b in bars)
                {
                    Rc w, g; if (!GetWindowRect(b, out w)) continue; var mon = MonitorFromWindow(b, 2); var mi = new Mi { Size = Marshal.SizeOf(typeof(Mi)) }; GetMonitorInfo(mon, ref mi); int dx, dy; if (GetDpiForMonitor(mon, 0, out dx, out dy) != 0) dx = 96; double s = dx / 96.0;
                    bool inside = c.X >= w.L - 40 && c.X < w.R + 40 && c.Y >= w.T - 40 && c.Y < w.B + 40; near |= inside; var r = w; int kind = GetWindowRgnBox(b, out g); if (kind > 1 && g.W > 0) r = new Rc { L = w.L + g.L, T = w.T + g.T, R = w.L + g.R, B = w.T + g.B };
                    // Saat dock bersembunyi, jendelanya tinggal garis tipis di tepi layar
                    bool show = clear && IsWindowVisible(b) && Math.Min(r.W, r.H) >= 24 * s; if (show && !inside && Covered(mi.Mon)) show = now - seen < .45; else if (show) seen = now;
                    Pane p; if (!panes.TryGetValue(b, out p)) { if (!show) continue; if (comp == null && Mode == 5) { IntPtr q; CreateDispatcherQueueController(new Dq { Size = 12, Thread = 2, Apartment = 0 }, out q); comp = Activator.CreateInstance(W("Compositor")); } p = new Pane(); if (Mode == 5) p.Glass(comp); panes[b] = p; }
                    if (show)
                    {
                        Put(p, b, r, mi.Mon, s); n++; if (p.Op < 1) { p.Fade(Mode == 5 ? p.Op + dt / .15 : 1); busy = true; }
                        // Sebagian PC menggambar kaca sebagai kotak hitam. Diuji sekali dengan alas putih kecil di bawah dock: bila tidak tembus, dicoba cara berikutnya.
                        if (test < 0) { alas = new Slab(Color.White); test = now; } if (test > 0) { alas.Put(p.Last, r.L + r.W / 2 - 30, r.T + 2, 60, Math.Max(8, r.H - 4)); if (now - test > .7) { bool ok = Light(r.L + r.W / 2, r.T + 5) > 45; alas.Dispose(); alas = null; test = 0; if (!ok) { Log.Write("Kaca dock cara " + Mode + " tidak tembus pandang di PC ini"); foreach (var z in panes.Values) z.Dispose(); panes.Clear(); Mode = Mode == 5 ? 4 : 0; if (Mode == 0) { dead = true; return; } test = -1; busy = true; break; } } }
                    }
                    else if (p.On) { if (p.Op > 0 && Mode == 5) { p.Fade(p.Op - dt / .1); busy = true; } else { p.On = false; p.Fade(0); p.Hide(); foreach (var z in p.Cuts) z.Hide(); } }
                }
                Shown = n; Application.DoEvents(); Thread.Sleep(bars.Count == 0 ? 500 : near || busy ? 15 : 60);
            }
        }
        catch (Exception e) { dead = true; Log.Write("Kaca dock: " + e); }
        finally { Shown = 0; if (alas != null) alas.Dispose(); foreach (var p in panes.Values) p.Dispose(); }
    }
    static int Light(int x, int y) { using (var g = Graphics.FromHwnd(IntPtr.Zero)) { var dc = g.GetHdc(); try { return Enumerable.Range(-6, 13).Sum(i => { uint c = GetPixel(dc, x + i, y); return (int)((c & 255) + (c >> 8 & 255) + (c >> 16 & 255)) / 3; }) / 13; } finally { g.ReleaseHdc(dc); } } }
    static List<IntPtr> Bars()
    {
        var l = new List<IntPtr>(); var b = new StringBuilder(64); EnumWindows((w, x) => { b.Length = 0; GetClassName(w, b, 64); if (b.ToString() == "PixelPerchBar") l.Add(w); return true; }, IntPtr.Zero); return l;
    }
    // Ada jendela penuh di layar ini, yang membuat dock bersembunyi
    static bool Covered(Rc m)
    {
        bool yes = false; var b = new StringBuilder(64); EnumWindows((w, x) =>
        {
            if (!IsWindowVisible(w) || !IsZoomed(w)) { if (IsWindowVisible(w)) { b.Length = 0; GetClassName(w, b, 64); var k = b.ToString(); if (k == "WorkerW" || k == "Progman") return false; } return true; }
            Rc r; int cloak; if (DwmGetWindowAttribute(w, 14, out cloak, 4) == 0 && cloak != 0 || !GetWindowRect(w, out r)) return true; int cx = (r.L + r.R) / 2, cy = (r.T + r.B) / 2; if (cx >= m.L && cx < m.R && cy >= m.T && cy < m.B) { yes = true; return false; } return true;
        }, IntPtr.Zero); return yes;
    }
    static void Shape() { var t = PixelPerch.DockShape; shape = t.Key; full = t.Value; }

    static void Put(Pane p, IntPtr bar, Rc r, Rc mon, double s)
    {
        // Sisi layar tempat dock menempel: 0 bawah, 1 atas, 2 kiri, 3 kanan
        int[] gap = { mon.B - r.B, r.T - mon.T, r.L - mon.L, mon.R - r.R }; int side = r.W >= r.H ? (gap[0] <= gap[1] ? 0 : 1) : gap[2] <= gap[3] ? 2 : 3; bool flat = full && Math.Max(r.W, r.H) >= (side < 2 ? mon.W : mon.H) - 2, notch = shape == "notch" && !flat;
        var key = r.W + "x" + r.H + "|" + side + notch + flat + s; bool moved = !p.On || p.X != r.L || p.Y != r.T || p.Shape != key;
        if (Mode == 4)
        {
            bool ada = p.Cuts.Any(c => GetWindow(bar, 2) == c.Handle); if (!moved && ada && p.Shape == key) return; var l = flat ? new List<Rectangle> { new Rectangle(0, 0, r.W, r.H) } : Rows(r.W, r.H, side, notch, 14 * s, notch ? Math.Round(10 * s) : 0);
            while (p.Cuts.Count < l.Count) { var c = new Slab(Color.Black); SetAccent(c.Handle, 4, 0x01000000); p.Cuts.Add(c); } for (int k = 0; k < p.Cuts.Count; k++) if (k < l.Count) p.Cuts[k].Put(bar, r.L + l[k].X, r.T + l[k].Y, l[k].Width, l[k].Height); else p.Cuts[k].Hide(); p.Last = p.Cuts[0].Handle; p.X = r.L; p.Y = r.T; p.Shape = key; p.On = true; return;
        }
        p.Last = p.Handle;
        if (p.Shape != key)
        {
            // Badan dock diperpanjang melewati sisi layar tempatnya menempel, jadi hanya sudut yang menghadap ke dalam yang membulat. Ditarik 1 piksel supaya tertutup tepi halus dock.
            float rad = flat ? 0 : (float)(14 * s), sh = notch ? (float)Math.Round(10 * s) : 0, i = flat ? 0 : 1, x = i, y = i, w = r.W - 2 * i, h = r.H - 2 * i, more = notch ? rad + 1 : 0; if (side < 2) { x += sh; w -= 2 * sh; h += more; if (side == 1) y -= more; } else { y += sh; h -= 2 * sh; w += more; if (side == 2) x -= more; }
            p.Cut(r.W, r.H, x, y, w, h, rad); p.Shape = key;
        }
        bool under = GetWindow(bar, 2) == p.Handle; if (!moved && under) return; SetWindowPos(p.Handle, bar, r.L, r.T, r.W, r.H, 0x10 | 0x40 | 0x200); p.X = r.L; p.Y = r.T; if (!p.On) { p.On = true; p.Visible = true; SetWindowPos(p.Handle, bar, r.L, r.T, r.W, r.H, 0x10 | 0x40 | 0x200); }
    }
    // Akrilik Windows 10 selalu kotak, jadi lengkung sudut dock disusun dari beberapa lembar bertumpuk: makin ke depan makin tinggi dan sempit. Tiap lembar menutup hampir seluruh dock, jadi sambungannya hanya ada di dekat sudut.
    static List<Rectangle> Rows(int w, int h, int side, bool notch, double rad, double sh)
    {
        int W = side < 2 ? w : h, H = side < 2 ? h : w; var l = new List<int[]>(); foreach (var f in new[] { 1, .5, .25, .07 }) { int y = Math.Max(1, (int)Math.Round(rad * f)); double d = rad - y; l.Add(new[] { y, notch ? H : H - y, (int)Math.Ceiling(sh + rad - Math.Sqrt(Math.Max(0, rad * rad - d * d))) + 1 }); }
        return l.Where(x => x[1] > x[0] && W > 2 * x[2]).Select(x => { int a = x[0], b = x[1]; if (side == 1 || side == 2) { a = H - x[1]; b = H - x[0]; } return side < 2 ? new Rectangle(x[2], a, W - 2 * x[2], b - a) : new Rectangle(a, x[2], b - a, W - 2 * x[2]); }).ToList();
    }
}
