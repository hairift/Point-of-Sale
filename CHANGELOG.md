# Catatan Rilis NEXORA

Format penulisan mengacu pada konvensi rilis terstruktur berdasarkan tanggal rilis resmi.

## [1.1.0] - 2026-12-02

### Ditambahkan
- Paket pemasang siap pakai lintas sistem operasi untuk pengguna akhir:
  - **Windows Setup `.exe`** (`installer/windows/nexora-setup.iss`) berbasis Inno Setup 6 lengkap dengan layar sambutan, penerimaan lisensi GNU AGPL-3.0, informasi akun awal, pintasan Desktop & Menu Mulai, opsi instalasi per pengguna tanpa admin, serta pencopotan pemasangan bersih (`Uninstaller`).
  - **Skrip pemasang Windows ZIP portabel** (`installer/windows/Install-Nexora.ps1`) sebagai alternatif satu klik untuk arsip portabel.
  - **Paket Linux Multi-Distro** (`installer/linux/build-deb.sh`, `build-appimage.sh`, `install-nexora.sh`, `uninstall-nexora.sh`, `nexora.desktop`) untuk distribusi `.deb` (`amd64`/`arm64`), `.AppImage` portabel, dan tarball pemasang otomatis.
  - **Paket macOS** (`installer/macos/Info.plist`, `build-dmg.sh`, `install-macos.sh`) untuk membangun bundel `NEXORA.app` dan disk image `.dmg` (`arm64` Apple Silicon & `x64` Intel) dengan penandatanganan ad-hoc.
- Ikon aplikasi multi-platform resmi NEXORA (`nexora.ico`, `nexora-256.png`, `nexora-icon-{128,256,512}.png`, `nexora.icns`) yang tersemat pada biner eksekusi Windows maupun jendela desktop Avalonia.
- Alur otomatisasi CI & Rilis Multi-OS GitHub Actions (`.github/workflows/ci-release.yml`) untuk menguji pada `ubuntu-latest` dan `windows-latest` serta menerbitkan artefak Windows, Linux, dan macOS beserta checksum `SHA256SUMS.txt`.

### Diperbaiki
- Perluasan pencarian font TrueType sistem lintas-platform pada `ResolverFontPdfNexora` (`src/Nexora.Reporting`) agar ekspor PDF laporan dan struk berjalan mulus di berbagai distro Linux (`DejaVu`, `Liberation`, `Noto`, `Ubuntu`, `FreeSans`) maupun macOS (`Arial.ttf`, `Arial Bold.ttf`, `Courier New.ttf`).
- Dokumentasi lengkap persiapan produksi kasir bagi pengguna awam di `docs/PANDUAN_INSTALASI.md` dan `README.md`.

## [1.0.0] - 2026-12-02

### Ditambahkan
- Arsitektur Clean Architecture 10 proyek (`Nexora.Domain`, `Nexora.Application`, `Nexora.Security`, `Nexora.Persistence`, `Nexora.Hardware`, `Nexora.Reporting`, `Nexora.Infrastructure`, `Nexora.Desktop`, `Nexora.Tests`, `Nexora.IntegrationTests`) dengan `.NET 8 LTS` dan `Avalonia UI 11.3`.
- Persistensi luring SQLite dengan enkripsi **SQLCipher AES-256**, mode WAL, penegakan Foreign Key, serta migrasi skema EF Core (`InisialisasiSkemaNexora`).
- Modul Kasir POS lengkap: pencarian cepat Barcode/SKU/PLU, multi-sesi keranjang, parkir & lanjutkan transaksi dengan reservasi stok, varian & modifier, promo Happy Hour, pajak inklusif/eksklusif, pembulatan moneter presisi `decimal`, split payment multi-metode, idempotensi anti-duplikasi, pembatalan (void) berotorisasi PIN, retur/penukaran, dan cetak ulang struk kustom.
- Manajemen Kasir & Shift: autentikasi PIN PBKDF2-SHA512 berbatas laju, RBAC 6 peran & 20 hak akses granular, buka/tutup shift, kas masuk/keluar/drop, serah terima shift, serta rekonsiliasi selisih kas.
- Pusat Integrasi Perangkat Keras: deteksi port serial OS (`COM`) & Windows Print Spooler, protokol ESC/POS (58mm/80mm & pulsa laci `ESC p`), label ZPL, layar tiang 2x20, pengurai timbangan serial, klasifikasi pemindai HID/QR, profil kompatibilitas eksplisit, dan log diagnosa perangkat.
- Manajemen Inventori & Pembelian: multi-gudang, batch, lot, kedaluwarsa, nomor seri, metode HPP FIFO dan Rata-Rata Tertimbang, stock opname, transfer antar gudang, pesanan pembelian (PO), penerimaan barang, serta resep bahan baku F&B.
- Keuangan, Pelaporan & CRM: laporan penjualan, laba kotor/bersih, HPP aktual, beban operasional, hutang/piutang usaha, anggaran bulanan, grafik LiveCharts2 berbasis data nyata, ekspor CSV/Excel/PDF, serta CRM pelanggan, tingkat loyalitas, poin, voucher, dompet kredit toko, dan umpan balik.
- Modul Restoran, Kafe & LAN KDS: tata letak meja per zona, antrean Kitchen Display System (KDS), recall pesanan, dan sinkronisasi TCP LAN lokal persisten tanpa internet dengan pencegahan duplikasi dan pemulihan luring.
- Radar Anomali Kasir (pendukung keputusan berbasis bukti lokal), manajemen gambar produk (validasi magic-byte, crop, thumbnail SkiaSharp, proteksi path traversal), serta cadangan terenkripsi AES-256-GCM `.nxbackup` dan pemulihan kerusakan basis data.
- Aksesibilitas antarmuka WCAG 2.2 AA: Tema Terang, Tema Gelap, Mode Kontras Tinggi, Skala Ukuran Teks (0.9x - 1.3x), Mode Kurangi Animasi, pintasan keyboard terminal, serta label aksesibilitas kontrol.
