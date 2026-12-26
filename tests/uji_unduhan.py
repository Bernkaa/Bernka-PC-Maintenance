#!/usr/bin/env python3
# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
import importlib.util, pathlib
s = importlib.util.spec_from_file_location('c', pathlib.Path(__file__).parent.parent / 'alat/catat-unduhan.py'); c = importlib.util.module_from_spec(s); s.loader.exec_module(c)
def r(tag, *a, draft=False): return {'tag_name': tag, 'draft': draft, 'assets': [{'id': i, 'name': n, 'download_count': k} for i, n, k in a]}
E = 'Bernka-PC-Maintenance-Setup.exe'
d = c.gabung({}, [r('v1.3.0', (1, E, 5), (2, 'Bernka-sertifikat.cer', 9))]); assert d == {'1': {'versi': '1.3.0', 'unduhan': 5}}
d = c.gabung(d, [r('v1.10.0', (3, E, 0)), r('v1.3.0', (1, E, 8))]); assert d['1']['unduhan'] == 8
d = c.gabung(d, [r('v1.10.0', (3, E, 4)), r('v1.3.0'), r('v9.0.0', (7, E, 99), draft=True)]); assert d['1']['unduhan'] == 8 and len(d) == 2   # file lama sudah dihapus
d = c.gabung(d, [r('v1.10.0', (4, E, 2))])   # installer dilampirkan ulang: angka lama dan baru dijumlahkan
t = c.tulis(d, '2026-12-27'); assert '**14**' in t and '| 1.10.0 | 6 |\n| 1.3.0 | 8 |' in t and c.baca(t) == d
assert c.baca('') == {}
try: c.baca('rusak'); raise AssertionError
except SystemExit: pass
print('Pencatat unduhan: LULUS')
