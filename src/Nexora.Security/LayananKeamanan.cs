using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Nexora.Application.Kontrak;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Security;

/// <summary>
/// Pengaturan direktori penyimpanan kunci lokal dan kebijakan penguncian autentikasi.
/// </summary>
public sealed class OpsiKeamananNexora
{
    public string DirektoriKunciLokal { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NEXORA",
        "Keamanan");

    public int MaksimalPercobaanPinGagal { get; set; } = 5;
    public int MenitPenguncianAkun { get; set; } = 5;

    /// <summary>
    /// Opsional: gunakan kata sandi eksternal hanya untuk pengujian terisolasi atau mode kontainer.
    /// Jika null, kunci 256-bit acak dibuat dan dilindungi DPAPI Windows per pengguna lokal.
    /// </summary>
    public string? KunciDatabaseOverrideUntukUji { get; set; }
}

/// <summary>
/// Implementasi layanan keamanan NEXORA: PBKDF2-SHA512 PIN, RBAC, DPAPI key protection, AES-256-GCM backup, dan proteksi path traversal.
/// </summary>
public sealed class LayananKeamanan : ILayananKeamanan
{
    private const int UkuranSalt = 16;
    private const int UkuranHashPin = 32;
    private const int IterasiPbkdf2Pin = 120_000;
    private const int IterasiPbkdf2Cadangan = 150_000;
    private static readonly byte[] MagicHeaderCadangan = Encoding.ASCII.GetBytes("NXBK1");
    private readonly OpsiKeamananNexora _opsi;
    private readonly object _kunciSinkron = new();

    public LayananKeamanan(OpsiKeamananNexora? opsi = null)
    {
        _opsi = opsi ?? new OpsiKeamananNexora();
    }

