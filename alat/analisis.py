#!/usr/bin/env python3
# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
"""Menganalisis laporan dari menu Performa.

  python3 alat/analisis.py laporan1.json Bernka-log-xxx.zip ...   ringkasan gabungan per versi
  python3 alat/analisis.py --issue event.json                     dipakai GitHub Actions: tulis komentar.md dan label.txt

Isi laporan berasal dari orang lain, jadi semuanya dianggap data: diperiksa jenis dan panjangnya, tidak pernah dijalankan.
"""
import json, math, os, re, sys, zipfile
from collections import defaultdict
from statistics import median

BATAS = 2 << 20


def angka(d, k, lo=-1e12, hi=1e12):
    v = d.get(k) if isinstance(d, dict) else None
    return max(lo, min(hi, v)) if isinstance(v, (int, float)) and not isinstance(v, bool) and math.isfinite(v) else 0


def teks(v, n=80):
    """Teks aman untuk Markdown: tanpa mention, tautan, HTML, atau baris baru."""
    s = re.sub(r"[^\w .,:;/()+\-%]", " ", str(v if v is not None else ""), flags=re.UNICODE)
    return re.sub(r"\s+", " ", re.sub(r"(?i)https?:|www\.", " ", s)).strip()[:n]


def daftar(d, k, n=20):
    v = d.get(k) if isinstance(d, dict) else None
    return [x for x in v if isinstance(x, dict)][:n] if isinstance(v, list) else []


def kamus(d, k):
    v = d.get(k) if isinstance(d, dict) else None
    return v if isinstance(v, dict) else {}


def versi(s):
    m = re.fullmatch(r"v?(\d{1,4})\.(\d{1,4})\.(\d{1,4})", str(s or "").strip())
    return tuple(map(int, m.groups())) if m else None


def f(v, d=0):
    return f"{v:.{d}f}".replace(".", ",")


def ambil(body):
    """Mengambil laporan JSON dari isi issue. None bila tidak ada atau rusak."""
    for m in re.finditer(r"```(?:json)?\s*\n(.*?)```", body or "", re.S):
        t = m.group(1).strip()
        if t.startswith("{") and len(t) < BATAS:
            try:
                d = json.loads(t)
                if isinstance(d, dict) and d.get("skema") == 1:
                    return d
            except (ValueError, RecursionError):
                pass
    return None


