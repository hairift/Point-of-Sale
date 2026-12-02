using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Application.Kontrak;

/// <summary>
/// Layanan CRM pelanggan, segmentasi, poin loyalitas, voucher, dompet kredit toko, dan umpan balik.
/// </summary>
public interface ILayananPelanggan
{
    Task<IReadOnlyList<Pelanggan>> AmbilDaftarPelangganAsync(Guid profilBisnisId, string? kataKunci = null, CancellationToken cancellationToken = default);
    Task<Pelanggan> SimpanPelangganAsync(Pelanggan pelanggan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TingkatKeanggotaan>> AmbilTingkatKeanggotaanAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VoucherPelanggan>> AmbilVoucherAktifAsync(Guid profilBisnisId, Guid? pelangganId = null, CancellationToken cancellationToken = default);
    Task<VoucherPelanggan> BuatVoucherAsync(VoucherPelanggan voucher, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<MutasiDompetPelanggan> TambahSaldoDompetAsync(Guid profilBisnisId, Guid pelangganId, decimal nominal, string keterangan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MutasiDompetPelanggan>> AmbilRiwayatDompetAsync(Guid profilBisnisId, Guid pelangganId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TransaksiPenjualan>> AmbilRiwayatBelanjaPelangganAsync(Guid profilBisnisId, Guid pelangganId, CancellationToken cancellationToken = default);
    Task<UmpanBalikPelanggan> CatatUmpanBalikAsync(UmpanBalikPelanggan umpanBalik, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UmpanBalikPelanggan>> AmbilUmpanBalikAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task PerbaruiSegmentasiOtomatisAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan keuangan bisnis: beban operasional, hutang usaha, piutang usaha, dan anggaran bulanan.
/// </summary>
public interface ILayananKeuangan
{
    Task<IReadOnlyList<BebanOperasional>> AmbilBebanAsync(Guid profilBisnisId, DateTimeOffset? dariUtc = null, DateTimeOffset? sampaiUtc = null, CancellationToken cancellationToken = default);
    Task<BebanOperasional> CatatBebanAsync(BebanOperasional beban, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HutangUsaha>> AmbilHutangUsahaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<HutangUsaha> BayarHutangUsahaAsync(Guid profilBisnisId, Guid hutangId, decimal nominalBayar, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PiutangUsaha>> AmbilPiutangUsahaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<PiutangUsaha> CatatPelunasanPiutangAsync(Guid profilBisnisId, Guid piutangId, decimal nominalTerima, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnggaranBisnis>> AmbilAnggaranAsync(Guid profilBisnisId, int tahun, int bulan, CancellationToken cancellationToken = default);
    Task<AnggaranBisnis> SimpanAnggaranAsync(AnggaranBisnis anggaran, Guid pelaksanaId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan manajemen meja restoran, alur dapur KDS, recall pesanan, dan antrean bar/dapur.
/// </summary>
public interface ILayananRestoran
{
    Task<IReadOnlyList<ZonaMeja>> AmbilZonaMejaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MejaRestoran>> AmbilDaftarMejaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<MejaRestoran> SimpanMejaAsync(MejaRestoran meja, CancellationToken cancellationToken = default);
    Task<MejaRestoran> UbahStatusMejaAsync(Guid profilBisnisId, Guid mejaId, StatusMeja statusBaru, Guid? transaksiAktifId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PesananDapur>> AmbilAntreanDapurAsync(Guid profilBisnisId, bool sertakanSelesaiTerbaru = false, CancellationToken cancellationToken = default);
    Task<PesananDapur> UbahStatusPesananDapurAsync(Guid profilBisnisId, Guid pesananDapurId, StatusPesananDapur statusBaru, CancellationToken cancellationToken = default);
    Task<PesananDapur> PanggilUlangPesananAsync(Guid profilBisnisId, Guid pesananDapurId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan sinkronisasi Kitchen Display System lewat jaringan lokal (LAN) tanpa bergantung pada internet.
/// </summary>
public interface ISinkronisasiDapurLan
{
    bool SedangBerjalan { get; }
    int PortAktif { get; }
    event EventHandler<PesananDapur>? PesananDiterimaDariLan;
    Task MulaiServerAsync(int port, CancellationToken cancellationToken = default);
    Task HentikanServerAsync();
    Task AntrekanDanKirimPesananAsync(Guid profilBisnisId, PesananDapur pesanan, IReadOnlyList<string> alamatTujuanLan, CancellationToken cancellationToken = default);
    Task<HasilSinkronisasiLan> ProsesAntreanKeluarAsync(Guid profilBisnisId, IReadOnlyList<string> alamatTujuanLan, CancellationToken cancellationToken = default);
    Task<bool> ProsesPesanMasukIdempotenAsync(Guid profilBisnisId, string idPesanUnik, string payloadJson, int versiDokumen, CancellationToken cancellationToken = default);
}
