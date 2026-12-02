using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Nexora.Application.Kontrak;
using Nexora.Desktop.Services;
using Nexora.Domain.Entitas;
using Nexora.Infrastructure;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// Halaman utama yang tersedia pada rel navigasi NEXORA.
/// </summary>
public enum HalamanNavigasi
{
    KasirPos = 0,
    ShiftDanKas = 1,
    InventoriDanPembelian = 2,
    KeuanganDanLaporan = 3,
    PelangganCrm = 4,
    RestoranDanDapur = 5,
    RadarAnomali = 6,
    HardwareCenter = 7,
    PengaturanDanBackup = 8
}

/// <summary>
/// Koordinator cangkang aplikasi utama: sesi autentikasi PIN, pengalihan bisnis, tema, pintasan keyboard, dan navigasi antar modul.
/// </summary>
public sealed partial class ViewModelUtama : ViewModelDasar
{
    private readonly IServiceProvider _sp;
    private readonly ILayananProfilBisnis _profilService;
    private readonly ILayananKasir _kasirService;
    private readonly PengelolaKonfigurasiLokal _pengelolaKonfig;

    [ObservableProperty] private bool _sudahSiap = false;
    [ObservableProperty] private bool _terkunciAtauBelumMasuk = true;
    [ObservableProperty] private string _kodePenggunaLogin = "OWNER01";
    [ObservableProperty] private string _pinLogin = string.Empty;

    [ObservableProperty] private ProfilBisnis? _profilBisnisAktif;
    [ObservableProperty] private PenggunaKasir? _penggunaAktif;
    [ObservableProperty] private ShiftKasir? _shiftAktif;
    [ObservableProperty] private HalamanNavigasi _halamanAktif = HalamanNavigasi.KasirPos;
    [ObservableProperty] private object? _kontenAktif;
    [ObservableProperty] private bool _navigasiDiperkecil;

    public ViewModelKasirPos Pos { get; }
    public ViewModelShiftDanKas ShiftKas { get; }
    public ViewModelInventoriDanPembelian Inventori { get; }
    public ViewModelKeuanganDanLaporan Keuangan { get; }
    public ViewModelPelangganCrm Pelanggan { get; }
    public ViewModelRestoranDapur Restoran { get; }
    public ViewModelRadarAnomali Radar { get; }
    public ViewModelHardwareCenter Hardware { get; }
    public ViewModelPengaturanDanBackup Pengaturan { get; }

    public ObservableCollection<ProfilBisnis> DaftarProfilBisnis { get; } = new();

    public string NamaBisnisHeader => ProfilBisnisAktif?.NamaBisnis ?? "NEXORA POS";
    public string StatusShiftHeader => ShiftAktif is not null
        ? $"Shift Terbuka: {ShiftAktif.KodeShift} ({ShiftAktif.KasDiharapkan:N0})"
        : "Shift Belum Dibuka";
    public string InfoPenggunaHeader => PenggunaAktif is not null
        ? $"{PenggunaAktif.NamaLengkap} ({PenggunaAktif.Peran})"
        : "Terkunci";
    public string LabelTemaToggle => Pengaturan.ModeGelap ? "Tema Terang" : "Tema Gelap";
    public bool DiKasirPos => HalamanAktif == HalamanNavigasi.KasirPos;
    public bool DiShiftKas => HalamanAktif == HalamanNavigasi.ShiftDanKas;
    public bool DiRestoranDapur => HalamanAktif == HalamanNavigasi.RestoranDanDapur;
    public bool DiInventori => HalamanAktif == HalamanNavigasi.InventoriDanPembelian;
    public bool DiKeuangan => HalamanAktif == HalamanNavigasi.KeuanganDanLaporan;
    public bool DiPelanggan => HalamanAktif == HalamanNavigasi.PelangganCrm;
    public bool DiRadar => HalamanAktif == HalamanNavigasi.RadarAnomali;
    public bool DiHardware => HalamanAktif == HalamanNavigasi.HardwareCenter;
    public bool DiPengaturan => HalamanAktif == HalamanNavigasi.PengaturanDanBackup;

    partial void OnHalamanAktifChanged(HalamanNavigasi value)
    {
        OnPropertyChanged(nameof(DiKasirPos));
        OnPropertyChanged(nameof(DiShiftKas));
        OnPropertyChanged(nameof(DiRestoranDapur));
        OnPropertyChanged(nameof(DiInventori));
        OnPropertyChanged(nameof(DiKeuangan));
        OnPropertyChanged(nameof(DiPelanggan));
        OnPropertyChanged(nameof(DiRadar));
        OnPropertyChanged(nameof(DiHardware));
        OnPropertyChanged(nameof(DiPengaturan));
    }

    public ViewModelUtama(
        IServiceProvider sp,
        ILayananProfilBisnis profilService,
        ILayananKasir kasirService,
        PengelolaKonfigurasiLokal pengelolaKonfig,
        ViewModelKasirPos pos,
        ViewModelShiftDanKas shiftKas,
        ViewModelInventoriDanPembelian inventori,
        ViewModelKeuanganDanLaporan keuangan,
        ViewModelPelangganCrm pelanggan,
        ViewModelRestoranDapur restoran,
        ViewModelRadarAnomali radar,
        ViewModelHardwareCenter hardware,
        ViewModelPengaturanDanBackup pengaturan)
    {
        _sp = sp;
        _profilService = profilService;
        _kasirService = kasirService;
        _pengelolaKonfig = pengelolaKonfig;

        Pos = pos;
        ShiftKas = shiftKas;
        Inventori = inventori;
        Keuangan = keuangan;
        Pelanggan = pelanggan;
        Restoran = restoran;
        Radar = radar;
        Hardware = hardware;
        Pengaturan = pengaturan;

        KontenAktif = Pos;

        ShiftKas.ShiftBerubah += async (_, _) => await SegarkanStatusShiftAsync();
        Pengaturan.ProfilBisnisBerubah += async (_, profilBaru) => await GantiProfilBisnisAktifAsync(profilBaru);
    }

