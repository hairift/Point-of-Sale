using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using SkiaSharp;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel laporan keuangan nyata, grafik LiveCharts2 berbasis data persisten, beban, hutang/piutang, anggaran, dan ekspor dokumen.
/// </summary>
public sealed partial class ViewModelKeuanganDanLaporan : ViewModelDasar
{
    private readonly ILayananLaporan _laporan;
    private readonly ILayananKeuangan _keuangan;
    private readonly ILayananProfilBisnis _profilService;

    private Guid _profilBisnisId;
    private Guid _pelaksanaId;
    private ProfilBisnis? _profilAktif;

    [ObservableProperty] private string _rentangDipilih = "Bulan Ini";
    [ObservableProperty] private LaporanKeuanganRingkas? _laporanRingkas;
    [ObservableProperty] private ISeries[] _seriGrafikPenjualan = Array.Empty<ISeries>();
    [ObservableProperty] private Axis[] _sumbuX = [new Axis { Labels = Array.Empty<string>() }];
    [ObservableProperty] private string _folderEksporTerpilih = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "NEXORA-Laporan");

    // Input beban operasional
    [ObservableProperty] private string _kategoriBebanInput = "Listrik & Utilitas";
    [ObservableProperty] private string _deskripsiBebanInput = string.Empty;
    [ObservableProperty] private decimal _nominalBebanInput;

    // Input anggaran bulanan
    [ObservableProperty] private string _kategoriAnggaranInput = "Listrik & Utilitas";
    [ObservableProperty] private decimal _batasAnggaranInput;

    public ObservableCollection<BebanOperasional> DaftarBeban { get; } = new();
    public ObservableCollection<HutangUsaha> DaftarHutang { get; } = new();
    public ObservableCollection<PiutangUsaha> DaftarPiutang { get; } = new();
    public ObservableCollection<RekonsiliasiPembayaranItem> RekonsiliasiPembayaran { get; } = new();
    public ObservableCollection<LaporanPerformaKasir> PerformaKasir { get; } = new();
    public ObservableCollection<LaporanValuasiInventori> ValuasiInventori { get; } = new();
    public ObservableCollection<RealisasiAnggaranItem> RealisasiAnggaran { get; } = new();

    public IReadOnlyList<string> PilihanRentang { get; } = ["Hari Ini", "7 Hari Terakhir", "Bulan Ini", "Tahun Ini"];

    public string PenjualanBersihTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.PenjualanBersih ?? 0m);
    public string LabaKotorTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.LabaKotor ?? 0m);
    public string LabaBersihTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.LabaBersih ?? 0m);
    public string HppTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.HargaPokokPenjualan ?? 0m);
    public string PajakTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.TotalPajakTerkumpul ?? 0m);
    public string ArusKasTampil => KebijakanMoneter.FormatUang(LaporanRingkas?.ArusKasBersih ?? 0m);
    public bool BelumAdaDataGrafik => SeriGrafikPenjualan.Length == 0 || (LaporanRingkas?.JumlahTransaksiSelesai ?? 0) == 0;

    public ViewModelKeuanganDanLaporan(ILayananLaporan laporan, ILayananKeuangan keuangan, ILayananProfilBisnis profilService)
    {
        _laporan = laporan;
        _keuangan = keuangan;
        _profilService = profilService;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _profilBisnisId = profilBisnisId;
        _pelaksanaId = pelaksanaId;

        await JalankanDenganAmanAsync(async () =>
        {
            _profilAktif = await _profilService.AmbilProfilDenganModulAsync(_profilBisnisId);
            var (dariUtc, sampaiUtc) = HitungRentangWaktu(RentangDipilih);

            LaporanRingkas = await _laporan.HitungLaporanKeuanganAsync(_profilBisnisId, dariUtc, sampaiUtc);
            OnPropertyChanged(nameof(PenjualanBersihTampil));
            OnPropertyChanged(nameof(LabaKotorTampil));
            OnPropertyChanged(nameof(LabaBersihTampil));
            OnPropertyChanged(nameof(HppTampil));
            OnPropertyChanged(nameof(PajakTampil));
            OnPropertyChanged(nameof(ArusKasTampil));

            var seriHarian = await _laporan.AmbilSeriPenjualanHarianAsync(_profilBisnisId, dariUtc, sampaiUtc);
            if (seriHarian.Count > 0)
            {
                SumbuX = [new Axis { Labels = seriHarian.Select(s => s.LabelTanggal).ToArray() }];
                SeriGrafikPenjualan =
                [
                    new ColumnSeries<decimal>
                    {
                        Name = "Penjualan Bersih",
                        Values = seriHarian.Select(s => s.PenjualanBersih).ToArray(),
                        Fill = new SolidColorPaint(SKColor.Parse("#527C78"))
                    },
                    new LineSeries<decimal>
                    {
                        Name = "Laba Kotor",
                        Values = seriHarian.Select(s => s.LabaKotor).ToArray(),
                        Stroke = new SolidColorPaint(SKColor.Parse("#172B3A"), 3),
                        GeometryStroke = new SolidColorPaint(SKColor.Parse("#D8B98A"), 3),
                        Fill = null
                    }
                ];
            }
            else
            {
                SumbuX = [new Axis { Labels = Array.Empty<string>() }];
                SeriGrafikPenjualan = Array.Empty<ISeries>();
            }
            OnPropertyChanged(nameof(BelumAdaDataGrafik));

            RekonsiliasiPembayaran.Clear();
            foreach (var r in await _laporan.HitungRekonsiliasiPembayaranAsync(_profilBisnisId, dariUtc, sampaiUtc))
                RekonsiliasiPembayaran.Add(r);

            PerformaKasir.Clear();
            foreach (var k in await _laporan.HitungPerformaKasirAsync(_profilBisnisId, dariUtc, sampaiUtc))
                PerformaKasir.Add(k);

            ValuasiInventori.Clear();
            foreach (var v in await _laporan.HitungValuasiInventoriAsync(_profilBisnisId))
                ValuasiInventori.Add(v);

            DaftarBeban.Clear();
            foreach (var b in await _keuangan.AmbilBebanAsync(_profilBisnisId, dariUtc, sampaiUtc))
                DaftarBeban.Add(b);

            DaftarHutang.Clear();
            foreach (var h in await _keuangan.AmbilHutangUsahaAsync(_profilBisnisId))
                DaftarHutang.Add(h);

            DaftarPiutang.Clear();
            foreach (var p in await _keuangan.AmbilPiutangUsahaAsync(_profilBisnisId))
                DaftarPiutang.Add(p);

            var sekarang = DateTime.UtcNow;
            RealisasiAnggaran.Clear();
            foreach (var ag in await _laporan.HitungRealisasiAnggaranAsync(_profilBisnisId, sekarang.Year, sekarang.Month))
                RealisasiAnggaran.Add(ag);
        });
    }

    partial void OnRentangDipilihChanged(string value)
    {
        if (_profilBisnisId != Guid.Empty) _ = MuatAsync(_profilBisnisId, _pelaksanaId);
    }

    [RelayCommand]
    public async Task CatatBebanBaruAsync()
    {
        await JalankanDenganAmanAsync(async () =>
        {
            await _keuangan.CatatBebanAsync(new BebanOperasional
            {
                ProfilBisnisId = _profilBisnisId,
                KategoriBeban = KategoriBebanInput,
                Deskripsi = DeskripsiBebanInput,
                Nominal = NominalBebanInput,
                MetodeBayar = MetodePembayaran.Tunai,
                TanggalBebanUtc = DateTimeOffset.UtcNow
            }, _pelaksanaId);

            DeskripsiBebanInput = string.Empty;
            NominalBebanInput = 0m;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Beban operasional tercatat dan memengaruhi perhitungan laba bersih.");
    }

    [RelayCommand]
    public async Task SimpanAnggaranBulanIniAsync()
    {
        if (BatasAnggaranInput <= 0m) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var sekarang = DateTime.UtcNow;
            await _keuangan.SimpanAnggaranAsync(new AnggaranBisnis
            {
                ProfilBisnisId = _profilBisnisId,
                Tahun = sekarang.Year,
                Bulan = sekarang.Month,
                Kategori = KategoriAnggaranInput,
                JenisAkun = JenisAkunKeuangan.BebanOperasional,
                BatasAnggaran = BatasAnggaranInput
            }, _pelaksanaId);
            BatasAnggaranInput = 0m;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Target anggaran bulanan disimpan.");
    }

    [RelayCommand]
    public async Task EksporCsvAsync()
    {
        if (LaporanRingkas is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var target = Path.Combine(FolderEksporTerpilih, $"NEXORA_Keuangan_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            await _laporan.EksporLaporanCsvAsync(LaporanRingkas, target);
            PesanStatus = $"Laporan CSV diekspor ke: {target}";
        });
    }

    [RelayCommand]
    public async Task EksporExcelAsync()
    {
        if (LaporanRingkas is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var target = Path.Combine(FolderEksporTerpilih, $"NEXORA_Keuangan_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            await _laporan.EksporLaporanExcelAsync(LaporanRingkas, PerformaKasir.ToList(), ValuasiInventori.ToList(), target);
            PesanStatus = $"Laporan Excel (.xlsx) diekspor ke: {target}";
        });
    }

    [RelayCommand]
    public async Task EksporPdfAsync()
    {
        if (LaporanRingkas is null || _profilAktif is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var target = Path.Combine(FolderEksporTerpilih, $"NEXORA_Keuangan_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
            await _laporan.EksporLaporanPdfAsync(_profilAktif, LaporanRingkas, RekonsiliasiPembayaran.ToList(), target);
            PesanStatus = $"Laporan PDF diekspor ke: {target}";
        });
    }

    private static (DateTimeOffset Dari, DateTimeOffset Sampai) HitungRentangWaktu(string rentang)
    {
        var sekarang = DateTimeOffset.UtcNow;
        return rentang switch
        {
            "Hari Ini" => (new DateTimeOffset(sekarang.Year, sekarang.Month, sekarang.Day, 0, 0, 0, TimeSpan.Zero), sekarang),
            "7 Hari Terakhir" => (sekarang.AddDays(-7), sekarang),
            "Tahun Ini" => (new DateTimeOffset(sekarang.Year, 1, 1, 0, 0, 0, TimeSpan.Zero), sekarang),
            _ => (new DateTimeOffset(sekarang.Year, sekarang.Month, 1, 0, 0, 0, TimeSpan.Zero), sekarang)
        };
    }
}