def periksa(r, terbaru=None):
    """Aturan analisis. Mengembalikan daftar (tingkat, label, judul, tindak lanjut). Tingkat 1 = paling mendesak."""
    h = []
    k, diri = kamus(r, "keandalan"), kamus(kamus(r, "keandalan"), "diri")
    n = int(angka(k, "berhenti_mendadak", 0))
    if n:
        saat = ", ".join(teks(x, 30) for x in (k.get("saat_berhenti") or [])[:5]) if isinstance(k.get("saat_berhenti"), list) else ""
        h.append((1, "keandalan", f"Aplikasi berhenti mendadak {n} kali" + (f" saat {saat}" if saat else ""), "Cari galat `crash` di bawah. Bila kosong, minta file log lengkap."))
    for g in daftar(k, "galat", 8):
        crash = g.get("di") == "crash"
        h.append((1 if crash else 2, "error", f"{teks(g.get('jenis'), 50)} di {teks(g.get('di'), 40)}, {int(angka(g, 'n', 0))} kali (versi {teks(g.get('versi'), 12)})", f"Pesan: {teks(g.get('pesan'), 160)}. Jejak: {teks(g.get('jejak'), 200)}"))
    for o in daftar(k, "kerja"):
        t, g = angka(o, "n", 0), angka(o, "gagal", 0)
        if t and g and (g / t >= .05 or g >= 3):
            h.append((2, "fitur-gagal", f"Fitur {teks(o.get('nama'), 40)} gagal {int(g)} dari {int(t)} kali", "Cocokkan dengan galat bernama sama."))
    rinci = [x for x in daftar(k, "macet_rinci", 5) if x.get("versi") == r.get("versi")]
    if rinci:
        x = max(rinci, key=lambda v: angka(v, "ms")); kead = teks(x.get("keadaan"), 30)
        sebab = "Kehabisan giliran prosesor." if kead.startswith("Ready") else f"Menunggu ({kead})." if kead else "Penyebabnya tidak tercatat."
        h.append((3, "performa", f"Tampilan macet di versi ini, terlama {f(angka(x, 'ms') / 1000, 1)} detik saat {teks(x.get('sedang') or x.get('langkah') or 'tidak diketahui', 30)}", sebab))
    elif "macet_rinci" not in k and angka(k, "macet", 0) >= 3:
        h.append((3, "performa", f"Tampilan macet {int(angka(k, 'macet'))} kali, terlama {f(angka(k, 'macet_maks_ms') / 1000, 1)} detik", "Pindahkan pekerjaan yang berat ke latar."))
    if angka(diri, "cpu_median") > 2:
        h.append((3, "performa", f"Aplikasi memakai prosesor {f(angka(diri, 'cpu_median'), 1)}% (target di bawah 2%)", "Periksa pekerjaan berkala."))
    if angka(diri, "ram_mb_median") > 200:
        h.append((3, "performa", f"Aplikasi memakai RAM {f(angka(diri, 'ram_mb_median'))} MB (target di bawah 200 MB)", "Periksa gambar dan daftar yang tidak dilepas."))
    if angka(diri, "sampel") >= 6 and angka(diri, "handle_maks") > max(1500, 2 * angka(diri, "handle_awal")):
        h.append((2, "performa", f"Handle naik dari {int(angka(diri, 'handle_awal'))} ke {int(angka(diri, 'handle_maks'))}, kemungkinan bocor", "Cari objek yang tidak ditutup."))
    for g in daftar(r, "game", 10):
        nama, v = teks(g.get("game"), 40), g.get("hasil")
        if v == "lebih_buruk":
            h.append((1, "mode-game", f"{nama}: Mode Game menurunkan FPS {f(abs(angka(g, 'selisih_fps')), 1)}%", "Minta dicoba dengan opsi Mode Game dimatikan satu per satu."))
        elif v == "lebih_baik":
            h.append((4, "mode-game", f"{nama}: Mode Game menaikkan FPS {f(angka(g, 'selisih_fps'), 1)}%", "Catat sebagai bukti manfaat."))
        elif v == "sama":
            h.append((4, "mode-game", f"{nama}: Mode Game tidak mengubah FPS", "Wajar bila PC tidak kekurangan RAM atau dibatasi kartu grafis."))
        a, b = angka(kamus(g, "tanpa"), "sendat_per_menit"), angka(kamus(g, "dengan"), "sendat_per_menit")
        if g.get("cara") == "satu_sesi" and b >= a + 5 and b >= a * 1.5:
            h.append((2, "mode-game", f"{nama}: sendatan naik dari {f(a, 1)} ke {f(b, 1)} per menit dengan Mode Game", "Bandingkan dengan prioritas game dan jeda layanan dimatikan."))
        if v in ("sama", "lebih_baik") and angka(g, "selisih_low1") <= -5:
            h.append((2, "mode-game", f"{nama}: rata-rata FPS baik, tetapi 1% low turun {f(abs(angka(g, 'selisih_low1')), 1)}%", "Di versi sebelum 1.2.5, curigai pembersihan RAM saat mulai."))
    for d in daftar(kamus(r, "pc"), "drive", 8):
        if d.get("status") == "Tidak diketahui" and d.get("bus") in ("SATA", "NVMe", "RAID", "ATA"):
            h.append((3, "drive", f"Kondisi {teks(d.get('model'), 50)} ({teks(d.get('bus'), 10)}) tidak terbaca", "Minta isi tombol Rincian, tanpa nomor seri."))
        elif d.get("status") in ("Berisiko rusak", "Perlu diawasi"):
            h.append((4, "drive", f"{teks(d.get('model'), 50)}: {teks(d.get('status'), 20)}", "Bandingkan dengan CrystalDiskInfo untuk memastikan angkanya benar."))
    a, b = versi(r.get("versi")), versi(terbaru)
    if a and b and a < b:
        h.append((3, "versi-lama", f"Memakai versi {'.'.join(map(str, a))}, terbaru {'.'.join(map(str, b))}", "Minta memperbarui dulu, lalu cek apakah masalahnya masih ada."))
    return sorted(h, key=lambda x: x[0])


TINGKAT = {1: "Mendesak", 2: "Penting", 3: "Perlu dicek", 4: "Catatan"}


def komentar(r, terbaru):
    if r is None:
        return ("<!-- analisis-bernka -->\nTerima kasih sudah menulis. Laporan aplikasinya belum terbaca, jadi masukan ini akan dibaca manual.\n\n"
                "Kalau masalahnya soal error atau performa, buka menu **Pengaturan > Laporan > Kirim masukan** di aplikasi, klik **Salin dan buka GitHub**, lalu tempel hasilnya di kolom **Laporan aplikasi** dengan mengedit issue ini."), ["perlu-laporan"]
    h, k, pc = periksa(r, terbaru), kamus(r, "keandalan"), kamus(r, "pc")
    gpu = ", ".join(teks(x, 50) for x in pc.get("gpu")[:2]) if isinstance(pc.get("gpu"), list) else ""
    o = ["<!-- analisis-bernka -->", "Terima kasih, laporannya sudah terbaca. Ini hasil pemeriksaan otomatis; keputusan akhirnya tetap dari pengembang.", "",
         f"**PC:** versi {teks(r.get('versi'), 12)}, Windows {teks(r.get('windows'), 40)}, {teks(pc.get('prosesor'), 60)}, RAM {int(angka(pc, 'ram_gb', 0, 4096))} GB, {gpu}",
         f"**{int(angka(k, 'hari'))} hari terakhir:** {f(angka(k, 'jam_jalan'), 1)} jam berjalan, {int(angka(k, 'sesi'))} kali dibuka", ""]
    if h:
        o += ["| Tingkat | Temuan | Tindak lanjut |", "| --- | --- | --- |"] + [f"| {TINGKAT[t]} | {j} | {x} |" for t, _, j, x in h[:15]]
    else:
        o += ["Tidak ada tanda masalah di laporan ini."]
    g = [x for x in daftar(r, "game", 10) if kamus(x, "tanpa") or kamus(x, "dengan")]
    if g:
        o += ["", "| Game | Tanpa Mode Game | Dengan Mode Game | Selisih |", "| --- | --- | --- | --- |"]
        for x in g:
            s = [f"{f(angka(kamus(x, y), 'fps'))} FPS, 1% low {f(angka(kamus(x, y), 'low1'))} ({int(angka(kamus(x, y), 'sesi'))} sesi)" if kamus(x, y) else "-" for y in ("tanpa", "dengan")]
            o.append(f"| {teks(x.get('game'), 40)} | {s[0]} | {s[1]} | {f(angka(x, 'selisih_fps'), 1) + '%' if x.get('selisih_fps') is not None else '-'} |")
    if any(t == 1 and l in ("keandalan", "error") for t, l, _, _ in h):
        o += ["", "Boleh lampirkan juga file dari tombol **Simpan file log**? Isinya sudah disamarkan, tetapi silakan dibaca dulu sebelum dikirim."]
    return "\n".join(o), sorted({x[1] for x in h if x[0] <= 3})


