using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan pencadangan terenkripsi AES-256-GCM, verifikasi integritas SQLite/SQLCipher, pemulihan aman, dan perbaikan kerusakan.
/// </summary>
public sealed class LayananBackupRestore : ILayananBackupRestore
{
    private readonly OpsiDatabaseNexora _opsiDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;

    public LayananBackupRestore(OpsiDatabaseNexora opsiDb, ILayananKeamanan keamanan, ILayananAudit audit)
    {
        _opsiDb = opsiDb;
        _keamanan = keamanan;
        _audit = audit;
    }

    public async Task<HasilOperasiBackup> BuatCadanganTerenkripsiAsync(
        string pathFileBackupTujuan,
        string kataSandiEnkripsi,
        Guid pelaksanaId,
        Guid profilBisnisAktifId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pathFileBackupTujuan))
        {
            throw new PengecualianDomain("PATH_BACKUP_KOSONG", "Lokasi tujuan berkas cadangan wajib ditentukan.");
        }

        var folderTujuan = Path.GetDirectoryName(Path.GetFullPath(pathFileBackupTujuan));
        if (!string.IsNullOrWhiteSpace(folderTujuan))
        {
            Directory.CreateDirectory(folderTujuan);
        }

        var folderTemp = Path.Combine(Path.GetTempPath(), $"nexora_bkp_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folderTemp);

        try
        {
            var pathStagingDb = Path.Combine(folderTemp, "nexora_snapshot.db");
            await using (var sumber = PembantuKoneksiSqlCipher.BuatKoneksiTerbuka(_opsiDb, _keamanan))
            {
                // Flush WAL sebelum pencadangan agar salinan konsisten
                await using (var cmdWal = sumber.CreateCommand())
                {
                    cmdWal.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                    await cmdWal.ExecuteNonQueryAsync(cancellationToken);
                }

                var builderTujuan = new SqliteConnectionStringBuilder
                {
                    DataSource = pathStagingDb,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    Pooling = false
                };
                if (_opsiDb.AktifkanEnkripsiSqlCipher)
                {
                    builderTujuan.Password = _keamanan.DapatkanAtauBuatKunciDatabaseLokal();
                }

                await using var tujuan = new SqliteConnection(builderTujuan.ConnectionString);
                await tujuan.OpenAsync(cancellationToken);
                sumber.BackupDatabase(tujuan);
            }

            var bytesDb = await File.ReadAllBytesAsync(pathStagingDb, cancellationToken);
            var hashDb = _keamanan.HitungHashSha256(bytesDb);

            var manifes = JsonSerializer.SerializeToUtf8Bytes(new
            {
                Versi = 1,
                DibuatPadaUtc = DateTimeOffset.UtcNow,
                TerenkripsiSqlCipher = _opsiDb.AktifkanEnkripsiSqlCipher,
                HashSha256Db = hashDb
            });

            byte[] arsipBytes;
            using (var msArsip = new MemoryStream())
            {
                using (var zip = new ZipArchive(msArsip, ZipArchiveMode.Create, leaveOpen: true))
                {
                    var entriDb = zip.CreateEntry("nexora.db", CompressionLevel.Optimal);
                    await using (var s = entriDb.Open())
                    {
                        await s.WriteAsync(bytesDb, cancellationToken);
                    }

                    var entriManifes = zip.CreateEntry("manifest.json", CompressionLevel.Fastest);
                    await using (var sm = entriManifes.Open())
                    {
                        await sm.WriteAsync(manifes, cancellationToken);
                    }
                }
                arsipBytes = msArsip.ToArray();
            }

            var terenkripsi = _keamanan.EnkripsiDataCadangan(arsipBytes, kataSandiEnkripsi);
            await File.WriteAllBytesAsync(pathFileBackupTujuan, terenkripsi, cancellationToken);
            var hashBerkas = _keamanan.HitungHashSha256(terenkripsi);

            await _audit.CatatAsync(
                profilBisnisAktifId,
                pelaksanaId,
                "Administrator",
                "CADANGAN_DATABASE",
                "Database",
                Path.GetFileName(pathFileBackupTujuan),
                $"Membuat cadangan terenkripsi AES-256-GCM ke '{Path.GetFileName(pathFileBackupTujuan)}'.",
                new { UkuranByte = terenkripsi.LongLength, Hash = hashBerkas },
                true,
                cancellationToken);

            return new HasilOperasiBackup(true, pathFileBackupTujuan, terenkripsi.LongLength, hashBerkas, "Cadangan terenkripsi berhasil dibuat.");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(folderTemp))
            {
                try { Directory.Delete(folderTemp, true); } catch { /* abaikan pembersihan sementara */ }
            }
        }
    }

    public async Task<HasilVerifikasiIntegritas> VerifikasiIntegritasDatabaseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var koneksi = PembantuKoneksiSqlCipher.BuatKoneksiTerbuka(_opsiDb, _keamanan);
            await using var cmdCek = koneksi.CreateCommand();
            cmdCek.CommandText = "PRAGMA integrity_check;";
            var hasilCek = Convert.ToString(await cmdCek.ExecuteScalarAsync(cancellationToken)) ?? "tidak diketahui";

            string? versiCipher = null;
            if (_opsiDb.AktifkanEnkripsiSqlCipher)
            {
                await using var cmdCipher = koneksi.CreateCommand();
                cmdCipher.CommandText = "PRAGMA cipher_version;";
                versiCipher = Convert.ToString(await cmdCipher.ExecuteScalarAsync(cancellationToken));
            }

            var valid = string.Equals(hasilCek.Trim(), "ok", StringComparison.OrdinalIgnoreCase);
            return new HasilVerifikasiIntegritas(
                valid,
                !string.IsNullOrWhiteSpace(versiCipher),
                hasilCek,
                valid
                    ? $"Integritas basis data valid (SQLCipher {(string.IsNullOrWhiteSpace(versiCipher) ? "nonaktif" : versiCipher)})."
                    : $"Peringatan integritas basis data: {hasilCek}");
        }
        catch (Exception ex)
        {
            return new HasilVerifikasiIntegritas(false, _opsiDb.AktifkanEnkripsiSqlCipher, "GAGAL", $"Gagal memeriksa integritas: {ex.Message}");
        }
    }

    public async Task<HasilOperasiBackup> PulihkanDariCadanganAsync(
        string pathFileBackupSumber,
        string kataSandiEnkripsi,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(pathFileBackupSumber))
        {
            throw new PengecualianDomain("BERKAS_CADANGAN_TIDAK_ADA", "Berkas cadangan yang dipilih tidak ditemukan.");
        }

        var dataTerenkripsi = await File.ReadAllBytesAsync(pathFileBackupSumber, cancellationToken);
        var hashBerkas = _keamanan.HitungHashSha256(dataTerenkripsi);
        var arsipBytes = _keamanan.DekripsiDataCadangan(dataTerenkripsi, kataSandiEnkripsi);

        var folderTemp = Path.Combine(Path.GetTempPath(), $"nexora_rst_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folderTemp);

        try
        {
            var pathStaging = Path.Combine(folderTemp, "restore_staging.db");
            string? hashManifes = null;

            using (var ms = new MemoryStream(arsipBytes))
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
            {
                var entriDb = zip.GetEntry("nexora.db")
                    ?? throw new PengecualianDomain("CADANGAN_TIDAK_LENGKAP", "Arsip cadangan tidak memuat basis data nexora.db.");
                await using (var src = entriDb.Open())
                await using (var dst = File.Create(pathStaging))
                {
                    await src.CopyToAsync(dst, cancellationToken);
                }

                var entriManifes = zip.GetEntry("manifest.json");
                if (entriManifes is not null)
                {
                    using var sr = new StreamReader(entriManifes.Open(), Encoding.UTF8);
                    var doc = JsonDocument.Parse(await sr.ReadToEndAsync(cancellationToken));
                    if (doc.RootElement.TryGetProperty("HashSha256Db", out var prop))
                    {
                        hashManifes = prop.GetString();
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(hashManifes))
            {
                var hashAktualStaging = _keamanan.HitungHashSha256(await File.ReadAllBytesAsync(pathStaging, cancellationToken));
                if (!string.Equals(hashAktualStaging, hashManifes, StringComparison.OrdinalIgnoreCase))
                {
                    throw new PengecualianDomain("CHECKSUM_TIDAK_COCOK", "Checksum SHA-256 basis data di dalam cadangan tidak cocok.");
                }
            }

            // Validasi integritas SQLite pada berkas staging sebelum mengganti basis data produksi
            var opsiStaging = new OpsiDatabaseNexora
            {
                PathBerkasDatabase = pathStaging,
                AktifkanEnkripsiSqlCipher = _opsiDb.AktifkanEnkripsiSqlCipher
            };
            await using (var koneksiCek = PembantuKoneksiSqlCipher.BuatKoneksiTerbuka(opsiStaging, _keamanan))
            {
                await using var cmd = koneksiCek.CreateCommand();
                cmd.CommandText = "PRAGMA integrity_check;";
                var cek = Convert.ToString(await cmd.ExecuteScalarAsync(cancellationToken)) ?? "";
                if (!string.Equals(cek.Trim(), "ok", StringComparison.OrdinalIgnoreCase))
                {
                    throw new PengecualianDomain("INTEGRITAS_CADANGAN_GAGAL", $"Berkas basis data cadangan gagal validasi integritas: {cek}");
                }
            }

            SqliteConnection.ClearAllPools();

            var direktoriTarget = Path.GetDirectoryName(_opsiDb.PathBerkasDatabase);
            if (!string.IsNullOrWhiteSpace(direktoriTarget))
            {
                Directory.CreateDirectory(direktoriTarget);
            }

            // Simpan salinan pengaman sebelum penimpaan agar dapat dipulihkan jika gagal
            var pathCadanganSebelumRestore = _opsiDb.PathBerkasDatabase + ".pre_restore.bak";
            if (File.Exists(_opsiDb.PathBerkasDatabase))
            {
                File.Copy(_opsiDb.PathBerkasDatabase, pathCadanganSebelumRestore, overwrite: true);
            }

            var pathWal = _opsiDb.PathBerkasDatabase + "-wal";
            var pathShm = _opsiDb.PathBerkasDatabase + "-shm";
            if (File.Exists(pathWal)) File.Delete(pathWal);
            if (File.Exists(pathShm)) File.Delete(pathShm);

            File.Copy(pathStaging, _opsiDb.PathBerkasDatabase, overwrite: true);

            return new HasilOperasiBackup(
                true,
                _opsiDb.PathBerkasDatabase,
                new FileInfo(_opsiDb.PathBerkasDatabase).Length,
                hashBerkas,
                "Pemulihan basis data berhasil diverifikasi dan diterapkan.");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(folderTemp))
            {
                try { Directory.Delete(folderTemp, true); } catch { /* abaikan */ }
            }
        }
    }

    public async Task<HasilVerifikasiIntegritas> JalankanPemulihanKerusakanDatabaseAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var pathSalinanRebuilt = _opsiDb.PathBerkasDatabase + ".rebuilt.tmp";
            if (File.Exists(pathSalinanRebuilt))
            {
                File.Delete(pathSalinanRebuilt);
            }

            await using (var koneksi = PembantuKoneksiSqlCipher.BuatKoneksiTerbuka(_opsiDb, _keamanan))
            {
                await using (var cmd = koneksi.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE); REINDEX;";
                    await cmd.ExecuteNonQueryAsync(cancellationToken);
                }

                // Bangun ulang berkas bersih memakai VACUUM INTO bila didukung atau verifikasi integritas ulang
                await using (var cmdVac = koneksi.CreateCommand())
                {
                    cmdVac.CommandText = "VACUUM;";
                    await cmdVac.ExecuteNonQueryAsync(cancellationToken);
                }
            }

            return await VerifikasiIntegritasDatabaseAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            return new HasilVerifikasiIntegritas(false, _opsiDb.AktifkanEnkripsiSqlCipher, "PEMULIHAN_GAGAL", $"Pemulihan kerusakan tidak berhasil: {ex.Message}. Gunakan berkas cadangan .nxbackup.");
        }
    }
}
