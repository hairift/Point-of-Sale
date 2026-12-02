using System.Globalization;
using System.IO.Ports;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Persistence;

namespace Nexora.Hardware;

/// <summary>
/// Pengurai keluaran timbangan digital serial dan pembacaan kode pemindai HID/QR/RFID.
/// </summary>
public static partial class PenguraiProtokolPerangkat
{
    [GeneratedRegex(@"[+-]?\s*(\d+(?:[.,]\d+)?)\s*(kg|g|gr|lb)?", RegexOptions.IgnoreCase)]
    private static partial Regex PolaBeratTimbangan();

    /// <summary>
    /// Mengurai bingkai teks dari timbangan serial (mis. 'ST,GS,+  1.250 kg') menjadi bobot dalam kilogram.
    /// </summary>
    public static (bool Valid, decimal BeratKg, string SatuanAsli) UraiDataTimbangan(string bingkaiMentah)
    {
        if (string.IsNullOrWhiteSpace(bingkaiMentah))
        {
            return (false, 0m, "");
        }

        var cocok = PolaBeratTimbangan().Match(bingkaiMentah);
        if (!cocok.Success)
        {
            return (false, 0m, "");
        }

        var angkaTeks = cocok.Groups[1].Value.Replace(',', '.');
        if (!decimal.TryParse(angkaTeks, NumberStyles.Number, CultureInfo.InvariantCulture, out var nilai))
        {
            return (false, 0m, "");
        }

        var satuan = cocok.Groups[2].Value.ToLowerInvariant();
        var dalamKg = satuan is "g" or "gr" ? nilai / 1000m
            : satuan == "lb" ? Math.Round(nilai * 0.45359237m, 4)
            : nilai;

        return (true, Math.Round(dalamKg, 4), string.IsNullOrWhiteSpace(satuan) ? "kg" : satuan);
    }

