#!/bin/bash
# ./build.sh -> build/BernkaPC.exe dan build/Bernka-PC-Utility-Setup.exe     ./build.sh TEST -> build uji (dengan --selftest)     ./build.sh STORE -> edisi Microsoft Store
set -e; cd "$(dirname "$0")"; mkdir -p build; rm -f build/*.exe
V=$(grep -oP 'Version = "\K[0-9.]+' Update.cs); D=; X=; M=app.manifest; for a in "$@"; do case $a in TEST) D="$D -define:TEST"; X="tests/SelfTest.cs tests/Toko.cs tests/Dx.cs";; STORE) D="$D -define:STORE"; TOKO=1;; esac; done
# Edisi Store berjalan dengan hak biasa
[ -z "$TOKO" ] || { sed 's/requireAdministrator/asInvoker/' app.manifest > build/toko.manifest; grep -q asInvoker build/toko.manifest; M=build/toko.manifest; }
cat > build/app.rc <<R
1 ICON "app.ico"
1 24 "$M"
1 VERSIONINFO
FILEVERSION ${V//./,},0
PRODUCTVERSION ${V//./,},0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "040904B0"
BEGIN
VALUE "FileDescription","Bernka - PC Utility"
VALUE "ProductName","Bernka - PC Utility"
VALUE "LegalCopyright","Copyright (c) 2026 Alvian William Yudhistira. MIT License"
VALUE "FileVersion","$V"
VALUE "ProductVersion","$V"
END
END
BLOCK "VarFileInfo"
BEGIN
VALUE "Translation",0x409,0x4B0
END
END
R
# Mesin Dynamic Island dari dynamic-island/ (dibangun di Windows). Tanpa file ini aplikasi tetap jadi, tetapi Dynamic Island tidak tersedia.
R=; if [ -n "$TOKO" ]; then :; elif [ -f pulau/BernkaIsland.exe ]; then gzip -9nc pulau/BernkaIsland.exe > build/pulau.gz; R=-resource:build/pulau.gz,pulau.gz; elif [ -n "$WAJIB_PULAU" ]; then echo "::error::pulau/BernkaIsland.exe tidak ada"; exit 1; fi
[ -z "$TOKO" ] || sed -i 's/Bernka - PC Utility/Bernka PC Utility/' build/app.rc
x86_64-w64-mingw32-windres --preprocessor=gcc --preprocessor-arg=-E --preprocessor-arg=-xc-header --preprocessor-arg=-DRC_INVOKED -O res build/app.rc build/app.res
mcs -nologo -warnaserror -nowarn:0649 -target:winexe -platform:anycpu -optimize+ -sdk:4.5 $D $R -win32res:build/app.res -out:build/BernkaPC.exe \
  -r:System.Windows.Forms,System.Drawing,System.Web.Extensions,System.Core,System.ServiceProcess,System.Management,System.IO.Compression Bahasa.cs Core.cs Clean.cs Steam.cs Game.cs Tweaks.cs Update.cs Disk.cs Setup.cs Ui.cs Frames.cs Perf.cs Banding.cs Muat.cs Tenang.cs Unreal.cs Diagnosa.cs Naikkan.cs Defrag.cs Kaca.cs PixelPerch.cs Island.cs Masukan.cs App.cs $X
[ -n "$TOKO" ] || cp build/BernkaPC.exe build/Bernka-PC-Utility-Setup.exe   # file yang sama; nama berisi "Setup" membuka layar pemasangan
