using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Application.Kontrak;

/// <summary>
/// Layanan keamanan inti meliputi hashing PIN, RBAC, penguncian akun, manajemen kunci lokal, dan enkripsi cadangan.
/// </summary>
public interface ILayananKeamanan
{
    (string Hash, string Salt) BuatHashPin(string pinMentah);
    bool VerifikasiPin(string pinMentah, string hashTersimpan, string saltTersimpan);
    bool MilikiIzin(PenggunaKasir pengguna, HakAkses izinDiperlukan);
    void PastikanIzin(PenggunaKasir pengguna, HakAkses izinDiperlukan, string konteksAksi);
    string DapatkanAtauBuatKunciDatabaseLokal();
    byte[] EnkripsiDataCadangan(byte[] dataPolos, string kataSandiPengguna);
    byte[] DekripsiDataCadangan(byte[] dataTerenkripsi, string kataSandiPengguna);
    string HitungHashSha256(byte[] data);
    string HitungHashIntegritasAudit(Guid profilBisnisId, string kategoriAksi, string namaEntitas, string idEntitas, string ringkasan, DateTimeOffset waktuUtc);
    string PastikanPathAmanDiDalamDirektori(string direktoriDasar, string pathRelatifAtauNamaFile);
    string SanitasiTeksMasukan(string? masukan, int panjangMaksimal = 500);
}

/// <summary>
/// Layanan pencatatan audit permanen untuk seluruh aksi sensitif bisnis dan keamanan.
/// </summary>
public interface ILayananAudit
{
    Task CatatAsync(
        Guid profilBisnisId,
        Guid? penggunaId,
        string namaPengguna,
        string kategoriAksi,
        string namaEntitas,
        string idEntitas,
        string ringkasan,
        object? detailObjek = null,
        bool berhasil = true,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LogAudit>> AmbilTerbaruAsync(
        Guid profilBisnisId,
        int jumlahMaksimal = 100,
        string? filterKategori = null,
        CancellationToken cancellationToken = default);

    Task<bool> VerifikasiIntegritasLogAsync(Guid logAuditId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Layanan manajemen profil multi-bisnis beserta isolasi data dan templat industri.
/// </summary>
public interface ILayananProfilBisnis
{
    Task<IReadOnlyList<ProfilBisnis>> AmbilSemuaProfilAsync(CancellationToken cancellationToken = default);
    Task<ProfilBisnis?> AmbilProfilDenganModulAsync(Guid profilBisnisId, CancellationToken cancellationToken = default);
    Task<ProfilBisnis> BuatProfilDariTemplatAsync(
        string namaBisnis,
        JenisIndustri jenisIndustri,
        string alamat,
        string telepon,
        bool muatDataContohIndustri,
        CancellationToken cancellationToken = default);
    Task PerbaruiPengaturanBisnisAsync(ProfilBisnis profil, KonfigurasiModulBisnis modul, Guid pelaksanaId, CancellationToken cancellationToken = default);
}
