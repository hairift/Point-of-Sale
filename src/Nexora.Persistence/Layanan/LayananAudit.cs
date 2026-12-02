using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Domain.Entitas;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Implementasi pencatatan audit permanen berbasis database lokal dan verifikasi integritas hash SHA-256.
/// </summary>
public sealed class LayananAudit : ILayananAudit
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;

    public LayananAudit(IDbContextFactory<NexoraDbContext> pabrikDb, ILayananKeamanan keamanan)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
    }

    public async Task CatatAsync(
        Guid profilBisnisId,
        Guid? penggunaId,
        string namaPengguna,
        string kategoriAksi,
        string namaEntitas,
        string idEntitas,
        string ringkasan,
        object? detailObjek = null,
        bool berhasil = true,
        CancellationToken cancellationToken = default)
    {
        var waktuUtc = DateTimeOffset.UtcNow;
        var bersihRingkasan = _keamanan.SanitasiTeksMasukan(ringkasan, 500);
        var json = detailObjek is null ? "{}" : JsonSerializer.Serialize(detailObjek);
        var hash = _keamanan.HitungHashIntegritasAudit(profilBisnisId, kategoriAksi, namaEntitas, idEntitas, bersihRingkasan, waktuUtc);

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        db.LogAudit.Add(new LogAudit
        {
            ProfilBisnisId = profilBisnisId,
            PenggunaId = penggunaId,
            NamaPenggunaSnapshot = _keamanan.SanitasiTeksMasukan(namaPengguna, 120),
            KategoriAksi = kategoriAksi,
            NamaEntitas = namaEntitas,
            IdEntitas = idEntitas,
            RingkasanPerubahan = bersihRingkasan,
            DetailJson = json,
            Berhasil = berhasil,
            DibuatPadaUtc = waktuUtc,
            HashIntegritas = hash
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LogAudit>> AmbilTerbaruAsync(
        Guid profilBisnisId,
        int jumlahMaksimal = 100,
        string? filterKategori = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.LogAudit.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId);

        if (!string.IsNullOrWhiteSpace(filterKategori))
        {
            kueri = kueri.Where(x => x.KategoriAksi == filterKategori);
        }

        return await kueri
            .OrderByDescending(x => x.DibuatPadaUtc)
            .Take(Math.Clamp(jumlahMaksimal, 1, 500))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> VerifikasiIntegritasLogAsync(Guid logAuditId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var entri = await db.LogAudit.AsNoTracking().FirstOrDefaultAsync(x => x.Id == logAuditId, cancellationToken);
        if (entri is null)
        {
            return false;
        }

        var hashUlang = _keamanan.HitungHashIntegritasAudit(
            entri.ProfilBisnisId,
            entri.KategoriAksi,
            entri.NamaEntitas,
            entri.IdEntitas,
            entri.RingkasanPerubahan,
            entri.DibuatPadaUtc);

        return string.Equals(entri.HashIntegritas, hashUlang, StringComparison.OrdinalIgnoreCase);
    }
}
