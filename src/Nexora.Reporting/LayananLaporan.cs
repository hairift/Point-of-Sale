using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Persistence;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Nexora.Reporting;

/// <summary>
/// Layanan pelaporan keuangan, analitik penjualan, valuasi stok, render struk kustom, serta ekspor CSV, Excel, dan PDF.
/// </summary>
public sealed class LayananLaporan : ILayananLaporan
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;

    public LayananLaporan(IDbContextFactory<NexoraDbContext> pabrikDb)
    {
        _pabrikDb = pabrikDb;
    }

    public async Task<LaporanKeuanganRingkas> HitungLaporanKeuanganAsync(
        Guid profilBisnisId,
        DateTimeOffset dariUtc,
        DateTimeOffset sampaiUtc,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);

        var daftarTrx = await db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarPembayaran)
            .Where(t => t.ProfilBisnisId == profilBisnisId &&
                        t.Status != StatusTransaksi.Diparkir &&
                        t.Status != StatusTransaksi.Draf &&
                        t.WaktuTransaksiUtc >= dariUtc &&
                        t.WaktuTransaksiUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        var selesai = daftarTrx.Where(t => t.Status != StatusTransaksi.Dibatalkan).ToList();
        var batal = daftarTrx.Count(t => t.Status == StatusTransaksi.Dibatalkan);

        var daftarRetur = await db.ReturPenjualan.AsNoTracking()
            .Where(r => r.ProfilBisnisId == profilBisnisId && r.TanggalReturUtc >= dariUtc && r.TanggalReturUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        var daftarBeban = await db.BebanOperasional.AsNoTracking()
            .Where(b => b.ProfilBisnisId == profilBisnisId && b.TanggalBebanUtc >= dariUtc && b.TanggalBebanUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        var hutang = await db.HutangUsaha.AsNoTracking()
            .Where(h => h.ProfilBisnisId == profilBisnisId)
            .ToListAsync(cancellationToken);
        var piutang = await db.PiutangUsaha.AsNoTracking()
            .Where(p => p.ProfilBisnisId == profilBisnisId)
            .ToListAsync(cancellationToken);

        var penjualanKotor = selesai.Sum(t => t.Subtotal);
        var totalDiskon = selesai.Sum(t => t.TotalDiskon);
        var totalRetur = daftarRetur.Sum(r => r.TotalPengembalianDana);
        var totalPajak = selesai.Sum(t => t.TotalPajak);
        var totalLayanan = selesai.Sum(t => t.BiayaLayanan);
        var totalTip = selesai.Sum(t => t.Tip);
        var totalHpp = selesai.Sum(t => t.TotalHpp);

        var penjualanBersih = Math.Max(0m, selesai.Sum(t => t.TotalAkhir) - totalRetur);
        var penjualanTanpaPajak = Math.Max(0m, penjualanBersih - totalPajak - totalTip);
        var labaKotor = penjualanTanpaPajak - totalHpp;
        var totalBeban = daftarBeban.Sum(b => b.Nominal);
        var labaBersih = labaKotor - totalBeban;

        var kasMasuk = selesai.SelectMany(t => t.DaftarPembayaran)
            .Where(p => p.Metode != MetodePembayaran.KreditTempo)
            .Sum(p => p.Nominal);
        var kasKeluar = totalBeban + daftarRetur.Where(r => r.MetodePengembalian != MetodePembayaran.DompetPelanggan).Sum(r => r.TotalPengembalianDana);
        var arusKasBersih = kasMasuk - kasKeluar;

        var totalHutangBelumLunas = hutang.Where(h => !h.Lunas).Sum(h => h.TotalTagihan - h.TotalTerbayar);
        var totalPiutangBelumLunas = piutang.Where(p => !p.Lunas).Sum(p => p.TotalPiutang - p.TotalTertagih);

        return new LaporanKeuanganRingkas(
            dariUtc,
            sampaiUtc,
            selesai.Count,
            batal,
            penjualanKotor,
            totalDiskon,
            totalRetur,
            penjualanBersih,
            totalPajak,
            totalLayanan,
            totalTip,
            totalHpp,
            labaKotor,
            totalBeban,
            labaBersih,
            kasMasuk,
            kasKeluar,
            arusKasBersih,
            totalHutangBelumLunas,
            totalPiutangBelumLunas);
    }

    public async Task<IReadOnlyList<TitikGrafikPenjualan>> AmbilSeriPenjualanHarianAsync(
        Guid profilBisnisId,
        DateTimeOffset dariUtc,
        DateTimeOffset sampaiUtc,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var profil = await db.ProfilBisnis.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profilBisnisId, cancellationToken);
        var tz = DapatkanZonaWaktu(profil?.ZonaWaktuIana ?? "Asia/Jakarta");

        var daftar = await db.TransaksiPenjualan.AsNoTracking()
            .Where(t => t.ProfilBisnisId == profilBisnisId &&
                        t.Status != StatusTransaksi.Dibatalkan &&
                        t.Status != StatusTransaksi.Diparkir &&
                        t.Status != StatusTransaksi.Draf &&
                        t.WaktuTransaksiUtc >= dariUtc &&
                        t.WaktuTransaksiUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        return daftar
            .GroupBy(t => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(t.WaktuTransaksiUtc.UtcDateTime, tz)))
            .OrderBy(g => g.Key)
            .Select(g => new TitikGrafikPenjualan(
                g.Key,
                g.Key.ToString("dd MMM", CultureInfo.GetCultureInfo("id-ID")),
                g.Sum(x => x.TotalAkhir),
                g.Sum(x => (x.TotalAkhir - x.TotalPajak - x.Tip) - x.TotalHpp),
                g.Count()))
            .ToList();
    }

    public async Task<IReadOnlyList<LaporanPerformaKasir>> HitungPerformaKasirAsync(
        Guid profilBisnisId,
        DateTimeOffset dariUtc,
        DateTimeOffset sampaiUtc,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var daftarKasir = await db.PenggunaKasir.AsNoTracking()
            .Where(u => u.ProfilBisnisId == profilBisnisId)
            .ToListAsync(cancellationToken);

        var daftarTrx = await db.TransaksiPenjualan.AsNoTracking()
            .Where(t => t.ProfilBisnisId == profilBisnisId && t.WaktuTransaksiUtc >= dariUtc && t.WaktuTransaksiUtc <= sampaiUtc && t.Status != StatusTransaksi.Diparkir)
            .ToListAsync(cancellationToken);

        var daftarRetur = await db.ReturPenjualan.AsNoTracking()
            .Where(r => r.ProfilBisnisId == profilBisnisId && r.TanggalReturUtc >= dariUtc && r.TanggalReturUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        var daftarShift = await db.ShiftKasir.AsNoTracking()
            .Where(s => s.ProfilBisnisId == profilBisnisId && s.WaktuBukaUtc >= dariUtc && s.WaktuBukaUtc <= sampaiUtc)
            .ToListAsync(cancellationToken);

        return daftarKasir.Select(k =>
        {
            var trx = daftarTrx.Where(t => t.KasirId == k.Id).ToList();
            var selesai = trx.Where(t => t.Status != StatusTransaksi.Dibatalkan).ToList();
            var batal = trx.Count(t => t.Status == StatusTransaksi.Dibatalkan);
            var retur = daftarRetur.Count(r => r.KasirId == k.Id);
            var shift = daftarShift.Where(s => s.KasirId == k.Id).ToList();
            var totalSelisih = shift.Sum(s => s.SelisihKas ?? 0m);

            return new LaporanPerformaKasir(
                k.Id,
                k.NamaLengkap,
                selesai.Count,
                selesai.Sum(t => t.TotalAkhir),
                batal,
                retur,
                shift.Count,
                totalSelisih);
        }).OrderByDescending(x => x.TotalPenjualan).ToList();
    }

    public async Task<IReadOnlyList<LaporanValuasiInventori>> HitungValuasiInventoriAsync(
        Guid profilBisnisId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var daftarProduk = await db.Produk.AsNoTracking()
            .Where(p => p.ProfilBisnisId == profilBisnisId && p.Aktif && p.LacakStok)
            .ToListAsync(cancellationToken);

        var stokPerProduk = await db.StokGudang.AsNoTracking()
            .Where(s => s.ProfilBisnisId == profilBisnisId)
            .ToListAsync(cancellationToken);

        var batchAktif = await db.BatchStok.AsNoTracking()
            .Where(b => b.ProfilBisnisId == profilBisnisId && b.JumlahSisa > 0m)
            .ToListAsync(cancellationToken);

        return daftarProduk.Select(p =>
        {
            var stokG = stokPerProduk.Where(s => s.ProdukId == p.Id).ToList();
            var totalUnit = stokG.Sum(s => s.JumlahTersedia);
            var nilaiFifo = batchAktif.Where(b => b.ProdukId == p.Id).Sum(b => b.JumlahSisa * b.BiayaPerUnit);
            var nilaiAvg = totalUnit * p.HargaPokokRataRata;
            var potensiJual = totalUnit * p.HargaJual;

            return new LaporanValuasiInventori(
                p.Id,
                p.Sku,
                p.NamaProduk,
                totalUnit,
                nilaiFifo > 0m ? nilaiFifo : nilaiAvg,
                nilaiAvg,
                potensiJual);
        }).OrderByDescending(x => x.NilaiFifo).ToList();
    }

    public async Task<IReadOnlyList<RekonsiliasiPembayaranItem>> HitungRekonsiliasiPembayaranAsync(
        Guid profilBisnisId,
        DateTimeOffset dariUtc,
        DateTimeOffset sampaiUtc,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var daftar = await db.PembayaranTransaksi.AsNoTracking()
            .Join(
                db.TransaksiPenjualan.AsNoTracking().Where(t =>
                    t.ProfilBisnisId == profilBisnisId &&
                    t.Status != StatusTransaksi.Dibatalkan &&
                    t.Status != StatusTransaksi.Diparkir &&
                    t.WaktuTransaksiUtc >= dariUtc &&
                    t.WaktuTransaksiUtc <= sampaiUtc),
                p => p.TransaksiPenjualanId,
                t => t.Id,
                (p, _) => p)
            .ToListAsync(cancellationToken);

        return daftar
            .GroupBy(p => p.Metode)
            .Select(g => new RekonsiliasiPembayaranItem(g.Key, g.Count(), g.Sum(x => x.Nominal)))
            .OrderByDescending(x => x.TotalNominalTercatat)
            .ToList();
    }

    public async Task<IReadOnlyList<RealisasiAnggaranItem>> HitungRealisasiAnggaranAsync(
        Guid profilBisnisId,
        int tahun,
        int bulan,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var daftarAnggaran = await db.AnggaranBisnis.AsNoTracking()
            .Where(a => a.ProfilBisnisId == profilBisnisId && a.Tahun == tahun && a.Bulan == bulan)
            .ToListAsync(cancellationToken);

        var awalBulan = new DateTimeOffset(tahun, bulan, 1, 0, 0, 0, TimeSpan.Zero);
        var akhirBulan = awalBulan.AddMonths(1).AddTicks(-1);
        var daftarBeban = await db.BebanOperasional.AsNoTracking()
            .Where(b => b.ProfilBisnisId == profilBisnisId && b.TanggalBebanUtc >= awalBulan && b.TanggalBebanUtc <= akhirBulan)
            .ToListAsync(cancellationToken);

        return daftarAnggaran.Select(a =>
        {
            var realisasi = daftarBeban
                .Where(b => string.Equals(b.KategoriBeban, a.Kategori, StringComparison.OrdinalIgnoreCase))
                .Sum(b => b.Nominal);
            var sisa = a.BatasAnggaran - realisasi;
            var persen = a.BatasAnggaran > 0m ? Math.Round((realisasi / a.BatasAnggaran) * 100m, 1) : 0m;
            return new RealisasiAnggaranItem(a.Kategori, a.JenisAkun, a.BatasAnggaran, realisasi, sisa, persen);
        }).ToList();
    }

    public async Task<string> RenderTeksStrukAsync(
        Guid profilBisnisId,
        Guid transaksiId,
        Guid? templateId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var profil = await db.ProfilBisnis.AsNoTracking().FirstAsync(p => p.Id == profilBisnisId, cancellationToken);
        var trx = await db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarItem)
            .Include(t => t.DaftarPembayaran)
            .Include(t => t.Kasir)
            .Include(t => t.Pelanggan)
            .FirstOrDefaultAsync(t => t.Id == transaksiId && t.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("TRANSAKSI_TIDAK_DITEMUKAN", "Transaksi tidak ditemukan untuk dicetak.");

        var template = templateId.HasValue
            ? await db.TemplateStruk.AsNoTracking().FirstOrDefaultAsync(t => t.Id == templateId.Value, cancellationToken)
            : await db.TemplateStruk.AsNoTracking().FirstOrDefaultAsync(t => t.ProfilBisnisId == profilBisnisId && t.TemplateDefault, cancellationToken);

        var lebar = template?.LebarKarakter ?? 42;
        var garis = new string('-', lebar);
        var waktuLokal = TimeZoneInfo.ConvertTimeFromUtc(trx.WaktuTransaksiUtc.UtcDateTime, DapatkanZonaWaktu(profil.ZonaWaktuIana));

        var sb = new StringBuilder();
        sb.AppendLine(Tengah(profil.NamaBisnis.ToUpperInvariant(), lebar));
        if (!string.IsNullOrWhiteSpace(profil.Alamat)) sb.AppendLine(Tengah(profil.Alamat, lebar));
        if (!string.IsNullOrWhiteSpace(profil.NomorTelepon)) sb.AppendLine(Tengah($"Telp: {profil.NomorTelepon}", lebar));
        if (!string.IsNullOrWhiteSpace(template?.HeaderTambahan) && !string.Equals(template.HeaderTambahan, profil.NamaBisnis, StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine(Tengah(template.HeaderTambahan, lebar));
        }

        sb.AppendLine(garis);
        sb.AppendLine(DuaKolom("Faktur", trx.NomorFaktur, lebar));
        sb.AppendLine(DuaKolom("Tanggal", waktuLokal.ToString("dd/MM/yyyy HH:mm"), lebar));
        if (template?.TampilkanKasir ?? true)
        {
            sb.AppendLine(DuaKolom("Kasir", trx.Kasir?.NamaLengkap ?? "-", lebar));
        }
        if (trx.Pelanggan is not null)
        {
            sb.AppendLine(DuaKolom("Pelanggan", trx.Pelanggan.NamaLengkap, lebar));
        }
        sb.AppendLine(garis);

        foreach (var item in trx.DaftarItem)
        {
            sb.AppendLine(item.NamaProdukSnapshot);
            if (!string.IsNullOrWhiteSpace(item.DeskripsiModifier))
            {
                sb.AppendLine($"  + {item.DeskripsiModifier}");
            }
            var kiri = $"  {item.Kuantitas:0.##} x {KebijakanMoneter.FormatUang(item.HargaSatuan, profil.KodeMataUang, profil.KodeLokal)}";
            var kanan = KebijakanMoneter.FormatUang(item.TotalBaris, profil.KodeMataUang, profil.KodeLokal);
            sb.AppendLine(DuaKolom(kiri, kanan, lebar));
        }

        sb.AppendLine(garis);
        sb.AppendLine(DuaKolom("Subtotal", KebijakanMoneter.FormatUang(trx.Subtotal, profil.KodeMataUang, profil.KodeLokal), lebar));
        if (trx.TotalDiskon > 0m)
        {
            sb.AppendLine(DuaKolom("Diskon", "-" + KebijakanMoneter.FormatUang(trx.TotalDiskon, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        if (trx.BiayaLayanan > 0m)
        {
            sb.AppendLine(DuaKolom("Biaya Layanan", KebijakanMoneter.FormatUang(trx.BiayaLayanan, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        if ((template?.TampilkanPajakTerpisah ?? true) && trx.TotalPajak > 0m)
        {
            sb.AppendLine(DuaKolom($"Pajak ({profil.PersentasePajakDefault:0.#}%)", KebijakanMoneter.FormatUang(trx.TotalPajak, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        if (trx.Tip > 0m)
        {
            sb.AppendLine(DuaKolom("Tip", KebijakanMoneter.FormatUang(trx.Tip, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        if (trx.Pembulatan != 0m)
        {
            sb.AppendLine(DuaKolom("Pembulatan", KebijakanMoneter.FormatUang(trx.Pembulatan, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        sb.AppendLine(DuaKolom("TOTAL", KebijakanMoneter.FormatUang(trx.TotalAkhir, profil.KodeMataUang, profil.KodeLokal), lebar));
        sb.AppendLine(garis);

        foreach (var pay in trx.DaftarPembayaran)
        {
            sb.AppendLine(DuaKolom($"Bayar ({pay.Metode})", KebijakanMoneter.FormatUang(pay.UangDiterima, profil.KodeMataUang, profil.KodeLokal), lebar));
        }
        if (trx.Kembalian > 0m)
        {
            sb.AppendLine(DuaKolom("Kembali", KebijakanMoneter.FormatUang(trx.Kembalian, profil.KodeMataUang, profil.KodeLokal), lebar));
        }

        sb.AppendLine(garis);
        sb.AppendLine(Tengah(template?.FooterTambahan ?? profil.PesanFooterStrukDefault, lebar));
        sb.AppendLine(Tengah("Dicetak oleh NEXORA POS", lebar));
        return sb.ToString();
    }

    public async Task EksporLaporanCsvAsync(
        LaporanKeuanganRingkas laporan,
        string pathFileTujuan,
        CancellationToken cancellationToken = default)
    {
        PastikanDirektoriAda(pathFileTujuan);
        var sb = new StringBuilder();
        sb.AppendLine("Metrik,Nilai");
        sb.AppendLine($"Periode Mulai,{laporan.DariUtc:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Periode Selesai,{laporan.SampaiUtc:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Transaksi Selesai,{laporan.JumlahTransaksiSelesai}");
        sb.AppendLine($"Transaksi Dibatalkan,{laporan.JumlahTransaksiDibatalkan}");
        sb.AppendLine($"Penjualan Kotor,{laporan.PenjualanKotor.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Total Diskon,{laporan.TotalDiskon.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Total Retur,{laporan.TotalRetur.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Penjualan Bersih,{laporan.PenjualanBersih.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Pajak Terkumpul,{laporan.TotalPajakTerkumpul.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Harga Pokok Penjualan (HPP),{laporan.HargaPokokPenjualan.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Laba Kotor,{laporan.LabaKotor.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Total Beban Operasional,{laporan.TotalBebanOperasional.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Laba Bersih,{laporan.LabaBersih.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Arus Kas Bersih,{laporan.ArusKasBersih.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Hutang Belum Lunas,{laporan.TotalHutangBelumLunas.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"Piutang Belum Lunas,{laporan.TotalPiutangBelumLunas.ToString(CultureInfo.InvariantCulture)}");

        await File.WriteAllTextAsync(pathFileTujuan, sb.ToString(), new UTF8Encoding(true), cancellationToken);
    }

    public Task EksporLaporanExcelAsync(
        LaporanKeuanganRingkas laporan,
        IReadOnlyList<LaporanPerformaKasir> performaKasir,
        IReadOnlyList<LaporanValuasiInventori> valuasiStok,
        string pathFileTujuan,
        CancellationToken cancellationToken = default)
    {
        PastikanDirektoriAda(pathFileTujuan);
        using var wb = new XLWorkbook();

        var wsRingkas = wb.Worksheets.Add("Ringkasan Keuangan");
        wsRingkas.Cell(1, 1).Value = "NEXORA - Laporan Keuangan Bisnis";
        wsRingkas.Cell(1, 1).Style.Font.Bold = true;
        wsRingkas.Cell(1, 1).Style.Font.FontSize = 14;

        var barisRingkas = new (string Label, decimal Nilai)[]
        {
            ("Jumlah Transaksi Selesai", laporan.JumlahTransaksiSelesai),
            ("Jumlah Transaksi Dibatalkan", laporan.JumlahTransaksiDibatalkan),
            ("Penjualan Kotor", laporan.PenjualanKotor),
            ("Total Diskon", laporan.TotalDiskon),
            ("Total Retur", laporan.TotalRetur),
            ("Penjualan Bersih", laporan.PenjualanBersih),
            ("Pajak Terkumpul", laporan.TotalPajakTerkumpul),
            ("Biaya Layanan", laporan.TotalBiayaLayanan),
            ("Tip", laporan.TotalTip),
            ("Harga Pokok Penjualan (HPP)", laporan.HargaPokokPenjualan),
            ("Laba Kotor", laporan.LabaKotor),
            ("Beban Operasional", laporan.TotalBebanOperasional),
            ("Laba Bersih", laporan.LabaBersih),
            ("Arus Kas Bersih", laporan.ArusKasBersih),
            ("Hutang Usaha Belum Lunas", laporan.TotalHutangBelumLunas),
            ("Piutang Usaha Belum Lunas", laporan.TotalPiutangBelumLunas)
        };

        wsRingkas.Cell(3, 1).Value = "Pos Keuangan";
        wsRingkas.Cell(3, 2).Value = "Nominal";
        wsRingkas.Range(3, 1, 3, 2).Style.Font.Bold = true;

        for (var i = 0; i < barisRingkas.Length; i++)
        {
            wsRingkas.Cell(i + 4, 1).Value = barisRingkas[i].Label;
            wsRingkas.Cell(i + 4, 2).Value = barisRingkas[i].Nilai;
            if (i >= 2) wsRingkas.Cell(i + 4, 2).Style.NumberFormat.Format = "#,##0.00";
        }
        wsRingkas.Columns().AdjustToContents();

        var wsKasir = wb.Worksheets.Add("Performa Kasir");
        string[] headerKasir = ["Nama Kasir", "Transaksi", "Total Penjualan", "Pembatalan", "Retur", "Jumlah Shift", "Selisih Kas"];
        for (var c = 0; c < headerKasir.Length; c++)
        {
            wsKasir.Cell(1, c + 1).Value = headerKasir[c];
            wsKasir.Cell(1, c + 1).Style.Font.Bold = true;
        }
        for (var r = 0; r < performaKasir.Count; r++)
        {
            var k = performaKasir[r];
            wsKasir.Cell(r + 2, 1).Value = k.NamaKasir;
            wsKasir.Cell(r + 2, 2).Value = k.JumlahTransaksi;
            wsKasir.Cell(r + 2, 3).Value = k.TotalPenjualan;
            wsKasir.Cell(r + 2, 4).Value = k.JumlahPembatalan;
            wsKasir.Cell(r + 2, 5).Value = k.JumlahRetur;
            wsKasir.Cell(r + 2, 6).Value = k.JumlahShift;
            wsKasir.Cell(r + 2, 7).Value = k.TotalSelisihKas;
        }
        wsKasir.Columns().AdjustToContents();

        var wsStok = wb.Worksheets.Add("Valuasi Inventori");
        string[] headerStok = ["SKU", "Nama Produk", "Unit Tersedia", "Nilai FIFO", "Nilai Rata-Rata", "Potensi Nilai Jual"];
        for (var c = 0; c < headerStok.Length; c++)
        {
            wsStok.Cell(1, c + 1).Value = headerStok[c];
            wsStok.Cell(1, c + 1).Style.Font.Bold = true;
        }
        for (var r = 0; r < valuasiStok.Count; r++)
        {
            var v = valuasiStok[r];
            wsStok.Cell(r + 2, 1).Value = v.Sku;
            wsStok.Cell(r + 2, 2).Value = v.NamaProduk;
            wsStok.Cell(r + 2, 3).Value = v.TotalUnitTersedia;
            wsStok.Cell(r + 2, 4).Value = v.NilaiFifo;
            wsStok.Cell(r + 2, 5).Value = v.NilaiRataRataTertimbang;
            wsStok.Cell(r + 2, 6).Value = v.PotensiNilaiJual;
        }
        wsStok.Columns().AdjustToContents();

        wb.SaveAs(pathFileTujuan);
        return Task.CompletedTask;
    }

    public Task EksporLaporanPdfAsync(
        ProfilBisnis profil,
        LaporanKeuanganRingkas laporan,
        IReadOnlyList<RekonsiliasiPembayaranItem> rekonsiliasi,
        string pathFileTujuan,
        CancellationToken cancellationToken = default)
    {
        PastikanDirektoriAda(pathFileTujuan);
        ResolverFontPdfNexora.PastikanTerdaftar();

        using var dok = new PdfDocument();
        dok.Info.Title = $"Laporan Keuangan - {profil.NamaBisnis}";
        var halaman = dok.AddPage();
        using var gfx = XGraphics.FromPdfPage(halaman);

        var fontJudul = new XFont("NexoraSans", 16, XFontStyleEx.Bold);
        var fontSub = new XFont("NexoraSans", 10, XFontStyleEx.Regular);
        var fontTebal = new XFont("NexoraSans", 10, XFontStyleEx.Bold);
        var kuasSlate = new XSolidBrush(XColor.FromArgb(0x17, 0x2B, 0x3A));
        var kuasPutih = XBrushes.White;
        var kuasGelap = XBrushes.Black;

        gfx.DrawRectangle(kuasSlate, 0, 0, halaman.Width.Point, 74);
        gfx.DrawString($"NEXORA - {profil.NamaBisnis}", fontJudul, kuasPutih, 36, 30);
        gfx.DrawString($"Laporan Keuangan ({laporan.DariUtc:dd/MM/yyyy} s.d. {laporan.SampaiUtc:dd/MM/yyyy})", fontSub, kuasPutih, 36, 52);

        double y = 100;
        void CetakBaris(string label, string nilai, bool tebal = false)
        {
            var f = tebal ? fontTebal : fontSub;
            gfx.DrawString(label, f, kuasGelap, 36, y);
            gfx.DrawString(nilai, f, kuasGelap, new XRect(320, y - 12, 230, 16), XStringFormats.BottomRight);
            y += 20;
        }

        CetakBaris("Transaksi Selesai / Batal", $"{laporan.JumlahTransaksiSelesai} / {laporan.JumlahTransaksiDibatalkan}");
        CetakBaris("Penjualan Kotor", KebijakanMoneter.FormatUang(laporan.PenjualanKotor, profil.KodeMataUang, profil.KodeLokal));
        CetakBaris("Total Diskon & Retur", KebijakanMoneter.FormatUang(laporan.TotalDiskon + laporan.TotalRetur, profil.KodeMataUang, profil.KodeLokal));
        CetakBaris("Penjualan Bersih", KebijakanMoneter.FormatUang(laporan.PenjualanBersih, profil.KodeMataUang, profil.KodeLokal), true);
        CetakBaris("Harga Pokok Penjualan (HPP)", KebijakanMoneter.FormatUang(laporan.HargaPokokPenjualan, profil.KodeMataUang, profil.KodeLokal));
        CetakBaris("Laba Kotor", KebijakanMoneter.FormatUang(laporan.LabaKotor, profil.KodeMataUang, profil.KodeLokal), true);
        CetakBaris("Beban Operasional", KebijakanMoneter.FormatUang(laporan.TotalBebanOperasional, profil.KodeMataUang, profil.KodeLokal));
        CetakBaris("Laba Bersih", KebijakanMoneter.FormatUang(laporan.LabaBersih, profil.KodeMataUang, profil.KodeLokal), true);
        CetakBaris("Pajak Terkumpul", KebijakanMoneter.FormatUang(laporan.TotalPajakTerkumpul, profil.KodeMataUang, profil.KodeLokal));
        CetakBaris("Arus Kas Bersih", KebijakanMoneter.FormatUang(laporan.ArusKasBersih, profil.KodeMataUang, profil.KodeLokal));

        y += 18;
        gfx.DrawString("Rekonsiliasi Metode Pembayaran", fontTebal, kuasSlate, 36, y);
        y += 20;
        foreach (var r in rekonsiliasi)
        {
            CetakBaris($"{r.Metode} ({r.JumlahPembayaran}x)", KebijakanMoneter.FormatUang(r.TotalNominalTercatat, profil.KodeMataUang, profil.KodeLokal));
        }

        dok.Save(pathFileTujuan);
        return Task.CompletedTask;
    }

    public Task EksporStrukPdfAsync(
        ProfilBisnis profil,
        string teksStruk,
        string pathFileTujuan,
        CancellationToken cancellationToken = default)
    {
        PastikanDirektoriAda(pathFileTujuan);
        ResolverFontPdfNexora.PastikanTerdaftar();

        using var dok = new PdfDocument();
        dok.Info.Title = $"Struk - {profil.NamaBisnis}";
        var halaman = dok.AddPage();
        halaman.Width = XUnit.FromMillimeter(80);
        var baris = teksStruk.Replace("\r\n", "\n").Split('\n');
        halaman.Height = XUnit.FromPoint(Math.Max(220, 40 + (baris.Length * 13)));

        using var gfx = XGraphics.FromPdfPage(halaman);
        var font = new XFont("Consolas", 8.5, XFontStyleEx.Regular);
        double y = 24;
        foreach (var b in baris)
        {
            gfx.DrawString(b, font, XBrushes.Black, 14, y);
            y += 12;
        }

        dok.Save(pathFileTujuan);
        return Task.CompletedTask;
    }

    private static void PastikanDirektoriAda(string pathFileTujuan)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(pathFileTujuan));
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
    }

    private static TimeZoneInfo DapatkanZonaWaktu(string iana)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(iana); }
        catch { return TimeZoneInfo.Local; }
    }

    private static string Tengah(string teks, int lebar)
    {
        if (teks.Length >= lebar) return teks[..lebar];
        var pad = (lebar - teks.Length) / 2;
        return new string(' ', pad) + teks;
    }

    private static string DuaKolom(string kiri, string kanan, int lebar)
    {
        var sisa = lebar - kiri.Length - kanan.Length;
        if (sisa >= 1) return kiri + new string(' ', sisa) + kanan;
        var maksKiri = Math.Max(4, lebar - kanan.Length - 1);
        return kiri[..Math.Min(kiri.Length, maksKiri)] + " " + kanan;
    }
}
