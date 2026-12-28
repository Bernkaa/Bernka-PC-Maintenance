# Code signing policy

**Status:** mulai versi 1.1.2, file rilis ditandatangani dengan sertifikat yang dibuat sendiri (self-signed). Windows belum mengenalnya, jadi peringatan SmartScreen tetap muncul. Pendaftaran ke program open source [SignPath Foundation](https://signpath.org/) pada 26 Desember 2026 belum disetujui karena proyek ini masih baru. Pendaftaran akan diajukan lagi setelah penggunanya bertambah. Halaman ini diperbarui bila sudah disetujui. *[English below](#english)*

- **Yang ditandatangani:** hanya `Bernka-PC-Utility-Setup.exe` yang dibangun GitHub Actions dari kode di repo ini.
- **Penulis dan peninjau:** [Bernkaa](https://github.com/Bernkaa)
- **Penyetuju:** [Bernkaa](https://github.com/Bernkaa). Setiap rilis disetujui secara manual.

## Privasi

Aplikasi tidak mengumpulkan atau mengirim data pribadi. Log performa disimpan di PC pengguna saja dan hanya terkirim bila pengguna menempelkannya sendiri di GitHub ([rinciannya](MASUKAN.md)). Aplikasi utamanya hanya tersambung ke GitHub, untuk memeriksa dan mengunduh pembaruan. Dynamic Island punya sambungan sendiri, misalnya untuk cuaca. Rincian lengkapnya ada di [kebijakan privasi](PRIVASI.md). Pemeriksaan otomatis bisa dimatikan di menu Pengaturan. DISM, bila Anda menjalankannya, mengunduh file perbaikan dari Microsoft.

## Bukti asal-usul build

Mulai versi 1.1.1, setiap rilis punya bukti kriptografis dari GitHub bahwa file itu dibangun dari repo ini. Bukti ini bukan pengganti tanda tangan Authenticode dan tidak menghilangkan peringatan Windows. Cara memeriksa dengan [GitHub CLI](https://cli.github.com/):

    gh attestation verify Bernka-PC-Utility-Setup.exe --repo Bernkaa/Bernka-PC-Maintenance

## Sertifikat buatan sendiri

- **Gunanya:** file yang diubah setelah ditandatangani langsung ketahuan, dan setiap rilis bisa dipastikan berasal dari kunci yang sama. Sidik jari sertifikat dicantumkan di setiap rilis, dan sertifikat publiknya dilampirkan sebagai `Bernka-sertifikat.cer`.
- **Batasnya:** pemeriksa identitasnya tidak ada selain pemilik repo ini. **Pengguna umum tidak perlu dan tidak disarankan memasang sertifikat ini** ke daftar tepercaya Windows.
- **Memeriksa:** klik kanan file > Properties > Digital Signatures, lalu cocokkan sidik jarinya dengan halaman rilis.

### Menyiapkannya (untuk pemilik repo, sekali saja)

Jalankan di PC sendiri, bukan sebagai Administrator:

    powershell -ExecutionPolicy Bypass -File buat-sertifikat.ps1

Kunci privat dibuat di PC itu dan disimpan sebagai secret `SIGN_PFX_BASE64` dan `SIGN_PASS` di repo ini. Sertifikat berlaku 5 tahun. Jangan membagikan kedua nilai itu.

Supaya nama Anda tampil sebagai penerbit di PC sendiri, tambahkan `-PercayaDiPCIni`. Akibatnya, siapa pun yang mendapatkan kunci privat itu bisa membuat program yang dipercaya PC tersebut. Untuk membatalkan, hapus sertifikatnya dari `certmgr.msc` di **Trusted Root Certification Authorities** dan **Trusted Publishers**.

Bila kuncinya bocor, hapus kedua secret, hapus sertifikat dari PC, jalankan skrip lagi, dan umumkan sidik jari yang baru.

Bila SignPath sudah aktif, SignPath yang dipakai dan sertifikat sendiri dilewati.

## Mengaktifkan SignPath (untuk pemilik repo)

1. Tunggu email persetujuan dari SignPath, lalu aktifkan juga verifikasi dua langkah di akun SignPath.
2. Setelah disetujui, buka **Settings > Secrets and variables > Actions** di repo ini dan isi dari akun SignPath:
   - Secret `SIGNPATH_API_TOKEN`
   - Variable `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_POLICY_SLUG`
3. Terbitkan rilis seperti biasa, lalu setujui permintaannya di SignPath. Workflow menunggu sampai 5 jam, memeriksa hasilnya, dan baru melampirkannya.

## English

**Status:** from version 1.1.2, releases are signed with a self-signed developer certificate, which Windows does not trust by default. A first application to the SignPath Foundation (26 December 2026) was not approved because the project is still new. We plan to reapply once it has more users. Once approved: free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Signed artifact:** only `Bernka-PC-Utility-Setup.exe`, built by GitHub Actions from this repository
- **Committers and reviewers:** [Bernkaa](https://github.com/Bernkaa)
- **Approver:** [Bernkaa](https://github.com/Bernkaa). Every release is approved manually.

**Privacy policy:** this program does not collect or transfer personal data. Performance logs stay on the PC and are shared only when the user pastes a report into a GitHub issue. The app itself connects only to GitHub, to check for and download updates. Dynamic Island makes its own connections, for example for the weather. See the full [privacy policy](PRIVASI.md#privacy-policy). The automatic check can be turned off in Settings (Pengaturan). If you choose to run DISM, Windows downloads repair files from Microsoft.
