; Installer 32-bit supaya jalan di Windows x64 dan ARM64.  /S = tanpa jendela, /BUKA = buka aplikasi setelahnya
Unicode true
!include MUI2.nsh
!include WinVer.nsh
!include x64.nsh
!include FileFunc.nsh
!define APP "RinganPC"
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\RinganPC"
Name "${APP}"
OutFile "build\RinganPC-Setup.exe"
InstallDir "$PROGRAMFILES64\${APP}"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
VIProductVersion ${VER}.0
VIAddVersionKey ProductName "${APP}"
VIAddVersionKey FileDescription "${APP} Setup"
VIAddVersionKey FileVersion "${VER}"
VIAddVersionKey LegalCopyright "Copyright (c) 2026 Alvian William Yudhistira. MIT License"
!define MUI_ICON "RinganPC.ico"
!define MUI_UNICON "RinganPC.ico"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "LICENSE"
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\RinganPC.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Indonesian"
Function .onInit
  ${IfNot} ${AtLeastWin10}
  ${OrIfNot} ${RunningX64}
  ${AndIfNot} ${IsNativeARM64}
    MessageBox MB_ICONSTOP "RinganPC butuh Windows 10 atau 11 versi 64-bit." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd
; File tidak bisa ditimpa selama aplikasinya terbuka. Tunggu sampai 60 detik, lalu tanyakan.
!macro TungguTutup
  StrCpy $2 0
  ${DoWhile} ${FileExists} "$INSTDIR\RinganPC.exe"
    ClearErrors
    FileOpen $1 "$INSTDIR\RinganPC.exe" a
    ${IfNot} ${Errors}
      FileClose $1
      ${ExitDo}
    ${EndIf}
    IntOp $2 $2 + 1
    ${If} $2 > 4
    ${AndIfNot} ${Silent}
    ${OrIf} $2 > 120
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Tutup dulu RinganPC (klik kanan ikonnya di dekat jam, lalu Keluar), kemudian klik Retry." /SD IDCANCEL IDRETRY +2
      Abort
      StrCpy $2 0
    ${EndIf}
    Sleep 500
  ${Loop}
!macroend
Section
  SetShellVarContext all
  SetRegView 64
  !insertmacro TungguTutup
  SetOutPath $INSTDIR
  File "build\RinganPC.exe"
  File /oname=LICENSE.txt "LICENSE"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\RinganPC.exe"
  ${IfNot} ${Silent}
    CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\RinganPC.exe"
  ${EndIf}
  WriteRegStr HKLM "${REG}" DisplayName "${APP}"
  WriteRegStr HKLM "${REG}" DisplayVersion "${VER}"
  WriteRegStr HKLM "${REG}" Publisher "Alvian William Yudhistira"
  WriteRegStr HKLM "${REG}" DisplayIcon "$INSTDIR\RinganPC.exe"
  WriteRegStr HKLM "${REG}" UninstallString '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${REG}" NoModify 1
  WriteRegDWORD HKLM "${REG}" NoRepair 1
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/BUKA" $1
  ${IfNot} ${Errors}
    Exec '"$INSTDIR\RinganPC.exe"'
  ${EndIf}
SectionEnd
Section Uninstall
  SetShellVarContext all
  SetRegView 64
  !insertmacro TungguTutup
  MessageBox MB_YESNO|MB_ICONQUESTION "Kembalikan setelan Windows yang pernah diubah RinganPC ke nilai aslinya?" /SD IDYES IDNO lewat
  ExecWait '"$INSTDIR\RinganPC.exe" --pulihkan'
  lewat:
  nsExec::Exec '"$SYSDIR\schtasks.exe" /delete /f /tn RinganPC'
  Pop $0
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$INSTDIR\RinganPC.exe"
  Delete "$INSTDIR\LICENSE.txt"
  Delete "$INSTDIR\data\RinganPC-Setup.exe"
  Delete "$INSTDIR\data\task.xml"
  RMDir "$INSTDIR\data"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${REG}"
SectionEnd
