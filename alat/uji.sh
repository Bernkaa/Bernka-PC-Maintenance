#!/bin/bash
# Mencoba perubahan di Windows lewat cabang "uji".  alat/uji.sh "Pesan"
# Yang bisa diperiksa di sini diperiksa dulu, supaya salah ketik tidak menjadi run yang gagal di GitHub.
set -euo pipefail; cd "$(dirname "$0")/.."
python3 -c 'import glob, yaml; [yaml.safe_load(open(f, encoding="utf-8")) for f in glob.glob(".github/workflows/*.yml")]'
python3 tests/uji_analisis.py; python3 tests/uji_unduhan.py; ./build.sh TEST; ./build.sh
git add -A; git diff --cached --quiet || git commit -qm "$1"; git push -qf origin HEAD:refs/heads/uji
