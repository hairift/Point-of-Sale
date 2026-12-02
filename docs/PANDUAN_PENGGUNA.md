# Panduan Pengguna Kasir NEXORA

Panduan ini disusun untuk kasir, pelayan, dan staf dapur dalam pengoperasian harian NEXORA secara luring di terminal toko.

## 1. Masuk Terminal & Membuka Shift

1. Pilih **Profil Bisnis Aktif** pada layar kunci terminal.
2. Masukkan **Kode Pengguna** dan **PIN Keamanan** (akun awal bawaan: `OWNER01` dengan PIN `123456` atau `KASIR01` dengan PIN `112233`; segera ganti PIN melalui menu **Shift & Kasir**).
3. Tekan **Masuk ke Terminal POS**.
4. Sebelum menerima uang tunai, buka menu **Shift & Kasir**, isi **Kas Awal Laci**, lalu tekan **Buka Shift Kasir**.

## 2. Transaksi Penjualan Cepat (Kasir POS)

- **Pindai Barcode / SKU / PLU**: Ketik atau pindai langsung pada kotak pindai di kiri atas lalu tekan `Enter` untuk menambahkan produk seketika.
- **Pilih dari Kisi Produk**: Gunakan penyaring kategori atau cari nama produk, lalu klik kartu produk. Jika produk memiliki varian ukuran atau modifier tambahan, dialog pemilih akan muncul.
- **Multi-Keranjang**: Tekan **+ Sesi** di pojok kanan atas panel keranjang untuk melayani pelanggan lain secara paralel tanpa menghapus pesanan pertama.
- **Parkir & Lanjutkan Pesanan**: Tekan **Parkir (F8)** untuk menahan keranjang dan mengunci reservasi stok sementara. Pesanan diparkir dapat dipanggil ulang pada tab **Parkir, Riwayat & Retur**.
- **Pembayaran Terpecah (Split Payment)**: Pilih metode (`Tunai`, `QRIS`, `KartuDebit`, `TransferBank`, `DompetPelanggan`, `Voucher`, `KreditTempo`), masukkan nominal sebagian, lalu tekan **+ Split** sebelum melunasi sisa tagihan dengan metode lain.
- **Selesai & Struk**: Tekan **Bayar & Cetak Struk (F4)**. Pratinjau struk akan terbuka dan laci kasir akan menerima pulsa buka otomatis bila pembayaran menggunakan tunai.

## 3. Pembatalan (Void) dan Retur Barang

1. Buka tab **Parkir, Riwayat & Retur**.
2. Pilih faktur transaksi yang dimaksud dari tabel riwayat.
3. Isi **Alasan pembatalan atau retur** dan masukkan **PIN Otorisator** (Supervisor atau Manajer yang memiliki izin `BatalTransaksi` atau `ReturDana`).
4. Tekan **Retur Penuh** untuk pengembalian barang ke stok layak jual, atau **Batalkan (Void)** untuk membatalkan faktur secara menyeluruh.

## 4. Layanan Meja & Dapur (KDS)

- Pada menu **Dapur & Meja**, staf dapur memantau antrean tiket masuk beserta catatan persiapan.
- Tekan **Lanjut Status** untuk memindahkan tiket (`Menunggu` -> `SedangDisiapkan` -> `SiapSaji` -> `Selesai`), atau **Recall** untuk memanggil ulang tiket ke antrean aktif.
- Jika terminal dapur terhubung lewat jaringan toko lokal (LAN), aktifkan **Server KDS LAN** pada perangkat dapur dan daftarkan alamat `IP:Port` tujuan pada komputer kasir.

## 5. Penutupan Shift Kasir

Pada akhir jam kerja, buka **Shift & Kasir**, hitung fisik uang tunai di laci, masukkan ke kolom **Jumlah Kas Fisik Aktual**, tambahkan catatan serah terima bila perlu, lalu tekan **Tutup Shift & Rekonsiliasi** untuk mencatat kas diharapkan, kas aktual, dan selisih kas ke log audit.
