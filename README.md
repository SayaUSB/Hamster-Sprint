# Hamster Sprint – Time Trial

Buka dengan Unity 6000.6.0f1. Scene awal ada di Assets/Scenes/HamsterMenu.unity.

- Setiap 12 wortel, level berikutnya dimuat otomatis dengan platform bertingkat, lereng, rintangan, dan posisi item baru. Skor total dan sisa waktu ikut terbawa. Retry memulai permainan baru dari level pertama. NavMesh dibangun ulang mengikuti rintangan.
- Mulai dengan 5 menit. Setiap peta memiliki 12 wortel. Satu wortel memberi satu poin dan hanya muncul sekali per peta.
- Item jam mint menambah 10 detik. Jam baru dapat muncul 16 detik setelah jam sebelumnya diambil.
- Ronde berakhir saat waktu habis atau penjaga menangkap pemain. Skor tertinggi disimpan secara lokal. Penjaga melihat ke arah cone cahaya dan bisa mendengar bola bergulir. Tanda ! merah muncul saat mengejar, tanda ? kuning saat mencari, dan patroli tidak menampilkan ikon.
- Gunakan WASD, panah, atau stik kiri. Tekan R untuk Retry di layar hasil dan Esc untuk kembali ke menu.

Pilih Hamster Sprint > Build Windows dari editor yang memiliki lisensi aktif. Hasil build berada di folder HamsterSprint-Windows di samping folder proyek. Kredit aset ada di Assets/HamsterSprint/Asset_Credits.txt.
