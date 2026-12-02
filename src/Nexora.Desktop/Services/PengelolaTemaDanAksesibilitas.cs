using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Nexora.Desktop.Services;

/// <summary>
/// Mengelola pergantian tema Terang/Gelap, Mode Kontras Tinggi, skala ukuran huruf, dan preferensi pengurangan animasi secara langsung.
/// </summary>
public static class PengelolaTemaDanAksesibilitas
{
    public static void Terapkan(bool modeGelap, bool kontrasTinggi, double skalaFont, bool kurangiAnimasi)
    {
        var app = Avalonia.Application.Current;
        if (app is null) return;

        var skala = Math.Clamp(skalaFont, 0.85, 1.45);
        app.Resources["FontKecil"] = Math.Round(12.0 * skala, 1);
        app.Resources["FontNormal"] = Math.Round(14.0 * skala, 1);
        app.Resources["FontSubjudul"] = Math.Round(16.0 * skala, 1);
        app.Resources["FontJudul"] = Math.Round(20.0 * skala, 1);
        app.Resources["FontBesar"] = Math.Round(26.0 * skala, 1);
        app.Resources["KetebalanBatas"] = new Thickness(kontrasTinggi ? 2 : 1);

        if (kontrasTinggi)
        {
            app.RequestedThemeVariant = ThemeVariant.Dark;
            SetBrush(app, "BrushLatarKanvas", "#000000");
            SetBrush(app, "BrushLatarPermukaan", "#0A0A0A");
            SetBrush(app, "BrushLatarSekunder", "#1A1A1A");
            SetBrush(app, "BrushLatarNavigasi", "#000000");
            SetBrush(app, "BrushTeksUtama", "#FFFFFF");
            SetBrush(app, "BrushTeksSekunder", "#F5F4F0");
            SetBrush(app, "BrushTeksNavigasi", "#FFFFFF");
            SetBrush(app, "BrushAksenUtama", "#FFD166");
            SetBrush(app, "BrushAksenTeks", "#FFD166");
            SetBrush(app, "BrushTeksDiAksen", "#000000");
            SetBrush(app, "BrushAksenHangat", "#FFD166");
            SetBrush(app, "BrushTeksDiHangat", "#000000");
            SetBrush(app, "BrushGarisBatas", "#FFFFFF");
            SetBrush(app, "BrushFokus", "#FFD166");
            SetBrush(app, "BrushSukses", "#6FD1A3");
            SetBrush(app, "BrushSuksesLatar", "#08291B");
            SetBrush(app, "BrushPeringatan", "#FFD166");
            SetBrush(app, "BrushPeringatanLatar", "#2E2100");
            SetBrush(app, "BrushBahaya", "#FF8A8A");
            SetBrush(app, "BrushBahayaLatar", "#360A0A");
            return;
        }

        if (modeGelap)
        {
            app.RequestedThemeVariant = ThemeVariant.Dark;
            SetBrush(app, "BrushLatarKanvas", "#111E28");
            SetBrush(app, "BrushLatarPermukaan", "#172B3A");
            SetBrush(app, "BrushLatarSekunder", "#1E3547");
            SetBrush(app, "BrushLatarNavigasi", "#0C161F");
            SetBrush(app, "BrushTeksUtama", "#F5F4F0");
            SetBrush(app, "BrushTeksSekunder", "#CBD5DC");
            SetBrush(app, "BrushTeksNavigasi", "#F5F4F0");
            SetBrush(app, "BrushAksenUtama", "#527C78");
            SetBrush(app, "BrushAksenTeks", "#86B5B0");
            SetBrush(app, "BrushTeksDiAksen", "#FFFFFF");
            SetBrush(app, "BrushAksenHangat", "#D8B98A");
            SetBrush(app, "BrushTeksDiHangat", "#172B3A");
            SetBrush(app, "BrushGarisBatas", "#344E63");
            SetBrush(app, "BrushFokus", "#D8B98A");
            SetBrush(app, "BrushSukses", "#6FD1A3");
            SetBrush(app, "BrushSuksesLatar", "#143528");
            SetBrush(app, "BrushPeringatan", "#E8B878");
            SetBrush(app, "BrushPeringatanLatar", "#382814");
            SetBrush(app, "BrushBahaya", "#F08A8B");
            SetBrush(app, "BrushBahayaLatar", "#3A181A");
        }
        else
        {
            app.RequestedThemeVariant = ThemeVariant.Light;
            SetBrush(app, "BrushLatarKanvas", "#F5F4F0");
            SetBrush(app, "BrushLatarPermukaan", "#FFFFFF");
            SetBrush(app, "BrushLatarSekunder", "#EAE8E1");
            SetBrush(app, "BrushLatarNavigasi", "#172B3A");
            SetBrush(app, "BrushTeksUtama", "#172B3A");
            SetBrush(app, "BrushTeksSekunder", "#425463");
            SetBrush(app, "BrushTeksNavigasi", "#F5F4F0");
            SetBrush(app, "BrushAksenUtama", "#527C78");
            SetBrush(app, "BrushAksenTeks", "#3B625E");
            SetBrush(app, "BrushTeksDiAksen", "#FFFFFF");
            SetBrush(app, "BrushAksenHangat", "#D8B98A");
            SetBrush(app, "BrushTeksDiHangat", "#172B3A");
            SetBrush(app, "BrushGarisBatas", "#CFCBC0");
            SetBrush(app, "BrushFokus", "#172B3A");
            SetBrush(app, "BrushSukses", "#1F6E4A");
            SetBrush(app, "BrushSuksesLatar", "#E3F2EA");
            SetBrush(app, "BrushPeringatan", "#8A4B08");
            SetBrush(app, "BrushPeringatanLatar", "#FBF1E1");
            SetBrush(app, "BrushBahaya", "#9E2A2B");
            SetBrush(app, "BrushBahayaLatar", "#FBEAEA");
        }
    }

    private static void SetBrush(Avalonia.Application app, string key, string hex)
    {
        var color = Color.Parse(hex);
        if (app.Resources.TryGetValue(key, out var existing) && existing is SolidColorBrush brush)
        {
            brush.Color = color;
        }
        else
        {
            app.Resources[key] = new SolidColorBrush(color);
        }
    }
}
