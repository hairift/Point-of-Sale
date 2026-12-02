using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel modul restoran dan kedai kopi: tata letak meja, Kitchen Display System (KDS), recall, dan sinkronisasi LAN luring.
/// </summary>
public sealed partial class ViewModelRestoranDapur : ViewModelDasar
{
    private readonly ILayananRestoran _restoran;
    private readonly ISinkronisasiDapurLan _lanSync;

    private Guid _profilBisnisId;

    [ObservableProperty] private int _portServerLan = 48120;
    [ObservableProperty] private string _alamatPeerLanInput = "127.0.0.1:48121";
    [ObservableProperty] private string _nomorMejaBaru = string.Empty;
    [ObservableProperty] private int _kapasitasMejaBaru = 4;

    public ObservableCollection<ZonaMeja> DaftarZona { get; } = new();
    public ObservableCollection<MejaRestoran> DaftarMeja { get; } = new();
    public ObservableCollection<PesananDapur> AntreanDapur { get; } = new();
    public ObservableCollection<string> DaftarTerminalLan { get; } = new();

    public bool ServerLanAktif => _lanSync.SedangBerjalan;
    public string StatusServerLanTeks => ServerLanAktif
        ? $"Server KDS LAN aktif di port {_lanSync.PortAktif} (tanpa internet)"
        : "Server KDS LAN nonaktif";

    public ViewModelRestoranDapur(ILayananRestoran restoran, ISinkronisasiDapurLan lanSync)
    {
        _restoran = restoran;
        _lanSync = lanSync;
        _lanSync.PesananDiterimaDariLan += (_, _) => _ = MuatAsync(_profilBisnisId);
    }

    public async Task MuatAsync(Guid profilBisnisId)
    {
        _profilBisnisId = profilBisnisId;
        await JalankanDenganAmanAsync(async () =>
        {
            DaftarZona.Clear();
            foreach (var z in await _restoran.AmbilZonaMejaAsync(_profilBisnisId)) DaftarZona.Add(z);

            DaftarMeja.Clear();
            foreach (var m in await _restoran.AmbilDaftarMejaAsync(_profilBisnisId)) DaftarMeja.Add(m);

            AntreanDapur.Clear();
            foreach (var k in await _restoran.AmbilAntreanDapurAsync(_profilBisnisId, sertakanSelesaiTerbaru: true))
                AntreanDapur.Add(k);
        });
    }

    [RelayCommand]
    public async Task UbahStatusMejaTersediaAsync(MejaRestoran? meja)
    {
        if (meja is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _restoran.UbahStatusMejaAsync(_profilBisnisId, meja.Id, StatusMeja.Tersedia);
            await MuatAsync(_profilBisnisId);
        });
    }

    [RelayCommand]
    public async Task TandaiMejaDipesanAsync(MejaRestoran? meja)
    {
        if (meja is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _restoran.UbahStatusMejaAsync(_profilBisnisId, meja.Id, StatusMeja.Dipesan);
            await MuatAsync(_profilBisnisId);
        });
    }

    [RelayCommand]
    public async Task TambahMejaBaruAsync()
    {
        if (string.IsNullOrWhiteSpace(NomorMejaBaru) || DaftarZona.Count == 0) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _restoran.SimpanMejaAsync(new MejaRestoran
            {
                ProfilBisnisId = _profilBisnisId,
                ZonaMejaId = DaftarZona[0].Id,
                NomorMeja = NomorMejaBaru.Trim(),
                KapasitasKursi = Math.Max(1, KapasitasMejaBaru),
                PosisiKolom = DaftarMeja.Count % 4,
                PosisiBaris = DaftarMeja.Count / 4
            });
            NomorMejaBaru = string.Empty;
            await MuatAsync(_profilBisnisId);
        }, "Meja restoran baru ditambahkan.");
    }

    [RelayCommand]
    public async Task ProsesPesananDapurAsync(PesananDapur? pesanan)
    {
        if (pesanan is null) return;
        var statusBerikutnya = pesanan.Status switch
        {
            StatusPesananDapur.Menunggu => StatusPesananDapur.SedangDisiapkan,
            StatusPesananDapur.SedangDisiapkan => StatusPesananDapur.SiapSaji,
            _ => StatusPesananDapur.Selesai
        };

        await JalankanDenganAmanAsync(async () =>
        {
            var hasil = await _restoran.UbahStatusPesananDapurAsync(_profilBisnisId, pesanan.Id, statusBerikutnya);
            if (DaftarTerminalLan.Count > 0)
            {
                await _lanSync.AntrekanDanKirimPesananAsync(_profilBisnisId, hasil, DaftarTerminalLan.ToList());
            }
            await MuatAsync(_profilBisnisId);
        });
    }

    [RelayCommand]
    public async Task PanggilUlangTiketDapurAsync(PesananDapur? pesanan)
    {
        if (pesanan is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _restoran.PanggilUlangPesananAsync(_profilBisnisId, pesanan.Id);
            await MuatAsync(_profilBisnisId);
        }, $"Tiket dapur {pesanan.NomorTiketDapur} dipanggil ulang.");
    }

    [RelayCommand]
    public async Task ToggleServerLanAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            if (_lanSync.SedangBerjalan)
            {
                await _lanSync.HentikanServerAsync();
            }
            else
            {
                await _lanSync.MulaiServerAsync(PortServerLan);
            }
            OnPropertyChanged(nameof(ServerLanAktif));
            OnPropertyChanged(nameof(StatusServerLanTeks));
        });
    }

    [RelayCommand]
    public void TambahTerminalPeerLan()
    {
        var alamat = AlamatPeerLanInput.Trim();
        if (!string.IsNullOrWhiteSpace(alamat) && !DaftarTerminalLan.Contains(alamat))
        {
            DaftarTerminalLan.Add(alamat);
        }
    }

    [RelayCommand]
    public async Task KirimUlangAntreanLanAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            var res = await _lanSync.ProsesAntreanKeluarAsync(_profilBisnisId, DaftarTerminalLan.ToList());
            PesanStatus = res.Ringkasan;
        });
    }
}
