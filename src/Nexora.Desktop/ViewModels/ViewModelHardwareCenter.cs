using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel Pusat Integrasi Perangkat Keras: deteksi lokal, profil kompatibilitas eksplisit, uji cetak/laci/pemindai/timbangan, dan log perangkat.
/// </summary>
public sealed partial class ViewModelHardwareCenter : ViewModelDasar
{
    private readonly ILayananHardware _hardware;
    private Guid _profilBisnisId;
    private Guid _pelaksanaId;

    [ObservableProperty] private ProfilKompatibilitasPerangkat? _profilKompatibilitasDipilih;
    [ObservableProperty] private PerangkatKeras? _perangkatTerpilih;
    [ObservableProperty] private string _namaPerangkatInput = string.Empty;
    [ObservableProperty] private string _jalurKoneksiInput = string.Empty;
    [ObservableProperty] private bool _jadikanUtama = true;
    [ObservableProperty] private string _masukanUjiBarcode = string.Empty;
    [ObservableProperty] private string _hasilDiagnostikTerakhir = "Belum ada uji perangkat dijalankan.";

    public IReadOnlyList<ProfilKompatibilitasPerangkat> KatalogProfil { get; }
    public ObservableCollection<InfoPerangkatTerdeteksi> PerangkatTerdeteksi { get; } = new();
    public ObservableCollection<PerangkatKeras> PerangkatTerdaftar { get; } = new();
    public ObservableCollection<LogPerangkatKeras> LogPerangkat { get; } = new();

    public ViewModelHardwareCenter(ILayananHardware hardware)
    {
        _hardware = hardware;
        KatalogProfil = _hardware.AmbilDaftarProfilKompatibilitas();
        ProfilKompatibilitasDipilih = KatalogProfil.FirstOrDefault();
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _profilBisnisId = profilBisnisId;
        _pelaksanaId = pelaksanaId;

        await JalankanDenganAmanAsync(async () =>
        {
            PerangkatTerdaftar.Clear();
            foreach (var p in await _hardware.AmbilPerangkatTerdaftarAsync(_profilBisnisId)) PerangkatTerdaftar.Add(p);

            LogPerangkat.Clear();
            foreach (var l in await _hardware.AmbilLogPerangkatAsync(_profilBisnisId)) LogPerangkat.Add(l);
        });
    }

    partial void OnProfilKompatibilitasDipilihChanged(ProfilKompatibilitasPerangkat? value)
    {
        if (value is not null && string.IsNullOrWhiteSpace(NamaPerangkatInput))
        {
            NamaPerangkatInput = value.NamaProfil;
        }
    }

    [RelayCommand]
    public async Task PindaiPerangkatLokalAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            PerangkatTerdeteksi.Clear();
            foreach (var d in await _hardware.TemukanPerangkatLokalAsync())
                PerangkatTerdeteksi.Add(d);
            HasilDiagnostikTerakhir = $"Ditemukan {PerangkatTerdeteksi.Count} antarmuka perangkat lokal dari OS.";
        });
    }

    [RelayCommand]
    public void PilihHasilDeteksiKeForm(InfoPerangkatTerdeteksi? info)
    {
        if (info is null) return;
        NamaPerangkatInput = info.NamaTampil;
        JalurKoneksiInput = info.JalurKoneksi;
        ProfilKompatibilitasDipilih = KatalogProfil.FirstOrDefault(k => k.JenisPerangkat == info.PerkiraanJenis) ?? ProfilKompatibilitasDipilih;
    }

    [RelayCommand]
    public async Task SimpanPerangkatAsync()
    {
        if (ProfilKompatibilitasDipilih is null || string.IsNullOrWhiteSpace(NamaPerangkatInput)) return;

        await JalankanDenganAmanAsync(async () =>
        {
            await _hardware.SimpanPerangkatAsync(new PerangkatKeras
            {
                ProfilBisnisId = _profilBisnisId,
                NamaPerangkat = NamaPerangkatInput,
                JenisPerangkat = ProfilKompatibilitasDipilih.JenisPerangkat,
                ProfilKompatibilitas = ProfilKompatibilitasDipilih.KodeProfil,
                JalurKoneksi = JalurKoneksiInput,
                Protokol = ProfilKompatibilitasDipilih.ProtokolKomunikasi,
                PengaturanJson = ProfilKompatibilitasDipilih.PengaturanDefaultJson,
                PerangkatUtama = JadikanUtama
            }, _pelaksanaId);
            NamaPerangkatInput = string.Empty;
            JalurKoneksiInput = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Perangkat keras berhasil disimpan ke profil bisnis.");
    }

    [RelayCommand]
    public async Task UjiCetakStrukAsync()
    {
        if (PerangkatTerpilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _hardware.UjiKoneksiDanCetakStrukAsync(
                _profilBisnisId,
                PerangkatTerpilih.Id,
                $"=== UJI CETAK NEXORA POS ===\nPerangkat: {PerangkatTerpilih.NamaPerangkat}\nWaktu: {DateTime.Now:dd/MM/yyyy HH:mm:ss}\nStatus: Koneksi & ESC/POS OK");
            HasilDiagnostikTerakhir = res.Pesan;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        });
    }

    [RelayCommand]
    public async Task UjiBukaLaciAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _hardware.BukaLaciKasirAsync(_profilBisnisId, PerangkatTerpilih?.Id, "Uji diagnostik Pusat Perangkat Keras", _pelaksanaId);
            HasilDiagnostikTerakhir = res.Pesan;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        });
    }

    [RelayCommand]
    public async Task UjiPemindaiBarcodeAsync()
    {
        if (PerangkatTerpilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _hardware.UjiPemindaiBarcodeAsync(_profilBisnisId, PerangkatTerpilih.Id, MasukanUjiBarcode);
            HasilDiagnostikTerakhir = res.Pesan;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        });
    }

    [RelayCommand]
    public async Task UjiTimbanganSerialAsync()
    {
        if (PerangkatTerpilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _hardware.BacaTimbanganDigitalAsync(_profilBisnisId, PerangkatTerpilih.Id);
            HasilDiagnostikTerakhir = res.Pesan;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        });
    }
}
