using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nexora.Desktop.Services;
using Nexora.Desktop.ViewModels;
using Nexora.Desktop.Views;
using Nexora.Infrastructure;

namespace Nexora.Desktop;

/// <summary>
/// Titik masuk aplikasi Avalonia UI yang mengelola siklus hidup DI container dan pemuatan tema.
/// </summary>
public partial class App : Avalonia.Application
{
    public static IHost? HostAplikasi { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && HostAplikasi is not null)
        {
            var pengelolaKonfig = HostAplikasi.Services.GetRequiredService<PengelolaKonfigurasiLokal>();
            var konfig = pengelolaKonfig.Muat();
            PengelolaTemaDanAksesibilitas.Terapkan(konfig.ModeGelap, konfig.ModeKontrasTinggi, konfig.SkalaFont, konfig.KurangiAnimasi);

            var vmUtama = HostAplikasi.Services.GetRequiredService<ViewModelUtama>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = vmUtama
            };

            _ = vmUtama.InisialisasiAplikasiAsync();

            desktop.Exit += async (_, _) =>
            {
                await HostAplikasi.StopAsync();
                HostAplikasi.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
