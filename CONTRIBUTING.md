# Panduan Kontribusi NEXORA

Terima kasih telah berpartisipasi dalam pengembangan sumber terbuka **NEXORA** (Enterprise Point of Sale). Dokumen ini mengatur alur kerja pengembang, standar kode berbahasa Indonesia, dan aturan mutu sebelum mengirimkan *pull request*.

## Prinsip Pengembangan

1. **Luring-Pertama (Offline-First)**: Fitur inti penjualan, inventori, kasir, laporan, perangkat keras, dan keamanan wajib beroperasi penuh tanpa akses internet.
2. **Integritas Moneter**: Seluruh perhitungan uang dan stok wajib memakai tipe `decimal` di dalam batas transaksi basis data yang atomik.
3. **Standar Penamaan & Dokumentasi Bahasa Indonesia**: Variabel, metode, properti domain, komentar bisnis, pesan galat, dan dokumentasi wajib menggunakan Bahasa Indonesia yang jelas dan konsisten (kecuali kontrak API kerangka kerja/protokol resmi seperti ESC/POS atau EF Core).
4. **Pengujian Wajib**: Setiap perubahan logika bisnis harus disertai pengujian unit (`Nexora.Tests`) dan/atau pengujian integrasi (`Nexora.IntegrationTests`) yang lulus lewat `dotnet test Nexora.sln`.
5. **Kepatuhan Lisensi GNU AGPL-3.0**: Pastikan setiap dependensi atau aset baru kompatibel dengan GNU AGPL-3.0 dan tercatat di `THIRD_PARTY_LICENSES.md` atau `ASSETS_LICENSES.md`.

## Langkah Berkontribusi

1. Fork repositori ini dan buat cabang baru dari `main` (`git checkout -b fitur/nama-fitur`).
2. Pastikan `.NET 8 LTS SDK` terpasang dan jalankan:
   ```bash
   dotnet restore Nexora.sln
   dotnet build Nexora.sln
   dotnet test Nexora.sln
   ```
3. Pastikan tidak ada logika bisnis di berkas code-behind XAML (`*.axaml.cs`).
4. Perbarui dokumen relevan pada folder `docs/` dan catat perubahan Anda di `CHANGELOG.md` serta `docs/RIWAYAT_PERUBAHAN.md`.
5. Kirimkan *pull request* dengan deskripsi perubahan, alasan teknis, dan hasil pengujian yang dijalankan.
