using Avalonia.Controls;
using Avalonia.Input;
using Nexora.Desktop.ViewModels;

namespace Nexora.Desktop.Views;

/// <summary>
/// Jendela utama NEXORA (hanya merutekan pintasan keyboard ke ViewModel, tanpa logika bisnis di code-behind).
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        KeyDown += TanganiPintasanKeyboard;
    }

    private void TanganiPintasanKeyboard(object? sender, KeyEventArgs e)
    {
        if (DataContext is not ViewModelUtama vm || vm.TerkunciAtauBelumMasuk) return;

        if (e.Key == Key.L && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            vm.KunciTerminalCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            _ = vm.NavigasiKeCommand.ExecuteAsync(HalamanNavigasi.KasirPos);
            e.Handled = true;
        }
        else if (e.Key == Key.F4 && vm.HalamanAktif == HalamanNavigasi.KasirPos)
        {
            _ = vm.Pos.SelesaikanCheckoutCommand.ExecuteAsync(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F8 && vm.HalamanAktif == HalamanNavigasi.KasirPos)
        {
            _ = vm.Pos.ParkirTransaksiAktifCommand.ExecuteAsync(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F9)
        {
            _ = vm.Hardware.UjiBukaLaciCommand.ExecuteAsync(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.Pos.TutupPreviewStrukCommand.Execute(null);
            vm.Pos.BatalPilihVarianCommand.Execute(null);
        }
    }
}