    public async Task InisialisasiAplikasiAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            await PendaftaranLayananNexora.InisialisasiBasisDataDanProfilAwalAsync(_sp, muatKatalogContohJikaKosong: true);

            DaftarProfilBisnis.Clear();
            foreach (var p in await _profilService.AmbilSemuaProfilAsync())
                DaftarProfilBisnis.Add(p);

            var konfig = _pengelolaKonfig.Muat();
            ProfilBisnisAktif = DaftarProfilBisnis.FirstOrDefault(p => p.Id == konfig.ProfilBisnisAktifId)
                ?? DaftarProfilBisnis.FirstOrDefault();

            OnPropertyChanged(nameof(NamaBisnisHeader));
            SudahSiap = true;
        });
    }

    /// <summary>
    /// Mengotentikasi kasir secara lokal (dipakai baik melalui layar kunci PIN maupun pengujian terintegrasi).
    /// </summary>
    [RelayCommand]
    public async Task MasukDenganPinAsync()
    {
        if (ProfilBisnisAktif is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var hasil = await _kasirService.AutentikasiPinAsync(ProfilBisnisAktif.Id, KodePenggunaLogin, PinLogin);
            if (!hasil.Berhasil || hasil.Pengguna is null)
            {
                throw new InvalidOperationException(hasil.Pesan);
            }

            PenggunaAktif = hasil.Pengguna;
            PinLogin = string.Empty;
            TerkunciAtauBelumMasuk = false;
            OnPropertyChanged(nameof(InfoPenggunaHeader));

            await SegarkanStatusShiftAsync();
            await MuatUlangHalamanAktifAsync();
        });
    }

    [RelayCommand]
    public void KunciTerminal()
    {
        PenggunaAktif = null;
        TerkunciAtauBelumMasuk = true;
        PinLogin = string.Empty;
        OnPropertyChanged(nameof(InfoPenggunaHeader));
    }

    [RelayCommand]
    public void ToggleTemaGelap()
    {
        Pengaturan.ModeGelap = !Pengaturan.ModeGelap;
        OnPropertyChanged(nameof(LabelTemaToggle));
    }

    [RelayCommand]
    public void ToggleNavigasiSamping() => NavigasiDiperkecil = !NavigasiDiperkecil;

    [RelayCommand]
    public async Task NavigasiKeAsync(HalamanNavigasi halaman)
    {
        HalamanAktif = halaman;
        KontenAktif = halaman switch
        {
            HalamanNavigasi.KasirPos => Pos,
            HalamanNavigasi.ShiftDanKas => ShiftKas,
            HalamanNavigasi.InventoriDanPembelian => Inventori,
            HalamanNavigasi.KeuanganDanLaporan => Keuangan,
            HalamanNavigasi.PelangganCrm => Pelanggan,
            HalamanNavigasi.RestoranDanDapur => Restoran,
            HalamanNavigasi.RadarAnomali => Radar,
            HalamanNavigasi.HardwareCenter => Hardware,
            HalamanNavigasi.PengaturanDanBackup => Pengaturan,
            _ => Pos
        };

        await MuatUlangHalamanAktifAsync();
    }

    public async Task GantiProfilBisnisAktifAsync(ProfilBisnis profilBaru)
    {
        ProfilBisnisAktif = await _profilService.AmbilProfilDenganModulAsync(profilBaru.Id) ?? profilBaru;
        DaftarProfilBisnis.Clear();
        foreach (var p in await _profilService.AmbilSemuaProfilAsync())
            DaftarProfilBisnis.Add(p);

        OnPropertyChanged(nameof(NamaBisnisHeader));
        await SegarkanStatusShiftAsync();
        await MuatUlangHalamanAktifAsync();
    }

    private async Task SegarkanStatusShiftAsync()
    {
        if (ProfilBisnisAktif is null) return;
        ShiftAktif = await _kasirService.AmbilShiftTerbukaAsync(ProfilBisnisAktif.Id);
        OnPropertyChanged(nameof(StatusShiftHeader));
    }

    private async Task MuatUlangHalamanAktifAsync()
    {
        if (ProfilBisnisAktif is null || PenggunaAktif is null) return;

        var pid = ProfilBisnisAktif.Id;
        var uid = PenggunaAktif.Id;

        switch (HalamanAktif)
        {
            case HalamanNavigasi.KasirPos:
                await Pos.MuatKonteksAsync(pid, uid, ShiftAktif?.Id);
                break;
            case HalamanNavigasi.ShiftDanKas:
                await ShiftKas.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.InventoriDanPembelian:
                await Inventori.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.KeuanganDanLaporan:
                await Keuangan.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.PelangganCrm:
                await Pelanggan.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.RestoranDanDapur:
                await Restoran.MuatAsync(pid);
                break;
            case HalamanNavigasi.RadarAnomali:
                await Radar.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.HardwareCenter:
                await Hardware.MuatAsync(pid, uid);
                break;
            case HalamanNavigasi.PengaturanDanBackup:
                await Pengaturan.MuatAsync(pid, uid);
                break;
        }
    }
}
