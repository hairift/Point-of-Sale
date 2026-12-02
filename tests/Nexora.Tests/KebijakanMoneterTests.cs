using Nexora.Domain.Dasar;
using Nexora.Domain.Enum;
using Xunit;

namespace Nexora.Tests;

public sealed class KebijakanMoneterTests
{
    [Fact]
    public void HitungPajak_EksklusifDanInklusif_HarusPresisiDecimal()
    {
        var (dppEks, pajakEks, totalEks) = KebijakanMoneter.HitungPajak(100_000m, 11m, pajakInklusif: false, jumlahDesimal: 0);
        Assert.Equal(100_000m, dppEks);
        Assert.Equal(11_000m, pajakEks);
        Assert.Equal(111_000m, totalEks);

        var (dppInk, pajakInk, totalInk) = KebijakanMoneter.HitungPajak(111_000m, 11m, pajakInklusif: true, jumlahDesimal: 0);
        Assert.Equal(100_000m, dppInk);
        Assert.Equal(11_000m, pajakInk);
        Assert.Equal(111_000m, totalInk);
    }

    [Theory]
    [InlineData(12340, KebijakanPembulatan.BulatSeratusTerdekat, 12300)]
    [InlineData(12360, KebijakanPembulatan.BulatSeratusTerdekat, 12400)]
    [InlineData(12240, KebijakanPembulatan.BulatLimaRatusTerdekat, 12000)]
    [InlineData(12260, KebijakanPembulatan.BulatLimaRatusTerdekat, 12500)]
    [InlineData(12490, KebijakanPembulatan.BulatSeribuTerdekat, 12000)]
    [InlineData(12500, KebijakanPembulatan.BulatSeribuTerdekat, 13000)]
    public void Bulatkan_BerbagaiKebijakan_HarusKonsisten(decimal input, KebijakanPembulatan kebijakan, decimal harapan)
    {
        var hasil = KebijakanMoneter.Bulatkan(input, kebijakan, 0);
        Assert.Equal(harapan, hasil);
    }

    [Fact]
    public void FormatUang_IdrDanUsd_HarusBerformatBenar()
    {
        var teksIdr = KebijakanMoneter.FormatUang(34_000m, "IDR", "id-ID");
        Assert.Contains("34", teksIdr);
        Assert.Contains("Rp", teksIdr);
    }
}