    /// <summary>
    /// Membersihkan dan memvalidasi masukan pemindai barcode/QR/RFID mode keyboard-wedge HID.
    /// </summary>
    public static (bool Valid, string KodeBersih, string TipeKode) KlasifikasiMasukanPemindai(string masukanMentah)
    {
        if (string.IsNullOrWhiteSpace(masukanMentah))
        {
            return (false, string.Empty, "Kosong");
        }

        var bersih = new string(masukanMentah.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (bersih.Length == 0)
        {
            return (false, string.Empty, "Kosong");
        }

        if (bersih.Length is 8 or 12 or 13 && bersih.All(char.IsDigit))
        {
            return (true, bersih, $"EAN/UPC-{bersih.Length}");
        }

        if (bersih.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            bersih.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            bersih.Contains('{') || bersih.Length > 24)
        {
            return (true, bersih, "QR / 2D Data");
        }

        if (bersih.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.'))
        {
            return (true, bersih, "Code128 / SKU / RFID");
        }

        return (true, bersih, "Teks Pemindai Umum");
    }
}

/// <summary>
/// Implementasi Pusat Integrasi Perangkat Keras POS dengan profil kompatibilitas eksplisit dan diagnosa nyata.
/// </summary>
public sealed class LayananHardware : ILayananHardware
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;

    private static readonly IReadOnlyList<ProfilKompatibilitasPerangkat> KatalogProfil =
    [
        new("ESC_POS_80_TCP", "Printer Termal 80mm ESC/POS (LAN / TCP 9100)", JenisPerangkatKeras.PrinterTermal80mm, "TCP/ESC-POS", "Mendukung printer jaringan port 9100 (Epson TM-T82/T88, Star, Xprinter).", "{\"lebarKarakter\":42,\"potongKertas\":true,\"portTcp\":9100}"),
        new("ESC_POS_80_SPOOLER", "Printer Termal 80mm ESC/POS (Windows Raw Spooler)", JenisPerangkatKeras.PrinterTermal80mm, "WinSpool/ESC-POS", "Mengirim byte ESC/POS mentah langsung melalui antrean printer Windows.", "{\"lebarKarakter\":42,\"potongKertas\":true}"),
        new("ESC_POS_58_SPOOLER", "Printer Termal 58mm ESC/POS (Windows/Serial)", JenisPerangkatKeras.PrinterTermal58mm, "WinSpool/Serial", "Printer struk 58mm lebar 32 karakter per baris.", "{\"lebarKarakter\":32,\"baudRate\":9600}"),
        new("DRAWER_PRINTER_RJ11", "Laci Kasir RJ-11 Terhubung Printer", JenisPerangkatKeras.LaciKasirPrinter, "ESC-POS-KICK", "Mengirim sinyal pulsa ESC p (pin 2/5) melalui printer struk utama.", "{\"pin\":0,\"t1\":25,\"t2\":250}"),
        new("DRAWER_SERIAL_COM", "Laci Kasir Port Serial (RS-232 / USB-to-COM)", JenisPerangkatKeras.LaciKasirSerial, "Serial/9600", "Membuka laci kasir langsung lewat port COM serial.", "{\"baudRate\":9600,\"parity\":\"None\"}"),
        new("DRAWER_USB_HID", "Laci Kasir USB Trigger Profile", JenisPerangkatKeras.LaciKasirUsb, "USB-Serial/VirtualCOM", "Membuka laci USB melalui antarmuka virtual COM atau printer terasosiasi.", "{\"baudRate\":9600}"),
        new("SCANNER_HID_WEDGE", "Pemindai Barcode / QR USB HID (Keyboard Wedge)", JenisPerangkatKeras.PemindaiBarcodeHid, "USB-HID", "Membaca masukan pemindai USB HID yang diakhiri karakter Enter/Tab.", "{\"akhiran\":\"Enter\",\"minPanjang\":3}"),
        new("SCANNER_QR_HID", "Pemindai QR 2D USB / Serial", JenisPerangkatKeras.PemindaiQr, "USB-HID/Serial", "Mendukung pembacaan kode QR struk, QRIS pelanggan, dan kode 2D.", "{\"akhiran\":\"Enter\"}"),
        new("SCANNER_SERIAL_RS232", "Pemindai Barcode Port Serial (RS-232)", JenisPerangkatKeras.PemindaiBarcodeSerial, "Serial/9600", "Membaca aliran data barcode dari port COM serial.", "{\"baudRate\":9600}"),
        new("SCALE_SERIAL_CAS", "Timbangan Digital Serial (CAS / Toledo RS-232)", JenisPerangkatKeras.TimbanganDigital, "Serial/9600", "Mengurai bingkai bobot kilogram/gram dari port serial RS-232.", "{\"baudRate\":9600,\"satuan\":\"kg\"}"),
        new("RFID_NFC_READER", "Pembaca Kartu RFID / NFC (PC/SC atau HID Emulation)", JenisPerangkatKeras.PembacaNfc, "HID/PC-SC", "Membaca UID kartu anggota atau otorisasi kasir berbasis RFID/NFC.", "{\"formatUid\":\"Hex\"}"),
        new("POLE_DISPLAY_ESC", "Layar Pelanggan / Pole Display 2x20 Serial", JenisPerangkatKeras.LayarTiang, "Serial/ESC-POS", "Menampilkan subtotal dan kembalian pada layar VFD/LCD 2x20 karakter.", "{\"baudRate\":9600,\"baris\":2,\"kolom\":20}"),
        new("LABEL_ZPL_TCP", "Printer Label Barcode (ZPL / TSPL)", JenisPerangkatKeras.PrinterLabel, "ZPL/TCP-Spooler", "Mencetak label harga dan barcode produk ukuran 50x30mm.", "{\"protokol\":\"ZPL\"}"),
        new("SECONDARY_DISPLAY", "Layar Sekunder Pelanggan (Monitor Kedua OS)", JenisPerangkatKeras.LayarSekunder, "Desktop-Display", "Menampilkan rincian keranjang dan total pembayaran di monitor pelanggan.", "{\"indeksLayar\":1}"),
        new("FINGERPRINT_WBF", "Pembaca Sidik Jari (Profil SDK Lokal / WBF)", JenisPerangkatKeras.PembacaSidikJari, "WBF/Serial-Profile", "Profil adaptor verifikasi sidik jari terpasang lokal (memerlukan driver vendor perangkat).", "{\"mode\":\"VerifikasiLokal\"}")
    ];

    public LayananHardware(IDbContextFactory<NexoraDbContext> pabrikDb, ILayananKeamanan keamanan, ILayananAudit audit)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
    }

    public IReadOnlyList<ProfilKompatibilitasPerangkat> AmbilDaftarProfilKompatibilitas() => KatalogProfil;