def baca(p):
    if p.endswith(".zip"):
        with zipfile.ZipFile(p) as z:
            i = z.getinfo("laporan.json")
            if i.file_size > BATAS:
                raise ValueError("laporan terlalu besar")
            return json.loads(z.read(i))
    if os.path.getsize(p) > BATAS:
        raise ValueError("laporan terlalu besar")
    return json.load(open(p, encoding="utf-8-sig"))


def gabung(rs):
    v = defaultdict(list)
    for r in rs:
        v[teks(r.get("versi"), 12)].append(r)
    o = ["| Versi | Laporan | Jam berjalan | Berhenti mendadak per 100 jam | Fitur gagal | Prosesor median | RAM median |", "| --- | --- | --- | --- | --- | --- | --- |"]
    for ver in sorted(v, key=lambda x: versi(x) or (0,)):
        k = [kamus(r, "keandalan") for r in v[ver]]
        jam, mati = sum(angka(x, "jam_jalan", 0) for x in k), sum(angka(x, "berhenti_mendadak", 0) for x in k)
        ker = [y for x in k for y in daftar(x, "kerja")]
        n, g = sum(angka(y, "n", 0) for y in ker), sum(angka(y, "gagal", 0) for y in ker)
        d = [kamus(x, "diri") for x in k if kamus(x, "diri")]
        o.append(f"| {ver} | {len(k)} | {f(jam, 1)} | {f(mati / jam * 100, 2) if jam else '-'} | {f(g / n * 100, 1) + '%' if n else '-'} | {f(median(angka(x, 'cpu_median') for x in d), 2) + '%' if d else '-'} | {f(median(angka(x, 'ram_mb_median') for x in d)) + ' MB' if d else '-'} |")
    e = defaultdict(lambda: [0, 0])
    for r in rs:
        for g in daftar(kamus(r, "keandalan"), "galat", 8):
            x = e[(teks(g.get("di"), 40), teks(g.get("jenis"), 50), teks(g.get("jejak"), 120))]
            x[0] += 1; x[1] += int(angka(g, "n", 0))
    if e:
        o += ["", "| Error tersering | Jejak | PC terdampak | Total |", "| --- | --- | --- | --- |"] + [f"| {j} di {d} | {t} | {a} | {b} |" for (d, j, t), (a, b) in sorted(e.items(), key=lambda x: (-x[1][0], -x[1][1]))[:10]]
    s = [angka(g, "selisih_fps") for r in rs for g in daftar(r, "game", 10) if g.get("hasil") in ("sama", "lebih_baik", "lebih_buruk", "belum_pasti")]
    if s:
        o += ["", f"**Mode Game:** {len(s)} perbandingan, median selisih FPS {f(median(s), 1)}%, terburuk {f(min(s), 1)}%, terbaik {f(max(s), 1)}%."]
    return "\n".join(o)


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "--issue":
        ev = json.load(open(sys.argv[2], encoding="utf-8"))
        t, l = komentar(ambil((ev.get("issue") or {}).get("body")), os.environ.get("TERBARU"))
        open("komentar.md", "w", encoding="utf-8").write(t); open("label.txt", "w").write("\n".join(l))
    elif len(sys.argv) > 1:
        rs = []
        for p in sys.argv[1:]:
            try:
                r = baca(p)
                if not isinstance(r, dict) or r.get("skema") != 1:
                    raise ValueError("bukan laporan skema 1")
                rs.append(r)
            except Exception as x:
                print(f"Dilewati {p}: {x}", file=sys.stderr)
        print(gabung(rs) if rs else "Tidak ada laporan yang bisa dibaca.")
    else:
        print(__doc__)
