# Code signing policy

**Status:** file rilis belum bertanda tangan Authenticode. Proyek ini disiapkan untuk mendaftar ke program open source [SignPath Foundation](https://signpath.org/). Halaman ini diperbarui bila pendaftarannya disetujui.

- **Yang ditandatangani:** hanya `Bernka-PC-Maintenance-Setup.exe` yang dibangun GitHub Actions dari kode di repo ini.
- **Penulis dan peninjau:** [Bernkaa](https://github.com/Bernkaa)
- **Penyetuju:** [Bernkaa](https://github.com/Bernkaa). Setiap rilis disetujui secara manual.

## Privasi

Aplikasi tidak mengumpulkan atau mengirim data pribadi. Satu-satunya sambungan internet dari aplikasi sendiri adalah ke GitHub untuk memeriksa dan mengunduh pembaruan. Pemeriksaan otomatis bisa dimatikan di menu Pengaturan. DISM, bila Anda menjalankannya, mengunduh file perbaikan dari Microsoft.

## Bukti asal-usul build

Mulai versi 1.1.1, setiap rilis punya bukti kriptografis dari GitHub bahwa file itu dibangun dari repo ini. Bukti ini bukan pengganti tanda tangan Authenticode dan tidak menghilangkan peringatan Windows. Cara memeriksa dengan [GitHub CLI](https://cli.github.com/):

    gh attestation verify Bernka-PC-Maintenance-Setup.exe --repo Bernkaa/Bernka-PC-Maintenance

## Mengaktifkan penandatanganan (untuk pemilik repo)

1. Aktifkan verifikasi dua langkah di GitHub, lalu daftar di <https://signpath.org/>.
2. Setelah disetujui, buka **Settings > Secrets and variables > Actions** di repo ini dan isi dari akun SignPath:
   - Secret `SIGNPATH_API_TOKEN`
   - Variable `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_POLICY_SLUG`
3. Terbitkan rilis seperti biasa, lalu setujui permintaannya di SignPath. Workflow menunggu sampai 5 jam, memeriksa hasilnya, dan baru melampirkannya.
