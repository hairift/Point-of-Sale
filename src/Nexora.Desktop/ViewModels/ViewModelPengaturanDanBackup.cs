using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Desktop.Services;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Infrastructure;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel pengaturan profil multi-bisnis, modul industri, aksesibilitas, integritas SQLCipher, dan backup/restore terenkripsi.
/// </summary>
public sealed partial class ViewModelPengaturanDanBackup : ViewModelDasar
{
    private readonly ILayananProfilBisnis _profilService;
    private readonly ILayananBackupRestore _backup;
    private readonly PengelolaKonfigurasiLokal _pengelolaKonfig;

    private Guid _pelaksanaId;

    [ObservableProperty] private ProfilBisnis? _profilAktif;
    [ObservableProperty] private KonfigurasiModulBisnis? _modulAktif;

    // Form buat profil bisnis baru
    [ObservableProperty] private string _namaBisnisBaru = string.Empty;
    [ObservableProperty] private JenisIndustri _industriBaru = JenisIndustri.Ritel;
    [ObservableProperty] private string _alamatBisnisBaru = string.Empty;
    [ObservableProperty] private string _teleponBisnisBaru = string.Empty;
    [ObservableProperty] private bool _muatKatalogContohBaru = true;

    // Aksesibilitas & Tampilan
    [ObservableProperty] private bool _modeGelap;
    [ObservableProperty] private bool _modeKontrasTinggi;
    [ObservableProperty] private bool _kurangiAnimasi;
    [ObservableProperty] private double _skalaFont = 1.0;

