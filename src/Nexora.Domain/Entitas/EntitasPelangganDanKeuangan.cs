using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Tingkat keanggotaan loyalitas pelanggan (mis. Reguler, Perak, Emas, Prioritas).
/// </summary>
public sealed class TingkatKeanggotaan : EntitasBisnisTerisolasi
{
    public string NamaTingkat { get; set; } = string.Empty;
    public decimal MinimalTotalBelanja { get; set; }
    public decimal PengaliPoin { get; set; } = 1m;
    public decimal DiskonOtomatisPersen { get; set; }
}

/// <summary>
/// Profil pelanggan CRM lokal beserta saldo dompet kredit toko dan poin loyalitas.
/// </summary>
public sealed class Pelanggan : EntitasBisnisTerisolasi
{
    public string KodePelanggan { get; set; } = string.Empty;
    public string NamaLengkap { get; set; } = string.Empty;
    public string Telepon { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public string SegmenPelanggan { get; set; } = "Baru";
    public Guid? TingkatKeanggotaanId { get; set; }
    public TingkatKeanggotaan? TingkatKeanggotaan { get; set; }
    public decimal SaldoPoin { get; set; }
    public decimal SaldoDompet { get; set; }
    public decimal TotalAkumulasiBelanja { get; set; }
    public int JumlahKunjungan { get; set; }
    public DateTimeOffset? KunjunganTerakhirUtc { get; set; }
    public string CatatanPreferensi { get; set; } = string.Empty;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Buku besar mutasi penambahan dan penukaran poin loyalitas pelanggan.
/// </summary>
public sealed class MutasiPoinLoyalitas : EntitasBisnisTerisolasi
{
    public Guid PelangganId { get; set; }
    public Guid? TransaksiPenjualanId { get; set; }
    public decimal PerubahanPoin { get; set; }
    public decimal SaldoSesudah { get; set; }
    public string Keterangan { get; set; } = string.Empty;
}

/// <summary>
/// Katalog hadiah penukaran poin loyalitas pelanggan.
/// </summary>
public sealed class HadiahLoyalitas : EntitasBisnisTerisolasi
{
    public string NamaHadiah { get; set; } = string.Empty;
    public decimal BiayaPoin { get; set; }
    public decimal NilaiPotonganNominal { get; set; }
    public Guid? ProdukGratisId { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Voucher potongan belanja khusus pelanggan atau kampanye promosi lokal.
/// </summary>
public sealed class VoucherPelanggan : EntitasBisnisTerisolasi
{
    public string KodeVoucher { get; set; } = string.Empty;
    public Guid? PelangganId { get; set; }
    public decimal NilaiPotongan { get; set; }
    public bool AdalahPersentase { get; set; }
    public decimal MinimalBelanja { get; set; }
    public DateTimeOffset BerlakuHinggaUtc { get; set; } = DateTimeOffset.UtcNow.AddMonths(3);
    public bool SudahDigunakan { get; set; }
    public Guid? DigunakanPadaTransaksiId { get; set; }
}

/// <summary>
/// Mutasi saldo kredit toko / dompet lokal pelanggan (top-up, pengembalian dana, pembayaran).
/// </summary>
public sealed class MutasiDompetPelanggan : EntitasBisnisTerisolasi
{
    public Guid PelangganId { get; set; }
    public Guid? TransaksiPenjualanId { get; set; }
    public decimal NominalPerubahan { get; set; }
    public decimal SaldoSesudah { get; set; }
    public string Keterangan { get; set; } = string.Empty;
}

/// <summary>
/// Catatan umpan balik dan penilaian kepuasan pelanggan setelah transaksi.
/// </summary>
public sealed class UmpanBalikPelanggan : EntitasBisnisTerisolasi
{
    public Guid? PelangganId { get; set; }
    public Guid? TransaksiPenjualanId { get; set; }
    public int SkorKepuasan { get; set; } = 5;
    public string Komentar { get; set; } = string.Empty;
}

/// <summary>
/// Beban operasional bisnis di luar harga pokok penjualan (listrik, sewa, gaji, kemasan).
/// </summary>
public sealed class BebanOperasional : EntitasBisnisTerisolasi
{
    public string NomorReferensi { get; set; } = string.Empty;
    public string KategoriBeban { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public decimal Nominal { get; set; }
    public MetodePembayaran MetodeBayar { get; set; } = MetodePembayaran.Tunai;
    public DateTimeOffset TanggalBebanUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid DicatatOlehId { get; set; }
}

/// <summary>
/// Catatan kewajiban pembayaran kepada pemasok (Accounts Payable).
/// </summary>
public sealed class HutangUsaha : EntitasBisnisTerisolasi
{
    public Guid PemasokId { get; set; }
    public string NomorReferensi { get; set; } = string.Empty;
    public decimal TotalTagihan { get; set; }
    public decimal TotalTerbayar { get; set; }
    public DateTimeOffset JatuhTempoUtc { get; set; }
    public bool Lunas => TotalTerbayar >= TotalTagihan;
}

/// <summary>
/// Catatan tagihan kredit pelanggan atau grosir (Accounts Receivable).
/// </summary>
public sealed class PiutangUsaha : EntitasBisnisTerisolasi
{
    public Guid PelangganId { get; set; }
    public Guid? TransaksiPenjualanId { get; set; }
    public string NomorFaktur { get; set; } = string.Empty;
    public decimal TotalPiutang { get; set; }
    public decimal TotalTertagih { get; set; }
    public DateTimeOffset JatuhTempoUtc { get; set; }
    public bool Lunas => TotalTertagih >= TotalPiutang;
}

/// <summary>
/// Target anggaran bulanan per kategori akun atau beban untuk evaluasi realisasi anggaran.
/// </summary>
public sealed class AnggaranBisnis : EntitasBisnisTerisolasi
{
    public int Tahun { get; set; }
    public int Bulan { get; set; }
    public string Kategori { get; set; } = string.Empty;
    public JenisAkunKeuangan JenisAkun { get; set; }
    public decimal BatasAnggaran { get; set; }
}
