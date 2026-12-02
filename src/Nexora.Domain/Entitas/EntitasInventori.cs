using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Lokasi penyimpanan fisik barang atau bahan baku (Toko Utama, Gudang Belakang, Dapur).
/// </summary>
public sealed class Gudang : EntitasBisnisTerisolasi
{
    public string KodeGudang { get; set; } = string.Empty;
    public string NamaGudang { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public bool GudangUtama { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Ringkasan saldo stok per produk, varian, dan gudang untuk pembacaan cepat saat checkout.
/// </summary>
public sealed class StokGudang : EntitasBisnisTerisolasi
{
    public Guid GudangId { get; set; }
    public Gudang? Gudang { get; set; }
    public Guid ProdukId { get; set; }
    public Produk? Produk { get; set; }
    public Guid? VarianProdukId { get; set; }
    public decimal JumlahTersedia { get; set; }
    public decimal JumlahDireservasi { get; set; }
    public decimal BiayaRataRataSaatIni { get; set; }

    public decimal JumlahBebas => Math.Max(0m, JumlahTersedia - JumlahDireservasi);
}

/// <summary>
/// Lapisan batch dan lot persediaan untuk mendukung metode HPP FIFO dan pelacakan kedaluwarsa.
/// </summary>
public sealed class BatchStok : EntitasBisnisTerisolasi
{
    public Guid GudangId { get; set; }
    public Guid ProdukId { get; set; }
    public Guid? VarianProdukId { get; set; }
    public string NomorBatch { get; set; } = string.Empty;
    public string? NomorLot { get; set; }
    public DateOnly? TanggalKadaluarsa { get; set; }
    public DateTimeOffset DiterimaPadaUtc { get; set; } = DateTimeOffset.UtcNow;
    public decimal JumlahAwal { get; set; }
    public decimal JumlahSisa { get; set; }
    public decimal BiayaPerUnit { get; set; }
    public Guid? PenerimaanBarangId { get; set; }
}

/// <summary>
/// Pelacakan unit bernomor seri tunggal (perangkat elektronik, garansi resmi).
/// </summary>
public sealed class NomorSeriStok : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public Guid GudangId { get; set; }
    public Guid? BatchStokId { get; set; }
    public string NomorSeri { get; set; } = string.Empty;
    public bool SudahTerjual { get; set; }
    public Guid? TransaksiPenjualanId { get; set; }
}

/// <summary>
/// Buku besar permanen setiap mutasi masuk, keluar, opname, dan transfer stok.
/// </summary>
public sealed class PergerakanStok : EntitasBisnisTerisolasi
{
    public Guid GudangId { get; set; }
    public Guid ProdukId { get; set; }
    public Guid? VarianProdukId { get; set; }
    public Guid? BatchStokId { get; set; }
    public JenisPergerakanStok JenisPergerakan { get; set; }
    public decimal PerubahanKuantitas { get; set; }
    public decimal StokSebelum { get; set; }
    public decimal StokSesudah { get; set; }
    public decimal BiayaPerUnit { get; set; }
    public string NomorReferensi { get; set; } = string.Empty;
    public string Catatan { get; set; } = string.Empty;
    public Guid? PenggunaId { get; set; }
}

/// <summary>
/// Dokumen pencacahan fisik stok (Stock Opname) per gudang.
/// </summary>
public sealed class StokOpname : EntitasBisnisTerisolasi
{
    public string NomorOpname { get; set; } = string.Empty;
    public Guid GudangId { get; set; }
    public Guid PenggunaId { get; set; }
    public DateTimeOffset TanggalOpnameUtc { get; set; } = DateTimeOffset.UtcNow;
    public string Catatan { get; set; } = string.Empty;
    public bool SudahDisahkan { get; set; }
    public ICollection<ItemStokOpname> DaftarItem { get; set; } = new List<ItemStokOpname>();
}

/// <summary>
/// Baris hasil pencocokan stok sistem dan stok fisik dalam stok opname.
/// </summary>
public sealed class ItemStokOpname : EntitasBisnisTerisolasi
{
    public Guid StokOpnameId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal StokSistem { get; set; }
    public decimal StokFisik { get; set; }
    public decimal Selisih => StokFisik - StokSistem;
    public string AlasanSelisih { get; set; } = string.Empty;
}

/// <summary>
/// Alokasi penguncian stok sementara untuk pesanan diparkir atau pesanan meja.
/// </summary>
public sealed class ReservasiStok : EntitasBisnisTerisolasi
{
    public Guid GudangId { get; set; }
    public Guid ProdukId { get; set; }
    public Guid TransaksiId { get; set; }
    public decimal Kuantitas { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Data pemasok pengadaan barang dagangan dan bahan baku.
/// </summary>
public sealed class Pemasok : EntitasBisnisTerisolasi
{
    public string KodePemasok { get; set; } = string.Empty;
    public string NamaPemasok { get; set; } = string.Empty;
    public string KontakNarahubung { get; set; } = string.Empty;
    public string Telepon { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public int TerminPembayaranHari { get; set; } = 14;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Dokumen pesanan pembelian resmi ke pemasok (Purchase Order).
/// </summary>
public sealed class PesananPembelian : EntitasBisnisTerisolasi
{
    public string NomorPo { get; set; } = string.Empty;
    public Guid PemasokId { get; set; }
    public Pemasok? Pemasok { get; set; }
    public Guid GudangTujuanId { get; set; }
    public StatusPesananPembelian Status { get; set; } = StatusPesananPembelian.Draf;
    public DateTimeOffset TanggalPoUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PerkiraanTibaUtc { get; set; }
    public decimal TotalBiaya { get; set; }
    public string Catatan { get; set; } = string.Empty;
    public Guid DibuatOlehId { get; set; }
    public ICollection<ItemPesananPembelian> DaftarItem { get; set; } = new List<ItemPesananPembelian>();
}

/// <summary>
/// Baris produk dalam dokumen pesanan pembelian.
/// </summary>
public sealed class ItemPesananPembelian : EntitasBisnisTerisolasi
{
    public Guid PesananPembelianId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal KuantitasDipesan { get; set; }
    public decimal KuantitasDiterima { get; set; }
    public decimal BiayaSatuan { get; set; }
    public decimal Subtotal => KuantitasDipesan * BiayaSatuan;
}

/// <summary>
/// Catatan penerimaan fisik barang dari pemasok yang memicu pembentukan batch FIFO dan hutang usaha.
/// </summary>
public sealed class PenerimaanBarang : EntitasBisnisTerisolasi
{
    public string NomorPenerimaan { get; set; } = string.Empty;
    public Guid? PesananPembelianId { get; set; }
    public Guid PemasokId { get; set; }
    public Guid GudangId { get; set; }
    public string NomorSuratJalan { get; set; } = string.Empty;
    public DateTimeOffset TanggalTerimaUtc { get; set; } = DateTimeOffset.UtcNow;
    public decimal TotalNilaiPenerimaan { get; set; }
    public Guid DiterimaOlehId { get; set; }
    public ICollection<ItemPenerimaanBarang> DaftarItem { get; set; } = new List<ItemPenerimaanBarang>();
}

/// <summary>
/// Baris penerimaan barang beserta informasi batch, lot, kedaluwarsa, dan serial.
/// </summary>
public sealed class ItemPenerimaanBarang : EntitasBisnisTerisolasi
{
    public Guid PenerimaanBarangId { get; set; }
    public Guid ProdukId { get; set; }
    public decimal KuantitasDiterima { get; set; }
    public decimal BiayaSatuan { get; set; }
    public string NomorBatch { get; set; } = string.Empty;
    public string? NomorLot { get; set; }
    public DateOnly? TanggalKadaluarsa { get; set; }
    public string? DaftarNomorSeriCsv { get; set; }
}

/// <summary>
/// Bahan baku atau komponen penyusun resep pada kedai kopi, restoran, dan toko roti.
/// </summary>
public sealed class BahanBaku : EntitasBisnisTerisolasi
{
    public string KodeBahan { get; set; } = string.Empty;
    public string NamaBahan { get; set; } = string.Empty;
    public string SatuanPakai { get; set; } = "gram";
    public decimal StokSaatIni { get; set; }
    public decimal BatasMinimum { get; set; }
    public decimal BiayaPerSatuan { get; set; }
}

/// <summary>
/// Definisi resep standar untuk satu produk olahan makanan dan minuman (F&amp;B).
/// </summary>
public sealed class ResepProduk : EntitasBisnisTerisolasi
{
    public Guid ProdukId { get; set; }
    public string NamaResep { get; set; } = string.Empty;
    public decimal PorsiHasil { get; set; } = 1m;
    public string InstruksiSingkat { get; set; } = string.Empty;
    public ICollection<KomponenResep> DaftarKomponen { get; set; } = new List<KomponenResep>();
}

/// <summary>
/// Takaran bahan baku per satu kali produksi resep produk.
/// </summary>
public sealed class KomponenResep : EntitasBisnisTerisolasi
{
    public Guid ResepProdukId { get; set; }
    public Guid BahanBakuId { get; set; }
    public BahanBaku? BahanBaku { get; set; }
    public decimal Takaran { get; set; }
}
