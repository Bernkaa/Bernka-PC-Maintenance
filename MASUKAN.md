# Log performa dan skema masukan

Aplikasi mencatat performa di PC pengguna saja. Tidak ada yang dikirim otomatis: pengguna membaca laporannya, menyalinnya, lalu mengirimnya sendiri sebagai issue di GitHub.

```mermaid
flowchart TD
    A[Aplikasi mencatat ke performa.jsonl di PC] --> B[Pengguna membuka Pengaturan > Laporan > Kirim masukan]
    B --> C[Laporan ditampilkan utuh, data pribadi disamarkan]
    C --> D[Pengguna menempel laporan di issue GitHub]
    D --> E[Workflow membaca laporan dan menjalankan aturan]
    E --> F{Laporan terbaca?}
    F -- tidak --> G[Label perlu-laporan dan petunjuk cara mengirim]
    F -- ya --> H[Label per jenis masalah dan tabel temuan]
    H --> I[Pengembang memutuskan: perbaiki, minta log lengkap, atau catat]
    I --> J[Rilis baru, pengguna memastikan masalahnya hilang]
    J --> A
```

## Yang dicatat

File `%APPDATA%\Bernka PC Maintenance\performa.jsonl`, satu baris JSON per kejadian. Disimpan paling lama 60 hari dan paling besar 4 MB. Bisa dimatikan di menu Performa.

| Kejadian (`e`) | Kapan | Isi | Untuk menjawab |
| --- | --- | --- | --- |
| `mulai`, `selesai` | Aplikasi dibuka dan ditutup | Lama membuka, versi Windows, lama berjalan, sebab ditutup | Berapa lama aplikasi benar-benar dipakai? |
| `berhenti_mendadak` | Dibuka lagi setelah tidak ditutup dengan wajar | Sebab (`aplikasi` atau `pc_mati`), sedang apa saat itu | Seberapa sering aplikasi mati sendiri, dan saat apa? |
| `galat` | Terjadi error | Bagian, jenis, pesan yang disamarkan, jejak kode | Apa yang harus diperbaiki lebih dulu? |
| `kerja` | Setiap fitur selesai | Nama, lama, berhasil atau gagal | Fitur mana yang lambat atau sering gagal? |
| `macet` | Tampilan tidak merespons lebih dari 6 detik | Lama, sedang apa | Pekerjaan mana yang menahan tampilan? |
| `diri` | Tiap 10 menit | Prosesor, RAM, handle, GDI, thread milik aplikasi | Apakah aplikasi ini sendiri membebani PC? |
| `dampak` | Sekitar 30 detik setelah Mode Game menyala | Perubahan RAM, jumlah proses, dan prosesor | Apa yang langsung berubah? |
| `uji_mode` | Selesai mengukur dalam satu sesi | FPS, 1% low, dan sendatan dengan dan tanpa Mode Game, serta selisih tiap pasangan | Apakah Mode Game benar-benar membantu? |
| `siap_file` | Selesai menyiapkan atau mempelajari file game | Jumlah MB, lama, dan persen bacaan yang melewati cache Windows | Apakah file game sempat disiapkan? |
| `sesi_game` | Selesai bermain game terdaftar | FPS, 1% low, sendatan per menit, dengan atau tanpa Mode Game | Bagaimana kelancaran game sehari-hari? |

## Cara dampak Mode Game diukur

