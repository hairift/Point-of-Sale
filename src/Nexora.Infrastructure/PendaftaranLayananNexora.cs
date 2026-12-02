using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Application.Validasi;
using Nexora.Hardware;
using Nexora.Persistence;
using Nexora.Persistence.Layanan;
using Nexora.Reporting;
using Nexora.Security;

namespace Nexora.Infrastructure;

/// <summary>
/// Ekstensi pendaftaran dependensi Clean Architecture seluruh modul platform NEXORA.
/// </summary>
public static class PendaftaranLayananNexora
{
    public static IServiceCollection TambahkanPlatformNexora(
        this IServiceCollection services,
        OpsiDatabaseNexora? opsiDb = null,
        OpsiKeamananNexora? opsiKeamanan = null,
        OpsiMediaNexora? opsiMedia = null,
        string? pathKonfigurasiLokal = null)
    {
        var dbOpsi = opsiDb ?? new OpsiDatabaseNexora();
        var secOpsi = opsiKeamanan ?? new OpsiKeamananNexora();
        var mediaOpsi = opsiMedia ?? new OpsiMediaNexora();

        services.AddSingleton(dbOpsi);
        services.AddSingleton(secOpsi);
        services.AddSingleton(mediaOpsi);
        services.AddSingleton(new PengelolaKonfigurasiLokal(pathKonfigurasiLokal));

        services.AddSingleton<ILayananKeamanan>(_ => new LayananKeamanan(secOpsi));

        services.AddDbContextFactory<NexoraDbContext>((sp, builder) =>
        {
            var keamanan = sp.GetRequiredService<ILayananKeamanan>();
            PembantuKoneksiSqlCipher.KonfigurasiDbContext(builder, dbOpsi, keamanan);
        });

        services.AddSingleton<IValidator<Nexora.Application.Model.PermintaanCheckout>, ValidatorPermintaanCheckout>();
        services.AddSingleton<IValidator<Nexora.Application.Model.PermintaanSimpanProduk>, ValidatorSimpanProduk>();
        services.AddSingleton<IValidator<Nexora.Domain.Entitas.Pelanggan>, ValidatorPelanggan>();
        services.AddSingleton<IValidator<Nexora.Domain.Entitas.BebanOperasional>, ValidatorBebanOperasional>();
        services.AddSingleton<IValidator<Nexora.Domain.Entitas.PerangkatKeras>, ValidatorPerangkatKeras>();

        services.AddSingleton<ILayananAudit, LayananAudit>();
        services.AddSingleton<ILayananBackupRestore, LayananBackupRestore>();
        services.AddSingleton<ILayananProfilBisnis, LayananProfilBisnis>();
        services.AddSingleton<ILayananKasir, LayananKasir>();
        services.AddSingleton<ILayananCheckout, LayananCheckout>();
        services.AddSingleton<ILayananInventori, LayananInventori>();
        services.AddSingleton<ILayananPembelian, LayananPembelian>();
        services.AddSingleton<ILayananPelanggan, LayananPelanggan>();
        services.AddSingleton<ILayananKeuangan, LayananKeuangan>();
        services.AddSingleton<ILayananRestoran, LayananRestoran>();
        services.AddSingleton<ILayananRadarAnomali, LayananRadarAnomali>();
        services.AddSingleton<ILayananHardware, LayananHardware>();
        services.AddSingleton<ILayananLaporan, LayananLaporan>();
        services.AddSingleton<ILayananGambarProduk, LayananGambarProduk>();
        services.AddSingleton<ISinkronisasiDapurLan, LayananSinkronisasiDapurLan>();

        return services;
    }

    /// <summary>
    /// Menjalankan migrasi basis data SQLite/SQLCipher dan memastikan minimal satu profil bisnis awal siap pakai.
    /// </summary>
    public static async Task InisialisasiBasisDataDanProfilAwalAsync(
        IServiceProvider serviceProvider,
        bool muatKatalogContohJikaKosong = true,
        CancellationToken cancellationToken = default)
    {
        var pabrikDb = serviceProvider.GetRequiredService<IDbContextFactory<NexoraDbContext>>();
        await using (var db = await pabrikDb.CreateDbContextAsync(cancellationToken))
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        var layananProfil = serviceProvider.GetRequiredService<ILayananProfilBisnis>();
        var daftar = await layananProfil.AmbilSemuaProfilAsync(cancellationToken);
        if (daftar.Count == 0)
        {
            await layananProfil.BuatProfilDariTemplatAsync(
                "NEXORA Roastery & Bakery",
                Domain.Enum.JenisIndustri.KedaiKopi,
                "Jl. Merdeka Raya No. 45, Jakarta",
                "021-5550100",
                muatKatalogContohJikaKosong,
                cancellationToken);
        }
    }
}
