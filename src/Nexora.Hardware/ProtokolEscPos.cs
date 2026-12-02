using System.Text;

namespace Nexora.Hardware;

/// <summary>
/// Pembangun paket biner standar ESC/POS untuk printer termal 58mm/80mm, laci kasir RJ-11, dan layar tiang pelanggan.
/// </summary>
public static class ProtokolEscPos
{
    public static readonly byte[] Inisialisasi = [0x1B, 0x40]; // ESC @
    public static readonly byte[] RataKiri = [0x1B, 0x61, 0x00]; // ESC a 0
    public static readonly byte[] RataTengah = [0x1B, 0x61, 0x01]; // ESC a 1
    public static readonly byte[] RataKanan = [0x1B, 0x61, 0x02]; // ESC a 2
    public static readonly byte[] TebalAktif = [0x1B, 0x45, 0x01]; // ESC E 1
    public static readonly byte[] TebalNonaktif = [0x1B, 0x45, 0x00]; // ESC E 0
    public static readonly byte[] PotongKertasSebagian = [0x1D, 0x56, 0x42, 0x10]; // GS V B 16

    /// <summary>
    /// Perintah pulsa pembuka laci kasir pin-2 atau pin-5 (ESC p m t1 t2).
    /// </summary>
    public static byte[] PerintahBukaLaciKasir(byte pin = 0x00, byte durasiOnMs = 0x19, byte durasiOffMs = 0xFA)
        => [0x1B, 0x70, pin, durasiOnMs, durasiOffMs];

    /// <summary>
    /// Mengemas teks struk UTF-8/ASCII menjadi stream ESC/POS siap kirim beserta inisialisasi dan pemotongan kertas.
    /// </summary>
    public static byte[] BangunMuatanStruk(string teksStruk, bool potongKertas = true, bool bukaLaciKasir = false)
    {
        using var ms = new MemoryStream();
        ms.Write(Inisialisasi);
        ms.Write(RataKiri);
        var baris = teksStruk.Replace("\r\n", "\n").Split('\n');
        foreach (var b in baris)
        {
            var bytesBaris = Encoding.UTF8.GetBytes(b);
            ms.Write(bytesBaris);
            ms.WriteByte(0x0A);
        }
        ms.Write(new byte[] { 0x0A, 0x0A, 0x0A });
        if (potongKertas)
        {
            ms.Write(PotongKertasSebagian);
        }
        if (bukaLaciKasir)
        {
            ms.Write(PerintahBukaLaciKasir());
        }
        return ms.ToArray();
    }

    /// <summary>
    /// Membangun perintah label ZPL dasar untuk printer label produk dan rak.
    /// </summary>
    public static byte[] BangunLabelZpl(string namaProduk, string sku, string hargaTampil)
    {
        var zpl = $"^XA\n^FO25,20^A0N,28,28^FD{BersihkanZpl(namaProduk)}^FS\n^FO25,58^BY2^BCN,55,Y,N,N^FD{BersihkanZpl(sku)}^FS\n^FO25,138^A0N,30,30^FD{BersihkanZpl(hargaTampil)}^FS\n^XZ\n";
        return Encoding.ASCII.GetBytes(zpl);
    }

    /// <summary>
    /// Memformat teks 2 baris x 20 karakter untuk layar tiang pelanggan (Pole Display).
    /// </summary>
    public static byte[] BangunLayarPelanggan2x20(string barisAtas, string barisBawah)
    {
        var b1 = (barisAtas ?? string.Empty).PadRight(20)[..20];
        var b2 = (barisBawah ?? string.Empty).PadRight(20)[..20];
        using var ms = new MemoryStream();
        ms.WriteByte(0x0C); // Clear display
        ms.Write(Encoding.ASCII.GetBytes(b1 + b2));
        return ms.ToArray();
    }

    private static string BersihkanZpl(string teks)
        => teks.Replace("^", " ").Replace("~", " ");
}
