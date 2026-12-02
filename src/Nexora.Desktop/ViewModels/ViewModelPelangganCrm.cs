using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Domain.Entitas;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel CRM lokal: profil pelanggan, tingkat loyalitas, segmentasi, voucher, dompet kredit toko, dan umpan balik.
/// </summary>
public sealed partial class ViewModelPelangganCrm : ViewModelDasar
{
    private readonly ILayananPelanggan _pelanggan;
    private Guid _profilBisnisId;
    private Guid _pelaksanaId;

    [ObservableProperty] private string _kataKunciCari = string.Empty;
    [ObservableProperty] private Pelanggan? _pelangganTerpilih;
    [ObservableProperty] private string _namaBaru = string.Empty;
    [ObservableProperty] private string _teleponBaru = string.Empty;
    [ObservableProperty] private string _emailBaru = string.Empty;

    [ObservableProperty] private decimal _nominalTopupDompet;
    [ObservableProperty] private string _kodeVoucherBaru = string.Empty;
    [ObservableProperty] private decimal _nilaiPotonganVoucherBaru = 15_000m;

    [ObservableProperty] private int _skorUmpanBalik = 5;
    [ObservableProperty] private string _komentarUmpanBalik = string.Empty;

    public ObservableCollection<Pelanggan> DaftarPelanggan { get; } = new();
    public ObservableCollection<TingkatKeanggotaan> DaftarTingkat { get; } = new();
    public ObservableCollection<VoucherPelanggan> DaftarVoucher { get; } = new();
    public ObservableCollection<MutasiDompetPelanggan> RiwayatDompetTerpilih { get; } = new();
    public ObservableCollection<TransaksiPenjualan> RiwayatBelanjaTerpilih { get; } = new();
    public ObservableCollection<UmpanBalikPelanggan> DaftarUmpanBalik { get; } = new();

    public ViewModelPelangganCrm(ILayananPelanggan pelanggan)
    {
        _pelanggan = pelanggan;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _profilBisnisId = profilBisnisId;
        _pelaksanaId = pelaksanaId;

        await JalankanDenganAmanAsync(async () =>
        {
            await _pelanggan.PerbaruiSegmentasiOtomatisAsync(_profilBisnisId);
            await MuatDaftarPelangganAsync();

            DaftarTingkat.Clear();
            foreach (var t in await _pelanggan.AmbilTingkatKeanggotaanAsync(_profilBisnisId)) DaftarTingkat.Add(t);

            DaftarVoucher.Clear();
            foreach (var v in await _pelanggan.AmbilVoucherAktifAsync(_profilBisnisId)) DaftarVoucher.Add(v);

            DaftarUmpanBalik.Clear();
            foreach (var u in await _pelanggan.AmbilUmpanBalikAsync(_profilBisnisId)) DaftarUmpanBalik.Add(u);
        });
    }

    [RelayCommand]
    public async Task MuatDaftarPelangganAsync()
    {
        if (_profilBisnisId == Guid.Empty) return;
        DaftarPelanggan.Clear();
        foreach (var p in await _pelanggan.AmbilDaftarPelangganAsync(_profilBisnisId, KataKunciCari))
            DaftarPelanggan.Add(p);
    }

    partial void OnKataKunciCariChanged(string value) => _ = MuatDaftarPelangganAsync();

    partial void OnPelangganTerpilihChanged(Pelanggan? value)
    {
        if (value is not null) _ = MuatDetailPelangganAsync(value.Id);
    }

    private async Task MuatDetailPelangganAsync(Guid pelangganId)
    {
        RiwayatDompetTerpilih.Clear();
        foreach (var d in await _pelanggan.AmbilRiwayatDompetAsync(_profilBisnisId, pelangganId))
            RiwayatDompetTerpilih.Add(d);

        RiwayatBelanjaTerpilih.Clear();
        foreach (var t in await _pelanggan.AmbilRiwayatBelanjaPelangganAsync(_profilBisnisId, pelangganId))
            RiwayatBelanjaTerpilih.Add(t);
    }

    [RelayCommand]
    public async Task TambahPelangganBaruAsync()
    {
        if (string.IsNullOrWhiteSpace(NamaBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _pelanggan.SimpanPelangganAsync(new Pelanggan
            {
                ProfilBisnisId = _profilBisnisId,
                KodePelanggan = $"PLG-{DateTime.UtcNow:HHmmss}",
                NamaLengkap = NamaBaru,
                Telepon = TeleponBaru,
                Email = EmailBaru,
                TingkatKeanggotaanId = DaftarTingkat.FirstOrDefault()?.Id
            }, _pelaksanaId);
            NamaBaru = string.Empty;
            TeleponBaru = string.Empty;
            EmailBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Pelanggan baru berhasil didaftarkan secara lokal.");
    }

    [RelayCommand]
    public async Task TopupDompetPelangganAsync()
    {
        if (PelangganTerpilih is null || NominalTopupDompet <= 0m) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _pelanggan.TambahSaldoDompetAsync(_profilBisnisId, PelangganTerpilih.Id, NominalTopupDompet, "Isi ulang kredit toko di kasir", _pelaksanaId);
            NominalTopupDompet = 0m;
            await MuatDetailPelangganAsync(PelangganTerpilih.Id);
            await MuatDaftarPelangganAsync();
        }, "Saldo dompet kredit pelanggan ditambahkan.");
    }

    [RelayCommand]
    public async Task BuatVoucherBaruAsync()
    {
        if (string.IsNullOrWhiteSpace(KodeVoucherBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _pelanggan.BuatVoucherAsync(new VoucherPelanggan
            {
                ProfilBisnisId = _profilBisnisId,
                KodeVoucher = KodeVoucherBaru,
                PelangganId = PelangganTerpilih?.Id,
                NilaiPotongan = NilaiPotonganVoucherBaru,
                AdalahPersentase = false,
                MinimalBelanja = NilaiPotonganVoucherBaru * 2m
            }, _pelaksanaId);
            KodeVoucherBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Voucher pelanggan dibuat.");
    }

    [RelayCommand]
    public async Task KirimUmpanBalikAsync()
    {
        if (string.IsNullOrWhiteSpace(KomentarUmpanBalik)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _pelanggan.CatatUmpanBalikAsync(new UmpanBalikPelanggan
            {
                ProfilBisnisId = _profilBisnisId,
                PelangganId = PelangganTerpilih?.Id,
                SkorKepuasan = SkorUmpanBalik,
                Komentar = KomentarUmpanBalik
            });
            KomentarUmpanBalik = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Umpan balik pelanggan dicatat.");
    }
}
