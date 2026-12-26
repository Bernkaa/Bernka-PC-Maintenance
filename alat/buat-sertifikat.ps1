# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
# Membuat sertifikat code signing sendiri dan menyimpannya sebagai secret di repo GitHub.
# Kunci privat dibuat di PC ini, disimpan di Windows (Current User), dan tidak ditulis ke file yang tertinggal.
#
#   powershell -ExecutionPolicy Bypass -File buat-sertifikat.ps1
#   powershell -ExecutionPolicy Bypass -File buat-sertifikat.ps1 -PercayaDiPCIni    (opsional, lihat PENANDATANGANAN.md)
param([string]$Nama = 'Alvian William Yudhistira', [string]$Repo = 'Bernkaa/Bernka-PC-Maintenance', [switch]$PercayaDiPCIni, [string]$FolderUji)
$ErrorActionPreference = 'Stop'
$label = 'Bernka - PC Maintenance code signing'

$cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.FriendlyName -eq $label -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date).AddDays(30) } | Sort-Object NotAfter -Descending | Select-Object -First 1
if ($cert) { Write-Host 'Memakai sertifikat yang sudah ada di PC ini.' }
else {
    # Hanya untuk code signing dan bukan CA, jadi tidak bisa dipakai menerbitkan sertifikat lain atau meniru situs web
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=$Nama, C=ID" -FriendlyName $label -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 `
        -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(5) -CertStoreLocation Cert:\CurrentUser\My -TextExtension @('2.5.29.19={critical}{text}ca=0')
    Write-Host 'Sertifikat baru dibuat.'
}
$sha = [Security.Cryptography.SHA256]::Create()
$sidik = [BitConverter]::ToString($sha.ComputeHash($cert.RawData)) -replace '-', ':'
Write-Host "  Nama      : $($cert.Subject)"
Write-Host "  Berlaku s/d: $($cert.NotAfter.ToString('yyyy-MM-dd'))"
Write-Host "  Sidik jari: $sidik`n"

if ($PercayaDiPCIni) {
    # Windows menampilkan jendela konfirmasi sebelum menambahkan
    $pub = New-Object Security.Cryptography.X509Certificates.X509Certificate2 (,$cert.RawData)
    foreach ($s in 'Root', 'TrustedPublisher') { $st = New-Object Security.Cryptography.X509Certificates.X509Store $s, 'CurrentUser'; $st.Open('ReadWrite'); $st.Add($pub); $st.Close() }
    Write-Host 'Sertifikat ini sekarang dipercaya di akun Windows Anda.'; return
}

$acak = New-Object byte[] 32; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($acak); $rng.Dispose()
$sandi = [Convert]::ToBase64String($acak)
$tmp = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N') + '.pfx')
try {
    Export-PfxCertificate -Cert $cert -FilePath $tmp -Password (ConvertTo-SecureString $sandi -AsPlainText -Force) -ChainOption EndEntityCertOnly -CryptoAlgorithmOption AES256_SHA256 | Out-Null
    $pfx = [Convert]::ToBase64String([IO.File]::ReadAllBytes($tmp))
} finally { if (Test-Path $tmp) { Remove-Item $tmp -Force } }

if ($FolderUji) { [IO.File]::WriteAllText("$FolderUji\pfx.txt", $pfx); [IO.File]::WriteAllText("$FolderUji\sandi.txt", $sandi); return }

$gh = Get-Command gh -ErrorAction SilentlyContinue
if ($gh) { $ErrorActionPreference = 'Continue'; & gh auth status 2>&1 | Out-Null; $siap = $LASTEXITCODE -eq 0 } else { $siap = $false }
if ($siap) {
    $pfx | & gh secret set SIGN_PFX_BASE64 -R $Repo; $a = $LASTEXITCODE
    $sandi | & gh secret set SIGN_PASS -R $Repo; $b = $LASTEXITCODE
    if ($a -or $b) { Write-Host 'Secret gagal disimpan lewat GitHub CLI.' -ForegroundColor Red; exit 1 }
    Write-Host 'Kedua secret sudah tersimpan di GitHub.' -ForegroundColor Green
} else {
    Add-Type -AssemblyName System.Windows.Forms
    # Salin tanpa masuk ke riwayat clipboard (Win+V) dan tanpa sinkron ke perangkat lain
    function Salin([string]$t) {
        $d = New-Object Windows.Forms.DataObject; $d.SetText($t)
        foreach ($f in 'CanIncludeInClipboardHistory', 'CanUploadToCloudClipboard') { $d.SetData($f, (New-Object IO.MemoryStream (,[byte[]](0, 0, 0, 0)))) }
        $d.SetData('ExcludeClipboardContentFromMonitorProcessing', (New-Object IO.MemoryStream (,[byte[]](0, 0, 0, 0))))
        [Windows.Forms.Clipboard]::SetDataObject($d, $true)
    }
    try {
        foreach ($x in @(@('SIGN_PFX_BASE64', $pfx), @('SIGN_PASS', $sandi))) {
            Salin $x[1]; Start-Process "https://github.com/$Repo/settings/secrets/actions/new"
            Write-Host "Di halaman GitHub yang terbuka:" -ForegroundColor Yellow
            Write-Host "  Name   : ketik  $($x[0])"
            Write-Host "  Secret : tekan Ctrl+V (nilainya sudah disalin)"
            Write-Host "  Lalu klik Add secret. Jangan tempel nilai ini di tempat lain."
            Read-Host 'Tekan Enter di sini setelah tersimpan' | Out-Null
        }
    } finally { [Windows.Forms.Clipboard]::Clear() }
    Write-Host 'Selesai. Clipboard sudah dikosongkan.' -ForegroundColor Green
}
Write-Host 'Rilis berikutnya akan ditandatangani otomatis dengan sertifikat ini.'