- FPS dibaca dari catatan Windows (ETW) setiap kali game menampilkan frame lewat DirectX 9 sampai 12. Aplikasi tidak menyentuh proses game. Game Vulkan dan OpenGL belum terbaca.
- 45 detik pertama tiap sesi dibuang karena berisi layar muat. Sesi yang terukur kurang dari 2 menit tidak dipakai.
- **1% low** adalah FPS pada 1% frame paling lambat, yang paling terasa sebagai tersendat.
- Pengguna cukup menyalakan Mode Game dan bermain. Setelah 45 detik, aplikasi mengukur 8 bagian masing-masing 30 detik dengan urutan jalan, jeda, jeda, jalan, jalan, jeda, jeda, jalan. Urutan ini membuat perubahan adegan yang perlahan saling meniadakan.
- Setelah setiap pergantian, 10 detik dibuang. Saat pindah jendela, bagian yang sedang diukur diulang.
- Yang ikut dijeda: paket daya, layanan latar, dan prioritas game. Pelepasan cache RAM dan aplikasi yang ditutup hanya terjadi sekali saat Mode Game menyala, jadi pengaruhnya **tidak** termasuk dalam selisih.
- "Lebih lancar" atau "lebih lambat" hanya ditulis bila rata-rata selisih 4 pasang bagian minimal 3% dan rentang kepercayaan 95%-nya tidak menyentuh nol. "Tidak ada beda" berarti rentangnya di dalam 5%. Selain itu hasilnya belum pasti dan diukur lagi pada sesi berikutnya, paling banyak 3 kali lalu digabung.
- Game yang hasilnya sudah jelas diukur lagi setelah 14 hari, atau lewat tombol **Ukur ulang**.

Bila tampilan macet lebih dari beberapa detik, laporan menyebut kapan dan keadaannya: `Ready` berarti kehabisan giliran prosesor, `Wait` berarti menunggu sesuatu.

## Cara file game disiapkan

- Selama 10 menit pertama permainan, aplikasi mencatat bagian file mana yang dibaca game lewat catatan Windows (ETW). Isi file dan proses game tidak disentuh. Hanya folder game itu yang dicatat, di `%APPDATA%\Bernka PC Maintenance\muat`.
- Di sesi berikutnya, bagian itu dibaca lebih dulu ke cache Windows, paling banyak 6 GB atau setengah RAM yang longgar setelah disisakan 2 GB. Cache ini langsung dilepas bila game membutuhkan RAM.
- Pembacaannya memakai prioritas drive rendah supaya tidak berebut dengan game.
- File yang berubah karena pembaruan game dipelajari ulang. Game yang membaca langsung dari drive tanpa cache Windows tidak bisa dibantu, dan aplikasi menuliskannya.

## Aturan analisis

| Tingkat | Syarat | Label | Tindak lanjut |
| --- | --- | --- | --- |
| Mendesak | Aplikasi berhenti mendadak, atau ada `crash` | `keandalan`, `error` | Minta file log, perbaiki di rilis berikutnya |
| Mendesak | Mode Game terbukti menurunkan FPS | `mode-game` | Coba opsinya satu per satu |
| Penting | Fitur gagal 5% ke atas, atau 3 kali | `fitur-gagal` | Cocokkan dengan error bernama sama |
| Penting | Error lain, atau handle naik dua kali lipat | `error`, `performa` | Perbaiki sesuai jumlah PC terdampak |
| Perlu dicek | Prosesor di atas 2%, RAM di atas 200 MB, atau 3 kali macet | `performa` | Ukur ulang setelah diperbaiki |
| Perlu dicek | Drive SATA atau NVMe tidak terbaca | `drive` | Tambahkan ke uji otomatis |
| Perlu dicek | Versi bukan yang terbaru | `versi-lama` | Minta memperbarui dulu |

Menggabungkan banyak laporan untuk membandingkan antarversi:

    python3 alat/analisis.py laporan1.json Bernka-log-*.zip

Hasilnya menunjukkan berhenti mendadak per 100 jam, fitur yang gagal, error tersering, dan median dampak Mode Game.

## Privasi

- **Ada di laporan:** versi aplikasi dan Windows, prosesor, RAM, kartu grafis, model dan kondisi drive, setelan Mode Game, ringkasan log, dan nama game (bisa dimatikan).
- **Tidak ada:** nama pengguna, nama PC, folder pribadi, email, dan nomor seri drive.
- **File log lengkap** hanya dibuat bila tombol **Simpan file log** diklik. Penyamaran dilakukan otomatis dan bisa saja melewatkan sesuatu, jadi baca dulu sebelum melampirkannya.

## Untuk yang mengubah format

Laporan memakai `"skema": 1`. Menambah kolom baru tidak perlu menaikkan nomornya. Bila arti kolom lama berubah, naikkan nomornya di `Perf.cs` dan dukung kedua nomor di `alat/analisis.py`.
