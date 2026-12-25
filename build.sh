#!/bin/bash
# ./build.sh -> build/RinganPC.exe dan build/RinganPC-Setup.exe     ./build.sh TEST -> build uji (dengan --selftest)
set -e; cd "$(dirname "$0")"; mkdir -p build; rm -f build/*.exe
V=$(grep -oP 'Version = "\K[0-9.]+' Update.cs); D=; X=; [ "$1" = TEST ] && { D=-define:TEST; X=tests/SelfTest.cs; }
cat > build/app.rc <<R
1 ICON "RinganPC.ico"
1 24 "app.manifest"
1 VERSIONINFO
FILEVERSION ${V//./,},0
PRODUCTVERSION ${V//./,},0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "040904B0"
BEGIN
VALUE "FileDescription","RinganPC"
VALUE "ProductName","RinganPC"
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
x86_64-w64-mingw32-windres --preprocessor=gcc --preprocessor-arg=-E --preprocessor-arg=-xc-header --preprocessor-arg=-DRC_INVOKED -O res build/app.rc build/app.res
mcs -nologo -warnaserror -nowarn:0649 -target:winexe -platform:anycpu -optimize+ -sdk:4.5 $D -win32res:build/app.res -out:build/RinganPC.exe \
  -r:System.Windows.Forms,System.Drawing,System.Web.Extensions,System.Core,System.ServiceProcess Core.cs Clean.cs Game.cs Tweaks.cs Update.cs Ui.cs App.cs $X
makensis -V2 -DVER=$V installer.nsi
