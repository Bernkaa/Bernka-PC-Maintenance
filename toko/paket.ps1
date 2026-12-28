# Membuat paket MSIX untuk Microsoft Store dari BernkaPC.exe edisi Store.  .\paket.ps1 -Exe BernkaPC.exe -Pulau BernkaIsland.exe -Versi 1.13.0 -Keluar Bernka.msix
# Paketnya sengaja tidak ditandatangani: Microsoft yang menandatanganinya setelah lolos pemeriksaan.
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Pulau, [Parameter(Mandatory)][string]$Versi, [Parameter(Mandatory)][string]$Keluar)
$ErrorActionPreference = 'Stop'; $sini = $PSScriptRoot
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $sdk) { throw 'Windows SDK (makeappx.exe) tidak ditemukan' }
$i = Get-Content "$sini\identitas.json" -Raw -Encoding utf8 | ConvertFrom-Json; $t = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()); New-Item -ItemType Directory $t | Out-Null
try {
  Copy-Item $Exe "$t\BernkaPC.exe"; Copy-Item $Pulau "$t\BernkaIsland.exe"; Copy-Item "$sini\..\dynamic-island\LICENSE-PixelPerch.txt" $t; Copy-Item "$sini\Assets" $t -Recurse; Copy-Item "$sini\..\LICENSE" "$t\LICENSE.txt"
  $x = Get-Content "$sini\AppxManifest.xml" -Raw -Encoding utf8; $e = { param($s) [Security.SecurityElement]::Escape($s) }
  $x = $x.Replace('@NAME@', (& $e $i.name)).Replace('@PUBLISHER@', (& $e $i.publisher)).Replace('@PUBLISHERDISPLAY@', (& $e $i.publisherDisplayName)).Replace('@DISPLAY@', (& $e $i.displayName)).Replace('@VERSION@', $Versi)
  [IO.File]::WriteAllText("$t\AppxManifest.xml", $x, (New-Object Text.UTF8Encoding $false))
  $pri = Join-Path $sdk.Directory 'makepri.exe'; Push-Location $t
  try { & $pri createconfig /cf "$t\priconfig.xml" /dq en-US /o | Out-Null
    # Satu paket untuk semua resolusi. Tanpa ini ikon resolusi tinggi dipisah ke indeks yang tidak dibaca Windows.
    $k = [xml](Get-Content "$t\priconfig.xml" -Raw); $n = $k.SelectSingleNode('//packaging'); if ($n) { [void]$n.ParentNode.RemoveChild($n) }; $k.Save("$t\priconfig.xml")
    & $pri new /pr $t /cf "$t\priconfig.xml" /of "$t\resources.pri" /mn "$t\AppxManifest.xml" /o | Out-Null; if ($LASTEXITCODE) { throw 'makepri gagal' } } finally { Pop-Location }
  Remove-Item "$t\priconfig.xml"; & $sdk.FullName pack /d $t /p $Keluar /o; if ($LASTEXITCODE) { throw 'makeappx gagal' }
} finally { Remove-Item $t -Recurse -Force }
