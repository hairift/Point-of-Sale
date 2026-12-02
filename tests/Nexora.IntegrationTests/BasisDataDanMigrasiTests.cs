using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Domain.Enum;
using Nexora.Persistence;
using Xunit;

namespace Nexora.IntegrationTests;

public sealed class BasisDataDanMigrasiTests
{
    [Fact]
    public async Task MigrasiSqlCipher_HarusMengaktifkanWalForeignKeyDanEnkripsi()
    {
        await using var env = new LingkunganUjiTerisolasi(aktifkanSqlCipher: true);
        await env.SiapkanDenganMigrasiAsync();

        var backup = env.Provider.GetRequiredService<ILayananBackupRestore>();
        var integritas = await backup.VerifikasiIntegritasDatabaseAsync();
        Assert.True(integritas.IntegritasValid);
        Assert.Equal("ok", integritas.HasilSqliteIntegrityCheck);

        // Verifikasi WAL & Foreign Keys aktif pada koneksi SQLite
        var opsiDb = env.Provider.GetRequiredService<OpsiDatabaseNexora>();
        var keamanan = env.Provider.GetRequiredService<ILayananKeamanan>();
        await using var koneksi = PembantuKoneksiSqlCipher.BuatKoneksiTerbuka(opsiDb, keamanan);

        await using var cmdWal = koneksi.CreateCommand();
        cmdWal.CommandText = "PRAGMA journal_mode;";
        var mode = Convert.ToString(await cmdWal.ExecuteScalarAsync());
        Assert.Equal("wal", mode?.ToLowerInvariant());

        await using var cmdFk = koneksi.CreateCommand();
        cmdFk.CommandText = "PRAGMA foreign_keys;";
        var fk = Convert.ToInt32(await cmdFk.ExecuteScalarAsync());
        Assert.Equal(1, fk);

        // Tutup koneksi dan baca header berkas di disk memakai FileShare.ReadWrite untuk membuktikan enkripsi SQLCipher
        await koneksi.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        var headerBytes = new byte[15];
        await using (var fs = new FileStream(env.PathDb, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            _ = await fs.ReadAsync(headerBytes);
        }
        var headerTeks = System.Text.Encoding.ASCII.GetString(headerBytes);
        Assert.NotEqual("SQLite format 3", headerTeks);
    }

    [Fact]
    public async Task IsolasiMultiBisnis_DataAntarProfilTidakBolehTercampur()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync(muatKatalogContoh: true);

        var profilService = env.Provider.GetRequiredService<ILayananProfilBisnis>();
        var inventori = env.Provider.GetRequiredService<ILayananInventori>();

        var profilKopi = (await profilService.AmbilSemuaProfilAsync()).First();
        var profilRitelKosong = await profilService.BuatProfilDariTemplatAsync(
            "Ritel Elektronik Mandiri",
            JenisIndustri.Elektronik,
            "Jl. Gatot Subroto",
            "021-888999",
            muatDataContohIndustri: false);

        var produkKopi = await inventori.AmbilDaftarProdukAsync(profilKopi.Id);
        var produkRitel = await inventori.AmbilDaftarProdukAsync(profilRitelKosong.Id);

        Assert.NotEmpty(produkKopi);
        Assert.Empty(produkRitel);
    }

    [Fact]
    public async Task JejakAudit_HarusMendeteksiManipulasiBarisLangsung()
    {
        await using var env = new LingkunganUjiTerisolasi();
        await env.SiapkanDenganMigrasiAsync();

        var profilId = (await env.Provider.GetRequiredService<ILayananProfilBisnis>().AmbilSemuaProfilAsync()).First().Id;
        var audit = env.Provider.GetRequiredService<ILayananAudit>();

        await audit.CatatAsync(profilId, null, "Tester", "UJI_INTEGRITAS", "Entitas", "ID-1", "Ringkasan asli");
        var daftar = await audit.AmbilTerbaruAsync(profilId, 10);
        var terbaru = daftar.First(x => x.KategoriAksi == "UJI_INTEGRITAS");

        Assert.True(await audit.VerifikasiIntegritasLogAsync(terbaru.Id));

        // Simulasikan modifikasi tidak sah pada tabel LogAudit langsung lewat DbContext
        var pabrik = env.Provider.GetRequiredService<IDbContextFactory<NexoraDbContext>>();
        await using (var db = await pabrik.CreateDbContextAsync())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE LogAudit SET RingkasanPerubahan = 'Ringkasan dimanipulasi' WHERE Id = {terbaru.Id}");
        }

        Assert.False(await audit.VerifikasiIntegritasLogAsync(terbaru.Id));
    }
}
