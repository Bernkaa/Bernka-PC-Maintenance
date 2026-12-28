using static Bahasa;
// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Halaman Naikkan FPS: setelan grafis per game, lalu hal di PC ini yang menahan FPS atau pemuatan gambar
class GameGrafis { public UeGame U; public string Hasil = "", Saran = ""; public bool GpuFull, VramFull, Ditolak; }
partial class Main_
{
    Panel bList; Label bInfo; bool bBusy; static readonly string[] bLevel = { "", "seimbang", "tertinggi" };
    void BoostPage(Panel p) { bInfo = Ui.Lbl(p, Tr("Mencari yang menahan FPS di PC ini..."), 33, 76, 760, 22, 10, false, Ui.Muted); bList = Ui.Scroll(p, 32, 108, 784, 552); }

    void LoadBoost()
    {
        if (bBusy) return; bBusy = true; Bg(() =>
        {
            var log = Perf.Read(60); var g = Unreal.All().Select(u =>
            {
                double gpu, vram; Perf.LastUse(log, u.G.Name, out gpu, out vram); var a = Perf.ByLevel(log, u.G.Name, ""); var b = Perf.ByLevel(log, u.G.Name, u.Level); var x = new GameGrafis { U = u, GpuFull = gpu >= 92, VramFull = vram >= 92, Ditolak = Unreal.Rejected(u) };
                if (Edisi.Toko && !x.Ditolak) x.Hasil = u.Level == "" ? Tr("Pilih tingkat, lalu bandingkan FPS di dalam game sebelum dan sesudahnya.") : Tr("Tingkat ini aktif. Pilih Asli untuk mengembalikannya.");
                else x.Hasil = x.Ditolak ? Tr("Game ini mengembalikan setelannya sendiri. Turunkan Shadow, Effects, dan Post Processing dari menu grafis di dalam game.")
                    : u.Level == "" ? (a.Sessions > 0 ? Tr("Sekarang rata-rata ") + Fmt(a.Fps) + " FPS. " : "") + Tr("Pilih tingkat, lalu mainkan seperti biasa. Hasilnya dibandingkan otomatis.")
                    : b.Sessions == 0 ? (a.Sessions > 0 ? Tr("Sebelumnya ") + Fmt(a.Fps) + " FPS. " : "") + Tr("Mainkan sekitar 7 menit untuk melihat hasilnya.")
                    : a.Sessions == 0 ? Tr("Sekarang rata-rata ") + Fmt(b.Fps) + Tr(" FPS. Setelan asli belum pernah diukur.") : Tr("Setelan asli ") + Fmt(a.Fps) + Tr(" FPS, sekarang ") + Fmt(b.Fps) + " FPS (" + (b.Fps >= a.Fps ? "+" : "") + Fmt((b.Fps / a.Fps - 1) * 100) + "%)."; return x;
            }).ToList(); return new KeyValuePair<List<GameGrafis>, List<Temuan>>(g, Diagnosa.Semua());
        }, r => { bBusy = false; ShowBoost(r.Key, r.Value); }, x => { bBusy = false; bInfo.Text = x.Message; Log.Write("Naikkan FPS: " + x); });
    }
    public void ShowBoost(List<GameGrafis> gs, List<Temuan> ts)
    {
        foreach (Control c in bList.Controls.Cast<Control>().ToArray()) c.Dispose(); int y = 0; bInfo.Text = Tr("Mode Game menjaga kelancaran. FPS yang lebih tinggi datang dari dua hal di bawah ini.");
        Ui.Lbl(bList, Tr("Ringankan grafis game"), 2, y, 740, 26, 11.5, true); y += 32;
        if (gs.Count == 0) { var c = Ui.CardAt(bList, 0, y, 760, 92); Ui.Lbl(c, Tr("Belum ada game yang bisa diatur dari sini"), 24, 16, 700, 24, 10.5, true); Ui.Lbl(c, Tr("Yang didukung adalah game Unreal Engine 4 dan 5 yang sudah pernah dibuka. Untuk game lain, turunkan Shadow dan Effects di menu grafisnya."), 24, 42, 712, 38, 9.5, false, Ui.Muted); y += 104; }
        foreach (var x in gs)
        {
            var g = x; var c = Ui.CardAt(bList, 0, y, 760, 104); Ui.Lbl(c, g.U.G.Name, 24, 18, 330, 28, 13, true).AutoEllipsis = true; Ui.Lbl(c, g.Hasil, 24, 58, 712, 38, 9.5, false, g.Ditolak ? Ui.Warn : Ui.Muted);
            Ui.Choice(c, 740, 16, new[] { Tr("Asli"), Tr("Seimbang"), Tr("FPS tertinggi") }, Array.IndexOf(bLevel, g.U.Level), n => SetBoost(g, bLevel[n])); y += 116;
        }
        if (gs.Count > 0) { Ui.Lbl(bList, Tr("Menurunkan bayangan, efek, dan jarak pandang, lalu menyamakan batas FPS dengan monitor. Tingkat tertinggi juga mematikan VSync. Cache shader tidak dihapus, tetapi game bisa menyusun sebagian shader baru saat pertama dibuka setelah diubah."), 2, y, 740, 54, 9.5, false, Ui.Muted); y += 64; }
        Ui.Lbl(bList, Tr("Penahan di PC ini"), 2, y, 740, 26, 11.5, true); y += 32;
        if (ts.Count == 0) { var c = Ui.CardAt(bList, 0, y, 760, 64); Ui.Lbl(c, Tr("Tidak ada penahan yang ditemukan."), 24, 20, 700, 24, 10); y += 76; }
        foreach (var x in ts)
        {
            var t = x; int w = t.Tombol == "" ? 712 : 520; var c = Ui.CardAt(bList, 0, y, 760, 104); Ui.Lbl(c, t.Judul, 24, 14, w, 24, 10.5, true).AutoEllipsis = true; Ui.Lbl(c, t.Isi, 24, 40, w, 56, 9.5, false, Ui.Muted);
            if (t.Tombol != "") Ui.Button(c, t.Tombol, 560, 32, 180, () => { try { t.Aksi(); } catch (Exception e) { Ui.Info(this, e.Message); } if (t.Id == "dvr" || t.Id == "beban") LoadBoost(); }, false, 40); y += 116;
        }
    }
    void SetBoost(GameGrafis g, string level)
    {
        if (bBusy || level == g.U.Level) return; bBusy = true; Bg(() => { Unreal.Apply(g.U, level, Diagnosa.Hz, g.GpuFull, g.VramFull); return 0; }, _ => { bBusy = false; LoadBoost(); }, x => { bBusy = false; Ui.Info(this, x.Message); LoadBoost(); });
    }
}
