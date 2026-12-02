# Catatan Rilis NEXORA

Format penulisan mengacu pada konvensi rilis terstruktur berdasarkan tanggal rilis resmi.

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
