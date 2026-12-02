using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Application.Kontrak;

/// <summary>
/// Layanan transaksi Point of Sale: perhitungan keranjang presisi decimal, checkout atomik, parkir, retur, dan pembatalan.
/// </summary>
public interface ILayananCheckout
{
    Task<Produk?> CariProdukBerdasarkanKodeAsync(Guid profilBisnisId, string kodeBarcodeAtauSkuAtauPlu, CancellationToken cancellationToken = default);
    Task<RingkasanPerhitunganKeranjang> HitungKeranjangAsync(PermintaanHitungKeranjang permintaan, CancellationToken cancellationToken = default);
    Task<TransaksiPenjualan> ProsesCheckoutAsync(PermintaanCheckout permintaan, CancellationToken cancellationToken = default);
    Task<TransaksiPenjualan> ParkirTransaksiAsync(PermintaanCheckout permintaan, string labelSesi, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TransaksiPenjualan>> AmbilTransaksiDiparkirAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<TransaksiPenjualan> AmbilDetailTransaksiAsync(Guid profilBisnisId, Guid transaksiId, CancellationToken cancellationToken = default);
    Task HapusTransaksiDiparkirAsync(Guid profilBisnisId, Guid transaksiId, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TransaksiPenjualan>> CariRiwayatTransaksiAsync(
        Guid profilBisnisId,
        DateTimeOffset? dariUtc = null,
        DateTimeOffset? sampaiUtc = null,
        string? kataKunci = null,
        StatusTransaksi? status = null,
        CancellationToken cancellationToken = default);
    Task<TransaksiPenjualan> BatalkanTransaksiAsync(
        Guid profilBisnisId,
        Guid transaksiId,
        Guid kasirPelaksanaId,
        string pinOtorisator,
        string alasanPembatalan,
        CancellationToken cancellationToken = default);
    Task<ReturPenjualan> ProsesReturAtauTukarAsync(PermintaanRetur permintaan, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan autentikasi kasir, kendali sesi shift, arus kas laci, dan rekonsiliasi penutupan shift.
/// </summary>
public interface ILayananKasir
{
    Task<HasilAutentikasiKasir> AutentikasiPinAsync(Guid profilBisnisId, string kodePengguna, string pinMentah, CancellationToken cancellationToken = default);
    Task<PenggunaKasir?> VerifikasiPinOtorisasiAsync(Guid profilBisnisId, string pinMentah, HakAkses izinDiperlukan, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PenggunaKasir>> AmbilDaftarPenggunaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<PenggunaKasir> SimpanPenggunaAsync(PermintaanSimpanPengguna permintaan, Guid pelaksanaId, CancellationToken cancellationToken = default);
    Task<ShiftKasir?> AmbilShiftTerbukaAsync(Guid profilBisnisId, Guid? kasirId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShiftKasir>> AmbilRiwayatShiftAsync(Guid profilBisnisId, int batas = 50, CancellationToken cancellationToken = default);
    Task<ShiftKasir> BukaShiftAsync(Guid profilBisnisId, Guid kasirId, decimal kasAwal, CancellationToken cancellationToken = default);
    Task<AktivitasKas> CatatAktivitasKasAsync(
        Guid profilBisnisId,
        Guid shiftId,
        Guid penggunaId,
        string jenisAktivitas,
        decimal nominal,
        string alasan,
        string? pinOtorisator = null,
        CancellationToken cancellationToken = default);
    Task<ShiftKasir> SerahTerimaShiftAsync(Guid profilBisnisId, Guid shiftId, Guid kasirBaruId, Guid otorisatorId, decimal kasFisikSaatSerah, string catatan, CancellationToken cancellationToken = default);
    Task<ShiftKasir> TutupShiftAsync(Guid profilBisnisId, Guid shiftId, Guid pelaksanaId, decimal kasAktual, string catatanPenutupan, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AktivitasKas>> AmbilAktivitasShiftAsync(Guid profilBisnisId, Guid shiftId, CancellationToken cancellationToken = default);
}
