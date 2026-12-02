<p align="center">
  <img src="assets/branding/nexora-logo.svg" alt="Logo NEXORA Enterprise Point of Sale" width="380" />
</p>

<h1 align="center">NEXORA Point of Sale</h1>

<p align="center">
  Platform Point of Sale (POS) desktop sumber terbuka, luring-pertama (<em>offline-first</em>), dan berarsitektur modular untuk operasional toko ritel, kedai kopi, restoran, apotek, toko roti, supermarket, hingga grosir.
</p>

<p align="center">
  <strong>C# &amp; .NET 8 LTS</strong> · <strong>Avalonia UI 11.3</strong> · <strong>SQLite + SQLCipher (AES-256)</strong> · <strong>Lisensi GNU AGPL-3.0</strong>
</p>

---

## Ringkasan Proyek

**NEXORA** dirancang sebagai sistem operasional kasir dan manajemen bisnis terpadu yang berjalan sepenuhnya di komputer lokal tanpa membutuhkan koneksi internet, basis data awan (*cloud*), maupun langganan berbayar. Seluruh transaksi penjualan, pemotongan stok FIFO/Rata-Rata Tertimbang, catatan kasir, analitik keuangan, radar anomali operasional, dan cadangan terenkripsi disimpan di basis data lokal berstandar enkripsi SQLCipher.

---

## Tangkapan Layar Aplikasi Nyata

Seluruh tangkapan layar di bawah diambil langsung dari jendela aplikasi `Nexora.Desktop` yang berjalan secara nyata terhadap basis data SQLCipher lokal.

### Kasir POS (Tema Terang & Tema Gelap)

| Tema Terang (Soft Ivory &amp; Deep Slate) | Tema Gelap (Shift Malam) |
|---|---|
| ![Kasir POS Tema Terang](docs/screenshots/02-kasir-pos-terang.png) | ![Kasir POS Tema Gelap](docs/screenshots/03-kasir-pos-gelap.png) |

### Keuangan, Dapur KDS LAN &amp; Pusat Perangkat Keras

| Keuangan, Laba &amp; Ekspor Laporan | Meja, Dapur KDS &amp; Sinkronisasi LAN | Pusat Integrasi Perangkat Keras |
|---|---|---|
| ![Keuangan dan Laporan](docs/screenshots/04-keuangan-laporan.png) | ![Dapur KDS dan LAN](docs/screenshots/05-dapur-meja-lan.png) | ![Pusat Perangkat Keras](docs/screenshots/06-pusat-hardware.png) |

### Autentikasi PIN Terminal Terkunci

<p align="center">
  <img src="docs/screenshots/01-layar-kunci-pin.png" alt="Layar Kunci dan Autentikasi PIN NEXORA" width="760" />
</p>

---

## Fitur Utama yang Diimplementasikan

