# RinganPC

Pembersih RAM, tune up 1 klik, dan Mode Game untuk Windows 10 dan 11. Gratis, tanpa iklan, tanpa telemetri, berlisensi MIT.

**[Unduh RinganPC-Setup.exe (versi terbaru)](https://github.com/Bernkaa/RinganPC/releases/latest/download/RinganPC-Setup.exe)**

Kalau muncul "Windows protected your PC", klik **More info** lalu **Run anyway**. Installer belum ditandatangani secara digital. Hash SHA-256-nya ada di [halaman rilis](https://github.com/Bernkaa/RinganPC/releases).

![Beranda RinganPC](docs/beranda.png)

## Fitur

| Menu | Isi |
| --- | --- |
| Beranda | Peta RAM (dipakai, cache, kosong), tombol **Bersihkan RAM**, pemakai RAM terbesar |
| Perawatan | Tune up 1 klik: file sementara, cache browser, laporan error, DNS, TRIM SSD, RAM. Opsional: Recycle Bin, sisa Windows Update, cache shader, DISM + SFC |
| Mode Game | Paket daya High performance, jeda layanan latar, tutup aplikasi pilihan, naikkan prioritas game. Bisa menyala sendiri saat game dibuka |
| Setelan Windows | Game Mode, perekaman latar Xbox, penjadwalan GPU, akselerasi mouse, animasi, dan lainnya |
| Startup | Pilih aplikasi yang ikut berjalan saat Windows dinyalakan |
| Pembaruan | Cek sekali sehari dari GitHub Releases, pasang dengan satu klik |

![Mode Game](docs/mode-game.png)

## Yang perlu diketahui

- RinganPC meminta izin Administrator karena mengosongkan cache RAM, menjeda layanan, dan membersihkan folder sistem membutuhkannya.
- Semua perubahan setelan bisa dikembalikan. Nilai aslinya dicatat sebelum diubah, dan uninstaller menawarkan untuk memulihkannya.
- File yang dihapus oleh tune up tidak masuk Recycle Bin. Yang dihapus hanya file sementara, cache, dan laporan error.
- Cache RAM bukan sampah. Windows memakainya supaya aplikasi terbuka lebih cepat, jadi bersihkan seperlunya, misalnya sebelum membuka game berat.
- Peningkatan FPS bergantung pada PC. Manfaat terbesar terasa di PC dengan RAM pas-pasan atau banyak aplikasi latar. RinganPC tidak menggantikan kartu grafis yang lebih kencang.
- RinganPC tidak mematikan Windows Defender, Windows Update, atau page file, dan tidak memakai "registry cleaner".

## Untuk pengembang

C# (.NET Framework 4.8, sudah ada di Windows 10 dan 11), WinForms, tanpa pustaka tambahan.

- `Core.cs`: pengaturan, log, RAM. `Clean.cs`: perawatan. `Game.cs`: Mode Game. `Tweaks.cs`: setelan dan startup
- `Update.cs`: nomor versi, catatan rilis, pembaruan. `Ui.cs`, `App.cs`: tampilan
- `tests/SelfTest.cs`: uji otomatis di Windows Server 2022 dan 2025 lewat GitHub Actions

Build di Ubuntu: `apt install mono-complete nsis binutils-mingw-w64-x86-64 gcc`, lalu `./build.sh`. Cara menerbitkan versi baru ada di [RELEASE.md](RELEASE.md).

## Lisensi

[MIT](LICENSE), Copyright (c) 2026 Alvian William Yudhistira.
