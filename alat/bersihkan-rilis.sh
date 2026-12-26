#!/bin/bash
# Menghapus file unduhan dari rilis yang lebih lama, supaya hanya versi terbaru yang bisa diunduh.
# Halaman rilis, catatan, dan tag lama dibiarkan.  ./bersihkan-rilis.sh v1.2.0 [--lihat]
set -euo pipefail; TAG=$1; MODE=${2:-}; R=${GITHUB_REPOSITORY:-Bernkaa/Bernka-PC-Maintenance}
[[ $TAG =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Tag $TAG tidak dikenal, tidak ada yang dihapus."; exit 0; }
# Hanya bila rilis ini memang yang terbaru dan installer-nya sudah benar-benar terlampir
[ "$(gh api "repos/$R/releases/latest" -q .tag_name)" = "$TAG" ] || { echo "$TAG bukan rilis terbaru, tidak ada yang dihapus."; exit 0; }
[ "$(gh api "repos/$R/releases/latest" -q '[.assets[]|select(.name|endswith("-Setup.exe"))|select(.state=="uploaded")]|length')" -ge 1 ] || { echo "::error::Installer $TAG belum terlampir, file lama tidak dihapus."; exit 1; }
gh api "repos/$R/releases?per_page=100" -q '.[]|select(.draft|not)|.tag_name as $t|.assets[]|"\($t) \(.id) \(.name)"' | while read -r t id nama; do
  [[ $t =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] && [ "$t" != "$TAG" ] && [ "$(printf '%s\n' "$t" "$TAG" | sort -V | head -1)" = "$t" ] || continue
  if [ "$MODE" = --lihat ]; then echo "Akan dihapus: $t $nama"; else gh api -X DELETE "repos/$R/releases/assets/$id"; echo "Dihapus: $t $nama"; fi
done
