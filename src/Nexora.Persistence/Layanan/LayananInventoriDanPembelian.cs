using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan katalog produk, multi-gudang, batch/lot/serial/kadaluarsa, transfer stok, opname, dan resep bahan baku.
/// </summary>
public sealed class LayananInventori : ILayananInventori
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;
    private readonly IValidator<PermintaanSimpanProduk> _validatorProduk;

    public LayananInventori(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananAudit audit,
        IValidator<PermintaanSimpanProduk> validatorProduk)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
        _validatorProduk = validatorProduk;
    }

    public async Task<IReadOnlyList<Produk>> AmbilDaftarProdukAsync(
        Guid profilBisnisId,
        string? kataKunci = null,
        Guid? kategoriId = null,
        bool hanyaAktif = true,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.Produk.AsNoTracking()
            .Include(p => p.Kategori)
            .Include(p => p.Merek)
            .Include(p => p.SatuanDasar)
            .Include(p => p.DaftarVarian)
            .Include(p => p.DaftarModifier)
            .Where(p => p.ProfilBisnisId == profilBisnisId);

        if (hanyaAktif) kueri = kueri.Where(p => p.Aktif);
        if (kategoriId.HasValue) kueri = kueri.Where(p => p.KategoriId == kategoriId.Value);
        if (!string.IsNullOrWhiteSpace(kataKunci))
        {
            var cari = kataKunci.Trim().ToLowerInvariant();
            kueri = kueri.Where(p =>
                p.NamaProduk.ToLower().Contains(cari) ||
                p.Sku.ToLower().Contains(cari) ||
                (p.Barcode != null && p.Barcode.ToLower().Contains(cari)) ||
                (p.KodePlu != null && p.KodePlu.ToLower().Contains(cari)));
        }

        return await kueri.OrderBy(p => p.NamaProduk).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KategoriProduk>> AmbilKategoriAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.KategoriProduk.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId && x.Aktif)
            .OrderBy(x => x.UrutanTampil).ThenBy(x => x.NamaKategori)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MerekProduk>> AmbilMerekAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.MerekProduk.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId && x.Aktif)
            .OrderBy(x => x.NamaMerek)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SatuanUkur>> AmbilSatuanAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.SatuanUkur.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId)
            .OrderBy(x => x.NamaSatuan)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Gudang>> AmbilGudangAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.Gudang.AsNoTracking()
            .Where(x => x.ProfilBisnisId == profilBisnisId && x.Aktif)
            .OrderByDescending(x => x.GudangUtama).ThenBy(x => x.NamaGudang)
            .ToListAsync(cancellationToken);
    }

    public async Task<KategoriProduk> SimpanKategoriAsync(
        Guid profilBisnisId,
        string namaKategori,
        string kodeKategori,
        Guid? id = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        KategoriProduk kat;
        if (id.HasValue)
        {
            kat = await db.KategoriProduk.FirstOrDefaultAsync(x => x.Id == id.Value && x.ProfilBisnisId == profilBisnisId, cancellationToken)
                ?? throw new PengecualianDomain("KATEGORI_TIDAK_DITEMUKAN", "Kategori tidak ditemukan.");
            kat.NamaKategori = _keamanan.SanitasiTeksMasukan(namaKategori, 100);
            kat.KodeKategori = _keamanan.SanitasiTeksMasukan(kodeKategori, 40).ToUpperInvariant();
        }
        else
        {
            kat = new KategoriProduk
            {
                ProfilBisnisId = profilBisnisId,
                NamaKategori = _keamanan.SanitasiTeksMasukan(namaKategori, 100),
                KodeKategori = _keamanan.SanitasiTeksMasukan(kodeKategori, 40).ToUpperInvariant()
            };
            db.KategoriProduk.Add(kat);
        }

        await db.SaveChangesAsync(cancellationToken);
        return kat;
    }

    public async Task<Produk> SimpanProdukAsync(
        PermintaanSimpanProduk permintaan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        var hasilValidasi = await _validatorProduk.ValidateAsync(permintaan, cancellationToken);
        if (!hasilValidasi.IsValid)
        {
            throw new PengecualianDomain("VALIDASI_PRODUK_GAGAL", hasilValidasi.Errors[0].ErrorMessage);
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        Produk entitas;
        var baru = !permintaan.Id.HasValue;

        if (!baru)
        {
            entitas = await db.Produk.FirstOrDefaultAsync(
                x => x.Id == permintaan.Id!.Value && x.ProfilBisnisId == permintaan.ProfilBisnisId,
                cancellationToken)
                ?? throw new PengecualianDomain("PRODUK_TIDAK_DITEMUKAN", "Produk tidak ditemukan.");
        }
        else
        {
            entitas = new Produk { ProfilBisnisId = permintaan.ProfilBisnisId };
            db.Produk.Add(entitas);
        }

        entitas.Sku = _keamanan.SanitasiTeksMasukan(permintaan.Sku, 60).ToUpperInvariant();
        entitas.Barcode = string.IsNullOrWhiteSpace(permintaan.Barcode) ? null : _keamanan.SanitasiTeksMasukan(permintaan.Barcode, 64);
        entitas.KodePlu = string.IsNullOrWhiteSpace(permintaan.KodePlu) ? null : _keamanan.SanitasiTeksMasukan(permintaan.KodePlu, 32);
        entitas.NamaProduk = _keamanan.SanitasiTeksMasukan(permintaan.NamaProduk, 180);
        entitas.Deskripsi = _keamanan.SanitasiTeksMasukan(permintaan.Deskripsi, 500);
        entitas.KategoriId = permintaan.KategoriId;
        entitas.MerekId = permintaan.MerekId;
        entitas.SatuanDasarId = permintaan.SatuanDasarId;
        entitas.HargaJual = permintaan.HargaJual;
        if (baru)
        {
            entitas.HargaPokokTerakhir = permintaan.HargaPokokAwal;
            entitas.HargaPokokRataRata = permintaan.HargaPokokAwal;
        }
        entitas.TarifPajakKhusus = permintaan.TarifPajakKhusus;
        entitas.BatasStokMinimum = permintaan.BatasStokMinimum;
        entitas.LacakStok = permintaan.LacakStok;
        entitas.WajibNomorSeri = permintaan.WajibNomorSeri;
        entitas.WajibTanggalKadaluarsa = permintaan.WajibTanggalKadaluarsa;
        entitas.ProdukTimbangan = permintaan.ProdukTimbangan;
        entitas.GunakanResepBahanBaku = permintaan.GunakanResepBahanBaku;
        entitas.TersediaUntukDijual = permintaan.TersediaUntukDijual;
        entitas.StasiunDapur = string.IsNullOrWhiteSpace(permintaan.StasiunDapur) ? null : _keamanan.SanitasiTeksMasukan(permintaan.StasiunDapur, 60);
        entitas.EstimasiMenitSaji = Math.Max(1, permintaan.EstimasiMenitSaji);

        if (baru && permintaan.LacakStok && permintaan.StokAwalJikaBaru > 0m)
        {
            var gudangId = permintaan.GudangStokAwalId ?? (await db.Gudang
                .Where(g => g.ProfilBisnisId == permintaan.ProfilBisnisId && g.Aktif)
                .OrderByDescending(g => g.GudangUtama)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken));

            if (gudangId != Guid.Empty)
            {
                var batch = new BatchStok
                {
                    ProfilBisnisId = permintaan.ProfilBisnisId,
                    GudangId = gudangId,
                    ProdukId = entitas.Id,
                    NomorBatch = $"AWAL-{entitas.Sku}",
                    JumlahAwal = permintaan.StokAwalJikaBaru,
                    JumlahSisa = permintaan.StokAwalJikaBaru,
                    BiayaPerUnit = permintaan.HargaPokokAwal
                };
                db.BatchStok.Add(batch);

                db.StokGudang.Add(new StokGudang
                {
                    ProfilBisnisId = permintaan.ProfilBisnisId,
                    GudangId = gudangId,
                    ProdukId = entitas.Id,
                    JumlahTersedia = permintaan.StokAwalJikaBaru,
                    BiayaRataRataSaatIni = permintaan.HargaPokokAwal
                });

                db.PergerakanStok.Add(new PergerakanStok
                {
                    ProfilBisnisId = permintaan.ProfilBisnisId,
                    GudangId = gudangId,
                    ProdukId = entitas.Id,
                    BatchStokId = batch.Id,
                    JenisPergerakan = JenisPergerakanStok.PenyesuaianTambah,
                    PerubahanKuantitas = permintaan.StokAwalJikaBaru,
                    StokSebelum = 0m,
                    StokSesudah = permintaan.StokAwalJikaBaru,
                    BiayaPerUnit = permintaan.HargaPokokAwal,
                    NomorReferensi = "STOK-AWAL",
                    Catatan = "Saldo awal produk baru",
                    PenggunaId = pelaksanaId
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            permintaan.ProfilBisnisId,
            pelaksanaId,
            "Pengelola",
            baru ? "TAMBAH_PRODUK" : "UBAH_PRODUK",
            nameof(Produk),
            entitas.Id.ToString(),
            $"{(baru ? "Menambahkan" : "Memperbarui")} produk '{entitas.NamaProduk}' (SKU: {entitas.Sku}, Harga: {entitas.HargaJual:N0}).",
            null,
            true,
            cancellationToken);

        return entitas;
    }

    public async Task<IReadOnlyList<RingkasanStokProduk>> AmbilRingkasanStokAsync(
        Guid profilBisnisId,
        Guid? gudangId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.StokGudang.AsNoTracking()
            .Include(s => s.Produk).ThenInclude(p => p!.Kategori)
            .Include(s => s.Gudang)
            .Where(s => s.ProfilBisnisId == profilBisnisId && s.Produk != null && s.Produk.Aktif);

        if (gudangId.HasValue)
        {
            kueri = kueri.Where(s => s.GudangId == gudangId.Value);
        }

        var daftar = await kueri.ToListAsync(cancellationToken);
        return daftar.Select(s => new RingkasanStokProduk(
            s.ProdukId,
            s.Produk!.Sku,
            s.Produk.NamaProduk,
            s.Produk.Kategori?.NamaKategori ?? "-",
            s.GudangId,
            s.Gudang?.NamaGudang ?? "-",
            s.JumlahTersedia,
            s.JumlahDireservasi,
            s.JumlahBebas,
            s.Produk.BatasStokMinimum,
            s.BiayaRataRataSaatIni,
            s.JumlahTersedia * s.BiayaRataRataSaatIni,
            s.JumlahBebas <= s.Produk.BatasStokMinimum))
            .OrderBy(r => r.NamaProduk)
            .ToList();
    }

    public async Task<IReadOnlyList<RingkasanStokProduk>> AmbilPeringatanStokMenipisAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        var semua = await AmbilRingkasanStokAsync(profilBisnisId, null, cancellationToken);
        return semua.Where(x => x.StokMenipis).ToList();
    }

    public async Task<IReadOnlyList<BatchStok>> AmbilBatchAktifAsync(Guid profilBisnisId, Guid? produkId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.BatchStok.AsNoTracking()
            .Where(b => b.ProfilBisnisId == profilBisnisId && b.JumlahSisa > 0m);
        if (produkId.HasValue) kueri = kueri.Where(b => b.ProdukId == produkId.Value);
        return await kueri.OrderBy(b => b.TanggalKadaluarsa ?? DateOnly.MaxValue).ThenBy(b => b.DiterimaPadaUtc).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PergerakanStok>> AmbilRiwayatPergerakanStokAsync(Guid profilBisnisId, Guid? produkId = null, int batas = 100, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.PergerakanStok.AsNoTracking()
            .Where(m => m.ProfilBisnisId == profilBisnisId);
        if (produkId.HasValue) kueri = kueri.Where(m => m.ProdukId == produkId.Value);
        return await kueri.OrderByDescending(m => m.DibuatPadaUtc).Take(Math.Clamp(batas, 1, 500)).ToListAsync(cancellationToken);
    }

    public async Task SesuaikanStokAsync(
        Guid profilBisnisId,
        Guid gudangId,
        Guid produkId,
        Guid? varianId,
        decimal perubahanKuantitas,
        decimal? biayaPerUnitJikaMasuk,
        string alasan,
        Guid penggunaId,
        CancellationToken cancellationToken = default)
    {
        if (perubahanKuantitas == 0m) return;

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == produkId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PRODUK_TIDAK_DITEMUKAN", "Produk tidak ditemukan.");

        var sg = await db.StokGudang.FirstOrDefaultAsync(
            s => s.ProfilBisnisId == profilBisnisId && s.GudangId == gudangId && s.ProdukId == produkId && s.VarianProdukId == varianId,
            cancellationToken);
        if (sg is null)
        {
            sg = new StokGudang
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangId,
                ProdukId = produkId,
                VarianProdukId = varianId,
                JumlahTersedia = 0m,
                BiayaRataRataSaatIni = biayaPerUnitJikaMasuk ?? produk.HargaPokokRataRata
            };
            db.StokGudang.Add(sg);
        }

        var sebelum = sg.JumlahTersedia;
        var sesudah = sebelum + perubahanKuantitas;
        if (sesudah < 0m)
        {
            throw new PengecualianStokTidakCukup(produkId, produk.NamaProduk, Math.Abs(perubahanKuantitas), sebelum);
        }

        var biayaSatuan = biayaPerUnitJikaMasuk ?? sg.BiayaRataRataSaatIni;
        if (perubahanKuantitas > 0m)
        {
            var totalNilaiLama = sebelum * sg.BiayaRataRataSaatIni;
            var totalNilaiBaru = perubahanKuantitas * biayaSatuan;
            sg.BiayaRataRataSaatIni = sesudah > 0m ? Math.Round((totalNilaiLama + totalNilaiBaru) / sesudah, 4) : biayaSatuan;
            produk.HargaPokokRataRata = sg.BiayaRataRataSaatIni;

            db.BatchStok.Add(new BatchStok
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangId,
                ProdukId = produkId,
                VarianProdukId = varianId,
                NomorBatch = $"ADJ-{DateTime.UtcNow:yyyyMMddHHmm}",
                JumlahAwal = perubahanKuantitas,
                JumlahSisa = perubahanKuantitas,
                BiayaPerUnit = biayaSatuan
            });
        }
        else
        {
            var sisaKurangi = Math.Abs(perubahanKuantitas);
            var daftarBatch = await db.BatchStok
                .Where(b => b.ProfilBisnisId == profilBisnisId && b.GudangId == gudangId && b.ProdukId == produkId && b.JumlahSisa > 0m)
                .OrderBy(b => b.DiterimaPadaUtc)
                .ToListAsync(cancellationToken);
            foreach (var b in daftarBatch)
            {
                if (sisaKurangi <= 0m) break;
                var pot = Math.Min(b.JumlahSisa, sisaKurangi);
                b.JumlahSisa -= pot;
                sisaKurangi -= pot;
            }
        }

        sg.JumlahTersedia = sesudah;
        db.PergerakanStok.Add(new PergerakanStok
        {
            ProfilBisnisId = profilBisnisId,
            GudangId = gudangId,
            ProdukId = produkId,
            VarianProdukId = varianId,
            JenisPergerakan = perubahanKuantitas > 0m ? JenisPergerakanStok.PenyesuaianTambah : JenisPergerakanStok.PenyesuaianKurang,
            PerubahanKuantitas = perubahanKuantitas,
            StokSebelum = sebelum,
            StokSesudah = sesudah,
            BiayaPerUnit = biayaSatuan,
            NomorReferensi = $"ADJ-{DateTime.UtcNow:yyyyMMdd}",
            Catatan = _keamanan.SanitasiTeksMasukan(alasan, 250),
            PenggunaId = penggunaId
        });

        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            penggunaId,
            "Pengelola Gudang",
            "PENYESUAIAN_STOK",
            nameof(Produk),
            produkId.ToString(),
            $"Menyesuaikan stok '{produk.NamaProduk}' sebesar {perubahanKuantitas:+#.##;-#.##;0} unit. Alasan: {alasan}.",
            new { perubahanKuantitas, sebelum, sesudah },
            true,
            cancellationToken);
    }

    public async Task TransferStokAntarGudangAsync(
        Guid profilBisnisId,
        Guid gudangAsalId,
        Guid gudangTujuanId,
        Guid produkId,
        decimal kuantitas,
        string catatan,
        Guid penggunaId,
        CancellationToken cancellationToken = default)
    {
        if (gudangAsalId == gudangTujuanId)
        {
            throw new PengecualianDomain("GUDANG_SAMA", "Gudang asal dan gudang tujuan transfer harus berbeda.");
        }
        if (kuantitas <= 0m)
        {
            throw new PengecualianDomain("KUANTITAS_TIDAK_VALID", "Kuantitas transfer harus lebih dari nol.");
        }

        await SesuaikanStokAsync(profilBisnisId, gudangAsalId, produkId, null, -kuantitas, null, $"Transfer keluar: {catatan}", penggunaId, cancellationToken);
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var biayaAsal = await db.StokGudang.AsNoTracking()
            .Where(s => s.ProfilBisnisId == profilBisnisId && s.GudangId == gudangAsalId && s.ProdukId == produkId)
            .Select(s => s.BiayaRataRataSaatIni)
            .FirstOrDefaultAsync(cancellationToken);
        await SesuaikanStokAsync(profilBisnisId, gudangTujuanId, produkId, null, kuantitas, biayaAsal, $"Transfer masuk: {catatan}", penggunaId, cancellationToken);
    }

    public async Task<StokOpname> SimpanDanSahkanOpnameAsync(
        Guid profilBisnisId,
        Guid gudangId,
        Guid penggunaId,
        string catatan,
        IReadOnlyList<(Guid ProdukId, decimal StokFisik, string Alasan)> daftarHitung,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var opname = new StokOpname
        {
            ProfilBisnisId = profilBisnisId,
            NomorOpname = $"OPN-{DateTime.UtcNow:yyyyMMddHHmm}",
            GudangId = gudangId,
            PenggunaId = penggunaId,
            Catatan = _keamanan.SanitasiTeksMasukan(catatan, 250),
            SudahDisahkan = true
        };

        foreach (var (produkId, stokFisik, alasan) in daftarHitung)
        {
            var stokSistem = await db.StokGudang
                .Where(s => s.ProfilBisnisId == profilBisnisId && s.GudangId == gudangId && s.ProdukId == produkId)
                .Select(s => s.JumlahTersedia)
                .FirstOrDefaultAsync(cancellationToken);

            opname.DaftarItem.Add(new ItemStokOpname
            {
                ProfilBisnisId = profilBisnisId,
                StokOpnameId = opname.Id,
                ProdukId = produkId,
                StokSistem = stokSistem,
                StokFisik = stokFisik,
                AlasanSelisih = _keamanan.SanitasiTeksMasukan(alasan, 200)
            });

            var selisih = stokFisik - stokSistem;
            if (selisih != 0m)
            {
                await SesuaikanStokAsync(profilBisnisId, gudangId, produkId, null, selisih, null, $"Stock Opname {opname.NomorOpname}: {alasan}", penggunaId, cancellationToken);
            }
        }

        db.StokOpname.Add(opname);
        await db.SaveChangesAsync(cancellationToken);
        return opname;
    }

    public async Task<IReadOnlyList<BahanBaku>> AmbilBahanBakuAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.BahanBaku.AsNoTracking()
            .Where(b => b.ProfilBisnisId == profilBisnisId)
            .OrderBy(b => b.NamaBahan)
            .ToListAsync(cancellationToken);
    }

    public async Task<BahanBaku> SimpanBahanBakuAsync(BahanBaku bahanBaku, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.BahanBaku.FirstOrDefaultAsync(b => b.Id == bahanBaku.Id && b.ProfilBisnisId == bahanBaku.ProfilBisnisId, cancellationToken);
        if (ada is null)
        {
            db.BahanBaku.Add(bahanBaku);
        }
        else
        {
            ada.NamaBahan = bahanBaku.NamaBahan;
            ada.KodeBahan = bahanBaku.KodeBahan;
            ada.SatuanPakai = bahanBaku.SatuanPakai;
            ada.StokSaatIni = bahanBaku.StokSaatIni;
            ada.BatasMinimum = bahanBaku.BatasMinimum;
            ada.BiayaPerSatuan = bahanBaku.BiayaPerSatuan;
        }
        await db.SaveChangesAsync(cancellationToken);
        return bahanBaku;
    }

    public async Task<ResepProduk?> AmbilResepProdukAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.ResepProduk.AsNoTracking()
            .Include(r => r.DaftarKomponen)
            .ThenInclude(k => k.BahanBaku)
            .FirstOrDefaultAsync(r => r.ProfilBisnisId == profilBisnisId && r.ProdukId == produkId, cancellationToken);
    }

    public async Task<ResepProduk> SimpanResepProdukAsync(
        Guid profilBisnisId,
        Guid produkId,
        string namaResep,
        decimal porsiHasil,
        IReadOnlyList<(Guid BahanBakuId, decimal Takaran)> komponen,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var lama = await db.ResepProduk.Include(r => r.DaftarKomponen)
            .FirstOrDefaultAsync(r => r.ProfilBisnisId == profilBisnisId && r.ProdukId == produkId, cancellationToken);
        if (lama is not null)
        {
            db.KomponenResep.RemoveRange(lama.DaftarKomponen);
            db.ResepProduk.Remove(lama);
            await db.SaveChangesAsync(cancellationToken);
        }

        var resepBaru = new ResepProduk
        {
            ProfilBisnisId = profilBisnisId,
            ProdukId = produkId,
            NamaResep = _keamanan.SanitasiTeksMasukan(namaResep, 140),
            PorsiHasil = Math.Max(1m, porsiHasil)
        };
        foreach (var (bahanId, takaran) in komponen)
        {
            resepBaru.DaftarKomponen.Add(new KomponenResep
            {
                ProfilBisnisId = profilBisnisId,
                ResepProdukId = resepBaru.Id,
                BahanBakuId = bahanId,
                Takaran = takaran
            });
        }
        db.ResepProduk.Add(resepBaru);

        var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == produkId && p.ProfilBisnisId == profilBisnisId, cancellationToken);
        if (produk is not null)
        {
            produk.GunakanResepBahanBaku = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        return resepBaru;
    }

    public async Task<decimal> HitungHppResepAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default)
    {
        var resep = await AmbilResepProdukAsync(profilBisnisId, produkId, cancellationToken);
        if (resep is null || resep.PorsiHasil <= 0m) return 0m;

        var totalBiaya = resep.DaftarKomponen.Sum(k => k.Takaran * (k.BahanBaku?.BiayaPerSatuan ?? 0m));
        return Math.Round(totalBiaya / resep.PorsiHasil, 2, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// Layanan pemasok, pesanan pembelian (PO), dan penerimaan barang dengan batch, lot, kedaluwarsa, serial, dan hutang usaha.
/// </summary>
public sealed class LayananPembelian : ILayananPembelian
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;

    public LayananPembelian(IDbContextFactory<NexoraDbContext> pabrikDb, ILayananKeamanan keamanan, ILayananAudit audit)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
    }

    public async Task<IReadOnlyList<Pemasok>> AmbilPemasokAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.Pemasok.AsNoTracking()
            .Where(p => p.ProfilBisnisId == profilBisnisId && p.Aktif)
            .OrderBy(p => p.NamaPemasok)
            .ToListAsync(cancellationToken);
    }

    public async Task<Pemasok> SimpanPemasokAsync(Pemasok pemasok, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.Pemasok.FirstOrDefaultAsync(p => p.Id == pemasok.Id && p.ProfilBisnisId == pemasok.ProfilBisnisId, cancellationToken);
        if (ada is null)
        {
            db.Pemasok.Add(pemasok);
        }
        else
        {
            ada.NamaPemasok = _keamanan.SanitasiTeksMasukan(pemasok.NamaPemasok, 160);
            ada.KontakNarahubung = _keamanan.SanitasiTeksMasukan(pemasok.KontakNarahubung, 100);
            ada.Telepon = _keamanan.SanitasiTeksMasukan(pemasok.Telepon, 40);
            ada.Email = _keamanan.SanitasiTeksMasukan(pemasok.Email, 120);
            ada.Alamat = _keamanan.SanitasiTeksMasukan(pemasok.Alamat, 250);
            ada.TerminPembayaranHari = pemasok.TerminPembayaranHari;
            ada.Aktif = pemasok.Aktif;
        }
        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(pemasok.ProfilBisnisId, pelaksanaId, "Pengadaan", "SIMPAN_PEMASOK", nameof(Pemasok), pemasok.Id.ToString(), $"Menyimpan data pemasok '{pemasok.NamaPemasok}'.", null, true, cancellationToken);
        return pemasok;
    }

    public async Task<IReadOnlyList<PesananPembelian>> AmbilPesananPembelianAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.PesananPembelian.AsNoTracking()
            .Include(p => p.Pemasok)
            .Include(p => p.DaftarItem)
            .Where(p => p.ProfilBisnisId == profilBisnisId)
            .OrderByDescending(p => p.TanggalPoUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<PesananPembelian> BuatPesananPembelianAsync(
        PermintaanBuatPo permintaan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        if (permintaan.DaftarItem.Count == 0)
        {
            throw new PengecualianDomain("ITEM_PO_KOSONG", "Pesanan pembelian minimal memiliki satu item.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var po = new PesananPembelian
        {
            ProfilBisnisId = permintaan.ProfilBisnisId,
            NomorPo = $"PO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}",
            PemasokId = permintaan.PemasokId,
            GudangTujuanId = permintaan.GudangTujuanId,
            Status = permintaan.LangsungKirimKePemasok ? StatusPesananPembelian.DikirimKePemasok : StatusPesananPembelian.Draf,
            PerkiraanTibaUtc = permintaan.PerkiraanTibaUtc,
            Catatan = _keamanan.SanitasiTeksMasukan(permintaan.Catatan, 300),
            DibuatOlehId = pelaksanaId
        };

        var total = 0m;
        foreach (var item in permintaan.DaftarItem)
        {
            po.DaftarItem.Add(new ItemPesananPembelian
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                PesananPembelianId = po.Id,
                ProdukId = item.ProdukId,
                KuantitasDipesan = item.Kuantitas,
                BiayaSatuan = item.BiayaSatuan
            });
            total += item.Kuantitas * item.BiayaSatuan;
        }
        po.TotalBiaya = total;

        db.PesananPembelian.Add(po);
        await db.SaveChangesAsync(cancellationToken);

        await _audit.CatatAsync(permintaan.ProfilBisnisId, pelaksanaId, "Pengadaan", "BUAT_PO", nameof(PesananPembelian), po.Id.ToString(), $"Membuat PO {po.NomorPo} total {total:N0}.", null, true, cancellationToken);
        return po;
    }

    public async Task<PenerimaanBarang> TerimaBarangAsync(
        PermintaanTerimaBarang permintaan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        if (permintaan.DaftarItem.Count == 0)
        {
            throw new PengecualianDomain("ITEM_TERIMA_KOSONG", "Minimal satu item penerimaan barang wajib diisi.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        var penerimaan = new PenerimaanBarang
        {
            ProfilBisnisId = permintaan.ProfilBisnisId,
            NomorPenerimaan = $"RCV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}",
            PesananPembelianId = permintaan.PesananPembelianId,
            PemasokId = permintaan.PemasokId,
            GudangId = permintaan.GudangId,
            NomorSuratJalan = _keamanan.SanitasiTeksMasukan(permintaan.NomorSuratJalan, 80),
            DiterimaOlehId = pelaksanaId
        };

        var totalNilai = 0m;
        foreach (var item in permintaan.DaftarItem)
        {
            var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == item.ProdukId && p.ProfilBisnisId == permintaan.ProfilBisnisId, cancellationToken)
                ?? throw new PengecualianDomain("PRODUK_TIDAK_DITEMUKAN", "Produk pada penerimaan tidak ditemukan.");

            penerimaan.DaftarItem.Add(new ItemPenerimaanBarang
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                PenerimaanBarangId = penerimaan.Id,
                ProdukId = item.ProdukId,
                KuantitasDiterima = item.KuantitasDiterima,
                BiayaSatuan = item.BiayaSatuan,
                NomorBatch = string.IsNullOrWhiteSpace(item.NomorBatch) ? $"BTH-{DateTime.UtcNow:yyyyMMdd}" : item.NomorBatch.Trim(),
                NomorLot = item.NomorLot,
                TanggalKadaluarsa = item.TanggalKadaluarsa,
                DaftarNomorSeriCsv = item.DaftarNomorSeriCsv
            });

            var batch = new BatchStok
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                GudangId = permintaan.GudangId,
                ProdukId = item.ProdukId,
                NomorBatch = string.IsNullOrWhiteSpace(item.NomorBatch) ? $"BTH-{DateTime.UtcNow:yyyyMMdd}" : item.NomorBatch.Trim(),
                NomorLot = item.NomorLot,
                TanggalKadaluarsa = item.TanggalKadaluarsa,
                JumlahAwal = item.KuantitasDiterima,
                JumlahSisa = item.KuantitasDiterima,
                BiayaPerUnit = item.BiayaSatuan,
                PenerimaanBarangId = penerimaan.Id
            };
            db.BatchStok.Add(batch);

            if (!string.IsNullOrWhiteSpace(item.DaftarNomorSeriCsv))
            {
                foreach (var seri in item.DaftarNomorSeriCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    db.NomorSeriStok.Add(new NomorSeriStok
                    {
                        ProfilBisnisId = permintaan.ProfilBisnisId,
                        ProdukId = item.ProdukId,
                        GudangId = permintaan.GudangId,
                        BatchStokId = batch.Id,
                        NomorSeri = seri
                    });
                }
            }

            var sg = await db.StokGudang.FirstOrDefaultAsync(
                s => s.ProfilBisnisId == permintaan.ProfilBisnisId && s.GudangId == permintaan.GudangId && s.ProdukId == item.ProdukId && s.VarianProdukId == null,
                cancellationToken);
            if (sg is null)
            {
                sg = new StokGudang
                {
                    ProfilBisnisId = permintaan.ProfilBisnisId,
                    GudangId = permintaan.GudangId,
                    ProdukId = item.ProdukId,
                    JumlahTersedia = 0m,
                    BiayaRataRataSaatIni = item.BiayaSatuan
                };
                db.StokGudang.Add(sg);
            }

            var sebelum = sg.JumlahTersedia;
            var sesudah = sebelum + item.KuantitasDiterima;
            sg.BiayaRataRataSaatIni = sesudah > 0m
                ? Math.Round(((sebelum * sg.BiayaRataRataSaatIni) + (item.KuantitasDiterima * item.BiayaSatuan)) / sesudah, 4)
                : item.BiayaSatuan;
            sg.JumlahTersedia = sesudah;

            produk.HargaPokokTerakhir = item.BiayaSatuan;
            produk.HargaPokokRataRata = sg.BiayaRataRataSaatIni;

            db.PergerakanStok.Add(new PergerakanStok
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                GudangId = permintaan.GudangId,
                ProdukId = item.ProdukId,
                BatchStokId = batch.Id,
                JenisPergerakan = JenisPergerakanStok.MasukPembelian,
                PerubahanKuantitas = item.KuantitasDiterima,
                StokSebelum = sebelum,
                StokSesudah = sesudah,
                BiayaPerUnit = item.BiayaSatuan,
                NomorReferensi = penerimaan.NomorPenerimaan,
                Catatan = $"Penerimaan barang dari pemasok ({penerimaan.NomorSuratJalan})",
                PenggunaId = pelaksanaId
            });

            totalNilai += item.KuantitasDiterima * item.BiayaSatuan;
        }

        penerimaan.TotalNilaiPenerimaan = totalNilai;
        db.PenerimaanBarang.Add(penerimaan);

        if (permintaan.PesananPembelianId.HasValue)
        {
            var po = await db.PesananPembelian.Include(p => p.DaftarItem)
                .FirstOrDefaultAsync(p => p.Id == permintaan.PesananPembelianId.Value, cancellationToken);
            if (po is not null)
            {
                foreach (var itTerima in permintaan.DaftarItem)
                {
                    var barisPo = po.DaftarItem.FirstOrDefault(b => b.ProdukId == itTerima.ProdukId);
                    if (barisPo is not null)
                    {
                        barisPo.KuantitasDiterima += itTerima.KuantitasDiterima;
                    }
                }
                po.Status = po.DaftarItem.All(b => b.KuantitasDiterima >= b.KuantitasDipesan)
                    ? StatusPesananPembelian.DiterimaPenuh
                    : StatusPesananPembelian.DiterimaSebagian;
            }
        }

        if (permintaan.CatatSebagaiHutangUsaha && totalNilai > 0m)
        {
            db.HutangUsaha.Add(new HutangUsaha
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                PemasokId = permintaan.PemasokId,
                NomorReferensi = penerimaan.NomorPenerimaan,
                TotalTagihan = totalNilai,
                TotalTerbayar = 0m,
                JatuhTempoUtc = DateTimeOffset.UtcNow.AddDays(Math.Max(1, permintaan.TerminHariHutang))
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            permintaan.ProfilBisnisId,
            pelaksanaId,
            "Pengadaan",
            "TERIMA_BARANG",
            nameof(PenerimaanBarang),
            penerimaan.Id.ToString(),
            $"Menerima barang {penerimaan.NomorPenerimaan} total nilai {totalNilai:N0}.",
            null,
            true,
            cancellationToken);

        return penerimaan;
    }
}
