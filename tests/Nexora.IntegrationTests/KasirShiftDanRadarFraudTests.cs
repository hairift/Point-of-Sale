using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Enum;
using Xunit;

namespace Nexora.IntegrationTests;

public sealed class KasirShiftDanRadarFraudTests
{
    [Fact]
    public async Task AutentikasiPin_HarusMengunciAkunSetelahBatasPercobaanGagal()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: false);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();

        var gagal1 = await kasirSvc.AutentikasiPinAsync(profil.Id, "KASIR01", "000000");
        Assert.False(gagal1.Berhasil);
        Assert.False(gagal1.TerkunciSementara);

        await kasirSvc.AutentikasiPinAsync(profil.Id, "KASIR01", "000000");
        var gagal3 = await kasirSvc.AutentikasiPinAsync(profil.Id, "KASIR01", "000000");
        Assert.False(gagal3.Berhasil);
        Assert.True(gagal3.TerkunciSementara);

        // Meski PIN benar dimasukkan saat terkunci, tetap ditolak
        var saatTerkunci = await kasirSvc.AutentikasiPinAsync(profil.Id, "KASIR01", "112233");
        Assert.False(saatTerkunci.Berhasil);
        Assert.True(saatTerkunci.TerkunciSementara);
    }

    [Fact]
    public async Task ShiftDanRadarAnomali_HarusMenghitungSelisihKasDanMemicuPeringatanBerbasisBukti()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();
        var radar = env.Provider.GetRequiredService<ILayananRadarAnomali>();

        var kasir = (await kasirSvc.AmbilDaftarPenggunaAsync(profil.Id)).First(u => u.KodePengguna == "KASIR01");
        var gudang = (await inventori.AmbilGudangAsync(profil.Id)).First();
        var produk = (await inventori.AmbilDaftarProdukAsync(profil.Id)).First();

        var shift = await kasirSvc.BukaShiftAsync(profil.Id, kasir.Id, 500_000m);

        // Transaksi dengan diskon besar (40%) + diotorisasi PIN pemilik -> memicu DISKON_BERLEBIH di Radar
        await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id,
            "IDEM-RADAR-1",
            kasir.Id,
            shift.Id,
            gudang.Id,
            null,
            null,
            JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(produk.Id, null, 2m)],
            [new MasukanPembayaran(MetodePembayaran.Tunai, 50_000m, 50_000m)],
            PersentaseDiskonTransaksi: 40m,
            PinOtorisatorOverrideHargaAtauDiskon: "123456"));

        // Buka laci manual 3 kali berturut -> memicu LACI_BUKA_MANUAL
        for (var i = 0; i < 3; i++)
        {
            await kasirSvc.CatatAktivitasKasAsync(profil.Id, shift.Id, kasir.Id, "BukaLaciManual", 0m, $"Uji laci {i}", "123456");
        }

        // Tutup shift dengan kekurangan kas Rp 100.000 -> memicu SELISIH_KAS_SHIFT
        var shiftAktif = await kasirSvc.AmbilShiftTerbukaAsync(profil.Id, kasir.Id);
        Assert.NotNull(shiftAktif);
        var ditutup = await kasirSvc.TutupShiftAsync(profil.Id, shiftAktif!.Id, kasir.Id, shiftAktif.KasDiharapkan - 100_000m, "Kurang hitung");
        Assert.Equal(-100_000m, ditutup.SelisihKas);

        var peringatan = await radar.JalankanPemindaianAnomaliAsync(profil.Id);
        Assert.Contains(peringatan, p => p.KodeAturan == "DISKON_BERLEBIH");
        Assert.Contains(peringatan, p => p.KodeAturan == "LACI_BUKA_MANUAL");
        Assert.Contains(peringatan, p => p.KodeAturan == "SELISIH_KAS_SHIFT");

        // Pastikan setiap peringatan memuat penjelasan bukti dan dapat ditandai positif palsu
        var target = peringatan.First();
        Assert.False(string.IsNullOrWhiteSpace(target.PenjelasanBukti));
        var diperbarui = await radar.PerbaruiInvestigasiAsync(profil.Id, target.Id, StatusInvestigasiAnomali.PositifPalsu, "Promo pembukaan resmi", kasir.Id);
        Assert.Equal(StatusInvestigasiAnomali.PositifPalsu, diperbarui.StatusInvestigasi);
    }
}
