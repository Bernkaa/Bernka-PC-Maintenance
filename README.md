# Bernka - PC Utility

*[English summary below](#english)*

Pembersih RAM, rapikan PC 1 klik, pemeriksaan kesehatan hard disk dan SSD, dan Mode Game untuk Windows 10 dan 11. Gratis, tanpa iklan, tanpa telemetri, berlisensi MIT.

**[Unduh Bernka-PC-Utility-Setup.exe (versi terbaru)](https://github.com/Bernkaa/Bernka-PC-Maintenance/releases/latest/download/Bernka-PC-Utility-Setup.exe)**, semua fitur

**[Pasang dari Microsoft Store](https://apps.microsoft.com/detail/9PFG5H3S7SM6)**, tanpa peringatan Windows dan tanpa hak administrator, tetapi [fiturnya lebih sedikit](docs/microsoft-store.md#isi-edisi-store)

Kalau muncul "Windows protected your PC", klik **More info** lalu **Run anyway**. Sertifikat penanda tangannya dibuat sendiri, jadi belum dikenal Windows. Hash SHA-256-nya ada di [halaman rilis](https://github.com/Bernkaa/Bernka-PC-Maintenance/releases).

![Beranda](docs/beranda.png)

## Fitur

| Menu | Isi |
| --- | --- |
| Beranda | Keadaan PC dalam satu kalimat, tombol **Rapikan PC**, Dynamic Island Mode, Mode Game, RAM, dan drive |
| Rapikan PC | 1 klik: file sementara, laporan error, cache browser, DNS, TRIM SSD, RAM. Bila perlu: Recycle Bin, sisa Windows Update, DISM + SFC. Cache shader game tidak pernah dihapus |
| Game | **Mode Game**: paket daya High performance, jeda layanan latar, prioritas game, aplikasi latar mengalah, siapkan file game (termasuk inventory dan ikon) di RAM, tutup aplikasi pilihan. **Naikkan FPS**: meringankan setelan grafis game Unreal Engine 4 dan 5 dengan satu klik (bisa dikembalikan), dan mencari penahan FPS di PC. **Hasil FPS**: perbandingan dengan dan tanpa Mode Game |
| Kesehatan drive | Kondisi, sisa umur, suhu, jam pakai, sektor rusak, rincian SMART, dan uji baca |
| Defragment | Persentase data terpecah di tiap hard disk, lalu merapikannya dengan mesin defrag bawaan Windows. SSD hanya diberi TRIM, tidak pernah di-defrag |
| Dynamic Island | Pulau di atas layar dan dock pengganti taskbar |
| Windows | **Setelan**: perekaman latar Xbox, penjadwalan GPU, akselerasi mouse, animasi, dan lainnya. **Saat dinyalakan**: aplikasi yang ikut terbuka bersama Windows |
| Pengaturan | **Umum**: bahasa Indonesia atau Inggris, tema terang atau gelap, perilaku, RAM otomatis. **Pembaruan** otomatis dari GitHub Releases saat PC tidak dipakai (bisa dimatikan). **Laporan**: keandalan aplikasi dan kirim masukan |

![Kesehatan Drive](docs/kesehatan-drive.png)

## Cara kesehatan drive dinilai

Angkanya dibaca langsung dari drive dengan perintah yang hanya membaca, bukan perkiraan aplikasi:

- **SSD NVMe:** log SMART / Health Information (02h).
- **Hard disk dan SSD SATA:** atribut dan batas SMART, penilaian drive sendiri, dan Device Statistics (log 04h). Data dengan checksum salah tidak dinilai.
- **Drive USB:** lewat SCSI/ATA Translation, bila kotak USB-nya meneruskan perintah itu.
- **Penilaian Windows** ikut dibaca sebagai pembanding.

| Status | Artinya |
| --- | --- |
| Baik | Tidak ada tanda kerusakan di data drive |
| Perlu diawasi | Ada sektor yang dialihkan, menunggu, atau tidak terbaca; error data; suhu tinggi; atau sisa umur tulis SSD 10% ke bawah |
| Berisiko rusak | Drive melaporkan dirinya gagal, melewati batas pabrik, blok cadangan habis, atau terkunci hanya-baca |
| Tidak diketahui | Drive tidak memberi data yang bisa dipercaya. Aplikasi tidak menebak |

Sisa umur SSD adalah hitungan pabrik berdasarkan jumlah penulisan, bukan ramalan kapan SSD akan mati. 

**Bar persentase:** untuk SSD, angkanya adalah sisa umur tulis yang dilaporkan drive, lalu diturunkan bila ada error. Hard disk tidak melaporkan persentase, jadi angkanya dihitung aplikasi: mulai dari 100%, dikurangi menurut jumlah sektor dialihkan, menunggu, tidak terbaca, dan error lain. Drive yang berisiko rusak dibatasi paling tinggi 10%. Asal angkanya selalu ditulis di bawah bar. Hitungan ini khas aplikasi ini, jadi bisa berbeda dari aplikasi lain. Kalau datanya tidak cukup, bar dibiarkan kosong.

 Uji baca membaca 1.000 titik yang tersebar di drive, bukan seluruh isinya. Drive bisa rusak tanpa tanda apa pun, jadi tetap cadangkan data penting.

![Performa](docs/performa.png)

## Performa dan masukan

Nyalakan Mode Game lalu main sekitar 7 menit: aplikasi mengukur sendiri FPS game DirectX yang terdaftar, dengan dan tanpa Mode Game, dalam satu sesi. Semua catatan disimpan di PC Anda. Tidak ada yang dikirim otomatis. Untuk melaporkan masalah, buka **Pengaturan > Laporan > Kirim masukan**, baca isinya, lalu tempel sendiri di GitHub. Rincian log, cara mengukur, dan aturan analisisnya ada di [MASUKAN.md](MASUKAN.md).

## Dynamic Island Mode

Pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip, dinyalakan dan dimatikan dari Beranda. Mesinnya dibangun dari kode [PixelPerch](https://github.com/Rover1218/PixelPerch) (hak cipta © 2026 Rover1218, lisensi MIT), disesuaikan oleh [dynamic-island/ubah.py](dynamic-island/ubah.py), dan disertakan di dalam aplikasi ini. Terima kasih kepada pembuatnya. Proyek PixelPerch tidak terkait dengan aplikasi ini, jadi laporkan masalahnya di repo ini.

Mesin ini berjalan sebagai proses tersendiri dengan hak biasa, bernama Bernka - PC Utility di Task Manager, dan tanpa ikon di dekat jam: klik kanan pulau atau dock untuk menunya. Yang berbeda dari PixelPerch asli: nama dan ikonnya, pembaruannya datang bersama aplikasi ini, pilihan bahasanya Indonesia dan Inggris, dan tab notifikasi tidak ada karena membutuhkan paket milik PixelPerch. Dock pengganti taskbar menyala secara bawaan dan bisa dimatikan kapan saja di menu Dynamic Island. Saat aplikasi ini dihapus, catatan dan riwayatnya tetap ada di `%LOCALAPPDATA%\Programs\Bernka Dynamic Island\data`.

**Windows 10:** dock di sana aslinya tembus pandang tanpa efek buram. Bernka PC menambahkan kaca buram di belakangnya, selama aplikasi ini berjalan. Caranya dipilih otomatis menurut yang didukung PC, dan bisa dimatikan di menu Dynamic Island.

## Yang perlu diketahui

- Aplikasi meminta izin Administrator karena membaca SMART, mengosongkan cache RAM, menjeda layanan, dan membersihkan folder sistem membutuhkannya.
- Tombol X menyembunyikan aplikasi ke dekat jam. Untuk benar-benar menutup, klik kanan ikonnya lalu **Keluar**, atau matikan pilihannya di Pengaturan.
- Hanya versi terbaru yang bisa diunduh. File versi lama dihapus otomatis setiap ada rilis baru.
- Game Steam yang terpasang masuk ke daftar Mode Game secara otomatis. Aplikasi hanya membaca daftar pustaka Steam di PC, tidak membuka akun Steam. Bisa diabaikan per game atau dimatikan.
- Semua perubahan setelan bisa dikembalikan. Nilai aslinya dicatat sebelum diubah, dan saat aplikasi dihapus Anda ditawari untuk memulihkannya.
- File yang dihapus saat merapikan PC tidak masuk Recycle Bin. Yang dihapus hanya file sementara, cache, dan laporan error.
- Cache RAM bukan sampah. Windows memakainya supaya aplikasi terbuka lebih cepat, jadi bersihkan seperlunya, misalnya sebelum membuka game berat.
- Peningkatan FPS bergantung pada PC, dan paling terasa di PC dengan RAM pas-pasan atau banyak aplikasi latar.
- Aplikasi ini tidak mematikan Windows Defender, Windows Update, atau page file, dan tidak memakai "registry cleaner".

## Untuk pengembang

C# dengan .NET Framework 4.8 dan WinForms, keduanya bawaan Windows. Kode aplikasinya asli dan **tidak memakai pustaka pihak ketiga**, kecuali mesin Dynamic Island yang dibangun dari PixelPerch dan pustaka Rust yang dipakainya. Satu file `.exe` menjadi aplikasi, installer, dan uninstaller.

- `Steam.cs`: daftar dan deteksi game. `Core.cs`: pengaturan, log, RAM. `Clean.cs`: perawatan. `Disk.cs`: kesehatan drive. `Defrag.cs`: defrag dan TRIM. `Bahasa.cs`: terjemahan Inggris. `Kaca.cs`: kaca buram dock di Windows 10. `Game.cs`: Mode Game. `Unreal.cs`: setelan grafis game. `Diagnosa.cs`: penahan FPS di PC. `Tenang.cs`: aplikasi latar mengalah dan penahan FPS. `Tweaks.cs`: setelan dan startup
- `toko/`: paket MSIX untuk edisi Microsoft Store, dari kode yang sama (`./build.sh STORE`), tanpa hak administrator. Lihat [docs/microsoft-store.md](docs/microsoft-store.md)
- `Setup.cs`: pemasangan dan penghapusan. `Update.cs`: nomor versi, catatan rilis, pembaruan. `Ui.cs`, `App.cs`: tampilan
- `Perf.cs`: log performa dan laporan. `Banding.cs`: perbandingan dalam satu sesi. `Muat.cs`: menyiapkan file game di RAM. `PixelPerch.cs`, `Island.cs`: Dynamic Island Mode dan Beranda. `dynamic-island/`: penyesuaian kode PixelPerch, dibangun oleh `.github/workflows/pulau.yml`. `Frames.cs`: pengukur FPS. `Masukan.cs`: menu Performa. `alat/analisis.py`: analisis laporan
- `tests/SelfTest.cs`: uji otomatis di Windows 11, Server 2022, dan Server 2025 lewat GitHub Actions. Hasil baca drive dibandingkan dengan smartctl, yang hanya dipakai di mesin uji

Alat build (tidak ikut dibagikan), di Ubuntu: `apt install mono-complete binutils-mingw-w64-x86-64 gcc`, lalu `./build.sh`. Cara menerbitkan versi baru ada di [RELEASE.md](RELEASE.md).

## Code signing policy

Mulai versi 1.1.2, file rilis ditandatangani dengan sertifikat yang dibuat sendiri. Windows belum mengenal sertifikat ini, jadi peringatan SmartScreen tetap muncul. Pendaftaran pertama ke [SignPath Foundation](https://signpath.org/) belum disetujui karena proyek ini masih baru, dan akan diajukan lagi setelah penggunanya bertambah. Peran tim, privasi, status pendaftaran, dan cara memeriksa keaslian file ada di [PENANDATANGANAN.md](PENANDATANGANAN.md).

## English

**[Get it from the Microsoft Store](https://apps.microsoft.com/detail/9PFG5H3S7SM6)** (no administrator rights, fewer features) or **[download the full version](https://github.com/Bernkaa/Bernka-PC-Maintenance/releases/latest/download/Bernka-PC-Utility-Setup.exe)**.

**Bernka - PC Utility** is a free, MIT-licensed maintenance tool for Windows 10 and 11. The interface is available in Indonesian (default) and English: choose in Settings > General (Pengaturan > Umum), or while installing.

- **Memory:** shows used, cached and free RAM, and releases background memory and standby cache on request
- **Maintenance:** one-click removal of temporary files, browser cache and crash reports, plus DNS flush and SSD TRIM
- **Drive health:** reads SMART / NVMe health data directly from the drive (read-only) and reports only what the drive itself provides
- **Game mode:** temporarily switches the power plan and pauses background services, then restores everything
- **Windows settings and startup:** each change is opt-in, explained in the app, and reversible

It needs administrator rights for these functions. It does not disable Windows Defender, Windows Update or the page file, and has no ads and no telemetry. Dynamic Island is based on PixelPerch by Rover1218 (MIT); the rest is original code. Uninstall it from Windows Settings; the uninstaller offers to restore every setting the app changed.

Code signing policy and privacy: see [PENANDATANGANAN.md](PENANDATANGANAN.md#english).

## Lisensi

[MIT](LICENSE), Copyright (c) 2026 Alvian William Yudhistira.
