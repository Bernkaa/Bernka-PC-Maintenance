# Menerbitkan di Microsoft Store

Status 28 Desember 2026: **belum diajukan**. Paketnya sudah bisa dibuat, tinggal diisi identitas dari Partner Center.

Jalurnya MSIX, jadi tidak perlu membeli sertifikat: Microsoft menandatanganinya setelah lolos pemeriksaan. Sebagai gantinya, edisi Store berjalan **tanpa hak administrator**, karena izin untuk itu (`allowElevation`) jarang disetujui.

## Isi edisi Store

| Ada | Hanya di edisi GitHub |
| --- | --- |
| Rapikan PC: file sementara, laporan error, cache browser, Recycle Bin | Pembersihan folder sistem, DNS, Windows Update, DISM, dan SFC |
| Lepas memori aplikasi latar | Pengosongan cache RAM Windows |
| Mode Game: paket daya, aplikasi latar mengalah, prioritas game | Jeda layanan Windows, menyiapkan file game di RAM |
| Naikkan FPS: setelan Unreal Engine dan penahan di PC | Pengukuran FPS |
| Tema, dua bahasa, laporan masukan | Kesehatan drive, Defragment, Setelan Windows, Startup |
| | Dynamic Island dan dock |

Dynamic Island tidak disertakan di pengajuan pertama. Namanya merek dagang Apple, dan dock-nya mengganti taskbar, yang diatur ketat oleh aturan 10.2.8.

## Langkah

- [x] 1. Buat akun Individual developer.
- [ ] 2. Di Partner Center: Apps and games, New product, **MSIX or PWA app**, pesan nama `Bernka - PC Utility`.
- [ ] 3. Buka Product management, **Product identity**, lalu isi `toko/identitas.json` dengan Package/Identity/Name, Package/Identity/Publisher, dan PublisherDisplayName. Harus sama persis.
- [ ] 4. Ambil file `.msix` dari artifact `toko-windows-2025` di GitHub Actions, lalu unggah di halaman Packages.
- [ ] 5. Isi bahan di bawah, lalu kirim.

Membuat paketnya sendiri di Windows: `./build.sh STORE` di Ubuntu, lalu `toko\paket.ps1 -Exe BernkaPC.exe -Versi <versi> -Keluar Bernka.msix`.

## Isian Partner Center

| Isian | Nilai |
| --- | --- |
| Category | Utilities & tools |
| Price | Free |
| Device family | Windows 10/11 Desktop |
| Languages | English, Indonesian |
| Privacy policy URL | `https://github.com/Bernkaa/Bernka-PC-Maintenance/blob/main/PRIVASI.md` |
| Support | `https://github.com/Bernkaa/Bernka-PC-Maintenance/issues` |

### Deskripsi (Indonesia)

Bernka - PC Utility membantu merawat PC Windows 10 dan 11 dari satu aplikasi yang gratis dan kodenya terbuka.

- Merapikan file sementara, cache browser, dan laporan error dengan satu klik
- Melihat pemakaian RAM dan melepas memori aplikasi latar
- Mode Game: menenangkan aplikasi latar saat bermain, lalu mengembalikan semuanya
- Meringankan setelan grafis game Unreal Engine, dan mengembalikannya kapan saja
- Menemukan penahan FPS di PC, seperti RAM yang berjalan lambat atau game di hard disk

Aplikasi berjalan tanpa hak administrator. Pengaruhnya berbeda di setiap PC dan game, dan kenaikan FPS tidak dijamin. Kesehatan drive, defragment, dan pengukuran FPS tidak ada di edisi Microsoft Store.

### Description (English)

Bernka - PC Utility looks after Windows 10 and 11 PCs from one free, open-source app.

- Clears temporary files, browser cache, and error reports in one click
- Shows memory use and releases memory held by background apps
- Game Mode: quiets background apps while you play, then puts everything back
- Lightens graphics settings in Unreal Engine games, and restores them anytime
- Finds what limits FPS on the PC, such as slow RAM settings or a game on a hard disk

The app runs without administrator rights. Its effect differs by PC and game, and higher FPS is not guaranteed. Drive health, defragmenting, and FPS measuring are not part of the Microsoft Store edition.

### Alasan izin runFullTrust (restricted capability)

This is a classic .NET Framework 4.8 desktop app packaged as MSIX, so it needs runFullTrust to run at all. It uses it to delete temporary files the user chooses, change the active power plan and process priorities during Game Mode, and edit the user's own game settings files on request. It does not request elevation.

### Notes for certification

No account or sign-in is needed. The app runs without elevation and installs no drivers or services. Game Mode starts when the user turns it on, or automatically when a listed game opens (this can be turned off). It switches the power plan and lowers the priority of background apps, and restores both when it stops or the app closes. To test: open Clean up PC, click Calculate, then Clean up now; then turn Game Mode on and off from Home. Source: https://github.com/Bernkaa/Bernka-PC-Maintenance
