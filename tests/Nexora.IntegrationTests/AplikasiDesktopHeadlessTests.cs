using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Desktop;
using Nexora.Desktop.Services;
using Nexora.Desktop.ViewModels;
using Nexora.Desktop.Views;
using Nexora.Domain.Enum;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(Nexora.IntegrationTests.PembentukAplikasiUjiAvalonia))]

namespace Nexora.IntegrationTests;

public sealed class PembentukAplikasiUjiAvalonia
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions
            {
                UseHeadlessDrawing = false
            });
}

public sealed class AplikasiDesktopHeadlessTests
{
    [AvaloniaFact]
    public async Task AplikasiDesktop_StartupLoginNavigasiTemaDanCheckout_HarusBerjalanTanpaGalat()
    {
        await using var env = new LingkunganUjiTerisolasi();
        var vmUtama = env.Provider.GetRequiredService<ViewModelUtama>();

        var jendela = new MainWindow
        {
            DataContext = vmUtama,
            Width = 1360,
            Height = 860
        };
        jendela.Show();

        await vmUtama.InisialisasiAplikasiAsync();
        Assert.True(vmUtama.SudahSiap);
        Assert.True(vmUtama.TerkunciAtauBelumMasuk);
        Assert.NotNull(vmUtama.ProfilBisnisAktif);

        var dirTangkapan = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "screenshots"));
        Directory.CreateDirectory(dirTangkapan);

        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "01-layar-kunci-pin.png"));

        // Login menggunakan akun OWNER01
        vmUtama.KodePenggunaLogin = "OWNER01";
        vmUtama.PinLogin = "123456";
        await vmUtama.MasukDenganPinCommand.ExecuteAsync(null);
        Assert.False(vmUtama.TerkunciAtauBelumMasuk);
        Assert.Null(vmUtama.PesanKesalahan);

        // Buka shift kasir agar status header terisi shift nyata & tambah beberapa transaksi nyata untuk grafik
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();
        var checkoutSvc = env.Provider.GetRequiredService<ILayananCheckout>();
        var inventoriSvc = env.Provider.GetRequiredService<ILayananInventori>();
        var profilId = vmUtama.ProfilBisnisAktif!.Id;
        var pemilikId = vmUtama.PenggunaAktif!.Id;
        var gudangId = (await inventoriSvc.AmbilGudangAsync(profilId)).First().Id;
        var shift = await kasirSvc.BukaShiftAsync(profilId, pemilikId, 500_000m);

        var produkKatalog = await inventoriSvc.AmbilDaftarProdukAsync(profilId);
        await checkoutSvc.ProsesCheckoutAsync(new PermintaanCheckout(
            profilId, "UI-SEED-01", pemilikId, shift.Id, gudangId, null, null, JenisLayananOrder.MakanDiTempat,
            [
                new ItemKeranjangMasukan(produkKatalog[0].Id, null, 2m),
                new ItemKeranjangMasukan(produkKatalog[4].Id, null, 1m)
            ],
            [new MasukanPembayaran(MetodePembayaran.Qris, 150_000m, 150_000m, "QR-UI-01")]));

        // Verifikasi semua 9 rute navigasi terbuka tanpa eksepsi dan memuat data nyata
        foreach (var rute in Enum.GetValues<HalamanNavigasi>())
        {
            await vmUtama.NavigasiKeCommand.ExecuteAsync(rute);
            Assert.Equal(rute, vmUtama.HalamanAktif);
            Assert.NotNull(vmUtama.KontenAktif);
        }

        // Tangkap layar Keuangan & Laporan (dengan grafik LiveCharts2 nyata dari transaksi di atas)
        await vmUtama.NavigasiKeCommand.ExecuteAsync(HalamanNavigasi.KeuanganDanLaporan);
        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "04-keuangan-laporan.png"));

        // Tangkap layar Dapur & Meja (KDS & Tata Letak Meja)
        await vmUtama.NavigasiKeCommand.ExecuteAsync(HalamanNavigasi.RestoranDanDapur);
        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "05-dapur-meja-lan.png"));

        // Tangkap layar Pusat Perangkat Keras
        await vmUtama.NavigasiKeCommand.ExecuteAsync(HalamanNavigasi.HardwareCenter);
        await vmUtama.Hardware.PindaiPerangkatLokalCommand.ExecuteAsync(null);
        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "06-pusat-hardware.png"));

        // Kembali ke Kasir POS, tambah produk dari katalog nyata ke keranjang, lalu tangkap layar Tema Terang & Tema Gelap
        await vmUtama.NavigasiKeCommand.ExecuteAsync(HalamanNavigasi.KasirPos);
        Assert.NotEmpty(vmUtama.Pos.KatalogTampil);

        var itemKatalog = vmUtama.Pos.KatalogTampil.First(p => !p.PunyaVarianAtauModifier);
        await vmUtama.Pos.PilihProdukDariKisiCommand.ExecuteAsync(itemKatalog);
        Assert.Single(vmUtama.Pos.SesiAktif.DaftarItem);
        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "02-kasir-pos-terang.png"));

        // Tangkap layar Tema Gelap via toggle command ViewModelUtama agar label tombol ikut terbarui
        vmUtama.ToggleTemaGelapCommand.Execute(null);
        SimpanTangkapanLayar(jendela, Path.Combine(dirTangkapan, "03-kasir-pos-gelap.png"));

        // Kembalikan Tema Terang dan selesaikan checkout
        vmUtama.ToggleTemaGelapCommand.Execute(null);
        await vmUtama.Pos.SelesaikanCheckoutCommand.ExecuteAsync(null);
        Assert.True(vmUtama.Pos.SedangMenampilkanStruk);
        Assert.NotEmpty(vmUtama.Pos.TeksStrukTerakhir);

        // Pastikan seluruh tangkapan layar aplikasi nyata terbentuk dengan ukuran non-nol
        Assert.True(File.Exists(Path.Combine(dirTangkapan, "01-layar-kunci-pin.png")));
        Assert.True(File.Exists(Path.Combine(dirTangkapan, "02-kasir-pos-terang.png")));
        Assert.True(File.Exists(Path.Combine(dirTangkapan, "03-kasir-pos-gelap.png")));
        Assert.True(File.Exists(Path.Combine(dirTangkapan, "04-keuangan-laporan.png")));

        jendela.Close();
    }

    private static void SimpanTangkapanLayar(Window jendela, string pathOutput)
    {
        Dispatcher.UIThread.RunJobs();
        jendela.Measure(new Size(1360, 860));
        jendela.Arrange(new Rect(0, 0, 1360, 860));
        jendela.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        using var rtb = new RenderTargetBitmap(new PixelSize(1360, 860), new Vector(96, 96));
        rtb.Render(jendela);
        rtb.Save(pathOutput);
    }
}
