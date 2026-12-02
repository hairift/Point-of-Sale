# Desain Basis Data Relasional NEXORA

Basis data NEXORA berjalan di atas **SQLite** yang diperkuat oleh **SQLCipher (AES-256)** melalui `SQLitePCLRaw.bundle_e_sqlcipher` dengan mode jurnal **WAL (Write-Ahead Logging)** dan penegakan kunci asing (`PRAGMA foreign_keys = ON`).

## 1. Standar Representasi Data

1. **Nilai Moneter dan Kuantitas (`decimal`)**: Seluruh kolom nominal uang dan stok dikonversi secara deterministik lewat `KonverterDesimalTitikTetap` menjadi `INTEGER` berskala `10.000` (presisi 4 angka di belakang koma) agar tidak pernah mengalami galat *floating-point* dan tetap mendukung indeks, pengurutan, serta kendala `CHECK` SQLite secara akurat.
2. **Stempel Waktu UTC**: Seluruh kejadian disimpan dalam **UTC** menggunakan `KonverterDateTimeOffsetUtcTicks` (`INTEGER` 64-bit) dan ditampilkan menurut pengaturan zona waktu IANA profil bisnis (`ZonaWaktuIana`).
3. **Isolasi Multi-Bisnis**: Seluruh entitas operasional mewarisi `EntitasBisnisTerisolasi` yang mewajibkan kolom indeks `ProfilBisnisId`. Data tidak pernah dicampur antar profil bisnis.
4. **Konkurensi Optimistik**: Setiap entitas memiliki token konkurensi `VersiBaris` yang naik otomatis setiap pembaruan.

## 2. Diagram Hubungan Entitas Inti (ERD)

```mermaid
erDiagram
    ProfilBisnis ||--|| KonfigurasiModulBisnis : memiliki
    ProfilBisnis ||--o{ PenggunaKasir : mempekerjakan
    ProfilBisnis ||--o{ Produk : mengelola
    ProfilBisnis ||--o{ Gudang : memiliki
    ProfilBisnis ||--o{ Pelanggan : mendaftarkan
    ProfilBisnis ||--o{ TransaksiPenjualan : mencatat
    ProfilBisnis ||--o{ ShiftKasir : menjalankan

    KategoriProduk ||--o{ Produk : mengelompokkan
    SatuanUkur ||--o{ Produk : mengukur
    Produk ||--o{ VarianProduk : memiliki
    Produk ||--o{ BatchStok : melacak
    Gudang ||--o{ StokGudang : menyimpan

    ShiftKasir ||--o{ TransaksiPenjualan : membukukan
    ShiftKasir ||--o{ AktivitasKas : mencatat
    Pelanggan ||--o{ TransaksiPenjualan : membeli
    TransaksiPenjualan ||--|{ ItemTransaksi : memuat
    TransaksiPenjualan ||--|{ PembayaranTransaksi : dilunasi
    TransaksiPenjualan ||--o{ ReturPenjualan : diretur
    TransaksiPenjualan ||--o{ PesananDapur : memicu
    PesananDapur ||--|{ ItemPesananDapur : merinci

    Pemasok ||--o{ PesananPembelian : memasok
    PesananPembelian ||--o{ PenerimaanBarang : diterima
```

## 3. Indeks Unik dan Kendala Integritas

- `ProfilBisnis.KodeBisnis`: unik global.
- `PenggunaKasir(ProfilBisnisId, KodePengguna)`: unik per bisnis.
- `Produk(ProfilBisnisId, Sku)` & `Produk(ProfilBisnisId, Barcode)`: unik per bisnis; `CK_Produk_HargaJual_NonNegatif ([HargaJual] >= 0)`.
- `TransaksiPenjualan(ProfilBisnisId, NomorFaktur)` & `TransaksiPenjualan(ProfilBisnisId, KunciIdempotensi)`: unik per bisnis untuk menjamin pencegahan pengiriman transaksi ganda di tingkat mesin basis data; `CK_Transaksi_TotalAkhir_NonNegatif ([TotalAkhir] >= 0)`.
- `BatchStok`: `CK_BatchStok_JumlahSisa_NonNegatif ([JumlahSisa] >= 0)` mencegah lapisan FIFO menjadi negatif.
- `StokGudang(ProfilBisnisId, GudangId, ProdukId, VarianProdukId)`: unik per kombinasi gudang dan varian.
- `NomorSeriStok(ProfilBisnisId, NomorSeri)`: unik per bisnis.
- `PesanSinkronisasiLan(ProfilBisnisId, IdPesanUnik)`: unik per bisnis untuk menjamin pengiriman pesan dapur LAN bersifat idempoten.
- Aturan `OnDelete(DeleteBehavior.Restrict)` diterapkan pada relasi historis (kasir ke shift/transaksi, pemasok ke PO, produk ke stok) agar catatan historis dan audit tidak dapat terhapus secara berantai.