    public Task<IReadOnlyList<InfoPerangkatTerdeteksi>> TemukanPerangkatLokalAsync(CancellationToken cancellationToken = default)
    {
        var hasil = new List<InfoPerangkatTerdeteksi>();

        // 1. Enumerasi Port Serial / Virtual COM nyata di sistem operasi
        try
        {
            foreach (var port in SerialPort.GetPortNames().OrderBy(p => p))
            {
                hasil.Add(new InfoPerangkatTerdeteksi(
                    $"Port Serial ({port})",
                    JenisPerangkatKeras.PemindaiBarcodeSerial,
                    port,
                    "Serial/RS-232",
                    "OS SerialPort"));
            }
        }
        catch
        {
            // Abaikan jika platform membatasi akses serial port
        }

        // 2. Enumerasi Printer Windows Spooler nyata
        try
        {
            foreach (var printer in SpoolerRawWindows.DapatkanDaftarPrinterTerpasang())
            {
                var perkiraan = printer.Contains("58", StringComparison.OrdinalIgnoreCase)
                    ? JenisPerangkatKeras.PrinterTermal58mm
                    : printer.Contains("label", StringComparison.OrdinalIgnoreCase) || printer.Contains("zebra", StringComparison.OrdinalIgnoreCase) || printer.Contains("tsc", StringComparison.OrdinalIgnoreCase)
                        ? JenisPerangkatKeras.PrinterLabel
                        : JenisPerangkatKeras.PrinterTermal80mm;

                hasil.Add(new InfoPerangkatTerdeteksi(
                    printer,
                    perkiraan,
                    printer,
                    "WinSpool/RAW",
                    "Windows Print Spooler"));
            }
        }
        catch
        {
            // Abaikan jika spooler tidak tersedia
        }

        // 3. Profil Pemindai HID Keyboard-Wedge selalu siap dideteksi lewat buffer fokus input
        hasil.Add(new InfoPerangkatTerdeteksi(
            "Antarmuka Keyboard-Wedge USB HID (Terminal Aktif)",
            JenisPerangkatKeras.PemindaiBarcodeHid,
            "HID-KEYBOARD-WEDGE",
            "USB-HID",
            "Input Terminal"));

        return Task.FromResult<IReadOnlyList<InfoPerangkatTerdeteksi>>(hasil);
    }

