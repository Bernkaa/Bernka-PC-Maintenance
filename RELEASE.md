# Cara menerbitkan versi baru

1. Naikkan `Version` dan tambah catatan di `AppInfo.Notes` (`Update.cs`), lalu tulis `release-notes/<versi>.md`.
2. Commit dan push ke `main`. Tunggu workflow **Uji di Windows** hijau.
3. Di GitHub: **Releases > Draft a new release**, tag `v<versi>`, target `main`, lalu **Publish release**. Deskripsi boleh kosong.
4. Workflow **Lampirkan installer** membangun installer dan melampirkannya beserta hash SHA-256 (sekitar 3 menit).
5. Setelah installer baru terlampir, file unduhan di semua rilis lama dihapus permanen supaya hanya versi terbaru yang bisa diunduh. Catatan dan tag lama tetap ada.
6. Aplikasi yang terpasang menemukan versi baru dalam sehari, atau langsung lewat menu Pembaruan.

Repo harus tetap publik supaya aplikasi bisa membaca rilisnya. Pembaruan hanya dipasang bila berasal dari repo ini dan hash-nya cocok dengan catatan GitHub.
