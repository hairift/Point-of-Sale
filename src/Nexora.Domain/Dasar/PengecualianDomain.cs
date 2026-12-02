namespace Nexora.Domain.Dasar;

/// <summary>
/// Pengecualian dasar pelanggaran aturan bisnis domain NEXORA.
/// </summary>
public class PengecualianDomain : Exception
{
    /// <summary>
    /// Kode kesalahan domain terstruktur untuk penanganan UI dan audit.
    /// </summary>
    public string KodeKesalahan { get; }

    public PengecualianDomain(string kodeKesalahan, string pesan) : base(pesan)
    {
        KodeKesalahan = kodeKesalahan;
    }
}

/// <summary>
/// Dilempar ketika stok fisik atau reservasi tidak mencukupi untuk menyelesaikan operasi.
/// </summary>
public sealed class PengecualianStokTidakCukup : PengecualianDomain
{
    public Guid ProdukId { get; }
    public decimal Diminta { get; }
    public decimal Tersedia { get; }

    public PengecualianStokTidakCukup(Guid produkId, string namaProduk, decimal diminta, decimal tersedia)
        : base("STOK_TIDAK_CUKUP", $"Stok produk '{namaProduk}' tidak mencukupi. Diminta: {diminta:N2}, tersedia: {tersedia:N2}.")
    {
        ProdukId = produkId;
        Diminta = diminta;
        Tersedia = tersedia;
    }
}

/// <summary>
/// Dilempar ketika pengguna tidak memiliki izin RBAC atau PIN otorisasi tidak valid.
/// </summary>
public sealed class PengecualianOtorisasi : PengecualianDomain
{
    public PengecualianOtorisasi(string pesan)
        : base("OTORISASI_DITOLAK", pesan)
    {
    }
}

/// <summary>
/// Dilempar ketika terjadi upaya pengiriman transaksi duplikat dengan kunci idempotensi yang sama.
/// </summary>
public sealed class PengecualianTransaksiDuplikat : PengecualianDomain
{
    public string KunciIdempotensi { get; }

    public PengecualianTransaksiDuplikat(string kunciIdempotensi)
        : base("TRANSAKSI_DUPLIKAT", $"Transaksi dengan kunci idempotensi '{kunciIdempotensi}' sudah pernah diproses.")
    {
        KunciIdempotensi = kunciIdempotensi;
    }
}
