using PdfSharp.Fonts;

namespace Nexora.Reporting;

/// <summary>
/// Penyelesai font lintas-platform untuk PDFsharp 6 agar rendering laporan dan struk PDF tidak bergantung pada GDI+.
/// </summary>
public sealed class ResolverFontPdfNexora : IFontResolver
{
    private static readonly Lazy<byte[]> FontReguler = new(() => MuatFontDariSistem(
        ["segoeui.ttf", "arial.ttf", "LiberationSans-Regular.ttf", "DejaVuSans.ttf"]));

    private static readonly Lazy<byte[]> FontTebal = new(() => MuatFontDariSistem(
        ["segoeuib.ttf", "arialbd.ttf", "LiberationSans-Bold.ttf", "DejaVuSans-Bold.ttf"]));

    private static readonly Lazy<byte[]> FontMono = new(() => MuatFontDariSistem(
        ["consola.ttf", "cour.ttf", "LiberationMono-Regular.ttf", "DejaVuSansMono.ttf"]));

    public static void PastikanTerdaftar()
    {
        if (GlobalFontSettings.FontResolver is null)
        {
            GlobalFontSettings.FontResolver = new ResolverFontPdfNexora();
        }
    }

    public byte[]? GetFont(string faceName) => faceName switch
    {
        "NexoraSans#Bold" => FontTebal.Value,
        "NexoraMono#Regular" => FontMono.Value,
        _ => FontReguler.Value
    };

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        if (familyName.Contains("Mono", StringComparison.OrdinalIgnoreCase) ||
            familyName.Contains("Consolas", StringComparison.OrdinalIgnoreCase))
        {
            return new FontResolverInfo("NexoraMono#Regular");
        }

        return new FontResolverInfo(isBold ? "NexoraSans#Bold" : "NexoraSans#Regular");
    }

    private static byte[] MuatFontDariSistem(string[] kandidatNamaFile)
    {
        var daftarDirektori = new List<string>();
        var dirWin = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (!string.IsNullOrWhiteSpace(dirWin)) daftarDirektori.Add(dirWin);
        daftarDirektori.Add("/usr/share/fonts/truetype/dejavu");
        daftarDirektori.Add("/usr/share/fonts/truetype/liberation");
        daftarDirektori.Add("/System/Library/Fonts/Supplemental");

        foreach (var dir in daftarDirektori)
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var nama in kandidatNamaFile)
            {
                var path = Path.Combine(dir, nama);
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
            }
        }

        throw new InvalidOperationException("Tidak ditemukan font TrueType sistem yang valid untuk generator PDF.");
    }
}
