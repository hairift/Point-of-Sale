using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Security;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel operasional kasir: sesi shift, kas masuk/keluar/drop, buka laci manual, rekonsiliasi, dan manajemen akun kasir.
/// </summary>
public sealed partial class ViewModelShiftDanKas : ViewModelDasar
{
    private readonly ILayananKasir _kasir;
    private readonly ILayananHardware _hardware;
    private readonly ILayananAudit _audit;

    private Guid _profilBisnisId;
    private Guid _penggunaAktifId;

    [ObservableProperty] private ShiftKasir? _shiftAktif;
    [ObservableProperty] private decimal _kasAwalInput = 500_000m;
    [ObservableProperty] private decimal _kasAktualTutupInput;
    [ObservableProperty] private string _catatanTutupShift = string.Empty;

    [ObservableProperty] private string _jenisAktivitasKas = "KasMasuk";
    [ObservableProperty] private decimal _nominalAktivitasKas;
    [ObservableProperty] private string _alasanAktivitasKas = string.Empty;
    [ObservableProperty] private string _pinOtorisator = string.Empty;

    // Form pengguna baru / sunting pengguna
    [ObservableProperty] private string _namaPenggunaBaru = string.Empty;
    [ObservableProperty] private string _kodePenggunaBaru = string.Empty;
    [ObservableProperty] private PeranPengguna _peranPenggunaBaru = PeranPengguna.Kasir;
    [ObservableProperty] private string _pinPenggunaBaru = string.Empty;

    public ObservableCollection<ShiftKasir> RiwayatShift { get; } = new();
    public ObservableCollection<AktivitasKas> AktivitasShiftAktif { get; } = new();
    public ObservableCollection<PenggunaKasir> DaftarPengguna { get; } = new();

    public IReadOnlyList<string> PilihanAktivitasKas { get; } = ["KasMasuk", "KasKeluar", "SetorTunai", "SetorBrankas", "BukaLaciManual"];
    public IReadOnlyList<PeranPengguna> DaftarPeran { get; } = Enum.GetValues<PeranPengguna>();

    public bool ShiftSedangTerbuka => ShiftAktif is not null;
    public event EventHandler? ShiftBerubah;

    public ViewModelShiftDanKas(ILayananKasir kasir, ILayananHardware hardware, ILayananAudit audit)
    {
        _kasir = kasir;
        _hardware = hardware;
        _audit = audit;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid penggunaAktifId)
    {
        _profilBisnisId = profilBisnisId;
        _penggunaAktifId = penggunaAktifId;

        await JalankanDenganAmanAsync(async () =>
        {
            ShiftAktif = await _kasir.AmbilShiftTerbukaAsync(_profilBisnisId);
            OnPropertyChanged(nameof(ShiftSedangTerbuka));

            AktivitasShiftAktif.Clear();
            if (ShiftAktif is not null)
            {
                KasAktualTutupInput = ShiftAktif.KasDiharapkan;
                foreach (var a in await _kasir.AmbilAktivitasShiftAsync(_profilBisnisId, ShiftAktif.Id))
                    AktivitasShiftAktif.Add(a);
            }

            RiwayatShift.Clear();
            foreach (var s in await _kasir.AmbilRiwayatShiftAsync(_profilBisnisId))
                RiwayatShift.Add(s);

            DaftarPengguna.Clear();
            foreach (var u in await _kasir.AmbilDaftarPenggunaAsync(_profilBisnisId))
                DaftarPengguna.Add(u);
        });
    }

    [RelayCommand]
    public async Task BukaShiftBaruAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            await _kasir.BukaShiftAsync(_profilBisnisId, _penggunaAktifId, KasAwalInput);
            await MuatAsync(_profilBisnisId, _penggunaAktifId);
            ShiftBerubah?.Invoke(this, EventArgs.Empty);
        }, "Shift kasir berhasil dibuka.");
    }

    [RelayCommand]
    public async Task CatatAktivitasKasDanLaciAsync()
    {
        if (ShiftAktif is null)
        {
            PesanKesalahan = "Buka shift terlebih dahulu sebelum mencatat aktivitas kas.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            await _kasir.CatatAktivitasKasAsync(
                _profilBisnisId,
                ShiftAktif.Id,
                _penggunaAktifId,
                JenisAktivitasKas,
                NominalAktivitasKas,
                AlasanAktivitasKas,
                string.IsNullOrWhiteSpace(PinOtorisator) ? null : PinOtorisator);

            if (JenisAktivitasKas == "BukaLaciManual")
            {
                await _hardware.BukaLaciKasirAsync(_profilBisnisId, null, AlasanAktivitasKas, _penggunaAktifId);
            }

            NominalAktivitasKas = 0m;
            AlasanAktivitasKas = string.Empty;
            PinOtorisator = string.Empty;
            await MuatAsync(_profilBisnisId, _penggunaAktifId);
            ShiftBerubah?.Invoke(this, EventArgs.Empty);
        }, "Aktivitas kas laci tercatat dan diaudit.");
    }

    [RelayCommand]
    public async Task TutupShiftAktifAsync()
    {
        if (ShiftAktif is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var ditutup = await _kasir.TutupShiftAsync(_profilBisnisId, ShiftAktif.Id, _penggunaAktifId, KasAktualTutupInput, CatatanTutupShift);
            CatatanTutupShift = string.Empty;
            await MuatAsync(_profilBisnisId, _penggunaAktifId);
            ShiftBerubah?.Invoke(this, EventArgs.Empty);
            PesanStatus = $"Shift {ditutup.KodeShift} ditutup. Selisih kas: {ditutup.SelisihKas:N0}.";
        });
    }

    [RelayCommand]
    public async Task TambahPenggunaBaruAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            await _kasir.SimpanPenggunaAsync(new PermintaanSimpanPengguna(
                null,
                _profilBisnisId,
                NamaPenggunaBaru,
                KodePenggunaBaru,
                PeranPenggunaBaru,
                PetaHakAksesPeran.AmbilHakAksesBaku(PeranPenggunaBaru),
                PinPenggunaBaru,
                true), _penggunaAktifId);

            NamaPenggunaBaru = string.Empty;
            KodePenggunaBaru = string.Empty;
            PinPenggunaBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _penggunaAktifId);
        }, "Akun kasir/staf baru berhasil disimpan dengan hashing PIN PBKDF2-SHA512.");
    }
}
