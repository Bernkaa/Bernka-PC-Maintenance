#!/bin/bash
# Menandatangani .exe dengan sertifikat sendiri.  ./tandatangani.sh masuk.exe keluar.exe sertifikat.cer
# Membutuhkan SIGN_PFX_BASE64 dan SIGN_PASS di environment.
set -euo pipefail; umask 077; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
base64 -d <<<"$SIGN_PFX_BASE64" > "$T/k.pfx"; printf %s "$SIGN_PASS" > "$T/p"
openssl pkcs12 -in "$T/k.pfx" -passin "file:$T/p" -clcerts -nokeys 2>/dev/null | openssl x509 -out "$T/c.pem"
openssl x509 -in "$T/c.pem" -noout -checkend 86400 >/dev/null || { echo "::error::Sertifikat sudah atau segera kedaluwarsa."; exit 1; }
sign() { rm -f "$2"; osslsigncode sign -pkcs12 "$T/k.pfx" -readpass "$T/p" -h sha256 -n "Bernka - PC Maintenance" -i https://github.com/Bernkaa/Bernka-PC-Maintenance "${@:3}" -in "$1" -out "$2"; }
# Cap waktu publik (gratis) membuat tanda tangan tetap sah setelah sertifikat kedaluwarsa. Bila servernya gagal, lanjut tanpa cap waktu.
sign "$1" "$2" -ts http://timestamp.digicert.com || sign "$1" "$2" -ts http://timestamp.sectigo.com || { echo "::warning::Server cap waktu tidak bisa dihubungi, ditandatangani tanpa cap waktu."; sign "$1" "$2"; }
osslsigncode extract-signature -in "$2" -out "$T/s.p7" >/dev/null
openssl x509 -in "$T/c.pem" -outform DER -out "$3"; chmod 644 "$2" "$3"
echo "Sidik jari SHA-256: $(openssl x509 -in "$T/c.pem" -noout -fingerprint -sha256 | cut -d= -f2)"
