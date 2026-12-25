# Code signing policy

**Status:** file rilis belum bertanda tangan Authenticode. Pendaftaran ke program open source [SignPath Foundation](https://signpath.org/) sudah dikirim pada 26 Desember 2026 dan menunggu persetujuan. Halaman ini diperbarui bila sudah disetujui. *[English below](#english)*

- **Yang ditandatangani:** hanya `Bernka-PC-Maintenance-Setup.exe` yang dibangun GitHub Actions dari kode di repo ini.
- **Penulis dan peninjau:** [Bernkaa](https://github.com/Bernkaa)
- **Penyetuju:** [Bernkaa](https://github.com/Bernkaa). Setiap rilis disetujui secara manual.

## Privasi

Aplikasi tidak mengumpulkan atau mengirim data pribadi. Satu-satunya sambungan internet dari aplikasi sendiri adalah ke GitHub untuk memeriksa dan mengunduh pembaruan. Pemeriksaan otomatis bisa dimatikan di menu Pengaturan. DISM, bila Anda menjalankannya, mengunduh file perbaikan dari Microsoft.

## Bukti asal-usul build

Mulai versi 1.1.1, setiap rilis punya bukti kriptografis dari GitHub bahwa file itu dibangun dari repo ini. Bukti ini bukan pengganti tanda tangan Authenticode dan tidak menghilangkan peringatan Windows. Cara memeriksa dengan [GitHub CLI](https://cli.github.com/):

    gh attestation verify Bernka-PC-Maintenance-Setup.exe --repo Bernkaa/Bernka-PC-Maintenance

## Mengaktifkan penandatanganan (untuk pemilik repo)

1. Tunggu email persetujuan dari SignPath, lalu aktifkan juga verifikasi dua langkah di akun SignPath.
2. Setelah disetujui, buka **Settings > Secrets and variables > Actions** di repo ini dan isi dari akun SignPath:
   - Secret `SIGNPATH_API_TOKEN`
   - Variable `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_POLICY_SLUG`
3. Terbitkan rilis seperti biasa, lalu setujui permintaannya di SignPath. Workflow menunggu sampai 5 jam, memeriksa hasilnya, dan baru melampirkannya.

## English

**Status:** releases are not Authenticode-signed yet. An application to the SignPath Foundation was submitted on 26 December 2026 and is pending. Once approved: free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Signed artifact:** only `Bernka-PC-Maintenance-Setup.exe`, built by GitHub Actions from this repository
- **Committers and reviewers:** [Bernkaa](https://github.com/Bernkaa)
- **Approver:** [Bernkaa](https://github.com/Bernkaa). Every release is approved manually.

**Privacy policy:** this program does not collect or transfer personal data. The app itself connects only to GitHub, to check for and download updates. The automatic check can be turned off in Settings (Pengaturan). If you choose to run DISM, Windows downloads repair files from Microsoft.
