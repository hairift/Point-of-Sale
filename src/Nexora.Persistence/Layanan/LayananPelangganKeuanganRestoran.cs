using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan CRM pelanggan: profil, segmentasi RFM lokal, poin loyalitas, voucher, dompet kredit toko, dan umpan balik.
/// </summary>
public sealed class LayananPelanggan : ILayananPelanggan
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;
    private readonly IValidator<Pelanggan> _validator;

    public LayananPelanggan(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananAudit audit,
        IValidator<Pelanggan> validator)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
        _validator = validator;
    }

    public async Task<IReadOnlyList<Pelanggan>> AmbilDaftarPelangganAsync(
        Guid profilBisnisId,
        string? kataKunci = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.Pelanggan.AsNoTracking()
            .Include(p => p.TingkatKeanggotaan)
            .Where(p => p.ProfilBisnisId == profilBisnisId && p.Aktif);

        if (!string.IsNullOrWhiteSpace(kataKunci))
        {
            var cari = kataKunci.Trim().ToLowerInvariant();
            kueri = kueri.Where(p =>
                p.NamaLengkap.ToLower().Contains(cari) ||
                p.KodePelanggan.ToLower().Contains(cari) ||
                p.Telepon.ToLower().Contains(cari));
        }

        return await kueri.OrderByDescending(p => p.TotalAkumulasiBelanja).ThenBy(p => p.NamaLengkap).ToListAsync(cancellationToken);
    }

    public async Task<Pelanggan> SimpanPelangganAsync(Pelanggan pelanggan, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        var hasilValidasi = await _validator.ValidateAsync(pelanggan, cancellationToken);
        if (!hasilValidasi.IsValid)
        {
            throw new PengecualianDomain("VALIDASI_PELANGGAN_GAGAL", hasilValidasi.Errors[0].ErrorMessage);
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.Pelanggan.FirstOrDefaultAsync(p => p.Id == pelanggan.Id && p.ProfilBisnisId == pelanggan.ProfilBisnisId, cancellationToken);
        if (ada is null)
        {
            pelanggan.NamaLengkap = _keamanan.SanitasiTeksMasukan(pelanggan.NamaLengkap, 160);
            pelanggan.Telepon = _keamanan.SanitasiTeksMasukan(pelanggan.Telepon, 40);
            pelanggan.Alamat = _keamanan.SanitasiTeksMasukan(pelanggan.Alamat, 250);
            db.Pelanggan.Add(pelanggan);
        }
        else
        {
            ada.NamaLengkap = _keamanan.SanitasiTeksMasukan(pelanggan.NamaLengkap, 160);
            ada.Telepon = _keamanan.SanitasiTeksMasukan(pelanggan.Telepon, 40);
            ada.Email = _keamanan.SanitasiTeksMasukan(pelanggan.Email, 120);
            ada.Alamat = _keamanan.SanitasiTeksMasukan(pelanggan.Alamat, 250);
            ada.CatatanPreferensi = _keamanan.SanitasiTeksMasukan(pelanggan.CatatanPreferensi, 300);
            ada.TingkatKeanggotaanId = pelanggan.TingkatKeanggotaanId;
        }
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(pelanggan.ProfilBisnisId, pelaksanaId, "Kasir/Admin", "SIMPAN_PELANGGAN", nameof(Pelanggan), pelanggan.Id.ToString(), $"Menyimpan profil pelanggan '{pelanggan.NamaLengkap}'.", null, true, cancellationToken);
        return pelanggan;
    }

    public async Task<IReadOnlyList<TingkatKeanggotaan>> AmbilTingkatKeanggotaanAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.TingkatKeanggotaan.AsNoTracking()
            .Where(t => t.ProfilBisnisId == profilBisnisId)
            .OrderBy(t => t.MinimalTotalBelanja)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VoucherPelanggan>> AmbilVoucherAktifAsync(Guid profilBisnisId, Guid? pelangganId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.VoucherPelanggan.AsNoTracking()
            .Where(v => v.ProfilBisnisId == profilBisnisId && !v.SudahDigunakan && v.BerlakuHinggaUtc >= DateTimeOffset.UtcNow);
        if (pelangganId.HasValue)
        {
            kueri = kueri.Where(v => v.PelangganId == null || v.PelangganId == pelangganId.Value);
        }
        return await kueri.OrderBy(v => v.BerlakuHinggaUtc).ToListAsync(cancellationToken);
    }

    public async Task<VoucherPelanggan> BuatVoucherAsync(VoucherPelanggan voucher, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        voucher.KodeVoucher = voucher.KodeVoucher.Trim().ToUpperInvariant();
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        db.VoucherPelanggan.Add(voucher);
        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(voucher.ProfilBisnisId, pelaksanaId, "Admin", "BUAT_VOUCHER", nameof(VoucherPelanggan), voucher.Id.ToString(), $"Membuat voucher {voucher.KodeVoucher}.", null, true, cancellationToken);
        return voucher;
    }

    public async Task<MutasiDompetPelanggan> TambahSaldoDompetAsync(
        Guid profilBisnisId,
        Guid pelangganId,
        decimal nominal,
        string keterangan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        if (nominal <= 0m)
        {
            throw new PengecualianDomain("NOMINAL_DOMPET_TIDAK_SAH", "Nominal isi ulang dompet harus lebih dari nol.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var plg = await db.Pelanggan.FirstOrDefaultAsync(p => p.Id == pelangganId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PELANGGAN_TIDAK_DITEMUKAN", "Pelanggan tidak ditemukan.");

        plg.SaldoDompet += nominal;
        var mutasi = new MutasiDompetPelanggan
        {
            ProfilBisnisId = profilBisnisId,
            PelangganId = pelangganId,
            NominalPerubahan = nominal,
            SaldoSesudah = plg.SaldoDompet,
            Keterangan = _keamanan.SanitasiTeksMasukan(keterangan, 200)
        };
        db.MutasiDompetPelanggan.Add(mutasi);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Kasir", "TOPUP_DOMPET", nameof(Pelanggan), pelangganId.ToString(), $"Menambah saldo dompet '{plg.NamaLengkap}' sebesar {nominal:N0}.", null, true, cancellationToken);
        return mutasi;
    }

    public async Task<IReadOnlyList<MutasiDompetPelanggan>> AmbilRiwayatDompetAsync(Guid profilBisnisId, Guid pelangganId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.MutasiDompetPelanggan.AsNoTracking()
            .Where(m => m.ProfilBisnisId == profilBisnisId && m.PelangganId == pelangganId)
            .OrderByDescending(m => m.DibuatPadaUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TransaksiPenjualan>> AmbilRiwayatBelanjaPelangganAsync(Guid profilBisnisId, Guid pelangganId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarItem)
            .Where(t => t.ProfilBisnisId == profilBisnisId && t.PelangganId == pelangganId && t.Status != StatusTransaksi.Diparkir)
            .OrderByDescending(t => t.WaktuTransaksiUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task<UmpanBalikPelanggan> CatatUmpanBalikAsync(UmpanBalikPelanggan umpanBalik, CancellationToken cancellationToken = default)
    {
        umpanBalik.SkorKepuasan = Math.Clamp(umpanBalik.SkorKepuasan, 1, 5);
        umpanBalik.Komentar = _keamanan.SanitasiTeksMasukan(umpanBalik.Komentar, 400);
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        db.UmpanBalikPelanggan.Add(umpanBalik);
        await db.SaveChangesAsync(cancellationToken);
        return umpanBalik;
    }

    public async Task<IReadOnlyList<UmpanBalikPelanggan>> AmbilUmpanBalikAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.UmpanBalikPelanggan.AsNoTracking()
            .Where(u => u.ProfilBisnisId == profilBisnisId)
            .OrderByDescending(u => u.DibuatPadaUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task PerbaruiSegmentasiOtomatisAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var semua = await db.Pelanggan.Where(p => p.ProfilBisnisId == profilBisnisId && p.Aktif).ToListAsync(cancellationToken);
        var batasChurn = DateTimeOffset.UtcNow.AddDays(-60);

        foreach (var p in semua)
        {
            if (p.TotalAkumulasiBelanja >= 5_000_000m || p.JumlahKunjungan >= 15)
                p.SegmenPelanggan = "VIP";
            else if (p.KunjunganTerakhirUtc.HasValue && p.KunjunganTerakhirUtc.Value < batasChurn && p.JumlahKunjungan > 0)
                p.SegmenPelanggan = "Berisiko Churn";
            else if (p.JumlahKunjungan >= 2)
                p.SegmenPelanggan = "Pelanggan Aktif";
            else
                p.SegmenPelanggan = "Baru";
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Layanan pengelolaan keuangan bisnis: beban operasional, hutang usaha, piutang usaha, dan anggaran bulanan.
/// </summary>
public sealed class LayananKeuangan : ILayananKeuangan
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;
    private readonly IValidator<BebanOperasional> _validatorBeban;

    public LayananKeuangan(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananAudit audit,
        IValidator<BebanOperasional> validatorBeban)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
        _validatorBeban = validatorBeban;
    }

    public async Task<IReadOnlyList<BebanOperasional>> AmbilBebanAsync(
        Guid profilBisnisId,
        DateTimeOffset? dariUtc = null,
        DateTimeOffset? sampaiUtc = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.BebanOperasional.AsNoTracking().Where(b => b.ProfilBisnisId == profilBisnisId);
        if (dariUtc.HasValue) kueri = kueri.Where(b => b.TanggalBebanUtc >= dariUtc.Value);
        if (sampaiUtc.HasValue) kueri = kueri.Where(b => b.TanggalBebanUtc <= sampaiUtc.Value);
        return await kueri.OrderByDescending(b => b.TanggalBebanUtc).ToListAsync(cancellationToken);
    }

    public async Task<BebanOperasional> CatatBebanAsync(BebanOperasional beban, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        var cek = await _validatorBeban.ValidateAsync(beban, cancellationToken);
        if (!cek.IsValid) throw new PengecualianDomain("VALIDASI_BEBAN_GAGAL", cek.Errors[0].ErrorMessage);

        beban.KategoriBeban = _keamanan.SanitasiTeksMasukan(beban.KategoriBeban, 80);
        beban.Deskripsi = _keamanan.SanitasiTeksMasukan(beban.Deskripsi, 250);
        if (string.IsNullOrWhiteSpace(beban.NomorReferensi))
        {
            beban.NomorReferensi = $"EXP-{DateTime.UtcNow:yyyyMMddHHmm}";
        }
        beban.DicatatOlehId = pelaksanaId;

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        db.BebanOperasional.Add(beban);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(beban.ProfilBisnisId, pelaksanaId, "Keuangan", "CATAT_BEBAN", nameof(BebanOperasional), beban.Id.ToString(), $"Mencatat beban '{beban.KategoriBeban}' senilai {beban.Nominal:N0}.", null, true, cancellationToken);
        return beban;
    }

    public async Task<IReadOnlyList<HutangUsaha>> AmbilHutangUsahaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.HutangUsaha.AsNoTracking()
            .Where(h => h.ProfilBisnisId == profilBisnisId)
            .OrderBy(h => h.JatuhTempoUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<HutangUsaha> BayarHutangUsahaAsync(Guid profilBisnisId, Guid hutangId, decimal nominalBayar, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        if (nominalBayar <= 0m) throw new PengecualianDomain("NOMINAL_TIDAK_VALID", "Nominal pembayaran hutang harus lebih dari nol.");
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var hutang = await db.HutangUsaha.FirstOrDefaultAsync(h => h.Id == hutangId && h.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("HUTANG_TIDAK_DITEMUKAN", "Catatan hutang usaha tidak ditemukan.");

        hutang.TotalTerbayar = Math.Min(hutang.TotalTagihan, hutang.TotalTerbayar + nominalBayar);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Keuangan", "BAYAR_HUTANG", nameof(HutangUsaha), hutang.Id.ToString(), $"Membayar hutang {hutang.NomorReferensi} sebesar {nominalBayar:N0}.", null, true, cancellationToken);
        return hutang;
    }

    public async Task<IReadOnlyList<PiutangUsaha>> AmbilPiutangUsahaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.PiutangUsaha.AsNoTracking()
            .Where(p => p.ProfilBisnisId == profilBisnisId)
            .OrderBy(p => p.JatuhTempoUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<PiutangUsaha> CatatPelunasanPiutangAsync(Guid profilBisnisId, Guid piutangId, decimal nominalTerima, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        if (nominalTerima <= 0m) throw new PengecualianDomain("NOMINAL_TIDAK_VALID", "Nominal pelunasan piutang harus lebih dari nol.");
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var piutang = await db.PiutangUsaha.FirstOrDefaultAsync(p => p.Id == piutangId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PIUTANG_TIDAK_DITEMUKAN", "Catatan piutang usaha tidak ditemukan.");

        piutang.TotalTertagih = Math.Min(piutang.TotalPiutang, piutang.TotalTertagih + nominalTerima);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Keuangan", "TERIMA_PIUTANG", nameof(PiutangUsaha), piutang.Id.ToString(), $"Menerima pembayaran piutang {piutang.NomorFaktur} sebesar {nominalTerima:N0}.", null, true, cancellationToken);
        return piutang;
    }

    public async Task<IReadOnlyList<AnggaranBisnis>> AmbilAnggaranAsync(Guid profilBisnisId, int tahun, int bulan, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.AnggaranBisnis.AsNoTracking()
            .Where(a => a.ProfilBisnisId == profilBisnisId && a.Tahun == tahun && a.Bulan == bulan)
            .OrderBy(a => a.Kategori)
            .ToListAsync(cancellationToken);
    }

    public async Task<AnggaranBisnis> SimpanAnggaranAsync(AnggaranBisnis anggaran, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.AnggaranBisnis.FirstOrDefaultAsync(
            a => a.ProfilBisnisId == anggaran.ProfilBisnisId &&
                 a.Tahun == anggaran.Tahun &&
                 a.Bulan == anggaran.Bulan &&
                 a.Kategori == anggaran.Kategori,
            cancellationToken);
        if (ada is null)
        {
            db.AnggaranBisnis.Add(anggaran);
        }
        else
        {
            ada.BatasAnggaran = anggaran.BatasAnggaran;
            ada.JenisAkun = anggaran.JenisAkun;
        }
        await db.SaveChangesAsync(cancellationToken);
        return anggaran;
    }
}

/// <summary>
/// Layanan operasional restoran dan kedai kopi: tata letak meja serta Kitchen Display System (KDS).
/// </summary>
public sealed class LayananRestoran : ILayananRestoran
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;

    public LayananRestoran(IDbContextFactory<NexoraDbContext> pabrikDb)
    {
        _pabrikDb = pabrikDb;
    }

    public async Task<IReadOnlyList<ZonaMeja>> AmbilZonaMejaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.ZonaMeja.AsNoTracking()
            .Where(z => z.ProfilBisnisId == profilBisnisId)
            .OrderBy(z => z.Urutan)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MejaRestoran>> AmbilDaftarMejaAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.MejaRestoran.AsNoTracking()
            .Where(m => m.ProfilBisnisId == profilBisnisId)
            .OrderBy(m => m.PosisiBaris).ThenBy(m => m.PosisiKolom)
            .ToListAsync(cancellationToken);
    }

    public async Task<MejaRestoran> SimpanMejaAsync(MejaRestoran meja, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.MejaRestoran.FirstOrDefaultAsync(m => m.Id == meja.Id && m.ProfilBisnisId == meja.ProfilBisnisId, cancellationToken);
        if (ada is null) db.MejaRestoran.Add(meja);
        else
        {
            ada.NomorMeja = meja.NomorMeja;
            ada.KapasitasKursi = meja.KapasitasKursi;
            ada.ZonaMejaId = meja.ZonaMejaId;
            ada.PosisiBaris = meja.PosisiBaris;
            ada.PosisiKolom = meja.PosisiKolom;
        }
        await db.SaveChangesAsync(cancellationToken);
        return meja;
    }

    public async Task<MejaRestoran> UbahStatusMejaAsync(
        Guid profilBisnisId,
        Guid mejaId,
        StatusMeja statusBaru,
        Guid? transaksiAktifId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var meja = await db.MejaRestoran.FirstOrDefaultAsync(m => m.Id == mejaId && m.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("MEJA_TIDAK_DITEMUKAN", "Meja tidak ditemukan.");
        meja.Status = statusBaru;
        meja.TransaksiAktifId = statusBaru == StatusMeja.Tersedia ? null : transaksiAktifId ?? meja.TransaksiAktifId;
        await db.SaveChangesAsync(cancellationToken);
        return meja;
    }

    public async Task<IReadOnlyList<PesananDapur>> AmbilAntreanDapurAsync(
        Guid profilBisnisId,
        bool sertakanSelesaiTerbaru = false,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.PesananDapur.AsNoTracking()
            .Include(p => p.DaftarItem)
            .Where(p => p.ProfilBisnisId == profilBisnisId);

        if (!sertakanSelesaiTerbaru)
        {
            kueri = kueri.Where(p => p.Status != StatusPesananDapur.Selesai && p.Status != StatusPesananDapur.Dibatalkan);
        }

        return await kueri.OrderBy(p => p.DiterimaPadaUtc).Take(100).ToListAsync(cancellationToken);
    }

    public async Task<PesananDapur> UbahStatusPesananDapurAsync(
        Guid profilBisnisId,
        Guid pesananDapurId,
        StatusPesananDapur statusBaru,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var pesanan = await db.PesananDapur.Include(p => p.DaftarItem)
            .FirstOrDefaultAsync(p => p.Id == pesananDapurId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PESANAN_DAPUR_TIDAK_DITEMUKAN", "Tiket pesanan dapur tidak ditemukan.");

        pesanan.Status = statusBaru;
        pesanan.VersiSinkronisasi += 1;
        if (statusBaru == StatusPesananDapur.Selesai)
        {
            pesanan.SelesaiPadaUtc = DateTimeOffset.UtcNow;
            foreach (var it in pesanan.DaftarItem)
            {
                it.SelesaiDisiapkan = true;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        return pesanan;
    }

    public async Task<PesananDapur> PanggilUlangPesananAsync(Guid profilBisnisId, Guid pesananDapurId, CancellationToken cancellationToken = default)
    {
        return await UbahStatusPesananDapurAsync(profilBisnisId, pesananDapurId, StatusPesananDapur.SedangDisiapkan, cancellationToken);
    }
}
