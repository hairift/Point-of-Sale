# Panduan Administrator & Pengelola Bisnis NEXORA

Panduan ini mencakup pengelolaan katalog, gambar produk, inventori multi-gudang, pengadaan barang, keuangan, CRM, dan radar anomali.

## 1. Multi-Bisnis & Templat Industri

NEXORA memisahkan data produk, stok, transaksi, pelanggan, pemasok, dan laporan per **Profil Bisnis**.
- Buka **Pengaturan & Backup** -> **Buat Profil Bisnis Baru dari Templat Industri**.
- Pilih salah satu dari 11 jenis industri (`KedaiKopi`, `Restoran`, `Ritel`, `Supermarket`, `Kelontong`, `Apotek`, `Fashion`, `Elektronik`, `Grosir`, `TokoRoti`, `Kustom`).
- Centang opsi katalog contoh hanya jika ingin memulai dengan produk contoh berlisensi CC0.
- Atur pajak bawaan (inklusif/eksklusif), metode HPP (`Fifo` atau `RataRataTertimbang`), kebijakan pembulatan, serta sakelar modul aktif.

## 2. Katalog Produk & Manajemen Gambar

Pada menu **Inventori & PO -> Katalog & Gambar Produk**:
- Daftarkan SKU, Barcode, nama produk, kategori, satuan ukur, harga jual, HPP awal, stok awal, dan batas stok minimum.
- Untuk mengunggah foto produk, masukkan lokasi berkas gambar lokal (JPEG, PNG, atau WebP maksimal 5 MB) lalu tekan **Unggah Gambar**. NEXORA memvalidasi tanda tangan biner berkas, memotong gambar menjadi *thumbnail* persegi 256x256, dan menyimpannya dengan nama acak aman beserta hash SHA-256.

## 3. Stok Multi-Gudang, Batch FIFO & Pengadaan (PO)

- Tab **Stok Gudang, Batch & Mutasi** menampilkan saldo tersedia, stok terreservasi, nilai persediaan, peringatan stok menipis, lapisan `BatchStok` beserta tanggal kedaluwarsa, serta buku besar mutasi stok.
- Gunakan **Sesuaikan Stok** untuk opname/koreksi atau **Transfer Gudang** untuk memindahkan stok antarlokasi secara atomik.
- Pada tab **Pemasok & Pembelian (PO)**, daftarkan pemasok, buat PO, dan terima barang beserta nomor batch, nomor lot, dan tanggal kedaluwarsa yang otomatis membentuk lapisan biaya FIFO baru serta hutang usaha (bila bertermin).
- Pada tab **Bahan Baku & Resep**, kelola takaran gram/mililiter bahan baku untuk bisnis makanan dan minuman agar stok bahan berkurang otomatis saat produk terjual.

## 4. Keuangan Bisnis & Ekspor Laporan

Menu **Keuangan & Laporan** menghitung metrik keuangan langsung dari catatan faktur sah, retur, HPP transaksi, beban operasional, hutang, dan piutang:
- Pilih rentang waktu (`Hari Ini`, `7 Hari Terakhir`, `Bulan Ini`, `Tahun Ini`).
- Catat beban operasional (listrik, sewa, kemasan, gaji) pada formulir **Catat Beban Operasional**.
- Ekspor laporan lengkap ke **CSV**, **Excel (`.xlsx` 3 lembar kerja)**, atau **PDF** ke folder `Documents\NEXORA-Laporan`.

## 5. Pelanggan, Loyalitas & Radar Anomali

- Menu **Pelanggan & CRM** mengelola profil pelanggan, segmentasi otomatis (`Baru`, `Pelanggan Aktif`, `VIP`, `Berisiko Churn`), tingkat keanggotaan, poin loyalitas, voucher potongan, isi ulang dompet kredit toko, dan umpan balik pelanggan.
- Menu **Radar Anomali** menganalisis pola void berulang, retur besar, diskon berlebih, ubah harga manual, buka laci manual, selisih kas shift, penyesuaian stok manual besar, serta transaksi di luar jam wajar. Gunakan fitur **Tandai Positif Palsu** atau **Konfirmasi Insiden** disertai catatan investigasi; sistem ini berfungsi sebagai pendukung keputusan berbasis bukti, bukan tuduhan otomatis.
