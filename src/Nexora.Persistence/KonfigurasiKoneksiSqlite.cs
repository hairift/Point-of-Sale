using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Nexora.Application.Kontrak;
using SQLitePCL;

namespace Nexora.Persistence;

/// <summary>
/// Pengaturan lokasi berkas SQLite/SQLCipher dan mode enkripsi lokal.
/// </summary>
public sealed class OpsiDatabaseNexora
{
    public string PathBerkasDatabase { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NEXORA",
        "Data",
        "nexora.db");

    /// <summary>
    /// Mengaktifkan enkripsi SQLCipher AES-256 pada penyimpanan lokal.
    /// </summary>
    public bool AktifkanEnkripsiSqlCipher { get; set; } = true;
}

/// <summary>
/// Interceptor EF Core yang memaksa mode WAL, Foreign Key enforcement, dan busy_timeout pada setiap koneksi SQLite.
/// </summary>
public sealed class InterceptorPragmaSqlite : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        TerapkanPragma(connection);
        base.ConnectionOpened(connection, eventData);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await TerapkanPragmaAsync(connection, cancellationToken);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    private static void TerapkanPragma(DbConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000;";
        cmd.ExecuteNonQuery();
    }

    private static async Task TerapkanPragmaAsync(DbConnection connection, CancellationToken cancellationToken)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000;";
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}

/// <summary>
/// Inisialisasi tunggal mesin SQLitePCLRaw SQLCipher dan pembentuk connection string aman.
/// </summary>
public static class PembantuKoneksiSqlCipher
{
    private static int _sudahDiinisialisasi;

    public static void PastikanSqlCipherSiap()
    {
        if (Interlocked.Exchange(ref _sudahDiinisialisasi, 1) == 0)
        {
            Batteries_V2.Init();
        }
    }

    public static SqliteConnection BuatKoneksiTerbuka(OpsiDatabaseNexora opsi, ILayananKeamanan layananKeamanan)
    {
        PastikanSqlCipherSiap();
        var direktori = Path.GetDirectoryName(opsi.PathBerkasDatabase);
        if (!string.IsNullOrWhiteSpace(direktori))
        {
            Directory.CreateDirectory(direktori);
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = opsi.PathBerkasDatabase,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
            ForeignKeys = true
        };

        if (opsi.AktifkanEnkripsiSqlCipher)
        {
            builder.Password = layananKeamanan.DapatkanAtauBuatKunciDatabaseLokal();
        }

        var koneksi = new SqliteConnection(builder.ConnectionString);
        koneksi.Open();
        using var cmd = koneksi.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000;";
        cmd.ExecuteNonQuery();
        return koneksi;
    }

    public static void KonfigurasiDbContext(
        DbContextOptionsBuilder builder,
        OpsiDatabaseNexora opsi,
        ILayananKeamanan layananKeamanan)
    {
        PastikanSqlCipherSiap();
        var direktori = Path.GetDirectoryName(opsi.PathBerkasDatabase);
        if (!string.IsNullOrWhiteSpace(direktori))
        {
            Directory.CreateDirectory(direktori);
        }

        var csBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = opsi.PathBerkasDatabase,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
            ForeignKeys = true
        };

        if (opsi.AktifkanEnkripsiSqlCipher)
        {
            csBuilder.Password = layananKeamanan.DapatkanAtauBuatKunciDatabaseLokal();
        }

        builder.UseSqlite(csBuilder.ConnectionString, sqlite =>
        {
            sqlite.MigrationsAssembly(typeof(NexoraDbContext).Assembly.FullName);
            sqlite.CommandTimeout(30);
        });
        builder.AddInterceptors(new InterceptorPragmaSqlite());
    }
}

/// <summary>
/// Pabrik DbContext waktu desain untuk menjalankan perintah EF Core Migrations (dotnet ef).
/// </summary>
public sealed class PabrikDesainNexoraDbContext : IDesignTimeDbContextFactory<NexoraDbContext>
{
    public NexoraDbContext CreateDbContext(string[] args)
    {
        PembantuKoneksiSqlCipher.PastikanSqlCipherSiap();
        var optionsBuilder = new DbContextOptionsBuilder<NexoraDbContext>();
        optionsBuilder.UseSqlite("Data Source=nexora_design.db", sqlite =>
        {
            sqlite.MigrationsAssembly(typeof(NexoraDbContext).Assembly.FullName);
        });
        return new NexoraDbContext(optionsBuilder.Options);
    }
}