    public async Task<IReadOnlyList<PerangkatKeras>> AmbilPerangkatTerdaftarAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.PerangkatKeras.AsNoTracking()
            .Where(p => p.ProfilBisnisId == profilBisnisId)
            .OrderByDescending(p => p.PerangkatUtama)
            .ThenBy(p => p.NamaPerangkat)
            .ToListAsync(cancellationToken);
    }

    public async Task<PerangkatKeras> SimpanPerangkatAsync(PerangkatKeras perangkat, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        perangkat.NamaPerangkat = _keamanan.SanitasiTeksMasukan(perangkat.NamaPerangkat, 120);
        perangkat.JalurKoneksi = _keamanan.SanitasiTeksMasukan(perangkat.JalurKoneksi, 180);
        perangkat.Protokol = _keamanan.SanitasiTeksMasukan(perangkat.Protokol, 60);

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var ada = await db.PerangkatKeras.FirstOrDefaultAsync(p => p.Id == perangkat.Id && p.ProfilBisnisId == perangkat.ProfilBisnisId, cancellationToken);
        if (ada is null)
        {
            perangkat.StatusKoneksi = string.IsNullOrWhiteSpace(perangkat.JalurKoneksi)
                ? StatusKoneksiPerangkat.BelumDikonfigurasi
                : StatusKoneksiPerangkat.Siap;
            db.PerangkatKeras.Add(perangkat);
        }
        else
        {
            ada.NamaPerangkat = perangkat.NamaPerangkat;
            ada.JenisPerangkat = perangkat.JenisPerangkat;
            ada.ProfilKompatibilitas = perangkat.ProfilKompatibilitas;
            ada.JalurKoneksi = perangkat.JalurKoneksi;
            ada.Protokol = perangkat.Protokol;
            ada.PengaturanJson = perangkat.PengaturanJson;
            ada.PerangkatUtama = perangkat.PerangkatUtama;
            ada.StatusKoneksi = string.IsNullOrWhiteSpace(perangkat.JalurKoneksi)
                ? StatusKoneksiPerangkat.BelumDikonfigurasi
                : StatusKoneksiPerangkat.Siap;
        }
        await db.SaveChangesAsync(cancellationToken);

        await CatatLogInternalAsync(db, perangkat.ProfilBisnisId, perangkat.Id, "SIMPAN_KONFIGURASI", true, $"Menyimpan konfigurasi '{perangkat.NamaPerangkat}' ({perangkat.JalurKoneksi}).", cancellationToken);
        await _audit.CatatAsync(perangkat.ProfilBisnisId, pelaksanaId, "Teknisi/Admin", "KONFIGURASI_HARDWARE", nameof(PerangkatKeras), perangkat.Id.ToString(), $"Menyimpan perangkat '{perangkat.NamaPerangkat}'.", null, true, cancellationToken);

        return perangkat;
    }

    public async Task HapusPerangkatAsync(Guid profilBisnisId, Guid perangkatId, Guid pelaksanaId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var p = await db.PerangkatKeras.FirstOrDefaultAsync(x => x.Id == perangkatId && x.ProfilBisnisId == profilBisnisId, cancellationToken);
        if (p is not null)
        {
            db.PerangkatKeras.Remove(p);
            await db.SaveChangesAsync(cancellationToken);
            await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Admin", "HAPUS_HARDWARE", nameof(PerangkatKeras), perangkatId.ToString(), $"Menghapus perangkat '{p.NamaPerangkat}'.", null, true, cancellationToken);
        }
    }

    public async Task<HasilUjiPerangkat> UjiKoneksiDanCetakStrukAsync(
        Guid profilBisnisId,
        Guid perangkatId,
        string teksUji,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var perangkat = await db.PerangkatKeras.FirstOrDefaultAsync(p => p.Id == perangkatId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PERANGKAT_TIDAK_DITEMUKAN", "Perangkat keras tidak ditemukan.");

        var muatan = perangkat.JenisPerangkat == JenisPerangkatKeras.PrinterLabel
            ? ProtokolEscPos.BangunLabelZpl("UJI LABEL NEXORA", "NX-TEST-001", "Rp 25.000")
            : ProtokolEscPos.BangunMuatanStruk(teksUji);

        var (ok, pesan) = await KirimKeJalurPerangkatAsync(perangkat, muatan, cancellationToken);
        perangkat.StatusKoneksi = ok ? StatusKoneksiPerangkat.Terhubung : StatusKoneksiPerangkat.Kesalahan;
        perangkat.TerakhirDiperiksaUtc = DateTimeOffset.UtcNow;
        perangkat.PesanStatusTerakhir = pesan;

        await CatatLogInternalAsync(db, profilBisnisId, perangkat.Id, "UJI_CETAK", ok, pesan, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return new HasilUjiPerangkat(ok, pesan, null, DateTimeOffset.UtcNow);
    }

    public async Task<HasilUjiPerangkat> BukaLaciKasirAsync(
        Guid profilBisnisId,
        Guid? perangkatId,
        string alasan,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        PerangkatKeras? perangkat = null;
        if (perangkatId.HasValue)
        {
            perangkat = await db.PerangkatKeras.FirstOrDefaultAsync(p => p.Id == perangkatId.Value && p.ProfilBisnisId == profilBisnisId, cancellationToken);
        }
        perangkat ??= await db.PerangkatKeras.FirstOrDefaultAsync(
            p => p.ProfilBisnisId == profilBisnisId &&
                 (p.JenisPerangkat == JenisPerangkatKeras.LaciKasirPrinter ||
                  p.JenisPerangkat == JenisPerangkatKeras.LaciKasirSerial ||
                  p.JenisPerangkat == JenisPerangkatKeras.LaciKasirUsb ||
                  p.JenisPerangkat == JenisPerangkatKeras.PrinterTermal80mm ||
                  p.JenisPerangkat == JenisPerangkatKeras.PrinterTermal58mm),
            cancellationToken);

        if (perangkat is null)
        {
            const string pesanBelumAda = "Belum ada perangkat laci kasir atau printer termal terkonfigurasi untuk mengirim sinyal ESC p.";
            await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Kasir", "BUKA_LACI_PERANGKAT", nameof(PerangkatKeras), "-", $"{pesanBelumAda} Alasan: {alasan}", null, false, cancellationToken);
            return new HasilUjiPerangkat(false, pesanBelumAda, null, DateTimeOffset.UtcNow);
        }

        var pulsa = ProtokolEscPos.PerintahBukaLaciKasir();
        var (ok, pesan) = await KirimKeJalurPerangkatAsync(perangkat, pulsa, cancellationToken);
        perangkat.StatusKoneksi = ok ? StatusKoneksiPerangkat.Terhubung : StatusKoneksiPerangkat.Kesalahan;
        perangkat.TerakhirDiperiksaUtc = DateTimeOffset.UtcNow;
        perangkat.PesanStatusTerakhir = pesan;

        await CatatLogInternalAsync(db, profilBisnisId, perangkat.Id, "BUKA_LACI", ok, $"{pesan} (Alasan: {alasan})", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(profilBisnisId, pelaksanaId, "Kasir", "BUKA_LACI_PERANGKAT", nameof(PerangkatKeras), perangkat.Id.ToString(), $"{pesan} Alasan: {alasan}", null, ok, cancellationToken);

        return new HasilUjiPerangkat(ok, pesan, null, DateTimeOffset.UtcNow);
    }

    public async Task<HasilUjiPerangkat> UjiPemindaiBarcodeAsync(
        Guid profilBisnisId,
        Guid perangkatId,
        string contohScan,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var perangkat = await db.PerangkatKeras.FirstOrDefaultAsync(p => p.Id == perangkatId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PERANGKAT_TIDAK_DITEMUKAN", "Perangkat pemindai tidak ditemukan.");

        var (valid, kodeBersih, tipe) = PenguraiProtokolPerangkat.KlasifikasiMasukanPemindai(contohScan);
        var pesan = valid
            ? $"Pemindai '{perangkat.NamaPerangkat}' menerima masukan sah [{tipe}]: {kodeBersih}."
            : "Belum ada data pindaian sah. Arahkan kursor ke kotak uji dan pindai barcode/QR fisik.";

        perangkat.StatusKoneksi = valid ? StatusKoneksiPerangkat.Terhubung : StatusKoneksiPerangkat.Siap;
        perangkat.TerakhirDiperiksaUtc = DateTimeOffset.UtcNow;
        perangkat.PesanStatusTerakhir = pesan;

        await CatatLogInternalAsync(db, profilBisnisId, perangkat.Id, "UJI_PEMINDAI", valid, pesan, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return new HasilUjiPerangkat(valid, pesan, kodeBersih, DateTimeOffset.UtcNow);
    }

    public async Task<HasilUjiPerangkat> BacaTimbanganDigitalAsync(
        Guid profilBisnisId,
        Guid perangkatId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var perangkat = await db.PerangkatKeras.FirstOrDefaultAsync(p => p.Id == perangkatId && p.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PERANGKAT_TIDAK_DITEMUKAN", "Perangkat timbangan tidak ditemukan.");

        if (string.IsNullOrWhiteSpace(perangkat.JalurKoneksi))
        {
            return new HasilUjiPerangkat(false, "Port COM serial timbangan belum diisi pada konfigurasi perangkat.");
        }

        try
        {
            using var port = new SerialPort(perangkat.JalurKoneksi.Trim(), 9600, Parity.None, 8, StopBits.One)
            {
                ReadTimeout = 1500,
                WriteTimeout = 1500
            };
            port.Open();
            var baris = port.ReadLine();
            var (valid, beratKg, _) = PenguraiProtokolPerangkat.UraiDataTimbangan(baris);
            var pesan = valid
                ? $"Bobot terbaca dari {perangkat.JalurKoneksi}: {beratKg:N3} kg."
                : $"Data mentah diterima dari {perangkat.JalurKoneksi} namun format tidak dikenali: '{baris}'.";
            perangkat.StatusKoneksi = valid ? StatusKoneksiPerangkat.Terhubung : StatusKoneksiPerangkat.Kesalahan;
            perangkat.TerakhirDiperiksaUtc = DateTimeOffset.UtcNow;
            perangkat.PesanStatusTerakhir = pesan;
            await CatatLogInternalAsync(db, profilBisnisId, perangkat.Id, "BACA_TIMBANGAN", valid, pesan, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return new HasilUjiPerangkat(valid, pesan, valid ? beratKg.ToString("0.000", CultureInfo.InvariantCulture) : null, DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
            var pesan = $"Gagal membaca timbangan pada '{perangkat.JalurKoneksi}': {ex.Message}";
            perangkat.StatusKoneksi = StatusKoneksiPerangkat.Kesalahan;
            perangkat.TerakhirDiperiksaUtc = DateTimeOffset.UtcNow;
            perangkat.PesanStatusTerakhir = pesan;
            await CatatLogInternalAsync(db, profilBisnisId, perangkat.Id, "BACA_TIMBANGAN", false, pesan, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return new HasilUjiPerangkat(false, pesan, null, DateTimeOffset.UtcNow);
        }
    }

    public async Task<IReadOnlyList<LogPerangkatKeras>> AmbilLogPerangkatAsync(Guid profilBisnisId, int batas = 100, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.LogPerangkatKeras.AsNoTracking()
            .Where(l => l.ProfilBisnisId == profilBisnisId)
            .OrderByDescending(l => l.DicatatPadaUtc)
            .Take(Math.Clamp(batas, 1, 500))
            .ToListAsync(cancellationToken);
    }

    private static async Task<(bool Ok, string Pesan)> KirimKeJalurPerangkatAsync(
        PerangkatKeras perangkat,
        byte[] muatan,
        CancellationToken cancellationToken)
    {
        var jalur = perangkat.JalurKoneksi.Trim();
        if (string.IsNullOrWhiteSpace(jalur))
        {
            return (false, "Jalur koneksi perangkat belum diisi (isi IP:Port, COMx, atau nama printer Windows).");
        }

        // 1. Jalur jaringan TCP (mis. 192.168.1.50:9100)
        if (jalur.Contains(':'))
        {
            var bagian = jalur.Split(':', 2);
            if (int.TryParse(bagian[1], out var portTcp))
            {
                try
                {
                    using var tcp = new TcpClient();
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    cts.CancelAfter(TimeSpan.FromSeconds(3));
                    await tcp.ConnectAsync(bagian[0], portTcp, cts.Token);
                    await using var stream = tcp.GetStream();
                    await stream.WriteAsync(muatan, cts.Token);
                    await stream.FlushAsync(cts.Token);
                    return (true, $"Berhasil mengirim {muatan.Length} byte ESC/POS ke {jalur}.");
                }
                catch (Exception ex)
                {
                    return (false, $"Koneksi TCP ke '{jalur}' gagal: {ex.Message}");
                }
            }
        }

        // 2. Jalur port serial COM / /dev/tty*
        if (jalur.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || jalur.StartsWith("/dev/", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using var port = new SerialPort(jalur, 9600, Parity.None, 8, StopBits.One)
                {
                    WriteTimeout = 2000
                };
                port.Open();
                port.Write(muatan, 0, muatan.Length);
                return (true, $"Berhasil mengirim {muatan.Length} byte ke port serial '{jalur}'.");
            }
            catch (Exception ex)
            {
                return (false, $"Gagal mengirim data ke port serial '{jalur}': {ex.Message}");
            }
        }

        // 3. Jalur spooler printer Windows atau berkas keluaran uji lokal
        if (jalur.StartsWith("FILE:", StringComparison.OrdinalIgnoreCase))
        {
            var pathFile = jalur[5..].Trim();
            var folder = Path.GetDirectoryName(Path.GetFullPath(pathFile));
            if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(pathFile, muatan, cancellationToken);
            return (true, $"Muatan ESC/POS ({muatan.Length} byte) disimpan ke berkas diagnostik '{pathFile}'.");
        }

        return SpoolerRawWindows.KirimByteMentah(jalur, muatan);
    }

    private static async Task CatatLogInternalAsync(
        NexoraDbContext db,
        Guid profilBisnisId,
        Guid perangkatId,
        string aksi,
        bool berhasil,
        string pesan,
        CancellationToken cancellationToken)
    {
        db.LogPerangkatKeras.Add(new LogPerangkatKeras
        {
            ProfilBisnisId = profilBisnisId,
            PerangkatKerasId = perangkatId,
            Aksi = aksi,
            Berhasil = berhasil,
            Pesan = pesan,
            DicatatPadaUtc = DateTimeOffset.UtcNow
        });
        await Task.CompletedTask;
    }
}
