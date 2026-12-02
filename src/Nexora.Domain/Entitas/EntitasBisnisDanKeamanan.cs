using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Profil unit bisnis yang memisahkan penuh seluruh katalog, stok, transaksi, pelanggan, dan laporan.
/// </summary>
public sealed class ProfilBisnis : EntitasDasar
{
    public string KodeBisnis { get; set; } = string.Empty;
    public string NamaBisnis { get; set; } = string.Empty;
    public JenisIndustri JenisIndustri { get; set; } = JenisIndustri.Ritel;
    public string Alamat { get; set; } = string.Empty;
    public string NomorTelepon { get; set; } = string.Empty;
    public string NpwpAtauNomorPajak { get; set; } = string.Empty;
    public string KodeMataUang { get; set; } = "IDR";
    public string KodeLokal { get; set; } = "id-ID";
    public string ZonaWaktuIana { get; set; } = "Asia/Jakarta";
    public decimal PersentasePajakDefault { get; set; } = 11m;
    public bool PajakInklusif { get; set; }
    public decimal PersentaseBiayaLayanan { get; set; }
    public KebijakanHargaPokok KebijakanHargaPokok { get; set; } = KebijakanHargaPokok.Fifo;
    public KebijakanPembulatan KebijakanPembulatan { get; set; } = KebijakanPembulatan.StandarDesimal;
    public int JumlahDesimalMataUang { get; set; }
    public string PesanFooterStrukDefault { get; set; } = "Terima kasih atas kunjungan Anda.";
    public bool Aktif { get; set; } = true;

    public KonfigurasiModulBisnis? KonfigurasiModul { get; set; }
}

/// <summary>
/// Sakelar fitur per profil bisnis agar antarmuka menyesuaikan kebutuhan industri.
/// </summary>
public sealed class KonfigurasiModulBisnis : EntitasBisnisTerisolasi
{
    public bool AktifkanMejaDanDapur { get; set; }
    public bool AktifkanResepBahanBaku { get; set; }
    public bool AktifkanPelacakanBatchKadaluarsa { get; set; }
    public bool AktifkanPelacakanNomorSeri { get; set; }
    public bool AktifkanTimbanganDigital { get; set; }
    public bool AktifkanProgramLoyalitas { get; set; } = true;
    public bool AktifkanRadarAnomaliKasir { get; set; } = true;
    public bool AktifkanSinkronisasiDapurLan { get; set; }
    public int PortSinkronisasiLan { get; set; } = 48120;
}

/// <summary>
/// Profil pengguna dan kasir lokal beserta hash kredensial yang aman.
/// </summary>
public sealed class PenggunaKasir : EntitasBisnisTerisolasi
{
    public string NamaLengkap { get; set; } = string.Empty;
    public string KodePengguna { get; set; } = string.Empty;
    public PeranPengguna Peran { get; set; } = PeranPengguna.Kasir;
    public HakAkses HakAkses { get; set; } = HakAkses.TransaksiKasir;
    public string HashPin { get; set; } = string.Empty;
    public string SaltPin { get; set; } = string.Empty;
    public int PercobaanGagalBerturut { get; set; }
    public DateTimeOffset? TerkunciHinggaUtc { get; set; }
    public DateTimeOffset? LoginTerakhirUtc { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Jejak audit abadi atas seluruh operasi sensitif kasir, keamanan, stok, dan konfigurasi.
/// Catatan audit tidak boleh dihapus secara diam-diam.
/// </summary>
public sealed class LogAudit : EntitasBisnisTerisolasi
{
    public Guid? PenggunaId { get; set; }
    public string NamaPenggunaSnapshot { get; set; } = string.Empty;
    public string KategoriAksi { get; set; } = string.Empty;
    public string NamaEntitas { get; set; } = string.Empty;
    public string IdEntitas { get; set; } = string.Empty;
    public string RingkasanPerubahan { get; set; } = string.Empty;
    public string DetailJson { get; set; } = "{}";
    public string SumberPerangkat { get; set; } = Environment.MachineName;
    public bool Berhasil { get; set; } = true;
    public string HashIntegritas { get; set; } = string.Empty;
}
