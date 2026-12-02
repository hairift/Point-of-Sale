using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Security;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan autentikasi PIN berbatas laju, RBAC kasir, pengelolaan shift, arus laci tunai, dan rekonsiliasi penutupan shift.
/// </summary>
public sealed class LayananKasir : ILayananKasir
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;
    private readonly OpsiKeamananNexora _opsiKeamanan;

    public LayananKasir(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananAudit audit,
        OpsiKeamananNexora? opsiKeamanan = null)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
        _opsiKeamanan = opsiKeamanan ?? new OpsiKeamananNexora();
    }

    public async Task<HasilAutentikasiKasir> AutentikasiPinAsync(
        Guid profilBisnisId,
        string kodePengguna,
        string pinMentah,
        CancellationToken cancellationToken = default)
    {
        var kode = kodePengguna.Trim().ToUpperInvariant();
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var pengguna = await db.PenggunaKasir
            .FirstOrDefaultAsync(x => x.ProfilBisnisId == profilBisnisId && x.KodePengguna == kode, cancellationToken);

        if (pengguna is null || !pengguna.Aktif)
        {
            await _audit.CatatAsync(profilBisnisId, null, kode, "LOGIN_GAGAL", nameof(PenggunaKasir), kode, "Percobaan masuk dengan kode pengguna tidak dikenal atau nonaktif.", null, false, cancellationToken);
            return new HasilAutentikasiKasir(false, null, "Kode pengguna atau PIN salah.", false, null);
        }

        var sekarangUtc = DateTimeOffset.UtcNow;
        if (pengguna.TerkunciHinggaUtc.HasValue && pengguna.TerkunciHinggaUtc.Value > sekarangUtc)
        {
            await _audit.CatatAsync(profilBisnisId, pengguna.Id, pengguna.NamaLengkap, "LOGIN_TERKUNCI", nameof(PenggunaKasir), pengguna.Id.ToString(), "Percobaan masuk saat akun terkunci sementara akibat batas percobaan gagal.", null, false, cancellationToken);
            return new HasilAutentikasiKasir(false, null, $"Akun terkunci sementara hingga {pengguna.TerkunciHinggaUtc.Value.LocalDateTime:HH:mm:ss}.", true, pengguna.TerkunciHinggaUtc);
        }

        if (!_keamanan.VerifikasiPin(pinMentah, pengguna.HashPin, pengguna.SaltPin))
        {
            pengguna.PercobaanGagalBerturut += 1;
            var terkunci = pengguna.PercobaanGagalBerturut >= _opsiKeamanan.MaksimalPercobaanPinGagal;
            if (terkunci)
            {
                pengguna.TerkunciHinggaUtc = sekarangUtc.AddMinutes(_opsiKeamanan.MenitPenguncianAkun);
            }
            await db.SaveChangesAsync(cancellationToken);

            await _audit.CatatAsync(
                profilBisnisId,
                pengguna.Id,
                pengguna.NamaLengkap,
                "LOGIN_PIN_SALAH",
                nameof(PenggunaKasir),
                pengguna.Id.ToString(),
                $"PIN salah ke-{pengguna.PercobaanGagalBerturut}. {(terkunci ? "Akun dikunci sementara." : "")}",
                null,
                false,
                cancellationToken);

            return new HasilAutentikasiKasir(
                false,
                null,
                terkunci
                    ? $"Terlalu banyak percobaan gagal. Akun dikunci selama {_opsiKeamanan.MenitPenguncianAkun} menit."
                    : "PIN tidak cocok.",
                terkunci,
                pengguna.TerkunciHinggaUtc);
        }

        pengguna.PercobaanGagalBerturut = 0;
        pengguna.TerkunciHinggaUtc = null;
        pengguna.LoginTerakhirUtc = sekarangUtc;
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(profilBisnisId, pengguna.Id, pengguna.NamaLengkap, "LOGIN_BERHASIL", nameof(PenggunaKasir), pengguna.Id.ToString(), $"Kasir '{pengguna.NamaLengkap}' masuk ke terminal.", null, true, cancellationToken);
        return new HasilAutentikasiKasir(true, pengguna, "Autentikasi berhasil.", false, null);
    }

    public async Task<PenggunaKasir?> VerifikasiPinOtorisasiAsync(
        Guid profilBisnisId,
        string pinMentah,
        HakAkses izinDiperlukan,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pinMentah))
        {
            return null;
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kandidat = await db.PenggunaKasir.AsNoTracking()
            .Where(u => u.ProfilBisnisId == profilBisnisId && u.Aktif)
            .ToListAsync(cancellationToken);

        foreach (var pengguna in kandidat)
        {
            if (_keamanan.MilikiIzin(pengguna, izinDiperlukan) &&
                _keamanan.VerifikasiPin(pinMentah, pengguna.HashPin, pengguna.SaltPin))
            {
                return pengguna;
            }
        }

        return null;
    }

    public async Task<IReadOnlyList<PenggunaKasir>> AmbilDaftarPenggunaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.PenggunaKasir.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId)
            .OrderBy(x => x.Peran)
            .ThenBy(x => x.NamaLengkap)
            .ToListAsync(cancellationToken);
    }

    public async Task<PenggunaKasir> SimpanPenggunaAsync(
        PermintaanSimpanPengguna permintaan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        PenggunaKasir entitas;

        if (permintaan.Id.HasValue)
        {
            entitas = await db.PenggunaKasir.FirstOrDefaultAsync(
                x => x.Id == permintaan.Id.Value && x.ProfilBisnisId == permintaan.ProfilBisnisId,
                cancellationToken)
                ?? throw new PengecualianDomain("PENGGUNA_TIDAK_DITEMUKAN", "Profil pengguna tidak ditemukan.");
            entitas.NamaLengkap = _keamanan.SanitasiTeksMasukan(permintaan.NamaLengkap, 150);
            entitas.Peran = permintaan.Peran;
            entitas.HakAkses = permintaan.HakAkses;
            entitas.Aktif = permintaan.Aktif;
            if (!string.IsNullOrWhiteSpace(permintaan.PinBaru))
            {
                var (hash, salt) = _keamanan.BuatHashPin(permintaan.PinBaru);
                entitas.HashPin = hash;
                entitas.SaltPin = salt;
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(permintaan.PinBaru))
            {
                throw new PengecualianDomain("PIN_WAJIB", "PIN awal wajib diisi saat menambah pengguna baru.");
            }
            var (hash, salt) = _keamanan.BuatHashPin(permintaan.PinBaru);
            entitas = new PenggunaKasir
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                NamaLengkap = _keamanan.SanitasiTeksMasukan(permintaan.NamaLengkap, 150),
                KodePengguna = permintaan.KodePengguna.Trim().ToUpperInvariant(),
                Peran = permintaan.Peran,
                HakAkses = permintaan.HakAkses == HakAkses.TidakAda
                    ? PetaHakAksesPeran.AmbilHakAksesBaku(permintaan.Peran)
                    : permintaan.HakAkses,
                HashPin = hash,
                SaltPin = salt,
                Aktif = permintaan.Aktif
            };
            db.PenggunaKasir.Add(entitas);
        }

        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(
            permintaan.ProfilBisnisId,
            pelaksanaId,
            "Pengelola",
            "KELOLA_PENGGUNA",
            nameof(PenggunaKasir),
            entitas.Id.ToString(),
            $"Menyimpan akun '{entitas.NamaLengkap}' ({entitas.KodePengguna}, Peran: {entitas.Peran}).",
            null,
            true,
            cancellationToken);

        return entitas;
    }

    public async Task<ShiftKasir?> AmbilShiftTerbukaAsync(Guid profilBisnisId, Guid? kasirId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.ShiftKasir.AsNoTracking()
            .Include(s => s.Kasir)
            .Where(s => s.ProfilBisnisId == profilBisnisId && s.MasihTerbuka);
        if (kasirId.HasValue)
        {
            kueri = kueri.Where(s => s.KasirId == kasirId.Value);
        }
        return await kueri.OrderByDescending(s => s.WaktuBukaUtc).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ShiftKasir>> AmbilRiwayatShiftAsync(Guid profilBisnisId, int batas = 50, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.ShiftKasir.AsNoTracking()
            .Include(s => s.Kasir)
            .Where(s => s.ProfilBisnisId == profilBisnisId)
            .OrderByDescending(s => s.WaktuBukaUtc)
            .Take(Math.Clamp(batas, 1, 200))
            .ToListAsync(cancellationToken);
    }

    public async Task<ShiftKasir> BukaShiftAsync(Guid profilBisnisId, Guid kasirId, decimal kasAwal, CancellationToken cancellationToken = default)
    {
        if (kasAwal < 0m)
        {
            throw new PengecualianDomain("KAS_AWAL_NEGATIF", "Kas awal pembukaan shift tidak boleh negatif.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var sudahAdaTerbuka = await db.ShiftKasir.AnyAsync(
            s => s.ProfilBisnisId == profilBisnisId && s.KasirId == kasirId && s.MasihTerbuka,
            cancellationToken);
        if (sudahAdaTerbuka)
        {
            throw new PengecualianDomain("SHIFT_MASIH_TERBUKA", "Kasir ini masih memiliki sesi shift terbuka yang belum ditutup.");
        }

        var kasir = await db.PenggunaKasir.FirstOrDefaultAsync(u => u.Id == kasirId && u.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("KASIR_TIDAK_DITEMUKAN", "Profil kasir tidak ditemukan.");
        _keamanan.PastikanIzin(kasir, HakAkses.KelolaShift, "Membuka shift kasir");

        var shift = new ShiftKasir
        {
            ProfilBisnisId = profilBisnisId,
            KodeShift = $"SHF-{DateTime.UtcNow:yyyyMMddHHmm}-{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}",
            KasirId = kasirId,
            WaktuBukaUtc = DateTimeOffset.UtcNow,
            KasAwal = kasAwal,
            KasDiharapkan = kasAwal,
            MasihTerbuka = true
        };
        db.ShiftKasir.Add(shift);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            kasirId,
            kasir.NamaLengkap,
            "BUKA_SHIFT",
            nameof(ShiftKasir),
            shift.Id.ToString(),
            $"Membuka shift {shift.KodeShift} dengan modal kas awal {kasAwal:N0}.",
            null,
            true,
            cancellationToken);

        shift.Kasir = kasir;
        return shift;
    }

    public async Task<AktivitasKas> CatatAktivitasKasAsync(
        Guid profilBisnisId,
        Guid shiftId,
        Guid penggunaId,
        string jenisAktivitas,
        decimal nominal,
        string alasan,
        string? pinOtorisator = null,
        CancellationToken cancellationToken = default)
    {
        if (nominal < 0m)
        {
            throw new PengecualianDomain("NOMINAL_KAS_NEGATIF", "Nominal aktivitas kas tidak boleh negatif.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var shift = await db.ShiftKasir.FirstOrDefaultAsync(
            s => s.Id == shiftId && s.ProfilBisnisId == profilBisnisId && s.MasihTerbuka,
            cancellationToken)
            ?? throw new PengecualianDomain("SHIFT_TIDAK_TERBUKA", "Shift kasir tidak ditemukan atau sudah ditutup.");

        var pengguna = await db.PenggunaKasir.FirstAsync(u => u.Id == penggunaId, cancellationToken);
        Guid? otorisatorId = null;

        if (string.Equals(jenisAktivitas, "BukaLaciManual", StringComparison.OrdinalIgnoreCase))
        {
            if (!_keamanan.MilikiIzin(pengguna, HakAkses.BukaLaciManual))
            {
                var otor = !string.IsNullOrWhiteSpace(pinOtorisator)
                    ? await VerifikasiPinOtorisasiAsync(profilBisnisId, pinOtorisator, HakAkses.BukaLaciManual, cancellationToken)
                    : null;
                otorisatorId = otor?.Id ?? throw new PengecualianOtorisasi("Membuka laci kas secara manual memerlukan izin atau PIN otorisasi.");
            }
        }

        if (jenisAktivitas is "KasMasuk")
        {
            shift.KasDiharapkan += nominal;
        }
        else if (jenisAktivitas is "KasKeluar" or "SetorTunai" or "SetorBrankas")
        {
            shift.KasDiharapkan = Math.Max(0m, shift.KasDiharapkan - nominal);
        }

        var aktivitas = new AktivitasKas
        {
            ProfilBisnisId = profilBisnisId,
            ShiftKasirId = shiftId,
            PenggunaId = penggunaId,
            JenisAktivitas = jenisAktivitas,
            Nominal = nominal,
            Alasan = _keamanan.SanitasiTeksMasukan(alasan, 250),
            DiotorisasiOlehId = otorisatorId,
            TerjadiPadaUtc = DateTimeOffset.UtcNow
        };
        db.AktivitasKas.Add(aktivitas);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            penggunaId,
            pengguna.NamaLengkap,
            $"KAS_{jenisAktivitas.ToUpperInvariant()}",
            nameof(AktivitasKas),
            aktivitas.Id.ToString(),
            $"Aktivitas {jenisAktivitas} pada shift {shift.KodeShift} senilai {nominal:N0}. Alasan: {aktivitas.Alasan}.",
            null,
            true,
            cancellationToken);

        return aktivitas;
    }

    public async Task<ShiftKasir> SerahTerimaShiftAsync(
        Guid profilBisnisId,
        Guid shiftId,
        Guid kasirBaruId,
        Guid otorisatorId,
        decimal kasFisikSaatSerah,
        string catatan,
        CancellationToken cancellationToken = default)
    {
        await TutupShiftAsync(profilBisnisId, shiftId, otorisatorId, kasFisikSaatSerah, $"Serah terima shift: {catatan}", cancellationToken);
        return await BukaShiftAsync(profilBisnisId, kasirBaruId, kasFisikSaatSerah, cancellationToken);
    }

    public async Task<ShiftKasir> TutupShiftAsync(
        Guid profilBisnisId,
        Guid shiftId,
        Guid pelaksanaId,
        decimal kasAktual,
        string catatanPenutupan,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var shift = await db.ShiftKasir.Include(s => s.Kasir)
            .FirstOrDefaultAsync(s => s.Id == shiftId && s.ProfilBisnisId == profilBisnisId && s.MasihTerbuka, cancellationToken)
            ?? throw new PengecualianDomain("SHIFT_TIDAK_TERBUKA", "Shift tidak ditemukan atau sudah ditutup.");

        shift.WaktuTutupUtc = DateTimeOffset.UtcNow;
        shift.KasAktual = kasAktual;
        shift.SelisihKas = kasAktual - shift.KasDiharapkan;
        shift.CatatanPenutupan = _keamanan.SanitasiTeksMasukan(catatanPenutupan, 300);
        shift.DisetujuiOlehId = pelaksanaId;
        shift.MasihTerbuka = false;
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            pelaksanaId,
            shift.Kasir?.NamaLengkap ?? "Kasir",
            "TUTUP_SHIFT",
            nameof(ShiftKasir),
            shift.Id.ToString(),
            $"Menutup shift {shift.KodeShift}. Diharapkan: {shift.KasDiharapkan:N0}, Aktual: {kasAktual:N0}, Selisih: {shift.SelisihKas:N0}.",
            new { shift.KasDiharapkan, kasAktual, shift.SelisihKas },
            true,
            cancellationToken);

        return shift;
    }

    public async Task<IReadOnlyList<AktivitasKas>> AmbilAktivitasShiftAsync(Guid profilBisnisId, Guid shiftId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.AktivitasKas.AsNoTracking()
            .Where(a => a.ProfilBisnisId == profilBisnisId && a.ShiftKasirId == shiftId)
            .OrderByDescending(a => a.TerjadiPadaUtc)
            .ToListAsync(cancellationToken);
    }
}
