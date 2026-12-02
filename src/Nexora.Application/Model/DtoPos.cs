using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Application.Model;

public sealed record ItemKeranjangMasukan(
    Guid ProdukId,
    Guid? VarianProdukId,
    decimal Kuantitas,
    decimal DiskonBarisNominal = 0m,
    decimal PersentaseDiskonBaris = 0m,
    decimal? HargaManualOverride = null,
    string? DeskripsiModifier = null,
    decimal TambahanHargaModifier = 0m,
    string? NomorSeri = null);

public sealed record PermintaanHitungKeranjang(
    Guid ProfilBisnisId,
    IReadOnlyList<ItemKeranjangMasukan> DaftarItem,
    decimal DiskonTransaksiNominal = 0m,
    decimal PersentaseDiskonTransaksi = 0m,
    string? KodeVoucher = null,
    decimal Tip = 0m,
    bool TerapkanBiayaLayanan = true);

public sealed record RincianItemTerhitung(
    Guid ProdukId,
    Guid? VarianProdukId,
    string Sku,
    string NamaProduk,
    string? DeskripsiModifier,
    decimal Kuantitas,
    decimal HargaSatuanDasar,
    decimal HargaSatuanEfektif,
    bool HargaDiubahManual,
    decimal DiskonHappyHour,
    decimal DiskonBarisTotal,
    decimal PajakBaris,
    decimal TotalBaris);

public sealed record RingkasanPerhitunganKeranjang(
    IReadOnlyList<RincianItemTerhitung> DaftarItem,
    decimal Subtotal,
    decimal TotalDiskon,
    decimal PotonganVoucher,
    decimal BiayaLayanan,
    decimal TotalPajak,
    decimal Tip,
    decimal Pembulatan,
    decimal TotalAkhir,
    string? PesanPromoAtauVoucher);

public sealed record MasukanPembayaran(
    MetodePembayaran Metode,
    decimal Nominal,
    decimal UangDiterima = 0m,
    string? NomorReferensi = null,
    string? Catatan = null);

public sealed record PermintaanCheckout(
    Guid ProfilBisnisId,
    string KunciIdempotensi,
    Guid KasirId,
    Guid? ShiftKasirId,
    Guid GudangId,
    Guid? PelangganId,
    Guid? MejaRestoranId,
    JenisLayananOrder JenisLayanan,
    IReadOnlyList<ItemKeranjangMasukan> DaftarItem,
    IReadOnlyList<MasukanPembayaran> DaftarPembayaran,
    decimal DiskonTransaksiNominal = 0m,
    decimal PersentaseDiskonTransaksi = 0m,
    string? KodeVoucher = null,
    decimal PoinLoyalitasDitukar = 0m,
    decimal Tip = 0m,
    bool TerapkanBiayaLayanan = true,
    string? CatatanTransaksi = null,
    Guid? TransaksiDiparkirId = null,
    string? PinOtorisatorOverrideHargaAtauDiskon = null);

public sealed record ItemReturMasukan(
    Guid ItemTransaksiAsalId,
    decimal KuantitasDiretur,
    bool KembalikanKeStokLayakJual);

public sealed record PermintaanRetur(
    Guid ProfilBisnisId,
    Guid TransaksiAsalId,
    Guid KasirId,
    string PinOtorisator,
    bool AdalahPenukaran,
    MetodePembayaran MetodePengembalian,
    string AlasanRetur,
    IReadOnlyList<ItemReturMasukan> DaftarItem,
    IReadOnlyList<ItemKeranjangMasukan>? ItemPenggantiJikaTukar = null);

public sealed record HasilAutentikasiKasir(
    bool Berhasil,
    PenggunaKasir? Pengguna,
    string Pesan,
    bool TerkunciSementara,
    DateTimeOffset? TerkunciHinggaUtc);

public sealed record PermintaanSimpanPengguna(
    Guid? Id,
    Guid ProfilBisnisId,
    string NamaLengkap,
    string KodePengguna,
    PeranPengguna Peran,
    HakAkses HakAkses,
    string? PinBaru,
    bool Aktif);
