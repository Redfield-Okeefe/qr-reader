# SmartformQR / QR Reader

Baseline: **SmartformQR 0.2.0 (Windows x64)**, the original Codex build.

Aplikasi pembaca QR standar untuk JPEG, BMP, PNG dan PDF. Pembacaan dilakukan secara lokal/offline.

## Status repositori

Paket awal `SmartformQR-0.2.0-windows-x64.zip` (107.181.049 byte) adalah hasil publish Windows, bukan source code. Paket binary belum diunggah; simpan sebagai asset GitHub Releases dengan tag `v0.2.0`, setelah memeriksa data contoh dan izin distribusi. Source code asli Codex belum tersedia di repositori ini. Versi UI 0.3.0 belum dimasukkan.

## Fitur baseline

- Pembacaan QR langsung dan pemulihan otomatis.
- Pembacaan gambar dan PDF multipage.
- Salin hasil dan simpan TXT.
- Ekspor PDF SmartForm dengan QR yang dipulihkan.
- Teks QR asli ditampilkan apa adanya (termasuk Base64 apabila payload memang menggunakan Base64).

## Menjalankan paket Windows

1. Ekstrak seluruh isi ZIP ke folder lokal.
2. Jalankan `SmartformQR.exe`.
3. Pilih file gambar/PDF yang diizinkan untuk diuji.
4. Klik **Baca QR** dan pilih baris hasil untuk melihat isi QR.
5. Untuk PDF dengan hasil Pemulihan, gunakan **Ekspor PDF SmartForm**.

Paket Windows x64 mungkin memerlukan Microsoft Visual C++ Redistributable x64 untuk OpenCV.

## Pengembangan dari source asli

Setelah folder source dari Codex tersedia, impor proyek asli (bukan hasil publish). Struktur yang dirujuk dokumentasi paket:

- `src/SmartformQR.Desktop/SmartformQR.Desktop.csproj`
- `src/QrTool/QrTool.csproj`
- Pustaka `SmartForm.QrReader` (net8.0)
- `checks/` untuk pengujian sintetis

Perintah dari dokumentasi asli, hanya dapat dijalankan jika source sudah tersedia:

```powershell
dotnet build src/SmartformQR.Desktop/SmartformQR.Desktop.csproj -c Release
dotnet build src/QrTool/QrTool.csproj -c Release
```

## Dependensi

Lihat [DEPENDENCIES.md](DEPENDENCIES.md). Pertahankan folder notices/lisensi ketika mendistribusikan paket.

## Privasi

Jangan commit PDF nasabah, gambar QR nyata, keluaran TXT/JSON, atau payload hasil scan. Gunakan fixture sintetis tanpa informasi pribadi. Base64 bukan enkripsi.