- **Kasir Point of Sale (POS)**: Pencarian cepat Barcode, SKU, dan PLU; kisi katalog berfoto produk nyata; pemilih varian dan modifier; multi-sesi keranjang paralel; fitur Parkir dan Lanjutkan transaksi dengan reservasi stok; perhitungan pajak inklusif/eksklusif serta pembulatan berbasis `decimal`; promo Happy Hour; pembayaran terpecah (*split payment*) multi-metode; idempotensi anti-pengiriman ganda; pembatalan (*void*) dan retur berotorisasi PIN supervisor; serta pratinjau dan cetak ulang struk kustom.
- **Kasir &amp; Manajemen Shift**: Autentikasi PIN menggunakan `PBKDF2-SHA512` berbatas laju percobaan gagal, RBAC 6 peran dan 20 hak akses granular, buka/tutup shift, kas masuk/keluar/setor tunai/setor brankas, serah terima shift, pembukaan laci kas berotorisasi, dan perhitungan selisih kas otomatis.
- **Inventori Multi-Gudang &amp; Pengadaan**: Katalog produk, kategori, merek, satuan ukur dan konversi, banyak gudang, pelacakan Batch, Lot, Tanggal Kedaluwarsa, dan Nomor Seri, metode penilaian HPP **FIFO** maupun **Rata-Rata Tertimbang**, penyesuaian stok, transfer antar gudang, stock opname, peringatan stok menipis, pesanan pembelian (PO), penerimaan barang, serta resep dan pemotongan bahan baku otomatis untuk usaha makanan dan minuman.
- **Keuangan Bisnis, CRM &amp; Ekspor Laporan**: Laporan penjualan kotor/bersih, HPP aktual, laba kotor, laba bersih, beban operasional, hutang usaha, piutang usaha, arus kas, anggaran bulanan, rekonsiliasi pembayaran, performa kasir, grafik interaktif LiveCharts2 berbasis data transaksi nyata, ekspor ke **CSV**, **Excel (`.xlsx`)**, dan **PDF**, serta CRM pelanggan (tingkat keanggotaan, poin loyalitas, voucher, dompet kredit toko, segmentasi, dan umpan balik).
- **Restoran, Kafe &amp; Sinkronisasi Dapur LAN**: Tata letak meja per zona, antrean Kitchen Display System (KDS), pemanggilan ulang pesanan (*recall*), serta sinkronisasi jaringan lokal TCP/IP tanpa internet dilengkapi kotak keluar persisten, perlindungan duplikat, deteksi konflik versi, dan pemulihan saat terminal dapur luring sementara.
- **Radar Anomali Kasir (Pendukung Keputusan)**: Mendeteksi pola pembatalan berulang, retur bernilai besar, diskon berlebih, penurunan harga manual, pembukaan laci kas manual, selisih kas shift, pengurangan stok non-penjualan, serta aktivitas di luar jam operasi standar. Setiap peringatan menyertakan alasan berbasis bukti, mendukung investigasi maupun penandaan positif palsu, dan tidak pernah menghapus log audit.
- **Pusat Integrasi Perangkat Keras**: Deteksi antarmuka port serial OS dan antrean printer Windows, protokol ESC/POS 58mm/80mm, pulsa laci kasir `ESC p`, label ZPL, layar tiang 2x20, pengurai timbangan serial, klasifikasi pemindai USB HID/QR, daftar profil kompatibilitas terdokumentasi, serta riwayat log diagnostik.
- **Multi-Bisnis &amp; Manajemen Gambar Produk**: Pemisahan penuh data antar profil bisnis dengan 11 templat industri (`KedaiKopi`, `Restoran`, `Ritel`, `Supermarket`, `Kelontong`, `Apotek`, `Fashion`, `Elektronik`, `Grosir`, `TokoRoti`, `Kustom`), serta unggah, validasi *magic-byte*, pemotongan, dan pembuatan *thumbnail* gambar produk via `SkiaSharp` dengan perlindungan *path traversal*.
- **Keamanan, Backup &amp; Aksesibilitas WCAG 2.2 AA**: Enkripsi basis data SQLCipher AES-256 dengan kunci terproteksi Windows DPAPI, cadangan terenkripsi `.nxbackup` (`AES-256-GCM`), verifikasi `PRAGMA integrity_check`, Tema Terang/Gelap/Kontras Tinggi, skala huruf hingga `1.30x`, pengurangan animasi, serta pintasan keyboard terminal.

---

## Tumpukan Teknologi

- **Bahasa &amp; Runtime**: C# 12 pada **.NET 8.0 LTS**
- **Antarmuka Desktop**: **Avalonia UI 11.3.23**, XAML terkompilasi, **CommunityToolkit.Mvvm**, **LiveCharts2**, **LucideAvalonia**
- **Basis Data &amp; Enkripsi**: **Entity Framework Core 8.0.34**, **Microsoft.Data.Sqlite.Core**, **SQLitePCLRaw.bundle_e_sqlcipher** (mode WAL &amp; Foreign Key aktif)
- **Validasi, Logging &amp; Ekspor**: **FluentValidation**, **Serilog**, **ClosedXML**, **PDFsharp 6.2.4** (MIT), **SkiaSharp**, **System.IO.Ports**
- **Pengujian**: **xUnit**, **Avalonia.Headless.XUnit**

---

## Struktur Solusi Modular

- `src/Nexora.Domain` : Entitas bisnis, kebijakan moneter `decimal`, enum hak akses, dan pengecualian domain.
- `src/Nexora.Application` : Kontrak layanan, DTO record, dan validator `FluentValidation`.
- `src/Nexora.Security` : Hashing PIN, evaluasi RBAC, proteksi kunci lokal DPAPI, enkripsi cadangan AES-256-GCM, dan proteksi path.
- `src/Nexora.Persistence` : Konteks EF Core, migrasi SQLite/SQLCipher, layanan checkout atomik, inventori FIFO, kasir, pelanggan, radar anomali, dan backup/restore.
- `src/Nexora.Hardware` : Protokol ESC/POS, Raw Windows Spooler, Serial RS-232, HID wedge, dan diagnostik perangkat.
- `src/Nexora.Reporting` : Agregasi keuangan, template struk, serta generator ekspor CSV, Excel, dan PDF.
- `src/Nexora.Infrastructure` : Pengelola gambar SkiaSharp, sinkronisasi TCP KDS LAN, konfigurasi lokal, dan registrasi DI.
- `src/Nexora.Desktop` : Aplikasi desktop Avalonia UI MVVM beserta 9 modul antarmuka dan aset berlisensi CC0.
- `tests/Nexora.Tests` : Pengujian unit logika moneter, keamanan, protokol perangkat, validasi, dan gambar.
- `tests/Nexora.IntegrationTests` : Pengujian integrasi SQLCipher, transaksi atomik FIFO, shift, LAN TCP, backup/restore, serta UI headless Avalonia.