    public (string Hash, string Salt) BuatHashPin(string pinMentah)
    {
        if (string.IsNullOrWhiteSpace(pinMentah) || pinMentah.Length < 4 || pinMentah.Length > 32)
        {
            throw new PengecualianDomain("PIN_TIDAK_VALID", "PIN harus terdiri dari 4 hingga 32 karakter.");
        }

        var saltBytes = RandomNumberGenerator.GetBytes(UkuranSalt);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(pinMentah),
            saltBytes,
            IterasiPbkdf2Pin,
            HashAlgorithmName.SHA512,
            UkuranHashPin);

        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    public bool VerifikasiPin(string pinMentah, string hashTersimpan, string saltTersimpan)
    {
        if (string.IsNullOrWhiteSpace(pinMentah) ||
            string.IsNullOrWhiteSpace(hashTersimpan) ||
            string.IsNullOrWhiteSpace(saltTersimpan))
        {
            return false;
        }

        try
        {
            var saltBytes = Convert.FromBase64String(saltTersimpan);
            var hashTarget = Convert.FromBase64String(hashTersimpan);
            var hashMasukan = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(pinMentah),
                saltBytes,
                IterasiPbkdf2Pin,
                HashAlgorithmName.SHA512,
                hashTarget.Length);

            return CryptographicOperations.FixedTimeEquals(hashMasukan, hashTarget);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool MilikiIzin(PenggunaKasir pengguna, HakAkses izinDiperlukan)
    {
        if (!pengguna.Aktif)
        {
            return false;
        }

        return (pengguna.HakAkses & izinDiperlukan) == izinDiperlukan;
    }

    public void PastikanIzin(PenggunaKasir pengguna, HakAkses izinDiperlukan, string konteksAksi)
    {
        if (!MilikiIzin(pengguna, izinDiperlukan))
        {
            throw new PengecualianOtorisasi(
                $"Pengguna '{pengguna.NamaLengkap}' ({pengguna.Peran}) tidak memiliki hak akses '{izinDiperlukan}' untuk aksi: {konteksAksi}.");
        }
    }

    public string DapatkanAtauBuatKunciDatabaseLokal()
    {
        if (!string.IsNullOrWhiteSpace(_opsi.KunciDatabaseOverrideUntukUji))
        {
            return _opsi.KunciDatabaseOverrideUntukUji;
        }

        var envKunci = Environment.GetEnvironmentVariable("NEXORA_DB_KEY");
        if (!string.IsNullOrWhiteSpace(envKunci))
        {
            return envKunci;
        }

        lock (_kunciSinkron)
        {
            Directory.CreateDirectory(_opsi.DirektoriKunciLokal);
            var pathFileKunci = Path.Combine(_opsi.DirektoriKunciLokal, "kunci_sqlcipher.dpapi");

            if (File.Exists(pathFileKunci))
            {
                var payloadTerenkripsi = File.ReadAllBytes(pathFileKunci);
                var kunciDekripsi = BukaProteksiLokal(payloadTerenkripsi);
                return Convert.ToHexString(kunciDekripsi);
            }

            // Buat kunci acak 256-bit baru dari CSPRNG sistem operasi, tidak pernah di-hardcode.
            var kunciBaru = RandomNumberGenerator.GetBytes(32);
            var payloadTerproteksi = ProteksiLokal(kunciBaru);
            File.WriteAllBytes(pathFileKunci, payloadTerproteksi);
            return Convert.ToHexString(kunciBaru);
        }
    }

    public byte[] EnkripsiDataCadangan(byte[] dataPolos, string kataSandiPengguna)
    {
        if (string.IsNullOrWhiteSpace(kataSandiPengguna) || kataSandiPengguna.Length < 8)
        {
            throw new PengecualianDomain("SANDI_CADANGAN_LEMAH", "Kata sandi cadangan minimal 8 karakter.");
        }

        var salt = RandomNumberGenerator.GetBytes(16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var kunci = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(kataSandiPengguna),
            salt,
            IterasiPbkdf2Cadangan,
            HashAlgorithmName.SHA256,
            32);

        var ciphertext = new byte[dataPolos.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(kunci, 16);
        aes.Encrypt(nonce, dataPolos, ciphertext, tag, MagicHeaderCadangan);

        using var ms = new MemoryStream();
        ms.Write(MagicHeaderCadangan);
        ms.Write(salt);
        ms.Write(nonce);
        ms.Write(tag);
        ms.Write(ciphertext);
        return ms.ToArray();
    }

    public byte[] DekripsiDataCadangan(byte[] dataTerenkripsi, string kataSandiPengguna)
    {
        var panjangHeader = MagicHeaderCadangan.Length + 16 + 12 + 16;
        if (dataTerenkripsi.Length <= panjangHeader)
        {
            throw new PengecualianDomain("CADANGAN_RUSAK", "Berkas cadangan terenkripsi tidak lengkap atau korup.");
        }

        if (!dataTerenkripsi.AsSpan(0, MagicHeaderCadangan.Length).SequenceEqual(MagicHeaderCadangan))
        {
            throw new PengecualianDomain("FORMAT_CADANGAN_TIDAK_DIKENAL", "Format berkas cadangan bukan NXBK1 yang sah.");
        }

        var offset = MagicHeaderCadangan.Length;
        var salt = dataTerenkripsi.AsSpan(offset, 16); offset += 16;
        var nonce = dataTerenkripsi.AsSpan(offset, 12); offset += 12;
        var tag = dataTerenkripsi.AsSpan(offset, 16); offset += 16;
        var ciphertext = dataTerenkripsi.AsSpan(offset);

        var kunci = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(kataSandiPengguna),
            salt,
            IterasiPbkdf2Cadangan,
            HashAlgorithmName.SHA256,
            32);

        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(kunci, 16);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, MagicHeaderCadangan);
            return plaintext;
        }
        catch (CryptographicException)
        {
            throw new PengecualianDomain("DEKRIPSI_GAGAL", "Kata sandi cadangan salah atau berkas cadangan telah dimodifikasi.");
        }
    }

    public string HitungHashSha256(byte[] data)
    {
        return Convert.ToHexString(SHA256.HashData(data));
    }

    public string HitungHashIntegritasAudit(
        Guid profilBisnisId,
        string kategoriAksi,
        string namaEntitas,
        string idEntitas,
        string ringkasan,
        DateTimeOffset waktuUtc)
    {
        var kanonik = $"{profilBisnisId:N}|{kategoriAksi}|{namaEntitas}|{idEntitas}|{ringkasan}|{waktuUtc.ToUnixTimeMilliseconds()}";
        return HitungHashSha256(Encoding.UTF8.GetBytes(kanonik));
    }

    public string PastikanPathAmanDiDalamDirektori(string direktoriDasar, string pathRelatifAtauNamaFile)
    {
        if (string.IsNullOrWhiteSpace(pathRelatifAtauNamaFile) || pathRelatifAtauNamaFile.IndexOf('\0') >= 0)
        {
            throw new PengecualianDomain("PATH_TIDAK_AMAN", "Nama berkas atau path tidak valid.");
        }

        var dasarLengkap = Path.GetFullPath(direktoriDasar);
        if (!dasarLengkap.EndsWith(Path.DirectorySeparatorChar))
        {
            dasarLengkap += Path.DirectorySeparatorChar;
        }

        var bersihRelatif = pathRelatifAtauNamaFile.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var targetLengkap = Path.GetFullPath(Path.Combine(dasarLengkap, bersihRelatif));

        var perbandingan = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!targetLengkap.StartsWith(dasarLengkap, perbandingan))
        {
            throw new PengecualianDomain("PATH_TRAVERSAL_DITOLAK", "Akses path keluar dari direktori yang diizinkan ditolak.");
        }

        return targetLengkap;
    }

    public string SanitasiTeksMasukan(string? masukan, int panjangMaksimal = 500)
    {
        if (string.IsNullOrWhiteSpace(masukan))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(Math.Min(masukan.Length, panjangMaksimal));
        foreach (var ch in masukan.Trim())
        {
            if (!char.IsControl(ch) || ch == '\n' || ch == '\r' || ch == '\t')
            {
                sb.Append(ch);
                if (sb.Length >= panjangMaksimal)
                {
                    break;
                }
            }
        }

        return sb.ToString();
    }

    private static byte[] ProteksiLokal(byte[] dataRahasia)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ProtectedData.Protect(dataRahasia, Encoding.UTF8.GetBytes("NEXORA-SQLCIPHER-V1"), DataProtectionScope.CurrentUser);
        }

        // Fallback non-Windows: XOR terikat identitas mesin+pengguna saat DPAPI tidak tersedia (didokumentasikan di PANDUAN_KEAMANAN.md)
        var entropi = SHA256.HashData(Encoding.UTF8.GetBytes($"{Environment.MachineName}|{Environment.UserName}|NEXORA-V1"));
        var hasil = new byte[dataRahasia.Length];
        for (var i = 0; i < dataRahasia.Length; i++)
        {
            hasil[i] = (byte)(dataRahasia[i] ^ entropi[i % entropi.Length]);
        }
        return hasil;
    }

    private static byte[] BukaProteksiLokal(byte[] dataTerproteksi)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ProtectedData.Unprotect(dataTerproteksi, Encoding.UTF8.GetBytes("NEXORA-SQLCIPHER-V1"), DataProtectionScope.CurrentUser);
        }

        return ProteksiLokal(dataTerproteksi);
    }
}
