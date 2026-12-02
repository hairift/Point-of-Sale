using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexora.Desktop;
using Nexora.Infrastructure;
using Nexora.Persistence;
using Nexora.Security;

namespace Nexora.IntegrationTests;

/// <summary>
/// Menyediakan lingkungan SQLCipher dan DI container terisolasi sementara per pengujian integrasi.
/// </summary>
public sealed class LingkunganUjiTerisolasi : IAsyncDisposable
{
    public string DirektoriRoot { get; }
    public string PathDb { get; }
    public ServiceProvider Provider { get; }

    public LingkunganUjiTerisolasi(bool aktifkanSqlCipher = true)
    {
        DirektoriRoot = Path.Combine(Path.GetTempPath(), $"nexora_int_{Guid.NewGuid():N}");
        Directory.CreateDirectory(DirektoriRoot);
        PathDb = Path.Combine(DirektoriRoot, "nexora_uji.db");

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));

        services.TambahkanPlatformNexora(
            new OpsiDatabaseNexora
            {
                PathBerkasDatabase = PathDb,
                AktifkanEnkripsiSqlCipher = aktifkanSqlCipher
            },
            new OpsiKeamananNexora
            {
                DirektoriKunciLokal = Path.Combine(DirektoriRoot, "kunci"),
                KunciDatabaseOverrideUntukUji = "KunciUjiIntegrasiNexora2026!",
                MaksimalPercobaanPinGagal = 3,
                MenitPenguncianAkun = 5
            },
            new OpsiMediaNexora
            {
                DirektoriMediaAkar = Path.Combine(DirektoriRoot, "media")
            },
            Path.Combine(DirektoriRoot, "terminal.json"));

        Program.DaftarkanViewModelDesktop(services);
        Provider = services.BuildServiceProvider();
    }

    public async Task SiapkanDenganMigrasiAsync(bool muatKatalogContoh = true)
    {
        await PendaftaranLayananNexora.InisialisasiBasisDataDanProfilAwalAsync(Provider, muatKatalogContoh);
    }

    public async ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        await Provider.DisposeAsync();
        try
        {
            if (Directory.Exists(DirektoriRoot))
                Directory.Delete(DirektoriRoot, recursive: true);
        }
        catch
        {
            // Abaikan file handle yang sedang dilepas OS
        }
    }
}
