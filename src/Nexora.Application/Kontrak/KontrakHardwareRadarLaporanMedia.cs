using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Application.Kontrak;

/// <summary>
/// Layanan Pusat Integrasi Perangkat Keras POS dengan profil kompatibilitas dan diagnostik nyata.
/// </summary>
public interface ILayananHardware
{
    IReadOnlyList<ProfilKompatibilitasPerangkat> AmbilDaftarProfilKompatibilitas();
    Task<IReadOnlyList<InfoPerangkatTerdeteksi>> TemukanPerangkatLokalAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PerangkatKeras>> AmbilPerangkatTerdaftarAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<PerangkatKeras> SimpanPerangkatAsync(PerangkatKeras perangkat, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task HapusPerangkatAsync(Guid profilBisnisId, Guid perangkatId, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<HasilUjiPerangkat> UjiKoneksiDanCetakStrukAsync(Guid profilBisnisId, Guid perangkatId, string teksUji, CancellationToken cancellationToken = default);
    Task<HasilUjiPerangkat> BukaLaciKasirAsync(Guid profilBisnisId, Guid? perangkatId, string alasan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<HasilUjiPerangkat> UjiPemindaiBarcodeAsync(Guid profilBisnisId, Guid perangkatId, string contohScan, CancellationToken cancellationToken = default);
    Task<HasilUjiPerangkat> BacaTimbanganDigitalAsync(Guid profilBisnisId, Guid perangkatId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LogPerangkatKeras>> AmbilLogPerangkatAsync(Guid profilBisnisId, int batas = 100, CancellationToken cancellationToken = default);
}

/// <summary>
/// Mesin Radar Anomali dan Kecurangan Kasir sebagai sistem pendukung keputusan berbasis bukti lokal.
/// </summary>
public interface ILayananRadarAnomali
{
    Task<IReadOnlyList<AturanDeteksiFraud>> AmbilAturanDeteksiAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<AturanDeteksiFraud> SimpanAturanDeteksiAsync(AturanDeteksiFraud aturan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PeringatanAnomali>> JalankanPemindaianAnomaliAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PeringatanAnomali>> AmbilDaftarPeringatanAsync(Guid profilBisnisId, StatusInvestigasiAnomali? filterStatus = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ItemLinimasaKasir>> AmbilLinimasaAktivitasKasirAsync(Guid profilBisnisId, Guid kasirId, int batas = 100, CancellationToken cancellationToken = default);
    Task<PeringatanAnomali> PerbaruiInvestigasiAsync(
        Guid profilBisnisId,
        Guid peringatanId,
        StatusInvestigasiAnomali statusBaru,
        string catatanInvestigasi,
        Guid investigatorId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan pelaporan bisnis, akuntansi kas, rekonsiliasi, ekspor CSV/Excel/PDF, dan render struk.
/// </summary>
public interface ILayananLaporan
{
    Task<LaporanKeuanganRingkas> HitungLaporanKeuanganAsync(Guid profilBisnisId, DateTimeOffset dariUtc, DateTimeOffset sampaiUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TitikGrafikPenjualan>> AmbilSeriPenjualanHarianAsync(Guid profilBisnisId, DateTimeOffset dariUtc, DateTimeOffset sampaiUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LaporanPerformaKasir>> HitungPerformaKasirAsync(Guid profilBisnisId, DateTimeOffset dariUtc, DateTimeOffset sampaiUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LaporanValuasiInventori>> HitungValuasiInventoriAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RekonsiliasiPembayaranItem>> HitungRekonsiliasiPembayaranAsync(Guid profilBisnisId, DateTimeOffset dariUtc, DateTimeOffset sampaiUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RealisasiAnggaranItem>> HitungRealisasiAnggaranAsync(Guid profilBisnisId, int tahun, int bulan, CancellationToken cancellationToken = default);
    Task<string> RenderTeksStrukAsync(Guid profilBisnisId, Guid transaksiId, Guid? templateId = null, CancellationToken cancellationToken = default);
    Task EksporLaporanCsvAsync(LaporanKeuanganRingkas laporan, string pathFileTujuan, CancellationToken cancellationToken = default);
    Task EksporLaporanExcelAsync(LaporanKeuanganRingkas laporan, IReadOnlyList<LaporanPerformaKasir> performaKasir, IReadOnlyList<LaporanValuasiInventori> valuasiStok, string pathFileTujuan, CancellationToken cancellationToken = default);
    Task EksporLaporanPdfAsync(ProfilBisnis profil, LaporanKeuanganRingkas laporan, IReadOnlyList<RekonsiliasiPembayaranItem> rekonsiliasi, string pathFileTujuan, CancellationToken cancellationToken = default);
    Task EksporStrukPdfAsync(ProfilBisnis profil, string teksStruk, string pathFileTujuan, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan manajemen gambar produk: validasi magic-byte, pemotongan/crop, pembuatan thumbnail, dan proteksi path.
/// </summary>
public interface ILayananGambarProduk
{
    Task<MetadataGambarProduk> UnggahDanProsesGambarAsync(
        Guid profilBisnisId,
        Guid produkId,
        string pathFileSumber,
        int? cropX = null,
        int? cropY = null,
        int? cropLebar = null,
        int? cropTinggi = null,
        string? informasiLisensi = null,
        CancellationToken cancellationToken = default);
    Task HapusGambarProdukAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default);
    byte[]? MuatThumbnailDenganCache(string? pathRelatifThumbnail);
    string DapatkanPathLengkapAman(string pathRelatif);
}

/// <summary>
/// Layanan pencadangan terenkripsi, pemulihan aman, verifikasi integritas SQLite, dan pemulihan kerusakan.
/// </summary>
public interface ILayananBackupRestore
{
    Task<HasilOperasiBackup> BuatCadanganTerenkripsiAsync(string pathFileBackupTujuan, string kataSandiEnkripsi, Guid pelaksanaId, Guid profilBisnisAktifId, CancellationToken cancellationToken = default);
    Task<HasilVerifikasiIntegritas> VerifikasiIntegritasDatabaseAsync(CancellationToken cancellationToken = default);
    Task<HasilOperasiBackup> PulihkanDariCadanganAsync(string pathFileBackupSumber, string kataSandiEnkripsi, CancellationToken cancellationToken = default);
    Task<HasilVerifikasiIntegritas> JalankanPemulihanKerusakanDatabaseAsync(CancellationToken cancellationToken = default);
}
