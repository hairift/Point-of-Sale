using Microsoft.EntityFrameworkCore;
using Nexora.Application.Validasi;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Infrastructure;
using Nexora.Persistence;
using Nexora.Security;
using SkiaSharp;
using Xunit;

namespace Nexora.Tests;

public sealed class ValidatorDanGambarTests
{
    [Fact]
    public void ValidatorProduk_MenolakHargaNegatifDanSkuKosong()
    {
        var val = new ValidatorSimpanProduk();
        var hasil = val.Validate(new Nexora.Application.Model.PermintaanSimpanProduk(
            null, Guid.NewGuid(), "", null, null, "", "", Guid.NewGuid(), null, Guid.NewGuid(), -500m, 0m, null, 0m,
            true, false, false, false, false, true, null, 5, 0m, null));

        Assert.False(hasil.IsValid);
        Assert.Contains(hasil.Errors, e => e.PropertyName == "Sku");
        Assert.Contains(hasil.Errors, e => e.PropertyName == "HargaJual");
    }

    [Fact]
    public async Task LayananGambarProduk_HarusMemvalidasiMagicByteCropDanThumbnail()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"nexora_img_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);

        try
        {
            var dbPath = Path.Combine(tempRoot, "uji.db");
            var opsiDb = new OpsiDatabaseNexora { PathBerkasDatabase = dbPath, AktifkanEnkripsiSqlCipher = false };
            var keamanan = new LayananKeamanan(new OpsiKeamananNexora { KunciDatabaseOverrideUntukUji = "test" });

            var optBuilder = new DbContextOptionsBuilder<NexoraDbContext>();
            PembantuKoneksiSqlCipher.KonfigurasiDbContext(optBuilder, opsiDb, keamanan);
            var factory = new PabrikDbSederhana(optBuilder.Options);

            await using (var db = factory.CreateDbContext())
            {
                await db.Database.EnsureCreatedAsync();
            }

            var mediaOpsi = new OpsiMediaNexora { DirektoriMediaAkar = Path.Combine(tempRoot, "media") };
            var layananGambar = new LayananGambarProduk(factory, keamanan, mediaOpsi);

            // Uji penolakan berkas palsu berekstensi .jpg yang sebenarnya teks biasa
            var palsu = Path.Combine(tempRoot, "palsu.jpg");
            await File.WriteAllTextAsync(palsu, "MZ-EXECUTABLE-BUKAN-GAMBAR");
            await Assert.ThrowsAsync<PengecualianDomain>(() =>
                layananGambar.UnggahDanProsesGambarAsync(Guid.NewGuid(), Guid.NewGuid(), palsu));

            // Buat gambar PNG valid 400x300 menggunakan SkiaSharp dan uji crop + thumbnail
            var produkId = Guid.NewGuid();
            var bisnisId = Guid.NewGuid();
            await using (var db = factory.CreateDbContext())
            {
                var kat = new KategoriProduk { ProfilBisnisId = bisnisId, KodeKategori = "K1", NamaKategori = "Kat 1" };
                var sat = new SatuanUkur { ProfilBisnisId = bisnisId, KodeSatuan = "PCS", NamaSatuan = "Pcs" };
                db.ProfilBisnis.Add(new ProfilBisnis { Id = bisnisId, KodeBisnis = "B1", NamaBisnis = "Toko Uji" });
                db.KategoriProduk.Add(kat);
                db.SatuanUkur.Add(sat);
                db.Produk.Add(new Produk { Id = produkId, ProfilBisnisId = bisnisId, Sku = "SKU-1", NamaProduk = "Kopi", KategoriId = kat.Id, SatuanDasarId = sat.Id, HargaJual = 10_000m });
                await db.SaveChangesAsync();
            }

            var gambarValid = Path.Combine(tempRoot, "asli.png");
            using (var bmp = new SKBitmap(400, 300))
            using (var canvas = new SKCanvas(bmp))
            {
                canvas.Clear(SKColors.Teal);
                using var img = SKImage.FromBitmap(bmp);
                using var data = img.Encode(SKEncodedImageFormat.Png, 90);
                await File.WriteAllBytesAsync(gambarValid, data.ToArray());
            }

            var meta = await layananGambar.UnggahDanProsesGambarAsync(bisnisId, produkId, gambarValid, 20, 20, 200, 200, "CC0 Test");
            Assert.Equal(200, meta.LebarPiksel);
            Assert.Equal(200, meta.TinggiPiksel);
            var thumbBytes = layananGambar.MuatThumbnailDenganCache(meta.PathRelatifThumbnail);
            Assert.NotNull(thumbBytes);
            Assert.True(thumbBytes!.Length > 100);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { /* abaikan */ }
        }
    }

    private sealed class PabrikDbSederhana(DbContextOptions<NexoraDbContext> opsi) : IDbContextFactory<NexoraDbContext>
    {
        public NexoraDbContext CreateDbContext() => new(opsi);
    }
}
