# Panduan Instalasi & Publikasi NEXORA

## 1. Kebutuhan Sistem Minimum

| Komponen | Spesifikasi Minimum |
|---|---|
| Sistem Operasi | Windows 10 / 11 (64-bit), Ubuntu 22.04+, atau macOS 13+ |
| Prosesor | Dual-core x64 / ARM64 2.0 GHz |
| Memori (RAM) | 4 GB (disarankan 8 GB untuk katalog besar dengan gambar) |
| Penyimpanan | 300 MB ruang kosong + ruang pertumbuhan basis data & cadangan lokal |
| Koneksi Internet | Tidak diperlukan (beroperasi luring penuh) |

## 2. Instalasi dari Paket Rilis GitHub (Windows x64)

1. Unduh arsip rilis resmi `Nexora-win-x64-v1.0.0.zip` dari halaman **Releases** repositori GitHub `hairift/Point-of-Sale`.
2. Verifikasi checksum `SHA-256` arsip sesuai berkas `.sha256` yang menyertai rilis.
3. Ekstrak ke folder permanen (misalnya `C:\Aplikasi\NEXORA\`).
4. Jalankan `Nexora.Desktop.exe`.

## 3. Membangun Paket Distribusi Mandiri (Self-Contained)

Untuk membuat biner mandiri tanpa mengharuskan pengguna akhir memasang .NET Runtime secara terpisah:

```bash
dotnet publish src/Nexora.Desktop/Nexora.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o ./publish/win-x64
```

Ganti `-r win-x64` dengan `-r linux-x64` atau `-r osx-arm64` sesuai target sistem operasi toko.

## 4. Lokasi Penyimpanan Data Lokal

Saat aplikasi berjalan pada Windows, data disimpan di folder pengguna lokal berikut (`%LOCALAPPDATA%\NEXORA`):
- Basis data SQLCipher terenkripsi: `Data\nexora.db`
- Kunci SQLCipher terproteksi DPAPI: `Keamanan\kunci_sqlcipher.dpapi`
- Konfigurasi terminal & tema: `Konfigurasi\terminal_lokal.json`
- Gambar produk terproses: `Media\`
- Log operasional Serilog: `Log\nexora-*.log`