---

## Instalasi dan Menjalankan Aplikasi

### Instalasi Cepat Siap Pakai (Tinggal Klik)

Unduh pemasang resmi sesuai sistem operasi komputer kasir Anda di halaman [Releases](https://github.com/hairift/Point-of-Sale/releases):

- **Windows 10/11 (x64 & ARM64)**: Unduh `Nexora-Setup-v1.1.0-win-x64.exe` -> klik dua kali -> ikuti wizard Setup, setujui lisensi GNU AGPL-3.0, dan jalankan langsung dari ikon Desktop atau Menu Mulai.
- **Linux (Ubuntu/Debian/Mint/Fedora/Arch)**: Unduh `nexora_1.1.0_amd64.deb` (klik dua kali / `sudo apt install ./nexora_1.1.0_amd64.deb`) atau `Nexora-v1.1.0-linux-x64.AppImage` (jadikan executable lalu klik dua kali) atau `Nexora-Installer-v1.1.0-linux-x64.tar.gz` (`./install-nexora.sh`).
- **macOS (Apple Silicon M1-M4 & Intel)**: Unduh `Nexora-v1.1.0-macOS-arm64.dmg` (atau `macOS-x64.dmg`), buka DMG lalu seret **NEXORA.app** ke **Applications**.

Langkah lengkap mengatasi SmartScreen/Gatekeeper serta persiapan menuju operasional produksi kasir dijelaskan pada [Panduan Instalasi & Persiapan Produksi](docs/PANDUAN_INSTALASI.md).

### Menjalankan dari Kode Sumber

Prasyarat: **.NET 8.0 SDK**.

```bash
git clone https://github.com/hairift/Point-of-Sale.git
cd Point-of-Sale
dotnet restore Nexora.sln
dotnet build Nexora.sln
dotnet run --project src/Nexora.Desktop/Nexora.Desktop.csproj
```

Akun awal saat inisialisasi pertama (segera ganti PIN setelah masuk):
- Pemilik (`OWNER01`), PIN bawaan: `123456`
- Kasir Utama (`KASIR01`), PIN bawaan: `112233`

### Menjalankan Seluruh Pengujian Otomatis

```bash
dotnet test Nexora.sln --verbosity normal
```

---

## Dokumentasi Lengkap (Bahasa Indonesia)

Seluruh panduan teknis, pengguna, basis data, perangkat keras, dan keamanan tersedia di direktori `docs/`:

- [Arsitektur Sistem](docs/ARSITEKTUR.md)
- [Desain Basis Data](docs/DESAIN_DATABASE.md)
- [Panduan Pengguna Kasir](docs/PANDUAN_PENGGUNA.md)
- [Panduan Administrator &amp; Bisnis](docs/PANDUAN_ADMIN.md)
- [Panduan Pengembang](docs/PANDUAN_PENGEMBANG.md)
- [Panduan Instalasi &amp; Publikasi](docs/PANDUAN_INSTALASI.md)
- [Panduan Perangkat Keras](docs/PANDUAN_HARDWARE.md)
- [Panduan Keamanan](docs/PANDUAN_KEAMANAN.md)
- [Panduan Backup &amp; Restore](docs/PANDUAN_BACKUP_RESTORE.md)
- [Panduan Pengujian](docs/PANDUAN_PENGUJIAN.md)
- [Panduan Aksesibilitas](docs/PANDUAN_AKSESIBILITAS.md)
- [Riwayat Perubahan](docs/RIWAYAT_PERUBAHAN.md)

---

## Lisensi Sumber Terbuka

Proyek **NEXORA** dirilis di bawah lisensi **GNU Affero General Public License v3.0 (GNU AGPL-3.0)** ([LICENSE](LICENSE)).

- **Hak Pengguna**: Anda bebas menjalankan, mempelajari kode sumber, memodifikasi, dan mendistribusikan ulang perangkat lunak ini untuk keperluan pribadi maupun komersial tanpa biaya langganan.
- **Kewajiban Pengguna**: Jika Anda mendistribusikan salinan atau modifikasi perangkat lunak ini (termasuk menyediakannya melalui jaringan kepada pengguna lain), Anda wajib menyertakan teks lisensi GNU AGPL-3.0, mencantumkan perubahan yang dibuat, serta membuka kode sumber lengkap di bawah lisensi yang sama.

Informasi kompatibilitas dependensi pihak ketiga dan atribusi foto CC0 didokumentasikan secara rinci pada [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md) dan [ASSETS_LICENSES.md](ASSETS_LICENSES.md).
