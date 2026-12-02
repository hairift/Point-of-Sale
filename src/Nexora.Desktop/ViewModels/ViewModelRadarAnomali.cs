using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel Radar Anomali Kasir (sistem pendukung keputusan) dan penampil jejak audit permanen.
/// </summary>
public sealed partial class ViewModelRadarAnomali : ViewModelDasar
{
    private readonly ILayananRadarAnomali _radar;
    private readonly ILayananKasir _kasir;
    private readonly ILayananAudit _audit;

    private Guid _profilBisnisId;
    private Guid _pelaksanaId;

    [ObservableProperty] private PeringatanAnomali? _peringatanTerpilih;
    [ObservableProperty] private string _catatanInvestigasiInput = string.Empty;
    [ObservableProperty] private PenggunaKasir? _kasirLinimasaDipilih;
    [ObservableProperty] private string _statusIntegritasAudit = "Pilih catatan log untuk verifikasi integritas SHA-256.";

    public ObservableCollection<PeringatanAnomali> DaftarPeringatan { get; } = new();
    public ObservableCollection<AturanDeteksiFraud> DaftarAturan { get; } = new();
    public ObservableCollection<PenggunaKasir> DaftarKasir { get; } = new();
    public ObservableCollection<ItemLinimasaKasir> LinimasaKasir { get; } = new();
    public ObservableCollection<LogAudit> DaftarLogAudit { get; } = new();

    public ViewModelRadarAnomali(ILayananRadarAnomali radar, ILayananKasir kasir, ILayananAudit audit)
    {
        _radar = radar;
        _kasir = kasir;
        _audit = audit;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _profilBisnisId = profilBisnisId;
        _pelaksanaId = pelaksanaId;

        await JalankanDenganAmanAsync(async () =>
        {
            DaftarAturan.Clear();
            foreach (var a in await _radar.AmbilAturanDeteksiAsync(_profilBisnisId)) DaftarAturan.Add(a);

            DaftarPeringatan.Clear();
            foreach (var p in await _radar.AmbilDaftarPeringatanAsync(_profilBisnisId)) DaftarPeringatan.Add(p);

            DaftarKasir.Clear();
            foreach (var u in await _kasir.AmbilDaftarPenggunaAsync(_profilBisnisId)) DaftarKasir.Add(u);
            KasirLinimasaDipilih ??= DaftarKasir.FirstOrDefault();

            DaftarLogAudit.Clear();
            foreach (var l in await _audit.AmbilTerbaruAsync(_profilBisnisId, 120)) DaftarLogAudit.Add(l);
        });
    }

    partial void OnKasirLinimasaDipilihChanged(PenggunaKasir? value)
    {
        if (value is not null) _ = MuatLinimasaAsync(value.Id);
    }

    private async Task MuatLinimasaAsync(Guid kasirId)
    {
        LinimasaKasir.Clear();
        foreach (var item in await _radar.AmbilLinimasaAktivitasKasirAsync(_profilBisnisId, kasirId))
            LinimasaKasir.Add(item);
    }

    [RelayCommand]
    public async Task JalankanPemindaianSekarangAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var hasil = await _radar.JalankanPemindaianAnomaliAsync(_profilBisnisId);
            DaftarPeringatan.Clear();
            foreach (var p in hasil) DaftarPeringatan.Add(p);
        }, "Pemindaian radar anomali selesai berdasarkan bukti transaksi dan log lokal.");
    }

    [RelayCommand]
    public async Task TandaiInvestigasiTerkonfirmasiAsync()
    {
        if (PeringatanTerpilih is null) return;
        await PerbaruiStatusInvestigasiAsync(StatusInvestigasiAnomali.Terkonfirmasi);
    }

    [RelayCommand]
    public async Task TandaiPositifPalsuAsync()
    {
        if (PeringatanTerpilih is null) return;
        await PerbaruiStatusInvestigasiAsync(StatusInvestigasiAnomali.PositifPalsu);
    }

    private async Task PerbaruiStatusInvestigasiAsync(StatusInvestigasiAnomali statusBaru)
    {
        if (PeringatanTerpilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _radar.PerbaruiInvestigasiAsync(
                _profilBisnisId,
                PeringatanTerpilih.Id,
                statusBaru,
                string.IsNullOrWhiteSpace(CatatanInvestigasiInput) ? $"Diperbarui ke {statusBaru}" : CatatanInvestigasiInput,
                _pelaksanaId);
            CatatanInvestigasiInput = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, $"Status peringatan diperbarui menjadi {statusBaru}. Catatan audit tetap tersimpan permanen.");
    }

    [RelayCommand]
    public async Task SimpanPerubahanAturanAsync(AturanDeteksiFraud? aturan)
    {
        if (aturan is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _radar.SimpanAturanDeteksiAsync(aturan, _pelaksanaId);
        }, $"Ambang batas aturan '{aturan.NamaAturan}' diperbarui.");
    }

    [RelayCommand]
    public async Task VerifikasiIntegritasAuditAsync(LogAudit? log)
    {
        if (log is null) return;
        var sah = await _audit.VerifikasiIntegritasLogAsync(log.Id);
        StatusIntegritasAudit = sah
            ? $"Hash SHA-256 valid untuk log {log.KategoriAksi} ({log.Id:N}). Tidak ada manipulasi terdeteksi."
            : $"PERINGATAN: Hash integritas log {log.Id:N} tidak cocok!";
    }
}
