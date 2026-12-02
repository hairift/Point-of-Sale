using CommunityToolkit.Mvvm.ComponentModel;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// Kelas dasar seluruh ViewModel desktop untuk mengelola status muat, kesalahan, dan status operasional UI secara konsisten.
/// </summary>
public abstract partial class ViewModelDasar : ObservableObject
{
    [ObservableProperty]
    private bool _sedangMemuat;

    [ObservableProperty]
    private string? _pesanKesalahan;

    [ObservableProperty]
    private string? _pesanStatus;

    public bool AdaKesalahan => !string.IsNullOrWhiteSpace(PesanKesalahan);
    public bool AdaStatus => !string.IsNullOrWhiteSpace(PesanStatus);

    partial void OnPesanKesalahanChanged(string? value) => OnPropertyChanged(nameof(AdaKesalahan));
    partial void OnPesanStatusChanged(string? value) => OnPropertyChanged(nameof(AdaStatus));

    protected async Task JalankanDenganAmanAsync(Func<Task> aksi, string? pesanSukses = null)
    {
        try
        {
            PesanKesalahan = null;
            SedangMemuat = true;
            await aksi();
            if (!string.IsNullOrWhiteSpace(pesanSukses))
            {
                PesanStatus = pesanSukses;
            }
        }
        catch (Exception ex)
        {
            PesanKesalahan = ex.Message;
        }
        finally
        {
            SedangMemuat = false;
        }
    }
}
