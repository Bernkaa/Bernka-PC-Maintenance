# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
import copy, json, os, subprocess, sys, tempfile
D = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(D, "..", "alat")); import analisis as a
r = json.load(open(os.path.join(D, "laporan", "contoh.json"), encoding="utf-8"))
isi = lambda x: "### Laporan aplikasi\n\n```json\n" + json.dumps(x) + "\n```\n"
assert a.ambil(isi(r)) == r and a.ambil("kosong") is None and a.ambil("```json\n{rusak\n```") is None and a.ambil(isi({"skema": 2})) is None
t, l = a.komentar(r, "v9.0.0"); assert l == ["drive", "error", "fitur-gagal", "keandalan", "mode-game", "versi-lama"], l
assert "menurunkan FPS 6,2%" in t and "berhenti mendadak 1 kali saat perawatan_wu" in t and t.index("Mendesak") < t.index("Perlu dicek"), t
assert "perlu-laporan" in a.komentar(None, None)[1]
b = {"skema": 1, "versi": "1.2.1"}; assert a.komentar(b, "v1.2.1")[1] == [] and "Tidak ada tanda masalah" in a.komentar(b, None)[0]
m = copy.deepcopy(r); m["keandalan"]["macet_rinci"] = [{"versi": m["versi"], "ms": 22389, "sedang": "mode_game_nyala", "keadaan": "Ready"}, {"versi": "0.1", "ms": 99000}]
m["game"] = [{"game": "X", "tanpa": {"fps": 56.8, "sendat_per_menit": 12.6}, "dengan": {"fps": 56.2, "sendat_per_menit": 23.3}, "hasil": "sama", "cara": "satu_sesi"}]
t = a.komentar(m, None)[0]; assert "terlama 22,4 detik saat mode\\_game\\_nyala" in t or "terlama 22,4 detik saat mode_game_nyala" in t, t
assert "Kehabisan giliran prosesor" in t and "sendatan naik dari 12,6 ke 23,3" in t, t
# Isi jahat atau jenis data yang salah tidak boleh lolos ke komentar atau membuat skrip gagal
j = copy.deepcopy(r); j["keandalan"]["galat"][0].update(pesan="@semua <img src=x> [klik](http://jahat.test) | `x`\n# judul", di="$(rm -rf /)"); t = a.komentar(j, None)[0]
assert not any(x in t for x in ("@semua", "<img", "http", "](", "$(", "\n# judul")), t
for x in ([], "x", None, 5, True, {"diri": [], "galat": "x", "kerja": [1, None], "berhenti_mendadak": "9"}):
    for k in ("keandalan", "pc", "game", "versi", "windows"): z = copy.deepcopy(r); z[k] = x; a.komentar(z, "v1.0.0"); a.gabung([z])
assert "Infinity" not in a.komentar(json.loads('{"skema":1,"keandalan":{"jam_jalan":Infinity,"diri":{"cpu_median":NaN}}}'), None)[0]
g = a.gabung([r, r]); assert "| 1.2.1 | 2 |" in g and "median selisih FPS" in g, g
with tempfile.TemporaryDirectory() as d:
    p = os.path.join(d, "e.json"); json.dump({"issue": {"body": isi(r)}}, open(p, "w")); subprocess.run([sys.executable, a.__file__, "--issue", p], cwd=d, check=True, env={**os.environ, "TERBARU": "v1.2.1"}); assert "versi-lama" not in open(os.path.join(d, "label.txt")).read() and open(os.path.join(d, "komentar.md"), encoding="utf-8").read().startswith("<!--")
print("Analisis laporan: LULUS")
