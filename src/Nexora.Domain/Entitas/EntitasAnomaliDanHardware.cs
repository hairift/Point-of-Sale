using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Konfigurasi aturan deteksi anomali operasional kasir yang dapat disetel per bisnis.
/// </summary>
public sealed class AturanDeteksiFraud : EntitasBisnisTerisolasi
{
    public string KodeAturan { get; set; } = string.Empty;
    public string NamaAturan { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public decimal AmbangBatasNilai { get; set; }
    public int AmbangBatasFrekuensi { get; set; }
    public int JendelaMenit { get; set; } = 60;
    public int BobotSkorRisiko { get; set; } = 25;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Peringatan radar anomali sebagai sistem pendukung keputusan (bukan tuduhan otomatis terhadap karyawan).
/// </summary>
public sealed class PeringatanAnomali : EntitasBisnisTerisolasi
{
    public string KodeAturan { get; set; } = string.Empty;
    public string JudulAnomali { get; set; } = string.Empty;
    public string PenjelasanBukti { get; set; } = string.Empty;
    public Guid? KasirTerkaitId { get; set; }
    public string NamaKasirSnapshot { get; set; } = string.Empty;
    public string? ReferensiTransaksiAtauEntitas { get; set; }
    public int SkorRisiko { get; set; }
    public TingkatRisikoAnomali TingkatRisiko { get; set; } = TingkatRisikoAnomali.Sedang;
    public StatusInvestigasiAnomali StatusInvestigasi { get; set; } = StatusInvestigasiAnomali.Baru;
    public string CatatanInvestigasi { get; set; } = string.Empty;
    public Guid? DiinvestigasiOlehId { get; set; }
    public DateTimeOffset TerdeteksiPadaUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DiselesaikanPadaUtc { get; set; }
}

/// <summary>
/// Konfigurasi perangkat keras POS yang terdaftar pada terminal lokal.
/// </summary>
public sealed class PerangkatKeras : EntitasBisnisTerisolasi
{
    public string NamaPerangkat { get; set; } = string.Empty;
    public JenisPerangkatKeras JenisPerangkat { get; set; }
    public string ProfilKompatibilitas { get; set; } = string.Empty;
    public string JalurKoneksi { get; set; } = string.Empty;
    public string Protokol { get; set; } = "ESC/POS";
    public string PengaturanJson { get; set; } = "{}";
    public StatusKoneksiPerangkat StatusKoneksi { get; set; } = StatusKoneksiPerangkat.BelumDikonfigurasi;
    public bool PerangkatUtama { get; set; }
    public DateTimeOffset? TerakhirDiperiksaUtc { get; set; }
    public string? PesanStatusTerakhir { get; set; }
}

/// <summary>
/// Riwayat log komunikasi, uji coba, dan kesalahan perangkat keras untuk diagnosa teknisi.
/// </summary>
public sealed class LogPerangkatKeras : EntitasBisnisTerisolasi
{
    public Guid PerangkatKerasId { get; set; }
    public string Aksi { get; set; } = string.Empty;
    public bool Berhasil { get; set; }
    public string Pesan { get; set; } = string.Empty;
    public DateTimeOffset DicatatPadaUtc { get; set; } = DateTimeOffset.UtcNow;
}
