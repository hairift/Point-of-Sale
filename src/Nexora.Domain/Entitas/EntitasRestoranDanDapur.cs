using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Entitas;

/// <summary>
/// Zona atau area denah meja restoran/kafe (mis. Lantai 1, Teras, Ruang VIP).
/// </summary>
public sealed class ZonaMeja : EntitasBisnisTerisolasi
{
    public string NamaZona { get; set; } = string.Empty;
    public int Urutan { get; set; }
}

/// <summary>
/// Meja layanan makan di tempat dengan posisi koordinat pada tata letak visual.
/// </summary>
public sealed class MejaRestoran : EntitasBisnisTerisolasi
{
    public Guid ZonaMejaId { get; set; }
    public string NomorMeja { get; set; } = string.Empty;
    public int KapasitasKursi { get; set; } = 4;
    public StatusMeja Status { get; set; } = StatusMeja.Tersedia;
    public int PosisiKolom { get; set; }
    public int PosisiBaris { get; set; }
    public Guid? TransaksiAktifId { get; set; }
}

/// <summary>
/// Tiket pesanan dapur yang dikirim ke Kitchen Display System (KDS) dan dapat disinkronkan lewat LAN.
/// </summary>
public sealed class PesananDapur : EntitasBisnisTerisolasi
{
    public string NomorTiketDapur { get; set; } = string.Empty;
    public Guid TransaksiPenjualanId { get; set; }
    public string NomorFaktur { get; set; } = string.Empty;
    public string? LabelMejaAtauPelanggan { get; set; }
    public JenisLayananOrder JenisLayanan { get; set; } = JenisLayananOrder.MakanDiTempat;
    public string StasiunTujuan { get; set; } = "Dapur Utama";
    public StatusPesananDapur Status { get; set; } = StatusPesananDapur.Menunggu;
    public int TargetMenitSaji { get; set; } = 10;
    public DateTimeOffset DiterimaPadaUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SelesaiPadaUtc { get; set; }
    public int VersiSinkronisasi { get; set; } = 1;
    public ICollection<ItemPesananDapur> DaftarItem { get; set; } = new List<ItemPesananDapur>();
}

/// <summary>
/// Baris menu beserta catatan kustomisasi untuk disiapkan oleh staf dapur/barista.
/// </summary>
public sealed class ItemPesananDapur : EntitasBisnisTerisolasi
{
    public Guid PesananDapurId { get; set; }
    public string NamaItem { get; set; } = string.Empty;
    public decimal Kuantitas { get; set; }
    public string? CatatanPersiapan { get; set; }
    public bool SelesaiDisiapkan { get; set; }
}

/// <summary>
/// Kotak keluar/masuk pesan sinkronisasi LAN persisten untuk pemulihan luring tanpa kehilangan pesanan dapur.
/// </summary>
public sealed class PesanSinkronisasiLan : EntitasBisnisTerisolasi
{
    public string IdPesanUnik { get; set; } = Guid.NewGuid().ToString("N");
    public string Arah { get; set; } = "Keluar";
    public string Topik { get; set; } = "KDS_PESANAN";
    public string PayloadJson { get; set; } = "{}";
    public int VersiDokumen { get; set; } = 1;
    public int JumlahPercobaan { get; set; }
    public bool SudahTerkirimAtauDiproses { get; set; }
    public bool TerjadiKonflik { get; set; }
    public string? PesanKesalahanTerakhir { get; set; }
    public DateTimeOffset? PercobaanBerikutnyaUtc { get; set; }
}