    // Backup & Restore terenkripsi
    [ObservableProperty] private string _pathFileBackup = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "NEXORA-Cadangan",
        $"nexora_{DateTime.Now:yyyyMMdd}.nxbackup");
    [ObservableProperty] private string _kataSandiBackup = string.Empty;
    [ObservableProperty] private string _hasilIntegritasTeks = "Belum diperiksa.";

    public ObservableCollection<ProfilBisnis> DaftarProfil { get; } = new();
    public IReadOnlyList<JenisIndustri> DaftarJenisIndustri { get; } = Enum.GetValues<JenisIndustri>();
    public IReadOnlyList<KebijakanHargaPokok> DaftarMetodeHpp { get; } = Enum.GetValues<KebijakanHargaPokok>();
    public IReadOnlyList<KebijakanPembulatan> DaftarKebijakanBulat { get; } = Enum.GetValues<KebijakanPembulatan>();
    public IReadOnlyList<double> PilihanSkalaFont { get; } = [0.90, 1.00, 1.15, 1.30];

    public event EventHandler<ProfilBisnis>? ProfilBisnisBerubah;

    public ViewModelPengaturanDanBackup(
        ILayananProfilBisnis profilService,
        ILayananBackupRestore backup,
        PengelolaKonfigurasiLokal pengelolaKonfig)
    {
        _profilService = profilService;
        _backup = backup;
        _pengelolaKonfig = pengelolaKonfig;

        var konfig = _pengelolaKonfig.Muat();
        _modeGelap = konfig.ModeGelap;
        _modeKontrasTinggi = konfig.ModeKontrasTinggi;
        _kurangiAnimasi = konfig.KurangiAnimasi;
        _skalaFont = konfig.SkalaFont;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _pelaksanaId = pelaksanaId;
        await JalankanDenganAmanAsync(async () =>
        {
            DaftarProfil.Clear();
            foreach (var p in await _profilService.AmbilSemuaProfilAsync())
                DaftarProfil.Add(p);

            ProfilAktif = await _profilService.AmbilProfilDenganModulAsync(profilBisnisId);
            ModulAktif = ProfilAktif?.KonfigurasiModul;
        });
    }

    partial void OnModeGelapChanged(bool value) => TerapkanDanSimpanPreferensi();
    partial void OnModeKontrasTinggiChanged(bool value) => TerapkanDanSimpanPreferensi();
    partial void OnKurangiAnimasiChanged(bool value) => TerapkanDanSimpanPreferensi();
    partial void OnSkalaFontChanged(double value) => TerapkanDanSimpanPreferensi();

    private void TerapkanDanSimpanPreferensi()
    {
        PengelolaTemaDanAksesibilitas.Terapkan(ModeGelap, ModeKontrasTinggi, SkalaFont, KurangiAnimasi);
        var konfig = _pengelolaKonfig.Muat();
        konfig.ModeGelap = ModeGelap;
        konfig.ModeKontrasTinggi = ModeKontrasTinggi;
        konfig.KurangiAnimasi = KurangiAnimasi;
        konfig.SkalaFont = SkalaFont;
        konfig.ProfilBisnisAktifId = ProfilAktif?.Id;
        _pengelolaKonfig.Simpan(konfig);
    }

    [RelayCommand]
    public async Task SimpanPengaturanBisnisAktifAsync()
    {
        if (ProfilAktif is null || ModulAktif is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _profilService.PerbaruiPengaturanBisnisAsync(ProfilAktif, ModulAktif, _pelaksanaId);
            ProfilBisnisBerubah?.Invoke(this, ProfilAktif);
        }, "Pengaturan bisnis dan modul industri diperbarui.");
    }

    [RelayCommand]
    public async Task BuatProfilBisnisBaruAsync()
    {
        if (string.IsNullOrWhiteSpace(NamaBisnisBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var profilBaru = await _profilService.BuatProfilDariTemplatAsync(
                NamaBisnisBaru,
                IndustriBaru,
                AlamatBisnisBaru,
                TeleponBisnisBaru,
                MuatKatalogContohBaru);

            NamaBisnisBaru = string.Empty;
            AlamatBisnisBaru = string.Empty;
            TeleponBisnisBaru = string.Empty;
            await MuatAsync(profilBaru.Id, _pelaksanaId);
            ProfilBisnisBerubah?.Invoke(this, profilBaru);
        }, "Profil bisnis terisolasi baru berhasil dibuat dan diaktifkan.");
    }

    [RelayCommand]
    public void GantiProfilAktif(ProfilBisnis? target)
    {
        if (target is null) return;
        ProfilAktif = target;
        ModulAktif = target.KonfigurasiModul;
        var konfig = _pengelolaKonfig.Muat();
        konfig.ProfilBisnisAktifId = target.Id;
        _pengelolaKonfig.Simpan(konfig);
        ProfilBisnisBerubah?.Invoke(this, target);
    }

    [RelayCommand]
    public async Task BuatBackupTerenkripsiAsync()
    {
        if (ProfilAktif is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _backup.BuatCadanganTerenkripsiAsync(PathFileBackup, KataSandiBackup, _pelaksanaId, ProfilAktif.Id);
            HasilIntegritasTeks = $"{res.Pesan} SHA-256: {res.HashSha256[..16]}... ({res.UkuranByte:N0} byte)";
        }, "Cadangan terenkripsi AES-256-GCM selesai.");
    }

    [RelayCommand]
    public async Task PulihkanBackupAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _backup.PulihkanDariCadanganAsync(PathFileBackup, KataSandiBackup);
            HasilIntegritasTeks = res.Pesan;
            if (ProfilAktif is not null) ProfilBisnisBerubah?.Invoke(this, ProfilAktif);
        }, "Basis data berhasil dipulihkan dan terverifikasi.");
    }

    [RelayCommand]
    public async Task CekIntegritasDatabaseAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var cek = await _backup.VerifikasiIntegritasDatabaseAsync();
            HasilIntegritasTeks = cek.PesanRingkas;
        });
    }

    [RelayCommand]
    public async Task PerbaikiDatabaseRusakAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var cek = await _backup.JalankanPemulihanKerusakanDatabaseAsync();
            HasilIntegritasTeks = cek.PesanRingkas;
        });
    }
}
