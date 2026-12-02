using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Sesi shift operasional kasir untuk pengendalian laci tunai dan rekonsiliasi serah terima.
/// </summary>
public sealed class ShiftKasir : EntitasBisnisTerisolasi
{
    public string KodeShift { get; set; } = string.Empty;
    public Guid KasirId { get; set; }
    public PenggunaKasir? Kasir { get; set; }
    public Guid? DisetujuiOlehId { get; set; }
    public DateTimeOffset WaktuBukaUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? WaktuTutupUtc { get; set; }
    public decimal KasAwal { get; set; }
    public decimal KasDiharapkan { get; set; }
    public decimal? KasAktual { get; set; }
    public decimal? SelisihKas { get; set; }
    public string CatatanPenutupan { get; set; } = string.Empty;
    public bool MasihTerbuka { get; set; } = true;
}

/// <summary>
/// Catatan arus uang tunai non-penjualan dalam laci (Kas Masuk, Kas Keluar, Setor Tunai, Setor Brankas, Buka Manual).
/// </summary>
public sealed class AktivitasKas : EntitasBisnisTerisolasi
{
    public Guid ShiftKasirId { get; set; }
    public Guid PenggunaId { get; set; }
    public string JenisAktivitas { get; set; } = string.Empty;
    public decimal Nominal { get; set; }
    public string Alasan { get; set; } = string.Empty;
    public Guid? DiotorisasiOlehId { get; set; }
    public DateTimeOffset TerjadiPadaUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Entitas transaksi penjualan POS yang bersifat atomik dan memiliki kunci idempotensi pencegah duplikasi.
/// </summary>
public sealed class TransaksiPenjualan : EntitasBisnisTerisolasi
{
    public string NomorFaktur { get; set; } = string.Empty;
    public string KunciIdempotensi { get; set; } = Guid.NewGuid().ToString("N");
    public Guid KasirId { get; set; }
    public PenggunaKasir? Kasir { get; set; }
    public Guid? ShiftKasirId { get; set; }
    public Guid GudangId { get; set; }
    public Guid? PelangganId { get; set; }
    public Pelanggan? Pelanggan { get; set; }
    public Guid? MejaRestoranId { get; set; }
    public string? LabelSesiKeranjang { get; set; }
    public JenisLayananOrder JenisLayanan { get; set; } = JenisLayananOrder.BawaPulang;
    public StatusTransaksi Status { get; set; } = StatusTransaksi.Selesai;
    public DateTimeOffset WaktuTransaksiUtc { get; set; } = DateTimeOffset.UtcNow;
    public decimal Subtotal { get; set; }
    public decimal TotalDiskon { get; set; }
    public decimal BiayaLayanan { get; set; }
    public decimal TotalPajak { get; set; }
    public decimal Tip { get; set; }
    public decimal Pembulatan { get; set; }
    public decimal TotalAkhir { get; set; }
    public decimal TotalDibayar { get; set; }
    public decimal Kembalian { get; set; }
    public decimal TotalHpp { get; set; }
    public string KodeMataUang { get; set; } = "IDR";
    public string CatatanTransaksi { get; set; } = string.Empty;
    public string? AlasanPembatalan { get; set; }
    public Guid? DiotorisasiBatalOlehId { get; set; }

    public ICollection<ItemTransaksi> DaftarItem { get; set; } = new List<ItemTransaksi>();
    public ICollection<PembayaranTransaksi> DaftarPembayaran { get; set; } = new List<PembayaranTransaksi>();
}

/// <summary>
/// Baris item produk di dalam transaksi beserta snapshot harga, diskon, pajak, dan HPP aktual.
/// </summary>
public sealed class ItemTransaksi : EntitasBisnisTerisolasi
{
    public Guid TransaksiPenjualanId { get; set; }
    public Guid ProdukId { get; set; }
    public Guid? VarianProdukId { get; set; }
    public string SkuSnapshot { get; set; } = string.Empty;
    public string NamaProdukSnapshot { get; set; } = string.Empty;
    public string? DeskripsiModifier { get; set; }
    public decimal Kuantitas { get; set; }
    public decimal HargaSatuan { get; set; }
    public bool HargaDiubahManual { get; set; }
    public decimal HargaKatalogAsli { get; set; }
    public decimal DiskonBaris { get; set; }
    public decimal PajakBaris { get; set; }
    public decimal TotalBaris { get; set; }
    public decimal HppPerUnitSnapshot { get; set; }
    public decimal TotalHppBaris { get; set; }
    public string? NomorSeriTerjual { get; set; }
}

/// <summary>
/// Rincian pembayaran (mendukung pembayaran terpecah / split dan parsial).
/// </summary>
public sealed class PembayaranTransaksi : EntitasBisnisTerisolasi
{
    public Guid TransaksiPenjualanId { get; set; }
    public MetodePembayaran Metode { get; set; }
    public decimal Nominal { get; set; }
    public decimal UangDiterima { get; set; }
    public decimal Kembalian { get; set; }
    public string? NomorReferensi { get; set; }
    public string? CatatanPembayaran { get; set; }
    public DateTimeOffset DibayarPadaUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Dokumen pengembalian dana, retur barang, atau penukaran atas transaksi terdahulu.
/// </summary>
public sealed class ReturPenjualan : EntitasBisnisTerisolasi
{
    public string NomorRetur { get; set; } = string.Empty;
    public Guid TransaksiAsalId { get; set; }
    public Guid KasirId { get; set; }
    public Guid DiotorisasiOlehId { get; set; }
    public bool AdalahPenukaran { get; set; }
    public decimal TotalPengembalianDana { get; set; }
    public MetodePembayaran MetodePengembalian { get; set; } = MetodePembayaran.Tunai;
    public string AlasanRetur { get; set; } = string.Empty;
    public DateTimeOffset TanggalReturUtc { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<ItemReturPenjualan> DaftarItem { get; set; } = new List<ItemReturPenjualan>();
}

/// <summary>
/// Baris item yang dikembalikan atau ditukar dalam dokumen retur.
/// </summary>
public sealed class ItemReturPenjualan : EntitasBisnisTerisolasi
{
    public Guid ReturPenjualanId { get; set; }
    public Guid ItemTransaksiAsalId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal KuantitasDiretur { get; set; }
    public decimal NominalRefund { get; set; }
    public bool KembalikanKeStokLayakJual { get; set; } = true;
}

/// <summary>
/// Templat cetak struk yang dapat disesuaikan per profil bisnis dan lebar kertas.
/// </summary>
public sealed class TemplateStruk : EntitasBisnisTerisolasi
{
    public string NamaTemplate { get; set; } = "Standar 80mm";
    public int LebarKarakter { get; set; } = 42;
    public string HeaderTambahan { get; set; } = string.Empty;
    public string FooterTambahan { get; set; } = "Barang yang sudah dibeli sesuai ketentuan toko.";
    public bool TampilkanLogoTeks { get; set; } = true;
    public bool TampilkanKasir { get; set; } = true;
    public bool TampilkanPajakTerpisah { get; set; } = true;
    public bool TampilkanBarcodeFaktur { get; set; } = true;
    public bool TemplateDefault { get; set; } = true;
}
