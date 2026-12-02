namespace Nexora.Domain.Enum;

/// <summary>
/// Jenis industri yang menentukan templat konfigurasi awal dan modul aktif profil bisnis.
/// </summary>
public enum JenisIndustri
{
    KedaiKopi = 1,
    Restoran = 2,
    Ritel = 3,
    Supermarket = 4,
    Kelontong = 5,
    Apotek = 6,
    Fashion = 7,
    Elektronik = 8,
    Grosir = 9,
    TokoRoti = 10,
    Kustom = 99
}

/// <summary>
/// Metode penilaian harga pokok persediaan (HPP).
/// </summary>
public enum KebijakanHargaPokok
{
    Fifo = 1,
    RataRataTertimbang = 2
}

/// <summary>
/// Kebijakan pembulatan nominal transaksi akhir sesuai mata uang operasional.
/// </summary>
public enum KebijakanPembulatan
{
    StandarDesimal = 1,
    BulatSeratusTerdekat = 2,
    BulatLimaRatusTerdekat = 3,
    BulatSeribuTerdekat = 4
}

/// <summary>
/// Status siklus hidup transaksi penjualan di kasir.
/// </summary>
public enum StatusTransaksi
{
    Draf = 0,
    Diparkir = 1,
    SebagianDibayar = 2,
    Selesai = 3,
    Dibatalkan = 4,
    DireturSebagian = 5,
    DireturPenuh = 6
}

/// <summary>
/// Metode pembayaran yang tercatat dalam buku besar kasir.
/// </summary>
public enum MetodePembayaran
{
    Tunai = 1,
    KartuDebit = 2,
    KartuKredit = 3,
    Qris = 4,
    TransferBank = 5,
    DompetPelanggan = 6,
    Voucher = 7,
    PoinLoyalitas = 8,
    KreditTempo = 9,
    ManualLainnya = 10
}

/// <summary>
/// Jenis pergerakan mutasi stok untuk audit jejak inventori.
/// </summary>
public enum JenisPergerakanStok
{
    MasukPembelian = 1,
    KeluarPenjualan = 2,
    PenyesuaianTambah = 3,
    PenyesuaianKurang = 4,
    TransferMasuk = 5,
    TransferKeluar = 6,
    Opname = 7,
    ReturPenjualan = 8,
    PemakaianResep = 9,
    Kedaluwarsa = 10,
    Reservasi = 11,
    LepasReservasi = 12
}

/// <summary>
/// Status pesanan pembelian kepada pemasok.
/// </summary>
public enum StatusPesananPembelian
{
    Draf = 0,
    DikirimKePemasok = 1,
    DiterimaSebagian = 2,
    DiterimaPenuh = 3,
    Dibatalkan = 4
}

/// <summary>
/// Peran baku pengguna untuk kendali akses berbasis peran (RBAC).
/// </summary>
public enum PeranPengguna
{
    Pemilik = 1,
    Manajer = 2,
    Supervisor = 3,
    Kasir = 4,
    Gudang = 5,
    Dapur = 6
}

/// <summary>
/// Daftar izin granular yang dapat diberikan ke peran atau pengguna tertentu.
/// </summary>
[Flags]
public enum HakAkses : long
{
    TidakAda = 0,
    TransaksiKasir = 1L << 0,
    DiskonBesar = 1L << 1,
    BatalTransaksi = 1L << 2,
    ReturDana = 1L << 3,
    BukaLaciManual = 1L << 4,
    KelolaShift = 1L << 5,
    UbahHargaManual = 1L << 6,
    KelolaProduk = 1L << 7,
    KelolaInventori = 1L << 8,
    KelolaPembelian = 1L << 9,
    LihatLaporanKeuangan = 1L << 10,
    KelolaBeban = 1L << 11,
    KelolaPelanggan = 1L << 12,
    KelolaDapurMeja = 1L << 13,
    LihatRadarAnomali = 1L << 14,
    InvestigasiAnomali = 1L << 15,
    KelolaHardware = 1L << 16,
    KelolaPengguna = 1L << 17,
    KelolaProfilBisnis = 1L << 18,
    BackupRestore = 1L << 19,
    SemuaIzin = (1L << 20) - 1
}

/// <summary>
/// Jenis layanan pesanan pada usaha makanan dan minuman (F&amp;B) serta ritel.
/// </summary>
public enum JenisLayananOrder
{
    BawaPulang = 1,
    MakanDiTempat = 2,
    PesanAntar = 3
}

/// <summary>
/// Status operasional meja pada tata letak restoran atau kafe.
/// </summary>
public enum StatusMeja
{
    Tersedia = 0,
    Terisi = 1,
    Dipesan = 2,
    MenungguPembayaran = 3,
    SedangDibersihkan = 4
}

/// <summary>
/// Status antrean pesanan pada Kitchen Display System (KDS).
/// </summary>
public enum StatusPesananDapur
{
    Menunggu = 0,
    SedangDisiapkan = 1,
    SiapSaji = 2,
    Selesai = 3,
    Dibatalkan = 4
}

/// <summary>
/// Tingkat skor risiko peringatan radar anomali kasir.
/// </summary>
public enum TingkatRisikoAnomali
{
    Rendah = 1,
    Sedang = 2,
    Tinggi = 3,
    Kritis = 4
}

/// <summary>
/// Status tindak lanjut investigasi atas peringatan anomali operasional.
/// </summary>
public enum StatusInvestigasiAnomali
{
    Baru = 0,
    DalamInvestigasi = 1,
    Terkonfirmasi = 2,
    PositifPalsu = 3,
    Selesai = 4
}

/// <summary>
/// Kategori perangkat keras POS yang didukung melalui adaptor driver.
/// </summary>
public enum JenisPerangkatKeras
{
    PemindaiBarcodeHid = 1,
    PemindaiBarcodeSerial = 2,
    PemindaiQr = 3,
    PrinterTermal58mm = 4,
    PrinterTermal80mm = 5,
    LaciKasirUsb = 6,
    LaciKasirPrinter = 7,
    LaciKasirSerial = 8,
    TimbanganDigital = 9,
    PembacaRfid = 10,
    PembacaNfc = 11,
    LayarPelanggan = 12,
    LayarTiang = 13,
    PrinterLabel = 14,
    LayarSekunder = 15,
    PembacaSidikJari = 16
}

/// <summary>
/// Status koneksi perangkat keras terkini di Pusat Integrasi Perangkat.
/// </summary>
public enum StatusKoneksiPerangkat
{
    BelumDikonfigurasi = 0,
    Siap = 1,
    Terhubung = 2,
    Terputus = 3,
    Kesalahan = 4
}

/// <summary>
/// Jenis beban atau akun keuangan bisnis.
/// </summary>
public enum JenisAkunKeuangan
{
    Pendapatan = 1,
    HargaPokokPenjualan = 2,
    BebanOperasional = 3,
    HutangUsaha = 4,
    PiutangUsaha = 5
}
