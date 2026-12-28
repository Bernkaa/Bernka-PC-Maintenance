# Menerbitkan di Microsoft Store

Sudah terbit sejak 28 Desember 2026: [Bernka PC Utility](https://apps.microsoft.com/detail/9PFG5H3S7SM6), versi 1.12.1. Berikutnya 1.13.0 sebagai pembaruan. Ganti juga deskripsi, gambar, dan catatan sertifikasinya dengan yang di bawah.

Jalurnya MSIX, jadi tidak perlu membeli sertifikat: Microsoft menandatanganinya setelah lolos pemeriksaan. Sebagai gantinya, edisi Store berjalan **tanpa hak administrator**, karena izin untuk itu (`allowElevation`) jarang disetujui.

## Isi edisi Store

| Ada | Hanya di edisi GitHub |
| --- | --- |
| Rapikan PC: file sementara, laporan error, cache browser, Recycle Bin | Pembersihan folder sistem, DNS, Windows Update, DISM, dan SFC |
| Lepas memori aplikasi latar | Pengosongan cache RAM Windows |
| Mode Game: paket daya, aplikasi latar mengalah, prioritas game | Jeda layanan Windows, menyiapkan file game di RAM |
| Naikkan FPS: setelan Unreal Engine dan penahan di PC | Pengukuran FPS |
| Island Mode dan dock (sejak 1.13.0) | Kaca buram dock di Windows 10 |
| Kesehatan drive menurut Windows (sejak 1.13.0) | Data SMART lengkap dan uji baca |
| Pintasan alat Windows (sejak 1.13.0) | Defragment, Setelan Windows, dan Startup di dalam aplikasi |

Di Store, Dynamic Island bernama **Island Mode**, karena Dynamic Island merek dagang Apple. Fitur ini mati sampai pengguna menyetujuinya, dan dock pengganti taskbar harus dipilih sendiri (aturan 10.2.8). Mesinnya program terpisah di dalam paket, `BernkaIsland.exe`, dibuat dari PixelPerch dengan `ubah.py toko`.

## Langkah

- [x] 1. Buat akun Individual developer.
- [x] 2. Pesan nama di Partner Center: `Bernka PC Utility` (tanpa tanda hubung), Store ID `9PFG5H3S7SM6`.
- [x] 3. Isi `toko/identitas.json` dari halaman Product identity. Harus sama persis.
- [x] 4. Ambil file `.msix` dari artifact `toko-windows-2025` di GitHub Actions, lalu unggah di halaman Packages.
- [x] 5. Isi bahan di bawah, lalu kirim.
- [ ] 6. Kirim pembaruan 1.13.0: Start update, ganti paket, gambar, deskripsi, "Yang baru", dan catatan sertifikasi.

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

Bernka PC Utility membantu merawat PC Windows 10 dan 11 dari satu aplikasi yang gratis dan kodenya terbuka.

- Merapikan file sementara, cache browser, dan laporan error dengan satu klik
- Melihat pemakaian RAM dan melepas memori aplikasi latar
- Mode Game: menenangkan aplikasi latar saat bermain, lalu mengembalikan semuanya
- Meringankan setelan grafis game Unreal Engine, dan mengembalikannya kapan saja
- Menemukan penahan FPS di PC, seperti RAM yang berjalan lambat atau game di hard disk
- Island Mode: pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip, dengan dock pilihan sebagai pengganti taskbar
- Melihat penilaian Windows tentang kesehatan drive
- Membuka alat bawaan Windows untuk startup, optimasi drive, dan grafis dari satu tempat

Aplikasi berjalan tanpa hak administrator. Island Mode dan dock mati sampai Anda menyalakannya, dan taskbar Windows kembali begitu dock dimatikan. Pengaruhnya berbeda di setiap PC dan game, dan kenaikan FPS tidak dijamin. Data SMART lengkap dan pengukuran FPS tidak ada di edisi Microsoft Store.

Island Mode dibuat dari PixelPerch karya Rover1218 (lisensi MIT).

### Description (English)

Bernka PC Utility looks after Windows 10 and 11 PCs from one free, open-source app.

- Clears temporary files, browser cache, and error reports in one click
- Shows memory use and releases memory held by background apps
- Game Mode: quiets background apps while you play, then puts everything back
- Lightens graphics settings in Unreal Engine games, and restores them anytime
- Finds what limits FPS on the PC, such as slow RAM settings or a game on a hard disk
- Island Mode: a small island at the top of the screen for music, search, notes, and clipboard, with an optional dock in place of the taskbar
- Shows what Windows says about the health of your drives
- Opens Windows' own tools for startup apps, drive optimization, and graphics from one place

The app runs without administrator rights. Island Mode and the dock are off until you turn them on, and the Windows taskbar returns as soon as the dock is off. The effect differs by PC and game, and higher FPS is not guaranteed. Full SMART data and FPS measuring are not part of the Microsoft Store edition.

Island Mode is based on PixelPerch by Rover1218 (MIT license).

### Yang baru di 1.13.0

**Indonesia**

- Island Mode: pulau kecil di atas layar untuk musik, pencarian, catatan, dan papan klip
- Dock pilihan sebagai pengganti taskbar Windows
- Kesehatan drive menurut Windows
- Menu Windows: pintasan ke startup, optimasi drive, dan setelan grafis

**English**

- Island Mode: a small island at the top of the screen for music, search, notes, and clipboard
- An optional dock in place of the Windows taskbar
- Drive health as reported by Windows
- Windows menu: shortcuts to startup apps, drive optimization, and graphics settings

### Alasan izin runFullTrust (restricted capability)

This is a classic .NET Framework 4.8 desktop app packaged as MSIX, so it needs runFullTrust to run at all. It uses it to delete temporary files the user chooses, change the active power plan and process priorities during Game Mode, edit the user's own game settings files on request, and show the optional Island Mode window, with its global hotkeys, clipboard history, and optional dock. It does not request elevation.

### Notes for certification

No account or sign-in is needed. The app runs without elevation and installs no drivers or services.

Game Mode starts when the user turns it on, or automatically when a listed game opens (this can be turned off). It switches the power plan and lowers the priority of background apps, and restores both when it stops or the app closes. To test: open Clean up PC, click Calculate, then Clean up now; then turn Game Mode on and off from Home.

Island Mode is OFF by default. To test: on Home, click Turn on, read the dialog, and confirm. A small island appears at the top center; point at it to open it. The dock is a separate switch in that dialog and is also OFF by default. While the dock is on, the Windows taskbar is hidden. It comes back when the dock or Island Mode is turned off on the Island Mode page. A small helper brings the taskbar back if the app ends unexpectedly or is uninstalled while the dock is on. No Windows files are changed. Island Mode starts with Windows through the startupTask in the manifest, only after the user turned it on, and can be switched off there or in Windows Settings, Apps, Startup.

The radios and wiFiControl capabilities are for the Wi-Fi and Bluetooth tiles in Island Mode, which act only when clicked.

Everything is kept in the package's own local folder and goes away with the app. Source: https://github.com/Bernkaa/Bernka-PC-Maintenance
