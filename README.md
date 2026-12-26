# Dermaga Senja: Simulator Memancing 3D

Game memancing 3D orientasi landscape, dibuat dengan Unity 6000.7.1f1 (URP). Semua model dibuat lewat skrip Blender Python, tanpa bentuk primitif Unity.

## Cara bermain

| Aksi | Keyboard | Sentuh / mouse |
| --- | --- | --- |
| Atur tenaga, lempar | Tahan lalu lepas Spasi | Tahan lalu lepas tombol bulat |
| Tarik saat ikan menggigit | Spasi | Tombol bulat |
| Gulung senar | Tahan Spasi | Tahan tombol bulat |
| Arahkan joran | A / D atau panah | Tombol panah kiri |
| Lompat waktu | - | Ketuk jam |

Lepas tombol saat bar ketegangan merah. Arahkan joran berlawanan dengan arah ikan agar senar lebih ringan.

## Isi

- 8 spesies: Nila, Mas, Kakap Merah, Kerapu, Barakuda, Tuna Sirip Biru, Pari, dan Hiu Martil (bos malam).
- Toko joran, senar, dan umpan, serta ensiklopedia ikan dengan rekor berat.
- Siklus Pagi, Siang, Senja, dan Malam dengan lentera dan mercusuar.

## Membangun dari sumber

1. Buka folder ini dengan Unity 6000.7.1f1.
2. Jalankan menu **Fishing > 1. Setup Project**, lalu **Fishing > 2. Build Windows**.
3. Untuk membuat ulang aset, jalankan skrip di `Tools/Blender` dengan Blender 4.5:

```
blender --background --python Tools/Blender/build_env.py
blender --background --python Tools/Blender/build_fish.py -- Nila Mas
```

Untuk APK, pasang modul Android di Unity Hub, lalu jalankan **Fishing > 3. Build Android APK** (ARM64, Android 8.0 ke atas). APK rilis ditandatangani dengan kunci debug, jadi hanya untuk pemasangan langsung, bukan Play Store.

## Lisensi aset pihak ketiga

- Tekstur PBR: [Poly Haven](https://polyhaven.com), CC0.
- Font Poppins: SIL Open Font License 1.1 (`Assets/Resources/Fonts/OFL.txt`).
- Audio: disintesis oleh `Tools/Blender/build_media.py`.
