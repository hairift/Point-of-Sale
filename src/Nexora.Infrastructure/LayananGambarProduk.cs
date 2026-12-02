using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Persistence;
using SkiaSharp;

namespace Nexora.Infrastructure;

/// <summary>
/// Pengaturan direktori penyimpanan gambar produk lokal serta batas ukuran unggahan.
/// </summary>
public sealed class OpsiMediaNexora
{
    public string DirektoriMediaAkar { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NEXORA",
        "Media");

    public long MaksimalUkuranByte { get; set; } = 5 * 1024 * 1024;
    public int UkuranThumbnail { get; set; } = 256;
}

/// <summary>
/// Layanan manajemen gambar produk: validasi magic-byte, pemotongan gambar, pembuatan thumbnail SkiaSharp, cache memori, dan proteksi path traversal.
/// </summary>
public sealed class LayananGambarProduk : ILayananGambarProduk
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly OpsiMediaNexora _opsi;
    private readonly ConcurrentDictionary<string, byte[]> _cacheThumbnail = new(StringComparer.OrdinalIgnoreCase);

    public LayananGambarProduk(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        OpsiMediaNexora? opsi = null)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _opsi = opsi ?? new OpsiMediaNexora();
        Directory.CreateDirectory(_opsi.DirektoriMediaAkar);
    }

    public async Task<MetadataGambarProduk> UnggahDanProsesGambarAsync(
        Guid profilBisnisId,
        Guid produkId,
        string pathFileSumber,
        int? cropX = null,
        int? cropY = null,
        int? cropLebar = null,
        int? cropTinggi = null,
        string? informasiLisensi = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pathFileSumber) || !File.Exists(pathFileSumber))
        {
            throw new PengecualianDomain("BERKAS_GAMBAR_TIDAK_ADA", "Berkas gambar sumber tidak ditemukan.");
        }

        var info = new FileInfo(pathFileSumber);
        if (info.Length == 0 || info.Length > _opsi.MaksimalUkuranByte)
        {
            throw new PengecualianDomain(
                "UKURAN_GAMBAR_TIDAK_SAH",
                $"Ukuran gambar harus antara 1 byte hingga {_opsi.MaksimalUkuranByte / (1024 * 1024)} MB.");
        }

        var bytesSumber = await File.ReadAllBytesAsync(pathFileSumber, cancellationToken);
        var (formatSah, ekstensi, mime) = ValidasiMagicBytes(bytesSumber);
        if (!formatSah)
        {
            throw new PengecualianDomain("FORMAT_GAMBAR_DITOLAK", "Format berkas gambar tidak sah (hanya JPEG, PNG, atau WebP berdasarkan tanda tangan biner).");
        }

        using var bitmapAsli = SKBitmap.Decode(bytesSumber)
            ?? throw new PengecualianDomain("DECODE_GAMBAR_GAGAL", "Berkas gambar tidak dapat didekode oleh pemroses grafik.");

        // Terapkan pemotongan (crop) jika koordinat valid diberikan
        SKBitmap bitmapDiproses;
        if (cropLebar is > 0 && cropTinggi is > 0)
        {
            var x = Math.Clamp(cropX ?? 0, 0, Math.Max(0, bitmapAsli.Width - 1));
            var y = Math.Clamp(cropY ?? 0, 0, Math.Max(0, bitmapAsli.Height - 1));
            var w = Math.Min(cropLebar.Value, bitmapAsli.Width - x);
            var h = Math.Min(cropTinggi.Value, bitmapAsli.Height - y);
            bitmapDiproses = new SKBitmap(w, h);
            bitmapAsli.ExtractSubset(bitmapDiproses, new SKRectI(x, y, x + w, y + h));
        }
        else
        {
            bitmapDiproses = bitmapAsli.Copy();
        }

        using (bitmapDiproses)
        {
            var subFolderRelatif = profilBisnisId.ToString("N");
            var idUnik = Guid.NewGuid().ToString("N");
            var namaAmanAsli = $"{idUnik}{ekstensi}";
            var namaAmanThumb = $"{idUnik}_thumb.jpg";

            var relatifAsli = Path.Combine(subFolderRelatif, namaAmanAsli);
            var relatifThumb = Path.Combine(subFolderRelatif, namaAmanThumb);

            var pathPenuhAsli = _keamanan.PastikanPathAmanDiDalamDirektori(_opsi.DirektoriMediaAkar, relatifAsli);
            var pathPenuhThumb = _keamanan.PastikanPathAmanDiDalamDirektori(_opsi.DirektoriMediaAkar, relatifThumb);
            Directory.CreateDirectory(Path.GetDirectoryName(pathPenuhAsli)!);

            // Simpan versi bersih hasil proses (tanpa EXIF berbahaya) sebagai JPEG/PNG terstandar
            using var imgAsli = SKImage.FromBitmap(bitmapDiproses);
            var formatEncodeAsli = ekstensi == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
            using var dataAsli = imgAsli.Encode(formatEncodeAsli, 90);
            var bytesAsliBersih = dataAsli.ToArray();
            await File.WriteAllBytesAsync(pathPenuhAsli, bytesAsliBersih, cancellationToken);

            // Buat thumbnail persegi 256x256 berpusat
            using var bitmapThumb = BuatThumbnailTengah(bitmapDiproses, _opsi.UkuranThumbnail);
            using var imgThumb = SKImage.FromBitmap(bitmapThumb);
            using var dataThumb = imgThumb.Encode(SKEncodedImageFormat.Jpeg, 85);
            var bytesThumb = dataThumb.ToArray();
            await File.WriteAllBytesAsync(pathPenuhThumb, bytesThumb, cancellationToken);

            _cacheThumbnail[relatifThumb] = bytesThumb;

            await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
            var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == produkId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
                ?? throw new PengecualianDomain("PRODUK_TIDAK_DITEMUKAN", "Produk tidak ditemukan.");

            // Hapus berkas gambar lama milik produk jika ada di penyimpanan lokal
            HapusBerkasLokalJikaAda(produk.PathGambarUtama);
            HapusBerkasLokalJikaAda(produk.PathThumbnail);

            produk.PathGambarUtama = relatifAsli;
            produk.PathThumbnail = relatifThumb;

            var metadata = new MetadataGambarProduk
            {
                ProfilBisnisId = profilBisnisId,
                ProdukId = produkId,
                NamaFileAman = namaAmanAsli,
                PathRelatifAsli = relatifAsli,
                PathRelatifThumbnail = relatifThumb,
                TipeMime = mime,
                UkuranByte = bytesAsliBersih.LongLength,
                LebarPiksel = bitmapDiproses.Width,
                TinggiPiksel = bitmapDiproses.Height,
                HashSha256 = _keamanan.HitungHashSha256(bytesAsliBersih),
                InformasiLisensi = _keamanan.SanitasiTeksMasukan(informasiLisensi, 200)
            };
            db.MetadataGambarProduk.Add(metadata);
            await db.SaveChangesAsync(cancellationToken);
            return metadata;
        }
    }

    public async Task HapusGambarProdukAsync(Guid profilBisnisId, Guid produkId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == produkId && p.ProfilBisnisId == profilBisnisId, cancellationToken);
        if (produk is null) return;

        HapusBerkasLokalJikaAda(produk.PathGambarUtama);
        HapusBerkasLokalJikaAda(produk.PathThumbnail);
        if (!string.IsNullOrWhiteSpace(produk.PathThumbnail))
        {
            _cacheThumbnail.TryRemove(produk.PathThumbnail, out _);
        }

        produk.PathGambarUtama = null;
        produk.PathThumbnail = null;

        var metaLama = await db.MetadataGambarProduk.Where(m => m.ProfilBisnisId == profilBisnisId && m.ProdukId == produkId).ToListAsync(cancellationToken);
        if (metaLama.Count > 0) db.MetadataGambarProduk.RemoveRange(metaLama);

        await db.SaveChangesAsync(cancellationToken);
    }

    public byte[]? MuatThumbnailDenganCache(string? pathRelatifThumbnail)
    {
        if (string.IsNullOrWhiteSpace(pathRelatifThumbnail) || pathRelatifThumbnail.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (_cacheThumbnail.TryGetValue(pathRelatifThumbnail, out var tercache))
        {
            return tercache;
        }

        try
        {
            var pathAman = DapatkanPathLengkapAman(pathRelatifThumbnail);
            if (!File.Exists(pathAman)) return null;
            var bytes = File.ReadAllBytes(pathAman);
            if (_cacheThumbnail.Count > 256) _cacheThumbnail.Clear();
            _cacheThumbnail[pathRelatifThumbnail] = bytes;
            return bytes;
        }
        catch
        {
            return null;
        }
    }

    public string DapatkanPathLengkapAman(string pathRelatif)
        => _keamanan.PastikanPathAmanDiDalamDirektori(_opsi.DirektoriMediaAkar, pathRelatif);

    private void HapusBerkasLokalJikaAda(string? pathRelatif)
    {
        if (string.IsNullOrWhiteSpace(pathRelatif) || pathRelatif.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            var pathAman = _keamanan.PastikanPathAmanDiDalamDirektori(_opsi.DirektoriMediaAkar, pathRelatif);
            if (File.Exists(pathAman)) File.Delete(pathAman);
        }
        catch
        {
            // Abaikan kegagalan hapus path lama yang tidak valid
        }
    }

    private static (bool Sah, string Ekstensi, string Mime) ValidasiMagicBytes(byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return (true, ".jpg", "image/jpeg");

        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
            return (true, ".png", "image/png");

        if (data.Length >= 12 &&
            data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F' &&
            data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
            return (true, ".webp", "image/webp");

        return (false, string.Empty, string.Empty);
    }

    private static SKBitmap BuatThumbnailTengah(SKBitmap sumber, int sisiTarget)
    {
        var sisiPotong = Math.Min(sumber.Width, sumber.Height);
        var kiri = (sumber.Width - sisiPotong) / 2;
        var atas = (sumber.Height - sisiPotong) / 2;

        using var persegi = new SKBitmap(sisiPotong, sisiPotong);
        sumber.ExtractSubset(persegi, new SKRectI(kiri, atas, kiri + sisiPotong, atas + sisiPotong));
        return persegi.Resize(new SKImageInfo(sisiTarget, sisiTarget), SKFilterQuality.High);
    }
}
