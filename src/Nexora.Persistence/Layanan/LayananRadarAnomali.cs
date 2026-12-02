using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Mesin Radar Anomali dan Kecurangan Kasir berbasis bukti lokal sebagai sistem pendukung keputusan.
/// Tidak pernah menuduh karyawan secara otomatis dan tidak pernah menghapus catatan audit.
/// </summary>
public sealed class LayananRadarAnomali : ILayananRadarAnomali
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;

    public LayananRadarAnomali(IDbContextFactory<NexoraDbContext> pabrikDb, ILayananKeamanan keamanan, ILayananAudit audit)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
    }

    public async Task<IReadOnlyList<AturanDeteksiFraud>> AmbilAturanDeteksiAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.AturanDeteksiFraud.AsNoTracking()
            .Where(a => a.ProfilBisnisId == profilBisnisId)
            .OrderBy(a => a.KodeAturan)
            .ToListAsync(cancellationToken);
    }

    public async Task<AturanDeteksiFraud> SimpanAturanDeteksiAsync(AturanDeteksiFraud aturan, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.AturanDeteksiFraud.FirstOrDefaultAsync(a => a.Id == aturan.Id && a.ProfilBisnisId == aturan.ProfilBisnisId, cancellationToken);
        if (ada is null) db.AturanDeteksiFraud.Add(aturan);
        else
        {
            ada.AmbangBatasNilai = aturan.AmbangBatasNilai;
            ada.AmbangBatasFrekuensi = aturan.AmbangBatasFrekuensi;
            ada.JendelaMenit = aturan.JendelaMenit;
            ada.BobotSkorRisiko = aturan.BobotSkorRisiko;
            ada.Aktif = aturan.Aktif;
        }
        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(aturan.ProfilBisnisId, pelaksanaId, "Pengelola", "UBAH_ATURAN_RADAR", nameof(AturanDeteksiFraud), aturan.Id.ToString(), $"Memperbarui aturan deteksi '{aturan.KodeAturan}'.", null, true, cancellationToken);
        return aturan;
    }

    public async Task<IReadOnlyList<PeringatanAnomali>> JalankanPemindaianAnomaliAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var profil = await db.ProfilBisnis.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profilBisnisId, cancellationToken);
        var daftarAturan = await db.AturanDeteksiFraud.AsNoTracking()
            .Where(a => a.ProfilBisnisId == profilBisnisId && a.Aktif)
            .ToDictionaryAsync(a => a.KodeAturan, cancellationToken);

        var peringatanBaru = new List<PeringatanAnomali>();
        var sekarangUtc = DateTimeOffset.UtcNow;
        var kamusKasir = await db.PenggunaKasir.AsNoTracking()
            .Where(u => u.ProfilBisnisId == profilBisnisId)
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        // 1. Pembatalan / Void berulang dalam jendela waktu
        if (daftarAturan.TryGetValue("VOID_BERULANG", out var aturanVoid))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanVoid.JendelaMenit);
            var daftarVoid = await db.TransaksiPenjualan.AsNoTracking()
                .Where(t => t.ProfilBisnisId == profilBisnisId && t.Status == StatusTransaksi.Dibatalkan && t.WaktuTransaksiUtc >= batasWaktu)
                .ToListAsync(cancellationToken);

            foreach (var grup in daftarVoid.GroupBy(t => t.KasirId))
            {
                if (grup.Count() >= Math.Max(1, aturanVoid.AmbangBatasFrekuensi))
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(grup.Key)?.NamaLengkap ?? "Kasir";
                    var refKunci = $"VOID-{grup.Key:N}-{sekarangUtc:yyyyMMddHH}";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "VOID_BERULANG",
                        $"Frekuensi pembatalan transaksi tinggi ({grup.Count()} kali)",
                        $"Tercatat {grup.Count()} transaksi dibatalkan oleh {namaKasir} dalam {aturanVoid.JendelaMenit} menit terakhir (ambang: {aturanVoid.AmbangBatasFrekuensi}). Perlu peninjauan manajerial apakah terjadi kesalahan input berulang atau pelanggaran prosedur.",
                        grup.Key, namaKasir, refKunci, aturanVoid.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 2. Retur tidak wajar (nilai besar atau frekuensi tinggi)
        if (daftarAturan.TryGetValue("RETUR_TIDAK_WAJAR", out var aturanRetur))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanRetur.JendelaMenit);
            var daftarRetur = await db.ReturPenjualan.AsNoTracking()
                .Where(r => r.ProfilBisnisId == profilBisnisId && r.TanggalReturUtc >= batasWaktu)
                .ToListAsync(cancellationToken);

            foreach (var grup in daftarRetur.GroupBy(r => r.KasirId))
            {
                var totalNilai = grup.Sum(r => r.TotalPengembalianDana);
                if (grup.Count() >= aturanRetur.AmbangBatasFrekuensi || totalNilai >= aturanRetur.AmbangBatasNilai)
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(grup.Key)?.NamaLengkap ?? "Kasir";
                    var refKunci = $"RTR-{grup.Key:N}-{sekarangUtc:yyyyMMddHH}";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "RETUR_TIDAK_WAJAR",
                        $"Pola pengembalian dana menonjol ({totalNilai:N0})",
                        $"Kasir {namaKasir} memproses {grup.Count()} retur dengan nilai kumulatif {totalNilai:N0} dalam {aturanRetur.JendelaMenit} menit. Disarankan mencocokkan fisik barang retur dengan nota asli.",
                        grup.Key, namaKasir, refKunci, aturanRetur.BobotSkorRisiko + (totalNilai >= aturanRetur.AmbangBatasNilai * 2m ? 15 : 0), cancellationToken);
                }
            }
        }

        // 3. Pemberian diskon di atas ambang kewajaran
        if (daftarAturan.TryGetValue("DISKON_BERLEBIH", out var aturanDiskon))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanDiskon.JendelaMenit);
            var trxBaru = await db.TransaksiPenjualan.AsNoTracking()
                .Where(t => t.ProfilBisnisId == profilBisnisId && t.Status == StatusTransaksi.Selesai && t.WaktuTransaksiUtc >= batasWaktu && t.Subtotal > 0m)
                .ToListAsync(cancellationToken);

            foreach (var t in trxBaru)
            {
                var persen = (t.TotalDiskon / t.Subtotal) * 100m;
                if (persen >= aturanDiskon.AmbangBatasNilai)
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(t.KasirId)?.NamaLengkap ?? "Kasir";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "DISKON_BERLEBIH",
                        $"Diskon faktur {t.NomorFaktur} mencapai {persen:N1}%",
                        $"Faktur {t.NomorFaktur} oleh {namaKasir} memberikan potongan {t.TotalDiskon:N0} ({persen:N1}% dari subtotal {t.Subtotal:N0}), melampaui ambang {aturanDiskon.AmbangBatasNilai:N0}%.",
                        t.KasirId, namaKasir, t.NomorFaktur, aturanDiskon.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 4. Perubahan harga manual pada item transaksi
        if (daftarAturan.TryGetValue("UBAH_HARGA_MANUAL", out var aturanHarga))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanHarga.JendelaMenit);
            var itemOverride = await db.ItemTransaksi.AsNoTracking()
                .Where(i => i.ProfilBisnisId == profilBisnisId && i.HargaDiubahManual && i.DibuatPadaUtc >= batasWaktu)
                .ToListAsync(cancellationToken);

            foreach (var item in itemOverride)
            {
                var persenTurun = item.HargaKatalogAsli > 0m ? ((item.HargaKatalogAsli - item.HargaSatuan) / item.HargaKatalogAsli) * 100m : 0m;
                if (persenTurun >= aturanHarga.AmbangBatasNilai)
                {
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "UBAH_HARGA_MANUAL",
                        $"Penurunan harga manual '{item.NamaProdukSnapshot}' ({persenTurun:N1}%)",
                        $"Harga item diturunkan dari {item.HargaKatalogAsli:N0} menjadi {item.HargaSatuan:N0} (turun {persenTurun:N1}%). Pastikan kesepakatan harga khusus ini terotorisasi.",
                        null, "Kasir", $"OVR-{item.Id:N}", aturanHarga.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 5. Pembukaan laci kas manual tanpa transaksi penjualan
        if (daftarAturan.TryGetValue("LACI_BUKA_MANUAL", out var aturanLaci))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanLaci.JendelaMenit);
            var aktivitasLaci = await db.AktivitasKas.AsNoTracking()
                .Where(a => a.ProfilBisnisId == profilBisnisId && a.JenisAktivitas == "BukaLaciManual" && a.TerjadiPadaUtc >= batasWaktu)
                .ToListAsync(cancellationToken);

            foreach (var grup in aktivitasLaci.GroupBy(a => a.PenggunaId))
            {
                if (grup.Count() >= Math.Max(1, aturanLaci.AmbangBatasFrekuensi))
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(grup.Key)?.NamaLengkap ?? "Kasir";
                    var refKunci = $"LACI-{grup.Key:N}-{sekarangUtc:yyyyMMddHH}";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "LACI_BUKA_MANUAL",
                        $"Laci kas dibuka manual {grup.Count()} kali",
                        $"{namaKasir} membuka laci kasir secara manual tanpa transaksi sebanyak {grup.Count()} kali dalam {aturanLaci.JendelaMenit} menit terakhir.",
                        grup.Key, namaKasir, refKunci, aturanLaci.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 6. Selisih kas signifikan saat penutupan shift
        if (daftarAturan.TryGetValue("SELISIH_KAS_SHIFT", out var aturanSelisih))
        {
            var shiftSelisih = await db.ShiftKasir.AsNoTracking()
                .Where(s => s.ProfilBisnisId == profilBisnisId && !s.MasihTerbuka && s.SelisihKas != null)
                .OrderByDescending(s => s.WaktuTutupUtc)
                .Take(20)
                .ToListAsync(cancellationToken);

            foreach (var s in shiftSelisih)
            {
                var absSelisih = Math.Abs(s.SelisihKas ?? 0m);
                if (absSelisih >= aturanSelisih.AmbangBatasNilai)
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(s.KasirId)?.NamaLengkap ?? "Kasir";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "SELISIH_KAS_SHIFT",
                        $"Selisih kas shift {s.KodeShift} sebesar {s.SelisihKas:N0}",
                        $"Penutupan shift {s.KodeShift} oleh {namaKasir} memiliki selisih kas {(s.SelisihKas < 0 ? "kurang" : "lebih")} sebesar {absSelisih:N0} dibandingkan kas diharapkan ({s.KasDiharapkan:N0}).",
                        s.KasirId, namaKasir, s.KodeShift, aturanSelisih.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 7. Penyesuaian stok manual pengurangan besar
        if (daftarAturan.TryGetValue("PENYESUAIAN_STOK_BESAR", out var aturanStok))
        {
            var batasWaktu = sekarangUtc.AddMinutes(-aturanStok.JendelaMenit);
            var mutasiKurang = await db.PergerakanStok.AsNoTracking()
                .Where(m => m.ProfilBisnisId == profilBisnisId && m.JenisPergerakan == JenisPergerakanStok.PenyesuaianKurang && m.DibuatPadaUtc >= batasWaktu)
                .ToListAsync(cancellationToken);

            foreach (var m in mutasiKurang)
            {
                if (Math.Abs(m.PerubahanKuantitas) >= aturanStok.AmbangBatasNilai)
                {
                    var namaPelaku = m.PenggunaId.HasValue ? kamusKasir.GetValueOrDefault(m.PenggunaId.Value)?.NamaLengkap ?? "Staf" : "Staf";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "PENYESUAIAN_STOK_BESAR",
                        $"Pengurangan stok manual {Math.Abs(m.PerubahanKuantitas):N0} unit",
                        $"Tercatat pengurangan stok non-penjualan sebesar {Math.Abs(m.PerubahanKuantitas):N0} unit dengan catatan '{m.Catatan}'. Tinjau kesesuaian bukti kerusakan atau susut barang.",
                        m.PenggunaId, namaPelaku, $"STK-{m.Id:N}", aturanStok.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        // 8. Transaksi pada jam di luar operasi wajar (00:00 - 05:00 lokal)
        if (daftarAturan.TryGetValue("JAM_TRANSAKSI_TIDAK_WAJAR", out var aturanJam))
        {
            var batasWaktu = sekarangUtc.AddHours(-24);
            var trxHariIni = await db.TransaksiPenjualan.AsNoTracking()
                .Where(t => t.ProfilBisnisId == profilBisnisId && t.WaktuTransaksiUtc >= batasWaktu && t.Status != StatusTransaksi.Diparkir)
                .ToListAsync(cancellationToken);

            foreach (var t in trxHariIni)
            {
                var jamLokal = KonversiLokal(t.WaktuTransaksiUtc, profil?.ZonaWaktuIana ?? "Asia/Jakarta").Hour;
                if (jamLokal >= 0 && jamLokal < 5)
                {
                    var namaKasir = kamusKasir.GetValueOrDefault(t.KasirId)?.NamaLengkap ?? "Kasir";
                    await TambahJikaBelumAdaAsync(
                        db, peringatanBaru, profilBisnisId, "JAM_TRANSAKSI_TIDAK_WAJAR",
                        $"Transaksi {t.NomorFaktur} pada pukul {jamLokal:D2}:00",
                        $"Faktur {t.NomorFaktur} diproses di luar jam operasi standar (pukul {jamLokal:D2}:00 waktu lokal). Verifikasi apakah toko memang beroperasi 24 jam.",
                        t.KasirId, namaKasir, $"JAM-{t.NomorFaktur}", aturanJam.BobotSkorRisiko, cancellationToken);
                }
            }
        }

        if (peringatanBaru.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return await AmbilDaftarPeringatanAsync(profilBisnisId, null, cancellationToken);
    }

    public async Task<IReadOnlyList<PeringatanAnomali>> AmbilDaftarPeringatanAsync(
        Guid profilBisnisId,
        StatusInvestigasiAnomali? filterStatus = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.PeringatanAnomali.AsNoTracking().Where(p => p.ProfilBisnisId == profilBisnisId);
        if (filterStatus.HasValue) kueri = kueri.Where(p => p.StatusInvestigasi == filterStatus.Value);
        return await kueri.OrderByDescending(p => p.TerdeteksiPadaUtc).Take(200).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ItemLinimasaKasir>> AmbilLinimasaAktivitasKasirAsync(
        Guid profilBisnisId,
        Guid kasirId,
        int batas = 100,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var daftar = new List<ItemLinimasaKasir>();

        var trx = await db.TransaksiPenjualan.AsNoTracking()
            .Where(t => t.ProfilBisnisId == profilBisnisId && t.KasirId == kasirId)
            .OrderByDescending(t => t.WaktuTransaksiUtc).Take(40)
            .ToListAsync(cancellationToken);

        foreach (var t in trx)
        {
            daftar.Add(new ItemLinimasaKasir(
                t.WaktuTransaksiUtc,
                "Transaksi POS",
                $"{t.NomorFaktur} ({t.Status})",
                $"Total: {t.TotalAkhir:N0}, Diskon: {t.TotalDiskon:N0}",
                t.Status == StatusTransaksi.Dibatalkan || t.TotalDiskon > t.Subtotal * 0.25m));
        }

        var log = await db.LogAudit.AsNoTracking()
            .Where(l => l.ProfilBisnisId == profilBisnisId && l.PenggunaId == kasirId)
            .OrderByDescending(l => l.DibuatPadaUtc).Take(40)
            .ToListAsync(cancellationToken);

        foreach (var l in log)
        {
            daftar.Add(new ItemLinimasaKasir(
                l.DibuatPadaUtc,
                "Audit Keamanan",
                l.KategoriAksi,
                l.RingkasanPerubahan,
                !l.Berhasil || l.KategoriAksi.Contains("VOID") || l.KategoriAksi.Contains("BUKALACI")));
        }

        return daftar.OrderByDescending(x => x.WaktuUtc).Take(batas).ToList();
    }

    public async Task<PeringatanAnomali> PerbaruiInvestigasiAsync(
        Guid profilBisnisId,
        Guid peringatanId,
        StatusInvestigasiAnomali statusBaru,
        string catatanInvestigasi,
        Guid investigatorId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var p = await db.PeringatanAnomali.FirstOrDefaultAsync(x => x.Id == peringatanId && x.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PERINGATAN_TIDAK_DITEMUKAN", "Catatan peringatan anomali tidak ditemukan.");

        p.StatusInvestigasi = statusBaru;
        p.CatatanInvestigasi = _keamanan.SanitasiTeksMasukan(catatanInvestigasi, 500);
        p.DiinvestigasiOlehId = investigatorId;
        if (statusBaru is StatusInvestigasiAnomali.PositifPalsu or StatusInvestigasiAnomali.Selesai or StatusInvestigasiAnomali.Terkonfirmasi)
        {
            p.DiselesaikanPadaUtc = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            investigatorId,
            "Investigator",
            "INVESTIGASI_ANOMALI",
            nameof(PeringatanAnomali),
            p.Id.ToString(),
            $"Menetapkan status investigasi '{statusBaru}' untuk peringatan {p.JudulAnomali}. Catatan: {p.CatatanInvestigasi}",
            null,
            true,
            cancellationToken);

        return p;
    }

    private static async Task TambahJikaBelumAdaAsync(
        NexoraDbContext db,
        List<PeringatanAnomali> target,
        Guid profilBisnisId,
        string kodeAturan,
        string judul,
        string penjelasan,
        Guid? kasirId,
        string namaKasir,
        string refKunci,
        int skor,
        CancellationToken cancellationToken)
    {
        var sudahAda = await db.PeringatanAnomali.AnyAsync(
            x => x.ProfilBisnisId == profilBisnisId &&
                 x.KodeAturan == kodeAturan &&
                 x.ReferensiTransaksiAtauEntitas == refKunci,
            cancellationToken);
        if (sudahAda) return;

        var skorTerbatas = Math.Clamp(skor, 1, 100);
        var tingkat = skorTerbatas >= 70 ? TingkatRisikoAnomali.Kritis
            : skorTerbatas >= 45 ? TingkatRisikoAnomali.Tinggi
            : skorTerbatas >= 25 ? TingkatRisikoAnomali.Sedang
            : TingkatRisikoAnomali.Rendah;

        var entitas = new PeringatanAnomali
        {
            ProfilBisnisId = profilBisnisId,
            KodeAturan = kodeAturan,
            JudulAnomali = judul,
            PenjelasanBukti = penjelasan,
            KasirTerkaitId = kasirId,
            NamaKasirSnapshot = namaKasir,
            ReferensiTransaksiAtauEntitas = refKunci,
            SkorRisiko = skorTerbatas,
            TingkatRisiko = tingkat,
            StatusInvestigasi = StatusInvestigasiAnomali.Baru,
            TerdeteksiPadaUtc = DateTimeOffset.UtcNow
        };
        db.PeringatanAnomali.Add(entitas);
        target.Add(entitas);
    }

    private static DateTime KonversiLokal(DateTimeOffset utc, string zonaWaktuIana)
    {
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(utc.UtcDateTime, TimeZoneInfo.FindSystemTimeZoneById(zonaWaktuIana));
        }
        catch
        {
            return utc.LocalDateTime;
        }
    }
}
