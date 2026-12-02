using Nexora.Domain.Dasar;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Kategori pengelompokan produk untuk penyaringan kasir dan pelaporan.
/// </summary>
public sealed class KategoriProduk : EntitasBisnisTerisolasi
{
    public string NamaKategori { get; set; } = string.Empty;
    public string KodeKategori { get; set; } = string.Empty;
    public int UrutanTampil { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Merek pabrikan atau brand produk katalog.
/// </summary>
public sealed class MerekProduk : EntitasBisnisTerisolasi
{
    public string NamaMerek { get; set; } = string.Empty;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Satuan ukuran dasar atau kemasan produk (mis. Pcs, Kg, Gram, Dus, Botol).
/// </summary>
public sealed class SatuanUkur : EntitasBisnisTerisolasi
{
    public string KodeSatuan { get; set; } = string.Empty;
    public string NamaSatuan { get; set; } = string.Empty;
    public bool MendukungDesimal { get; set; }
}

/// <summary>
/// Aturan konversi antar satuan ukur untuk pengadaan grosir ke penjualan eceran.
/// </summary>
public sealed class KonversiSatuan : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public Guid SatuanAsalId { get; set; }
    public Guid SatuanTujuanId { get; set; }
    public decimal FaktorPengali { get; set; } = 1m;
}

/// <summary>
/// Entitas produk inti pada katalog bisnis termasuk dukungan varian, bundel, pajak khusus, dan gambar lokal.
/// </summary>
public sealed class Produk : EntitasBisnisTerisolasi
{
    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? KodePlu { get; set; }
    public string NamaProduk { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public Guid KategoriId { get; set; }
    public KategoriProduk? Kategori { get; set; }
    public Guid? MerekId { get; set; }
    public MerekProduk? Merek { get; set; }
    public Guid SatuanDasarId { get; set; }
    public SatuanUkur? SatuanDasar { get; set; }
    public decimal HargaJual { get; set; }
    public decimal HargaPokokTerakhir { get; set; }
    public decimal HargaPokokRataRata { get; set; }
    public decimal? TarifPajakKhusus { get; set; }
    public decimal BatasStokMinimum { get; set; }
    public bool LacakStok { get; set; } = true;
    public bool WajibNomorSeri { get; set; }
    public bool WajibTanggalKadaluarsa { get; set; }
    public bool ProdukTimbangan { get; set; }
    public bool AdalahPaketBundel { get; set; }
    public bool GunakanResepBahanBaku { get; set; }
    public bool TersediaUntukDijual { get; set; } = true;
    public string? StasiunDapur { get; set; }
    public int EstimasiMenitSaji { get; set; } = 5;
    public string? PathGambarUtama { get; set; }
    public string? PathThumbnail { get; set; }
    public bool Aktif { get; set; } = true;

    public ICollection<VarianProduk> DaftarVarian { get; set; } = new List<VarianProduk>();
    public ICollection<OpsiModifierProduk> DaftarModifier { get; set; } = new List<OpsiModifierProduk>();
    public ICollection<KomponenBundel> KomponenBundel { get; set; } = new List<KomponenBundel>();
}

/// <summary>
/// Varian ukuran, warna, atau kemasan dari satu produk induk.
/// </summary>
public sealed class VarianProduk : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public Produk? Produk { get; set; }
    public string NamaVarian { get; set; } = string.Empty;
    public string SkuVarian { get; set; } = string.Empty;
    public string? BarcodeVarian { get; set; }
    public decimal SelisihHargaJual { get; set; }
    public decimal PengurangAtauPengaliStok { get; set; } = 1m;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Tambahan modifier, topping, tingkat gula/es, atau add-on berbayar pada produk.
/// </summary>
public sealed class OpsiModifierProduk : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public string GrupModifier { get; set; } = "Tambahan";
    public string NamaOpsi { get; set; } = string.Empty;
    public decimal TambahanHarga { get; set; }
    public bool WajibPilih { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Daftar isi produk dalam satu paket kombo atau bundel penjualan.
/// </summary>
public sealed class KomponenBundel : EntitasBisnisTerisolasi
{
    public Guid ProdukBundelId { get; set; }
    public Guid ProdukKomponenId { get; set; }
    public decimal KuantitasKomponen { get; set; } = 1m;
}

/// <summary>
/// Metadata dan verifikasi file gambar lokal milik produk.
/// </summary>
public sealed class MetadataGambarProduk : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public string NamaFileAman { get; set; } = string.Empty;
    public string PathRelatifAsli { get; set; } = string.Empty;
    public string PathRelatifThumbnail { get; set; } = string.Empty;
    public string TipeMime { get; set; } = "image/jpeg";
    public long UkuranByte { get; set; }
    public int LebarPiksel { get; set; }
    public int TinggiPiksel { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public string? InformasiLisensi { get; set; }
}

/// <summary>
/// Aturan diskon waktu tertentu (Happy Hour) berdasarkan hari dan rentang jam lokal.
/// </summary>
public sealed class AturanHappyHour : EntitasBisnisTerisolasi
{
    public string NamaPromo { get; set; } = string.Empty;
    public Guid? KategoriId { get; set; }
    public Guid? ProdukId { get; set; }
    public decimal PersentaseDiskon { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string HariAktifCsv { get; set; } = "1,2,3,4,5,6,0";
    public bool Aktif { get; set; } = true;
}
