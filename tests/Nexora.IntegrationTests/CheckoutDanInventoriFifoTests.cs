using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Xunit;

namespace Nexora.IntegrationTests;

public sealed class CheckoutDanInventoriFifoTests
{
    [Fact]
    public async Task CheckoutFifo_HarusMenghitungHppLapisanBatchSecaraAkuratDanAtomik()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: false);

        var profilService = env.Provider.GetRequiredService<ILayananProfilBisnis>();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();
        var pembelian = env.Provider.GetRequiredService<ILayananPembelian>();
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();

        var profil = (await profilService.AmbilSemuaProfilAsync()).First();
        var pemilik = (await kasirSvc.AmbilDaftarPenggunaAsync(profil.Id)).First(u => u.Peran == PeranPengguna.Pemilik);
        var gudang = (await inventori.AmbilGudangAsync(profil.Id)).First();
        var satuan = (await inventori.AmbilSatuanAsync(profil.Id)).First();
        var kat = await inventori.SimpanKategoriAsync(profil.Id, "Minuman", "MNM");

        var produk = await inventori.SimpanProdukAsync(new PermintaanSimpanProduk(
            null, profil.Id, "KOPI-FIFO-1", "8990001112223", "501", "Kopi Tubruk", "",
            kat.Id, null, satuan.Id, 20_000m, 10_000m, 0m, 2m, true, false, false, false, false, true, null, 3, 0m, gudang.Id), pemilik.Id);

        var pemasok = await pembelian.SimpanPemasokAsync(new Pemasok { ProfilBisnisId = profil.Id, KodePemasok = "P01", NamaPemasok = "Pemasok A" }, pemilik.Id);

        // Terima Batch 1: 5 unit @ Rp 10.000
        await pembelian.TerimaBarangAsync(new PermintaanTerimaBarang(
            profil.Id, null, pemasok.Id, gudang.Id, "SJ-1", false, 14,
            [new ItemTerimaBarangMasukan(produk.Id, 5m, 10_000m, "B1", null, null, null)]), pemilik.Id);

        await Task.Delay(15);

        // Terima Batch 2: 5 unit @ Rp 14.000
        await pembelian.TerimaBarangAsync(new PermintaanTerimaBarang(
            profil.Id, null, pemasok.Id, gudang.Id, "SJ-2", false, 14,
            [new ItemTerimaBarangMasukan(produk.Id, 5m, 14_000m, "B2", null, null, null)]), pemilik.Id);

        var shift = await kasirSvc.BukaShiftAsync(profil.Id, pemilik.Id, 200_000m);

        // Jual 7 unit -> harus mengambil 5 dari B1 (50.000) + 2 dari B2 (28.000) = HPP 78.000
        var trx = await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id,
            "IDEM-FIFO-001",
            pemilik.Id,
            shift.Id,
            gudang.Id,
            null,
            null,
            JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(produk.Id, null, 7m)],
            [
                new MasukanPembayaran(MetodePembayaran.Tunai, 100_000m, 100_000m),
                new MasukanPembayaran(MetodePembayaran.Qris, 40_000m, 40_000m, "QR-9988")
            ]));

        Assert.Equal(78_000m, trx.TotalHpp);
        Assert.Equal(2, trx.DaftarPembayaran.Count);

        var stokTersisa = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).Single(s => s.ProdukId == produk.Id);
        Assert.Equal(3m, stokTersisa.JumlahTersedia);

        // Kirim ulang kunci idempotensi yang sama harus ditolak
        await Assert.ThrowsAsync<PengecualianTransaksiDuplikat>(() => checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id, "IDEM-FIFO-001", pemilik.Id, shift.Id, gudang.Id, null, null, JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(produk.Id, null, 1m)],
            [new MasukanPembayaran(MetodePembayaran.Tunai, 20_000m, 20_000m)])));
    }

    [Fact]
    public async Task CheckoutStokKurang_HarusRollbackTotalTanpaSisaData()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var pemilik = (await env.Provider.GetRequiredService<ILayananKasir>().AmbilDaftarPenggunaAsync(profil.Id)).First();
        var gudang = (await env.Provider.GetRequiredService<ILayananInventori>().AmbilGudangAsync(profil.Id)).First();
        var produk = (await env.Provider.GetRequiredService<ILayananInventori>().AmbilDaftarProdukAsync(profil.Id)).First();
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();

        await Assert.ThrowsAsync<PengecualianStokTidakCukup>(() => checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id,
            "IDEM-KURANG-001",
            pemilik.Id,
            null,
            gudang.Id,
            null,
            null,
            JenisLayananOrder.BawaPulang,
            [new ItemKeranjangMasukan(produk.Id, null, 999_999m)],
            [new MasukanPembayaran(MetodePembayaran.Tunai, 99_999_000_000m, 99_999_000_000m)])));

        var riwayat = await checkout.CariRiwayatTransaksiAsync(profil.Id);
        Assert.Empty(riwayat);
    }

    [Fact]
    public async Task ParkirVoidDanRetur_HarusMengelolaReservasiDanMengembalikanStok()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profil = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First();
        var kasirSvc = env.Provider.GetRequiredService<ILayananKasir>();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();
        var checkout = env.Provider.GetRequiredService<ILayananCheckout>();

        var pemilik = (await kasirSvc.AmbilDaftarPenggunaAsync(profil.Id)).First(u => u.Peran == PeranPengguna.Pemilik);
        var gudang = (await inventori.AmbilGudangAsync(profil.Id)).First();
        var latte = (await inventori.AmbilDaftarProdukAsync(profil.Id)).First(p => p.Sku == "KP-LAT-02");
        var stokAwal = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == latte.Id).JumlahTersedia;

        // 1. Parkir 2 unit -> stok bebas berkurang 2 karena reservasi
        var parkir = await checkout.ParkirTransaksiAsync(new PermintaanCheckout(
            profil.Id, "PARK-1", pemilik.Id, null, gudang.Id, null, null, JenisLayananOrder.MakanDiTempat,
            [new ItemKeranjangMasukan(latte.Id, null, 2m)], Array.Empty<MasukanPembayaran>()), "Meja 3");

        var stokSaatParkir = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == latte.Id);
        Assert.Equal(2m, stokSaatParkir.JumlahDireservasi);
        Assert.Equal(stokAwal - 2m, stokSaatParkir.JumlahBebas);

        // 2. Lanjutkan & selesaikan checkout -> reservasi lepas, stok fisik turun 2
        var trx = await checkout.ProsesCheckoutAsync(new PermintaanCheckout(
            profil.Id, "FINISH-PARK-1", pemilik.Id, null, gudang.Id, null, null, JenisLayananOrder.MakanDiTempat,
            [new ItemKeranjangMasukan(latte.Id, null, 2m)],
            [new MasukanPembayaran(MetodePembayaran.Tunai, 100_000m, 100_000m)],
            TransaksiDiparkirId: parkir.Id));

        var stokSetelahBayar = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == latte.Id);
        Assert.Equal(0m, stokSetelahBayar.JumlahDireservasi);
        Assert.Equal(stokAwal - 2m, stokSetelahBayar.JumlahTersedia);

        // 3. Retur 1 unit -> stok kembali bertambah 1
        var detail = await checkout.AmbilDetailTransaksiAsync(profil.Id, trx.Id);
        var itemId = detail.DaftarItem.First().Id;
        var retur = await checkout.ProsesReturAtauTukarAsync(new PermintaanRetur(
            profil.Id, trx.Id, pemilik.Id, "123456", false, MetodePembayaran.Tunai, "Salah pesan",
            [new ItemReturMasukan(itemId, 1m, true)]));
        Assert.True(retur.TotalPengembalianDana > 0m);

        var stokSetelahRetur = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == latte.Id);
        Assert.Equal(stokAwal - 1m, stokSetelahRetur.JumlahTersedia);

        // 4. Batalkan sisa transaksi -> stok kembali penuh
        await checkout.BatalkanTransaksiAsync(profil.Id, trx.Id, pemilik.Id, "123456", "Pembatalan uji");
        var stokAkhir = (await inventori.AmbilRingkasanStokAsync(profil.Id, gudang.Id)).First(s => s.ProdukId == latte.Id);
        Assert.Equal(stokAwal + 1m, stokAkhir.JumlahTersedia);
    }
}
