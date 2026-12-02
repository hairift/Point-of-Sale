# Kebijakan Keamanan NEXORA

## Pelaporan Kerentanan

Jika Anda menemukan celah keamanan pada kode sumber, skema enkripsi, kendali akses (RBAC), atau penanganan berkas NEXORA, mohon **tidak** mempublikasikan detail eksploitasi secara terbuka di GitHub Issues sebelum tim pengelola sempat melakukan perbaikan.

Laporkan temuan secara privat melalui fitur **GitHub Security Advisories** pada repositori ini dengan menyertakan:
- Deskripsi komponen yang terdampak dan versi aplikasi.
- Langkah reproduksi yang jelas.
- Dampak potensial terhadap integritas data atau kerahasiaan kredensial lokal.

## Model Ancaman dan Asumsi Keamanan

NEXORA dirancang untuk beroperasi secara lokal (luring) pada komputer kasir atau server toko:

1. **Perlindungan Kredensial Kasir**: PIN kasir dan supervisor di-hash memakai `PBKDF2-SHA512` (120.000 iterasi, salt acak 16-byte CSPRNG per pengguna) serta dibandingkan menggunakan `CryptographicOperations.FixedTimeEquals`. Akun dikunci sementara setelah beberapa kali kegagalan autentikasi berturut-turut.
2. **Enkripsi Basis Data Saat Istirahat (At-Rest)**: Basis data lokal menggunakan `SQLCipher` (AES-256) melalui `SQLitePCLRaw.bundle_e_sqlcipher`. Pada Windows, kunci acak 256-bit dilindungi oleh **Windows DPAPI** (`DataProtectionScope.CurrentUser`) agar tidak pernah di-hardcode di dalam kode sumber.
3. **Cadangan Terenkripsi**: Berkas `.nxbackup` dikemas dengan verifikasi hash `SHA-256` dan dienkripsi menggunakan `AES-256-GCM` dengan penurunan kunci `PBKDF2-SHA256` (150.000 iterasi) dari kata sandi pengguna.
4. **Integritas Audit**: Catatan sensitif pada `LogAudit` memuat `HashIntegritas` SHA-256 dan tidak menyediakan mekanisme penghapusan diam-diam.
5. **Proteksi Masukan & Berkas**: Validasi input memakai `FluentValidation`, penyaringan karakter kontrol, kueri berparameter EF Core/SQLite untuk mencegah SQL injection, validasi magic-byte untuk gambar produk, serta penjagaan kanonik `Path.GetFullPath` untuk mencegah *path traversal*.

## Batasan yang Didokumentasikan

NEXORA **tidak** mengklaim keamanan mutlak (100% aman). Batasan berikut berlaku di lingkungan produksi:
- Pada sistem non-Windows yang tidak memiliki DPAPI, penyimpanan kunci lokal memakai fallback derivasi identitas mesin dengan izin berkas terbatas; administrator Linux/macOS disarankan menggunakan enkripsi partisi penuh (seperti LUKS/FileVault) atau menyetel variabel lingkungan `NEXORA_DB_KEY` dari brankas sistem.
- Jika sistem operasi Windows telah disusupi oleh malware dengan hak pengguna yang sama saat sesi pengguna masuk, penyerang berpotensi mengakses kunci DPAPI pengguna tersebut.
- Sinkronisasi KDS melalui jaringan LAN lokal memakai protokol TCP internal jaringan toko; pastikan jaringan Wi-Fi/LAN lokal dipisahkan menggunakan VLAN atau WPA3 agar tidak dapat diakses publik.
- Pengembang dan pengelola wajib menjalankan pemindaian kerentanan dependensi secara berkala menggunakan `dotnet list package --vulnerable`.
