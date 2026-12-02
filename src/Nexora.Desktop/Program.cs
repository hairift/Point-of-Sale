using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nexora.Desktop.ViewModels;
using Nexora.Infrastructure;
using Serilog;

namespace Nexora.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var direktoriLog = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NEXORA",
            "Log");
        Directory.CreateDirectory(direktoriLog);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(direktoriLog, "nexora-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
            .CreateLogger();

        try
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddSerilog(Log.Logger, dispose: true);
            builder.Services.TambahkanPlatformNexora();
            DaftarkanViewModelDesktop(builder.Services);

            var host = builder.Build();
            host.Start();
            App.HostAplikasi = host;

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "NEXORA berhenti akibat kesalahan fatal pada inisialisasi.");
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    public static void DaftarkanViewModelDesktop(IServiceCollection services)
    {
        services.AddSingleton<ViewModelKasirPos>();
        services.AddSingleton<ViewModelShiftDanKas>();
        services.AddSingleton<ViewModelInventoriDanPembelian>();
        services.AddSingleton<ViewModelKeuanganDanLaporan>();
        services.AddSingleton<ViewModelPelangganCrm>();
        services.AddSingleton<ViewModelRestoranDapur>();
        services.AddSingleton<ViewModelRadarAnomali>();
        services.AddSingleton<ViewModelHardwareCenter>();
        services.AddSingleton<ViewModelPengaturanDanBackup>();
        services.AddSingleton<ViewModelUtama>();
    }
}
