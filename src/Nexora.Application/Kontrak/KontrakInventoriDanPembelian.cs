using Nexora.Application.Model;
using Nexora.Domain.Entitas;

namespace Nexora.Application.Kontrak;

/// <summary>
/// Layanan katalog produk, gudang, pergerakan stok, FIFO/rata-rata tertimbang, opname, transfer, dan resep bahan baku.
/// </summary>
public interface ILayananInventori
{
    Task<IReadOnlyList<Produk>> AmbilDaftarProdukAsync(Guid profilBisnisId, string? kataKunci = null, Guid? kategoriId = null, bool hanyaAktif = true, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KategoriProduk>> AmbilKategoriAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MerekProduk>> AmbilMerekAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SatuanUkur>> AmbilSatuanAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Gudang>> AmbilGudangAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<KategoriProduk> SimpanKategoriAsync(Guid profilBisnisId, string namaKategori, string kodeKategori, Guid? id = null, CancellationToken cancellationToken = default);
    Task<Produk> SimpanProdukAsync(PermintaanSimpanProduk permintaan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RingkasanStokProduk>> AmbilRingkasanStokAsync(Guid profilBisnisId, Guid? gudangId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RingkasanStokProduk>> AmbilPeringatanStokMenipisAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BatchStok>> AmbilBatchAktifAsync(Guid profilBisnisId, Guid? produkId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PergerakanStok>> AmbilRiwayatPergerakanStokAsync(Guid profilBisnisId, Guid? produkId = null, int batas = 100, CancellationToken cancellationToken = default);
    Task SesuaikanStokAsync(
        Guid profilBisnisId,
        Guid gudangId,
        Guid produkId,
        Guid? varianId,
        decimal perubahanKuantitas,
        decimal? biayaPerUnitJikaMasuk,
        string alasan,
        Guid penggunaId,
        CancellationToken cancellationToken = default);
    Task TransferStokAntarGudangAsync(
        Guid profilBisnisId,
        Guid gudangAsalId,
        Guid gudangTujuanId,
        Guid produkId,
        decimal kuantitas,
        string catatan,
        Guid penggunaId,
        CancellationToken cancellationToken = default);
    Task<StokOpname> SimpanDanSahkanOpnameAsync(
        Guid profilBisnisId,
        Guid gudangId,
        Guid penggunaId,
        string catatan,
        IReadOnlyList<(Guid ProdukId, decimal StokFisik, string Alasan)> daftarHitung,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BahanBaku>> AmbilBahanBakuAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<BahanBaku> SimpanBahanBakuAsync(BahanBaku bahanBaku, CancellationToken cancellationToken = default);
    Task<ResepProduk?> AmbilResepProdukAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default);
    Task<ResepProduk> SimpanResepProdukAsync(Guid profilBisnisId, Guid produkId, string namaResep, decimal porsiHasil, IReadOnlyList<(Guid BahanBakuId, decimal Takaran)> komponen, CancellationToken cancellationToken = default);
    Task<decimal> HitungHppResepAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan pemasok, pesanan pembelian (PO), dan penerimaan barang dengan pencatatan batch, lot, kedaluwarsa, dan serial.
/// </summary>
public interface ILayananPembelian
{
    Task<IReadOnlyList<Pemasok>> AmbilPemasokAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<Pemasok> SimpanPemasokAsync(Pemasok pemasok, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PesananPembelian>> AmbilPesananPembelianAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<PesananPembelian> BuatPesananPembelianAsync(PermintaanBuatPo permintaan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<PenerimaanBarang> TerimaBarangAsync(PermintaanTerimaBarang permintaan, Guid pelaksanaId, CancellationToken cancellationToken = default);
}
