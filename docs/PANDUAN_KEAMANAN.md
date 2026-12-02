# Panduan Keamanan dan Model Ancaman NEXORA

Dokumen ini menjelaskan kontrol keamanan yang diterapkan pada platform desktop NEXORA, asumsi operasional, serta batasannya. NEXORA **tidak** mengklaim keamanan mutlak 100%, melainkan menerapkan prinsip *security-by-design* berlapis untuk lingkungan kasir luring.

## 1. Kontrol Keamanan Utama

| Lapisan | Implementasi Teknis |
|---|---|
| Hashing Kredensial Kasir | `PBKDF2-SHA512` 120.000 iterasi dengan salt CSPRNG 16 byte per akun (`LayananKeamanan.BuatHashPin`) dan pembandingan waktu-konstan `CryptographicOperations.FixedTimeEquals`. |
| Pembatasan Laju Login | Akun dikunci sementara selama `MenitPenguncianAkun` (bawaan 5 menit) setelah kegagalan PIN berturut-turut melampaui `MaksimalPercobaanPinGagal` (bawaan 5 kali). Setiap kegagalan dicatat ke `LogAudit`. |
| Kendali Akses (RBAC) | Enum `[Flags] HakAkses` (20 izin granular) dipetakan ke 6 peran (`Pemilik`, `Manajer`, `Supervisor`, `Kasir`, `Gudang`, `Dapur`). Operasi kritis (void, retur, ubah harga manual, diskon > 15%, buka laci manual) meminta verifikasi PIN otorisator berhak. |
| Enkripsi Basis Data | `SQLCipher` AES-256 melalui `SQLitePCLRaw.bundle_e_sqlcipher`. Kunci acak 256-bit dibuat saat pertama berjalan dan disimpan terenkripsi dengan **Windows DPAPI** (`DataProtectionScope.CurrentUser`) di `%LOCALAPPDATA%\NEXORA\Keamanan\kunci_sqlcipher.dpapi`. Kunci tidak pernah ditulis keras (*hardcoded*) di kode sumber. |
| Cadangan Terenkripsi | Berkas `.nxbackup` memuat snapshot basis data dan manifes SHA-256 yang dienkripsi memakai `AES-256-GCM` dengan penurunan kunci `PBKDF2-SHA256` (150.000 iterasi) dari kata sandi pengguna. |
| Proteksi Berkas & Masukan | Validasi *magic-byte* (JPEG/PNG/WebP), batas ukuran 5 MB, pemrosesan ulang piksel lewat SkiaSharp, penamaan berkas UUID, dan penjagaan kanonik `Path.GetFullPath` untuk memblokir *path traversal*. |
| Jejak Audit Tahan Manipulasi | Tabel `LogAudit` menyimpan stempel waktu UTC dan `HashIntegritas` SHA-256. Tidak ada fungsi penghapusan log di antarmuka maupun layanan aplikasi. |

## 2. Audit Kerentanan Dependensi

Jalankan perintah berikut secara berkala saat pemeliharaan proyek untuk memverifikasi tidak ada paket NuGet dengan kerentanan dikenal:
```bash
dotnet list Nexora.sln package --vulnerable --include-transitive
```

## 3. Praktik Terbaik bagi Administrator Toko

1. Segera ganti PIN bawaan (`OWNER01` = `123456`, `KASIR01` = `112233`) pada tab **Shift & Kasir -> Pengguna & Hak Akses** setelah instalasi awal.
2. Gunakan akun pengguna Windows terpisah dengan hak standar untuk operator kasir harian, sementara hak administrator OS dibatasi hanya untuk pemilik atau teknisi.
3. Simpan cadangan `.nxbackup` pada media eksternal (USB terenkripsi atau NAS lokal terisolasi) menggunakan kata sandi minimal 12 karakter.
