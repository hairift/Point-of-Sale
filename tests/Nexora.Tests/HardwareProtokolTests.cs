using Nexora.Hardware;
using Xunit;

namespace Nexora.Tests;

public sealed class HardwareProtokolTests
{
    [Fact]
    public void ProtokolEscPos_BangunMuatanStruk_HarusMemuatHeaderInitPotongDanLaci()
    {
        var bytes = ProtokolEscPos.BangunMuatanStruk("KOPI LATTE\nRp 34.000", potongKertas: true, bukaLaciKasir: true);
        Assert.True(bytes.Length > 20);
        Assert.Equal(0x1B, bytes[0]);
        Assert.Equal(0x40, bytes[1]);
        // Harus memuat perintah kick laci ESC p
        Assert.Contains(bytes, b => b == 0x70);
    }

    [Theory]
    [InlineData("ST,GS,+  1.250 kg", true, 1.25)]
    [InlineData("WT: 500 g", true, 0.5)]
    [InlineData("2.00 lb", true, 0.9072)]
    [InlineData("TIDAK_ADA_ANGKA", false, 0)]
    public void UraiDataTimbangan_BerbagaiFormatSerial_HarusAkurat(string masukan, bool validHarapan, double beratKgHarapan)
    {
        var (valid, beratKg, _) = PenguraiProtokolPerangkat.UraiDataTimbangan(masukan);
        Assert.Equal(validHarapan, valid);
        Assert.Equal((decimal)beratKgHarapan, beratKg);
    }

    [Fact]
    public void KlasifikasiMasukanPemindai_HarusMengenaliEanQrDanSku()
    {
        var ean = PenguraiProtokolPerangkat.KlasifikasiMasukanPemindai("8991001000011\r\n");
        Assert.True(ean.Valid);
        Assert.Equal("8991001000011", ean.KodeBersih);
        Assert.Equal("EAN/UPC-13", ean.TipeKode);

        var qr = PenguraiProtokolPerangkat.KlasifikasiMasukanPemindai("https://pay.local/qris/INV-001");
        Assert.True(qr.Valid);
        Assert.Equal("QR / 2D Data", qr.TipeKode);
    }
}
