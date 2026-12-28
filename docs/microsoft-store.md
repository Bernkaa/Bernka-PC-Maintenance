# Menerbitkan di Microsoft Store

Status 28 Desember 2026: **belum diajukan**. Penghalangnya sertifikat, lihat langkah 1.

Jalurnya "EXE atau MSI app". Jalur MSIX punya tanda tangan gratis, tetapi aplikasi ini selalu berjalan sebagai administrator, dan izin untuk itu (`allowElevation`) jarang disetujui.

## Langkah

- [ ] 1. Beli sertifikat yang dipercaya Windows, misalnya Certum Open Source Code Signing in the Cloud. Sertifikat buatan sendiri ditolak Store.
- [ ] 2. Buat akun Individual developer di https://storedeveloper.microsoft.com, dengan akun Microsoft pribadi, KTP, dan swafoto.
- [ ] 3. Pesan nama aplikasi di Partner Center: `Bernka - PC Utility`.
- [ ] 4. Sesuaikan aplikasi (bagian di bawah), lalu terbitkan versinya di GitHub dengan sertifikat baru.
- [ ] 5. Isi pengajuan dengan bahan di bawah, lalu kirim.

## Penyesuaian aplikasi sebelum diajukan

- Dynamic Island dan dock pengganti taskbar harus ditawarkan dulu, tidak langsung menyala. Store mewajibkan persetujuan sebelum tampilan Windows diubah (10.2.8).
- Installer yang alamatnya didaftarkan ke Store tidak boleh berubah atau hilang. `alat/bersihkan-rilis.sh` harus melewatinya.
- Pembaruan otomatis hanya menerima penanda tangan yang sama. Sebelum pindah sertifikat, satu versi dengan sertifikat lama harus sudah mengenal sertifikat baru.
- Mesin Dynamic Island di dalam installer ikut ditandatangani dengan sertifikat yang sama (10.2.9).

Risiko yang tetap ada: pembersihan cache RAM dan kaca buram dock di Windows 10 memakai fungsi Windows yang tidak didokumentasikan. Aturan 10.2.8 melarang cara seperti itu untuk mengubah pengalaman Windows, jadi peninjau bisa memintanya dilepas.

## Isian Partner Center

| Isian | Nilai |
| --- | --- |
| Package URL | `https://github.com/Bernkaa/Bernka-PC-Maintenance/releases/download/v<versi>/Bernka-PC-Utility-Setup.exe` |
| App type | EXE |
| Installer parameters | `--pasang --diam` |
| Architecture | x64 (pastikan lagi saat mengisi) |
| Languages | Indonesian, English |
| Category | Utilities & tools |
| Price | Free |
| Privacy policy URL | `https://github.com/Bernkaa/Bernka-PC-Maintenance/blob/main/PRIVASI.md` |
| Support | `https://github.com/Bernkaa/Bernka-PC-Maintenance/issues` |

### Deskripsi (Indonesia)

Bernka - PC Utility membantu merawat PC Windows 10 dan 11 dari satu aplikasi yang gratis dan kodenya terbuka.

- Merapikan file sementara, cache browser, dan laporan error dengan satu klik
- Melihat pemakaian RAM dan melepas memori yang tidak dipakai
- Memeriksa kesehatan hard disk dan SSD dari data SMART dan NVMe
- Defrag untuk hard disk dan TRIM untuk SSD
- Mode Game: menenangkan aplikasi latar saat bermain, lalu mengembalikan semuanya
- Mengukur FPS dengan dan tanpa Mode Game, supaya pengaruhnya terlihat apa adanya
- Meringankan setelan grafis game Unreal Engine, dan mengembalikannya kapan saja

Aplikasi berjalan sebagai administrator, karena membaca data drive dan mengubah setelan Windows membutuhkannya. Pengaruh Mode Game berbeda di setiap PC dan game, dan tidak dijamin menaikkan FPS.

### Description (English)

Bernka - PC Utility looks after Windows 10 and 11 PCs from one free, open-source app.

- Clears temporary files, browser cache, and error reports in one click
- Shows memory use and releases memory that is not in use
- Checks hard disk and SSD health from SMART and NVMe data
- Defragments hard disks and runs TRIM on SSDs
- Game Mode: quiets background apps while you play, then puts everything back
- Measures FPS with and without Game Mode, so you see its real effect
- Lightens graphics settings in Unreal Engine games, and restores them anytime

The app runs as administrator, which reading drive data and changing Windows settings requires. The effect of Game Mode differs by PC and game, and higher FPS is not guaranteed.

### Notes for certification

The app requires elevation to read SMART/NVMe data, run the Windows defragmenter, pause Windows services during games, and change power plans. Game Mode is started by the user, or automatically when a listed game opens (this can be turned off). Its changes are restored when Game Mode stops or the app is uninstalled. It installs no drivers and no services. Dynamic Island is an optional component built by us from the MIT-licensed PixelPerch source and runs without elevation. Silent install: `--pasang --diam`. Silent uninstall: `--hapus --diam`. Source: https://github.com/Bernkaa/Bernka-PC-Maintenance
