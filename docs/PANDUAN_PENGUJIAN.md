# Panduan Pengujian & Jaminan Mutu (QA) NEXORA

NEXORA menerapkan pengujian otomatis berlapis menggunakan **xUnit** dan **Avalonia.Headless.XUnit**.

## 1. Menjalankan Seluruh Pengujian

```bash
dotnet test Nexora.sln --verbosity normal
```

Untuk menjalankan proyek unit test atau integrasi secara terpisah:

```bash
dotnet test tests/Nexora.Tests/Nexora.Tests.csproj
dotnet test tests/Nexora.IntegrationTests/Nexora.IntegrationTests.csproj
```

## 2. Cakupan Skenario Pengujian

### Pengujian Unit (`Nexora.Tests`)
- **Presisi Moneter (`KebijakanMoneterTests`)**: Perhitungan pajak inklusif dan eksklusif berbasis `decimal`, pembulatan standar/100/500/1000, serta pemformatan mata uang.
- **Keamanan & RBAC (`KeamananDanRbacTests`)**: Hashing PIN `PBKDF2-SHA512`, pembatasan hak akses peran kasir, enkripsi/dekripsi `AES-256-GCM` termasuk deteksi manipulasi *ciphertext* dan sandi salah, serta pemblokiran *path traversal*.
- **Protokol Perangkat Keras (`HardwareProtokolTests`)**: Pembentukan stream biner ESC/POS (init, potong kertas, kick laci), penguraian keluaran timbangan serial (`kg`, `g`, `lb`), dan klasifikasi masukan pemindai EAN/QR/SKU.
- **Validasi & Gambar Produk (`ValidatorDanGambarTests`)**: Validasi masukan `FluentValidation`, penolakan berkas bukan gambar (*magic-byte mismatch*), pemotongan (*crop*), dan pembuatan *thumbnail* `SkiaSharp`.

### Pengujian Integrasi & UI Headless (`Nexora.IntegrationTests`)
- **Basis Data & Migrasi (`BasisDataDanMigrasiTests`)**: Penerapan migrasi EF Core pada SQLCipher terenkripsi, verifikasi `WAL` dan `PRAGMA foreign_keys = ON`, verifikasi header terenkripsi di disk, isolasi ketat data antar profil bisnis, serta deteksi manipulasi baris `LogAudit`.
- **Checkout & FIFO Atomik (`CheckoutDanInventoriFifoTests`)**: Konsumsi lapisan batch FIFO lintas harga beli yang berbeda, penolakan duplikasi kunci idempotensi, *rollback* atomik saat stok kurang, reservasi stok saat parkir, serta pengembalian stok saat retur dan void berotorisasi PIN.
- **Shift, Rate Limiting & Radar Fraud (`KasirShiftDanRadarFraudTests`)**: Penguncian akun otomatis setelah kegagalan PIN berulang, rekonsiliasi selisih kas penutupan shift, dan pemicuan peringatan bukti Radar Anomali beserta penandaan positif palsu.
- **Sinkronisasi LAN, Laporan, Backup & Konkurensi (`LanDapurDanBackupLaporanTests`)**: Pengiriman TCP LAN luring beserta pemulihan antrean tertunda dan perlindungan duplikat idempoten, pembuatan laporan CSV/Excel/PDF/struk PDF, siklus backup-dan-restore terenkripsi `.nxbackup`, serta 5 transaksi checkout paralel di mode WAL.
- **Aplikasi Desktop Avalonia (`AplikasiDesktopHeadlessTests`)**: Pengujian startup penuh `MainWindow`, autentikasi PIN `OWNER01`, navigasi ke seluruh 9 modul aplikasi, transaksi kasir hingga pratinjau struk, serta pergantian Tema Terang, Gelap, dan Kontras Tinggi.
