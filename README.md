# Hamster Sprint - Time Trial

<img width="1043" height="529" alt="image" src="https://github.com/user-attachments/assets/73795f7f-eb5d-4585-896f-e533bbde0e8b" />

<img width="1076" height="533" alt="image" src="https://github.com/user-attachments/assets/a980fcbf-e36a-402e-866e-a3ff361a014f" />



Buka dengan Unity 6000.6.0f1. Scene awal ada di `Assets/Scenes/HamsterMenu.unity`.

## Cara bermain

- Setiap peta memiliki 12 wortel. Satu wortel memberi satu poin dan hanya muncul sekali per peta. Setelah semua wortel terkumpul, peta prosedural berikutnya dimuat otomatis dengan platform bertingkat, lereng, rintangan, dan posisi item baru. Skor dan sisa waktu ikut terbawa.
- Waktu awal adalah 5 menit. Item jam berwarna mint menambah 10 detik. Jam baru dapat muncul 16 detik setelah jam sebelumnya diambil.
- Penjaga melihat ke arah sorotan cahaya dan bisa mendengar bola bergulir. Ikon **!** merah muncul saat mengejar, ikon **?** kuning muncul saat mencari, dan ikon disembunyikan saat patroli.
- Ronde berakhir saat waktu habis atau pemain tertangkap. Skor tertinggi disimpan secara lokal.
- Gunakan **WASD**, tombol **panah**, atau **stik kiri** untuk bergerak. Tekan **R** di layar hasil untuk memulai ulang dari peta pertama atau **Esc** untuk kembali ke menu.

## Build Windows

Pilih **Hamster Sprint → Build Windows** di Unity Editor dengan lisensi aktif. Hasil build berada di folder `HamsterSprint-Windows` di samping folder proyek. Kredit aset ada di `Assets/HamsterSprint/Asset_Credits.txt`.

## Ringkasan pengerjaan

Dari tutorial Roll-a-Ball, saya mempelajari cara menggerakkan bola dengan Rigidbody, mendeteksi item yang diambil, dan menggunakan NavMesh untuk navigasi musuh. Saya mengembangkan game menjadi Time Trial 5 menit dengan 12 wortel per peta, item bonus 10 detik, dan peta prosedural berikutnya yang dimuat otomatis setelah semua wortel terkumpul. Saya juga menambahkan platform dengan bentuk dan ketinggian berbeda serta indikator animasi **!** merah saat penjaga mengejar dan **?** kuning saat mencari. Kendala utamanya adalah memastikan lereng bisa dilalui dan item bisa dijangkau. Skrip berhasil dikompilasi, tetapi pengujian Play Mode masih terhambat karena layanan lisensi Unity gagal terhubung.
