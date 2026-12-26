#!/usr/bin/env python3
# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
"""Mencatat jumlah unduhan installer ke UNDUHAN.md sebelum file versi lama dihapus, karena GitHub ikut menghapus angkanya.

catat-unduhan.py           catat dan simpan ke repo
catat-unduhan.py --lihat   tampilkan hasilnya saja
"""
import base64, datetime, json, os, re, subprocess, sys, time
R = os.environ.get('GITHUB_REPOSITORY', 'Bernkaa/Bernka-PC-Maintenance'); CABANG = os.environ.get('CABANG', 'main'); FILE = 'UNDUHAN.md'

def gh(*a, isi=None):
    return subprocess.run(['gh', 'api', *a], input=isi, capture_output=True, text=True)

def gabung(lama, rilis):
    """Kunci = id file. Angka tidak pernah turun, dan file yang sudah dihapus tetap tersimpan."""
    d = {k: dict(v) for k, v in lama.items()}
    for r in rilis:
        if r.get('draft'): continue
        for a in r['assets']:
            if not a['name'].endswith('-Setup.exe'): continue
            k = str(a['id']); d[k] = {'versi': r['tag_name'].lstrip('v'), 'unduhan': max(a['download_count'], d.get(k, {}).get('unduhan', 0))}
    return d

def baca(teks):
    m = re.search(r'<!-- data (.*?) -->', teks, re.S)
    if teks.strip() and not m: raise SystemExit(f'::error::Data di {FILE} tidak terbaca, pencatatan dibatalkan supaya angka lama tidak tertimpa.')
    return json.loads(m[1]) if m else {}

def tulis(d, hari):
    v = {}
    for x in d.values(): v[x['versi']] = v.get(x['versi'], 0) + x['unduhan']
    urut = sorted(v, key=lambda s: [int(n) for n in re.findall(r'\d+', s)], reverse=True)
    return '\n'.join(['# Jumlah unduhan', '', f'Total installer: **{sum(v.values())}** sejak versi 1.3.0. Terakhir dicatat {hari}.', '',
        '| Versi | Unduhan |', '| --- | --- |', *(f'| {s} | {v[s]} |' for s in urut), '',
        'Dicatat otomatis setiap rilis baru, sebelum file versi lama dihapus. Angka versi terbaru di sini adalah angka saat terakhir dicatat. Versi sebelum 1.3.0 tidak tercatat.', '',
        'Ini jumlah unduhan, bukan jumlah pengguna: pembaruan dari dalam aplikasi ikut terhitung.', '', f'<!-- data {json.dumps(d, sort_keys=True)} -->', ''])

def utama():
    for coba in range(4):
        p = gh('--paginate', '--slurp', f'repos/{R}/releases?per_page=100')
        if p.returncode: raise SystemExit(f'::error::Daftar rilis gagal dibaca: {p.stderr.strip()}')
        rilis = [r for hal in json.loads(p.stdout) for r in hal]
        q = gh(f'repos/{R}/contents/{FILE}?ref={CABANG}'); sha = None; teks = ''
        if q.returncode == 0: j = json.loads(q.stdout); sha = j['sha']; teks = base64.b64decode(j['content']).decode()
        elif 'HTTP 404' not in q.stderr: raise SystemExit(f'::error::{FILE} gagal dibaca: {q.stderr.strip()}')
        lama = baca(teks); baru = gabung(lama, rilis); isi = tulis(baru, datetime.date.today().isoformat())
        if '--lihat' in sys.argv: print(isi); return
        if baru == lama: print('Tidak ada perubahan angka unduhan.'); return
        b = {'message': 'Catat jumlah unduhan [skip ci]', 'content': base64.b64encode(isi.encode()).decode(), 'branch': CABANG}
        if sha: b['sha'] = sha
        w = gh('-X', 'PUT', f'repos/{R}/contents/{FILE}', '--input', '-', isi=json.dumps(b))
        if w.returncode == 0: print(f"Tercatat: total {sum(x['unduhan'] for x in baru.values())} unduhan."); return
        galat = w.stderr.strip(); time.sleep(3)   # file baru saja diubah pihak lain: baca ulang lalu coba lagi
    raise SystemExit(f'::error::Jumlah unduhan gagal disimpan: {galat}')

if __name__ == '__main__': utama()
