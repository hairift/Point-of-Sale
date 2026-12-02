using System.Globalization;
using Nexora.Domain.Enum;

namespace Nexora.Domain.Dasar;

/// <summary>
/// Kebijakan perhitungan moneter berbasis tipe decimal untuk mencegah galat pembulatan floating-point.
/// </summary>
public static class KebijakanMoneter
{
    /// <summary>
    /// Membulatkan nilai uang sesuai kebijakan pembulatan bisnis yang aktif.
    /// </summary>
    public static decimal Bulatkan(decimal nilai, KebijakanPembulatan kebijakan, int jumlahDesimal = 0)
    {
        return kebijakan switch
        {
            KebijakanPembulatan.StandarDesimal => Math.Round(nilai, Math.Clamp(jumlahDesimal, 0, 4), MidpointRounding.AwayFromZero),
            KebijakanPembulatan.BulatSeratusTerdekat => Math.Round(nilai / 100m, 0, MidpointRounding.AwayFromZero) * 100m,
            KebijakanPembulatan.BulatLimaRatusTerdekat => Math.Round(nilai / 500m, 0, MidpointRounding.AwayFromZero) * 500m,
            KebijakanPembulatan.BulatSeribuTerdekat => Math.Round(nilai / 1000m, 0, MidpointRounding.AwayFromZero) * 1000m,
            _ => Math.Round(nilai, 2, MidpointRounding.AwayFromZero)
        };
    }

    /// <summary>
    /// Menghitung rincian pajak (inklusif atau eksklusif) secara presisi berbasis decimal.
    /// </summary>
    public static (decimal DasarPengenaan, decimal NominalPajak, decimal TotalSetelahPajak) HitungPajak(
        decimal jumlahKenaPajak,
        decimal persentasePajak,
        bool pajakInklusif,
        int jumlahDesimal = 0)
    {
        if (jumlahKenaPajak <= 0m || persentasePajak <= 0m)
        {
            var bersih = Math.Round(Math.Max(0m, jumlahKenaPajak), Math.Clamp(jumlahDesimal, 0, 4), MidpointRounding.AwayFromZero);
            return (bersih, 0m, bersih);
        }

        var tarif = persentasePajak / 100m;
        if (pajakInklusif)
        {
            var dpp = Math.Round(jumlahKenaPajak / (1m + tarif), Math.Clamp(jumlahDesimal, 0, 4), MidpointRounding.AwayFromZero);
            var pajak = Math.Round(jumlahKenaPajak - dpp, Math.Clamp(jumlahDesimal, 0, 4), MidpointRounding.AwayFromZero);
            return (dpp, pajak, dpp + pajak);
        }

        var nominalPajak = Math.Round(jumlahKenaPajak * tarif, Math.Clamp(jumlahDesimal, 0, 4), MidpointRounding.AwayFromZero);
        return (jumlahKenaPajak, nominalPajak, jumlahKenaPajak + nominalPajak);
    }

    /// <summary>
    /// Memformat nilai moneter sesuai kode mata uang dan budaya lokal profil bisnis.
    /// </summary>
    public static string FormatUang(decimal nilai, string kodeMataUang = "IDR", string kodeLokal = "id-ID")
    {
        try
        {
            var budaya = (CultureInfo)CultureInfo.GetCultureInfo(kodeLokal).Clone();
            if (string.Equals(kodeMataUang, "IDR", StringComparison.OrdinalIgnoreCase))
            {
                budaya.NumberFormat.CurrencySymbol = "Rp ";
                budaya.NumberFormat.CurrencyDecimalDigits = 0;
            }
            return nilai.ToString("C", budaya);
        }
        catch
        {
            return $"{kodeMataUang} {nilai:N2}";
        }
    }
}
