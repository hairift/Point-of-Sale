using System.Text.Json;
using Nexora.Domain.Enum;

namespace Nexora.Infrastructure;

/// <summary>
/// Preferensi antarmuka dan terminal lokal yang tersimpan luring di direktori konfigurasi aplikasi.
/// </summary>
public sealed class KonfigurasiTerminalLokal
{
    public Guid? ProfilBisnisAktifId { get; set; }
    public bool ModeGelap { get; set; }
    public bool ModeKontrasTinggi { get; set; }
    public bool KurangiAnimasi { get; set; }
    public double SkalaFont { get; set; } = 1.0;
    public JenisLayananOrder JenisLayananDefault { get; set; } = JenisLayananOrder.BawaPulang;
    public List<string> DaftarTerminalLanKds { get; set; } = new();
    public string PintasanCariProduk { get; set; } = "F2";
    public string PintasanBayar { get; set; } = "F4";
    public string PintasanParkir { get; set; } = "F8";
    public string PintasanBukaLaci { get; set; } = "F9";
}

/// <summary>
/// Pengelola pembacaan dan penyimpanan berkas konfigurasi JSON lokal secara atomik.
/// </summary>
public sealed class PengelolaKonfigurasiLokal
{
    private readonly string _pathBerkas;
    private static readonly JsonSerializerOptions OpsiJson = new() { WriteIndented = true };

    public PengelolaKonfigurasiLokal(string? pathBerkas = null)
    {
        _pathBerkas = pathBerkas ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NEXORA",
            "Konfigurasi",
            "terminal_lokal.json");
    }

    public KonfigurasiTerminalLokal Muat()
    {
        try
        {
            if (!File.Exists(_pathBerkas))
            {
                return new KonfigurasiTerminalLokal();
            }
            var json = File.ReadAllText(_pathBerkas);
            return JsonSerializer.Deserialize<KonfigurasiTerminalLokal>(json, OpsiJson) ?? new KonfigurasiTerminalLokal();
        }
        catch
        {
            return new KonfigurasiTerminalLokal();
        }
    }

    public void Simpan(KonfigurasiTerminalLokal konfigurasi)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(_pathBerkas));
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        var sementara = _pathBerkas + ".tmp";
        File.WriteAllText(sementara, JsonSerializer.Serialize(konfigurasi, OpsiJson));
        File.Move(sementara, _pathBerkas, overwrite: true);
    }
}
