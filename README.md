# Dermaga Senja: Simulator Kehidupan Nelayan 3D

Game 3D orientasi landscape tentang hidup sebagai nelayan: melaut, menangkap ikan, menimbangnya di pasar, lalu memakai uangnya untuk alat dan kapal yang lebih baik. Dibuat dengan Unity 6000.7.1f1 (URP). Semua model dibuat lewat skrip Blender Python.

## Alur permainan

1. Dekati perahu di dermaga, naik, lalu kemudikan ke salah satu zona: Dermaga Dangkal, Gugusan Karang, Bangkai Kapal Tua, atau Laut Dalam.
2. Cari kawanan ikan dengan sonar. Umpan yang jatuh dekat kawanan lebih cepat disambar.
3. Simpan tangkapan di Boks Es. Kapasitasnya dihitung dalam kilogram.
4. Bersandar, lalu berjalan ke Pasar Ikan. Hasil jual adalah berat dikali harga pasar hari itu.
5. Belanjakan uang untuk bensin, umpan hidup, joran, reel, senar, Boks Es, dan kapal motor.

Harga berubah setiap hari. Jika bensin habis, perahu masih bisa didayung pulang.

## Kontrol

| Aksi | Sentuh | Keyboard dan mouse |
| --- | --- | --- |
| Berjalan, menyetir, mengarahkan joran | Tuas kiri | W A S D atau panah |
| Memutar kamera | Geser layar | Tarik mouse |
| Aksi utama (naik, timbang, belanja, memancing) | Tombol besar | E |
| Aksi kedua (turun, bersandar, kemudi) | Tombol kecil | F |
| Melempar, menarik, dan menggulung | Tahan tombol besar | Tahan Spasi |
| Mengganti umpan | Ketuk umpan | B |
| Membuka Boks Es | Ikon tas | Tab |
| Melompati waktu | Ketuk jam | Klik jam |

Saat ikan melawan, lepas tombol ketika lingkaran senar memerah dan arahkan joran berlawanan dengan arah ikan.

## Membangun dari sumber

1. Buka folder ini dengan Unity 6000.7.1f1.
2. Jalankan menu **Fishing > 1. Setup Project**, lalu **Fishing > 2. Build Windows**.
3. Untuk APK, pasang modul Android di Unity Hub, lalu jalankan **Fishing > 3. Build Android APK** (ARM64, Android 8.0 ke atas). APK ditandatangani dengan kunci debug, jadi hanya untuk pemasangan langsung, bukan Play Store.

Aset dapat dibuat ulang dengan skrip di `Tools/Blender`. Skrip model memakai Blender 4.5:

```
blender --background --python Tools/Blender/build_env.py
blender --background --python Tools/Blender/build_port.py
blender --background --python Tools/Blender/build_people.py -- fisher
```

`build_sky.py` dan `build_audio_v2.py` memakai Python 3 dengan NumPy dan Pillow.

## Lisensi aset pihak ketiga

- Tekstur PBR: [Poly Haven](https://polyhaven.com), CC0.
- Ikon antarmuka: [Lucide](https://lucide.dev), lisensi ISC (`Assets/Resources/UI/LUCIDE-LICENSE.txt`).
- Font Poppins: SIL Open Font License 1.1 (`Assets/Resources/Fonts/OFL.txt`).
- Audio: disintesis oleh `Tools/Blender/build_media.py` dan `build_audio_v2.py`.
