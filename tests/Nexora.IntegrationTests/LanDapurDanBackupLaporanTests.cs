using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Persistence;
using Xunit;

namespace Nexora.IntegrationTests;

public sealed class LanDapurDanBackupLaporanTests
{
    [Fact]
    public async Task SinkronisasiDapurLan_HarusMengirimTerimaIdempotenDanPulihSaatOffline()
    {
        await using var envPengirim = new LingkunganUjiTerisolasi();
        await using var envPenerima = new LingkunganUjiTerisolasi();
        await envPengirim.SiapkanDenganMigrasiAsync();
        await envPenerima.SiapkanDenganMigrasiAsync();

        var profilPengirim = (await envPengirim.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var profilPenerima = (await envPenerima.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();

        var lanPenerima = envPenerima.Provider.GetRequiredService<ISinkronisasiDapurLan>();
        var lanPengirim = envPengirim.Provider.GetRequiredService<ISinkronisasiDapurLan>();
        var restoranPenerima = envPenerima.Provider.GetRequiredService<ILayananRestoran>();

        // 1. Uji saat server LAN tujuan belum nyala -> pesan masuk antrean keluar (offline recovery)
        // Terminal kasir dan terminal dapur dalam satu toko berbagi ProfilBisnisId bisnis yang sama
        var pesanan = new PesananDapur
        {
            ProfilBisnisId = profilPenerima.Id,
            NomorTiketDapur = "KDS-LAN-001",
            NomorFaktur = "INV-LAN-001",
            LabelMejaAtauPelanggan = "Meja M-02",
            JenisLayanan = JenisLayananOrder.MakanDiTempat,
            StasiunTujuan = "Bar Kopi",
            Status = StatusPesananDapur.Menunggu,
            VersiSinkronisasi = 2
        };
        pesanan.DaftarItem.Add(new ItemPesananDapur { ProfilBisnisId = profilPenerima.Id, PesananDapurId = pesanan.Id, NamaItem = "Caffe Latte", Kuantitas = 2m });

        await lanPengirim.AntrekanDanKirimPesananAsync(profilPenerima.Id, pesanan, ["127.0.0.1:48999"]);
        var antreanSebelumNyala = await restoranPenerima.AmbilAntreanDapurAsync(profilPenerima.Id);
        Assert.Empty(antreanSebelumNyala);

        // 2. Nyalakan server LAN penerima pada port acak tersedia & uji pengiriman ulang antrean tertunda berhasil
        await lanPenerima.MulaiServerAsync(0);
        try
        {
            var alamatAktif = $"127.0.0.1:{lanPenerima.PortAktif}";
            await lanPengirim.AntrekanDanKirimPesananAsync(profilPenerima.Id, pesanan, [alamatAktif]);

            var antreanSesudah = await restoranPenerima.AmbilAntreanDapurAsync(profilPenerima.Id);
            Assert.Single(antreanSesudah);
            Assert.Equal("KDS-LAN-001", antreanSesudah[0].NomorTiketDapur);

            // 3. Deteksi konflik versi jika datang versi lebih lama (versi 1 < versi 2)
            var payloadLama = System.Text.Json.JsonSerializer.Serialize(new
            {
                IdPesanUnik = "KONFLIK-VERSI-1",
                ProfilBisnisId = profilPenerima.Id,
                PesananDapurId = pesanan.Id,
                NomorTiketDapur = "KDS-LAN-001",
                NomorFaktur = "INV-LAN-001",
                LabelMejaAtauPelanggan = "Meja M-02",
                JenisLayanan = JenisLayananOrder.MakanDiTempat,
                StasiunTujuan = "Bar Kopi",
                Status = StatusPesananDapur.Menunggu,
                VersiSinkronisasi = 1,
                DaftarItem = new[] { new { NamaItem = "Caffe Latte", Kuantitas = 2m, CatatanPersiapan = (string?)null } }
            });
            var hasilKonflik = await lanPenerima.ProsesPesanMasukIdempotenAsync(profilPenerima.Id, "KONFLIK-VERSI-1", payloadLama, 1);
            Assert.False(hasilKonflik);

            // 3. Perlindungan duplikat idempoten: kirim ID pesan sama tidak boleh membuat duplikat atau menerima ulang
            var idUnik = "DUPLIKAT-TES-01";
            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                IdPesanUnik = idUnik,
                ProfilBisnisId = profilPenerima.Id,
                PesananDapurId = Guid.NewGuid(),
                NomorTiketDapur = "KDS-IDEM-2",
                NomorFaktur = "INV-2",
                LabelMejaAtauPelanggan = "Meja M-04",
                JenisLayanan = JenisLayananOrder.BawaPulang,
                StasiunTujuan = "Dapur",
                Status = StatusPesananDapur.Menunggu,
                VersiSinkronisasi = 1,
                DaftarItem = new[] { new { NamaItem = "Croissant", Kuantitas = 1m, CatatanPersiapan = (string?)null } }
            });
            var pertama = await lanPenerima.ProsesPesanMasukIdempotenAsync(profilPenerima.Id, idUnik, payload, 1);
            var kedua = await lanPenerima.ProsesPesanMasukIdempotenAsync(profilPenerima.Id, idUnik, payload, 1);
            Assert.True(pertama);
            Assert.False(kedua);
        }
        finally
        {
            await lanPenerima.HentikanServerAsync();
        }
    }

