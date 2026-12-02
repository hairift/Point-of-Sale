# Panduan Pencadangan, Pemulihan & Verifikasi Integritas

NEXORA melindungi data transaksi dan stok bisnis dengan mekanisme pencadangan terenkripsi **AES-256-GCM** (`.nxbackup`) dan pemulihan aman berbasis berkas staging.

## 1. Membuat Cadangan Terenkripsi (`.nxbackup`)

1. Masuk sebagai akun dengan hak akses `BackupRestore` (bawaan: `Pemilik`).
2. Buka menu **Pengaturan & Backup**.
3. Tentukan lokasi penyimpanan berkas tujuan (contoh: `D:\CadanganToko\nexora_20261202.nxbackup`).
4. Masukkan **Kata Sandi Enkripsi Cadangan** minimal 8 karakter (disarankan 12+ karakter gabungan huruf, angka, dan simbol).
5. Tekan **Buat Cadangan Terenkripsi**.

Di balik layar, `LayananBackupRestore`:
- Menjalankan `PRAGMA wal_checkpoint(TRUNCATE)` agar seluruh transaksi pada berkas WAL masuk ke berkas utama.
- Mengambil salinan konsisten menggunakan API `SqliteConnection.BackupDatabase`.
- Menghitung hash `SHA-256` dari snapshot basis data dan membungkusnya bersama manifes ke dalam arsip ZIP.
- Mengenkripsi arsip memakai `AES-256-GCM` dengan penurunan kunci `PBKDF2-SHA256` (150.000 iterasi) serta tag autentikasi GCM.

## 2. Memulihkan Basis Data dari Cadangan

1. Buka **Pengaturan & Backup**, isi path berkas `.nxbackup` sumber dan kata sandi enkripsinya.
2. Tekan **Pulihkan dari Cadangan**.
3. Sebelum menyentuh basis data aktif, NEXORA melakukan dekripsi dan memverifikasi tag GCM, memeriksa kecocokan checksum `SHA-256`, serta menjalankan `PRAGMA integrity_check` pada salinan *staging*.
4. Jika lolos seluruh pemeriksaan, salinan pengaman pra-pemulihan (`.pre_restore.bak`) disimpan sementara, berkas `-wal` dan `-shm` lama dibersihkan, lalu basis data aktif diganti secara atomik.

## 3. Verifikasi Integritas & Pemulihan Kerusakan

- Tekan **Periksa Integritas SQLite** untuk menjalankan `PRAGMA integrity_check` dan memastikan versi `SQLCipher` aktif.
- Jika terjadi pemadaman listrik mendadak saat penulisan, gunakan **Pulihkan Kerusakan DB** untuk menjalankan `PRAGMA wal_checkpoint(TRUNCATE)`, `REINDEX`, dan `VACUUM`, atau pulihkan segera dari cadangan `.nxbackup` terbaru.