    [Fact]
    public async Task BackupRestoreTerenkripsiDanEksporLaporan_CsvExcelPdfStruk_HarusBerhasilPenuh()
    {
        await using var env = new LingkunganUjiTerisolasi(aktifkanSqlCipher: true);
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();
        var keuangan = env.Provider.GetRequiredService<ILayananKeuangan>();
        var laporanSvc = env.Provider.GetRequiredService<ILayananLaporan>();
        var backupSvc = env.Provider.GetRequiredService<ILayananBackupRestore>();

        var pemilik = (await kasirSvc.AmbilDaftarPenggunaAsync(profil.Id)).First(u => u.Peran == PeranPengguna.Pemilik);
        var gudang = (await inventori.AmbilGudangAsync(profil.Id)).First();
        var latte = (await inventori.AmbilDaftarProdukAsync(profil.Id)).First(p => p.Sku == "KP-LAT-02");

        // Catat transaksi nyata + beban operasional
        var trx = await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id, "IDEM-REP-01", pemilik.Id, null, gudang.Id, null, null, JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(latte.Id, null, 3m)],
            [new MasukanPembayaran(MetodePembayaran.Tunai, 120_000m, 150_000m)]));

        await keuangan.CatatBebanAsync(new BebanOperasional
        {
            ProfilBisnisId = profil.Id,
            KategoriBeban = "Kemasan",
            Deskripsi = "Pembelian gelas kertas",
            Nominal = 15_000m
        }, pemilik.Id);

        // Pastikan bahan baku resep Latte ikut berkurang (3 porsi x 18g espresso = 54g)
        var bahanSetelah = (await inventori.AmbilBahanBakuAsync(profil.Id)).First(b => b.KodeBahan == "BHN-ESP");
        Assert.Equal(5000m - 54m, bahanSetelah.StokSaatIni);

        // Uji laporan keuangan + ekspor CSV, Excel, PDF, dan Struk
        var ringkas = await laporanSvc.HitungLaporanKeuanganAsync(profil.Id, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        Assert.Equal(1, ringkas.JumlahTransaksiSelesai);
        Assert.True(ringkas.PenjualanBersih > 0m);
        Assert.Equal(15_000m, ringkas.TotalBebanOperasional);

        var dirEkspor = Path.Combine(env.DirektoriRoot, "ekspor");
        var csvPath = Path.Combine(dirEkspor, "laporan.csv");
        var xlsxPath = Path.Combine(dirEkspor, "laporan.xlsx");
        var pdfPath = Path.Combine(dirEkspor, "laporan.pdf");
        var strukPdfPath = Path.Combine(dirEkspor, "struk.pdf");

        await laporanSvc.EksporLaporanCsvAsync(ringkas, csvPath);
        await laporanSvc.EksporLaporanExcelAsync(ringkas, await laporanSvc.HitungPerformaKasirAsync(profil.Id, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)), await laporanSvc.HitungValuasiInventoriAsync(profil.Id), xlsxPath);
        await laporanSvc.EksporLaporanPdfAsync(profil, ringkas, await laporanSvc.HitungRekonsiliasiPembayaranAsync(profil.Id, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)), pdfPath);

        var teksStruk = await laporanSvc.RenderTeksStrukAsync(profil.Id, trx.Id);
        Assert.Contains(trx.NomorFaktur, teksStruk);
        await laporanSvc.EksporStrukPdfAsync(profil, teksStruk, strukPdfPath);

        Assert.True(File.Exists(csvPath) && new FileInfo(csvPath).Length > 50);
        Assert.True(File.Exists(xlsxPath) && new FileInfo(xlsxPath).Length > 1000);
        Assert.True(File.Exists(pdfPath) && new FileInfo(pdfPath).Length > 500);
        Assert.True(File.Exists(strukPdfPath) && new FileInfo(strukPdfPath).Length > 300);

        using (var wb = new XLWorkbook(xlsxPath))
        {
            Assert.Equal(3, wb.Worksheets.Count);
        }

        // Uji Backup Terenkripsi -> Hapus/Ubah data -> Restore -> Verifikasi data kembali utuh
        var backupPath = Path.Combine(env.DirektoriRoot, "cadangan.nxbackup");
        var hasilBkp = await backupSvc.BuatCadanganTerenkripsiAsync(backupPath, "SandiBackupAman#99", pemilik.Id, profil.Id);
        Assert.True(hasilBkp.Berhasil);

        // Tambah transaksi ke-2 setelah backup
        await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id, "IDEM-REP-02", pemilik.Id, null, gudang.Id, null, null, JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(latte.Id, null, 1m)],
            [new MasukanPembayaran(MetodePembayaran.Qris, 34_000m, 34_000m)]));
        Assert.Equal(2, (await checkout.CariRiwayatTransaksiAsync(profil.Id)).Count);

        // Pulihkan dari cadangan sebelum transaksi ke-2
        var hasilRst = await backupSvc.PulihkanDariCadanganAsync(backupPath, "SandiBackupAman#99");
        Assert.True(hasilRst.Berhasil);

        // Setelah restore, hanya 1 transaksi yang tersisa
        var riwayatPulih = await checkout.CariRiwayatTransaksiAsync(profil.Id);
        Assert.Single(riwayatPulih);
        Assert.Equal(trx.NomorFaktur, riwayatPulih[0].NomorFaktur);

        var cekPemulihan = await backupSvc.JalankanPemulihanKerusakanDatabaseAsync();
        Assert.True(cekPemulihan.IntegritasValid);
    }

    [Fact]
    public async Task AksesKonkurenWal_BanyakCheckoutParalelHarusAmanTanpaKorupsiStok()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var pemilik = (await env.Provider.GetRequiredService<ILayananKasir>().AmbilDaftarPenggunaAsync(profil.Id)).First();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();
        var gudang = (await inventori.AmbilGudangAsync(profil.Id)).First();
        var espresso = (await inventori.AmbilDaftarProdukAsync(profil.Id)).First(p => p.Sku == "KP-ESP-01");
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();

        var stokAwal = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == espresso.Id).JumlahTersedia;

        var tugas = Enumerable.Range(1, 5).Select(async idx =>
        {
            await Task.Delay(idx * 25);
            return await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
                profil.Id, $"CONC-{idx}", pemilik.Id, null, gudang.Id, null, null, JenisLayananOrder.BawaPulang,
                [new ItemKeranjangMasukan(espresso.Id, null, 2m)],
                [new MasukanPembayaran(MetodePembayaran.Tunai, 60_000m, 60_000m)]));
        });

        var hasil = await Task.WhenAll(tugas);
        Assert.Equal(5, hasil.Length);

        var stokAkhir = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == espresso.Id).JumlahTersedia;
        Assert.Equal(stokAwal - 10m, stokAkhir);
    }
}
