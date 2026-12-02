using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// ViewModel katalog produk, unggah/crop gambar produk, stok multi-gudang, batch, penyesuaian, opname, pemasok, dan pembelian.
/// </summary>
public sealed partial class ViewModelInventoriDanPembelian : ViewModelDasar
{
    private readonly ILayananInventori _inventori;
    private readonly ILayananPembelian _pembelian;
    private readonly ILayananGambarProduk _gambar;

    private Guid _profilBisnisId;
    private Guid _pelaksanaId;

    // Form produk baru / sunting
    [ObservableProperty] private Produk? _produkTerpilih;
    [ObservableProperty] private string _skuInput = string.Empty;
    [ObservableProperty] private string _barcodeInput = string.Empty;
    [ObservableProperty] private string _namaProdukInput = string.Empty;
    [ObservableProperty] private decimal _hargaJualInput;
    [ObservableProperty] private decimal _hargaPokokAwalInput;
    [ObservableProperty] private decimal _stokAwalInput;
    [ObservableProperty] private decimal _batasMinInput = 5m;
    [ObservableProperty] private KategoriProduk? _kategoriInput;
    [ObservableProperty] private SatuanUkur? _satuanInput;
    [ObservableProperty] private string _pathGambarSumberInput = string.Empty;

    // Form kategori baru
    [ObservableProperty] private string _namaKategoriBaru = string.Empty;
    [ObservableProperty] private string _kodeKategoriBaru = string.Empty;

    // Penyesuaian & Transfer stok
    [ObservableProperty] private RingkasanStokProduk? _stokTerpilih;
    [ObservableProperty] private decimal _perubahanStokInput;
    [ObservableProperty] private string _alasanStokInput = string.Empty;
    [ObservableProperty] private Gudang? _gudangTujuanTransfer;

    // Pemasok & Penerimaan PO
    [ObservableProperty] private string _kodePemasokBaru = string.Empty;
    [ObservableProperty] private string _namaPemasokBaru = string.Empty;
    [ObservableProperty] private string _teleponPemasokBaru = string.Empty;
    [ObservableProperty] private Pemasok? _pemasokPoDipilih;
    [ObservableProperty] private Produk? _produkPoDipilih;
    [ObservableProperty] private decimal _kuantitasPoInput = 10m;
    [ObservableProperty] private decimal _biayaSatuanPoInput;
    [ObservableProperty] private string _nomorBatchTerimaInput = string.Empty;

    // Bahan baku F&B
    [ObservableProperty] private string _kodeBahanBaru = string.Empty;
    [ObservableProperty] private string _namaBahanBaru = string.Empty;
    [ObservableProperty] private string _satuanBahanBaru = "gram";
    [ObservableProperty] private decimal _stokBahanBaru;
    [ObservableProperty] private decimal _biayaBahanBaru;

    public ObservableCollection<Produk> DaftarProduk { get; } = new();
    public ObservableCollection<KategoriProduk> DaftarKategori { get; } = new();
    public ObservableCollection<SatuanUkur> DaftarSatuan { get; } = new();
    public ObservableCollection<Gudang> DaftarGudang { get; } = new();
    public ObservableCollection<RingkasanStokProduk> DaftarRingkasanStok { get; } = new();
    public ObservableCollection<RingkasanStokProduk> DaftarStokMenipis { get; } = new();
    public ObservableCollection<BatchStok> DaftarBatchAktif { get; } = new();
    public ObservableCollection<PergerakanStok> RiwayatMutasiStok { get; } = new();
    public ObservableCollection<Pemasok> DaftarPemasok { get; } = new();
    public ObservableCollection<PesananPembelian> DaftarPo { get; } = new();
    public ObservableCollection<BahanBaku> DaftarBahanBaku { get; } = new();

    public ViewModelInventoriDanPembelian(
        ILayananInventori inventori,
        ILayananPembelian pembelian,
        ILayananGambarProduk gambar)
    {
        _inventori = inventori;
        _pembelian = pembelian;
        _gambar = gambar;
    }

    public async Task MuatAsync(Guid profilBisnisId, Guid pelaksanaId)
    {
        _profilBisnisId = profilBisnisId;
        _pelaksanaId = pelaksanaId;

        await JalankanDenganAmanAsync(async () =>
        {
            DaftarKategori.Clear();
            foreach (var k in await _inventori.AmbilKategoriAsync(_profilBisnisId)) DaftarKategori.Add(k);
            KategoriInput ??= DaftarKategori.FirstOrDefault();

            DaftarSatuan.Clear();
            foreach (var s in await _inventori.AmbilSatuanAsync(_profilBisnisId)) DaftarSatuan.Add(s);
            SatuanInput ??= DaftarSatuan.FirstOrDefault();

            DaftarGudang.Clear();
            foreach (var g in await _inventori.AmbilGudangAsync(_profilBisnisId)) DaftarGudang.Add(g);

            DaftarProduk.Clear();
            foreach (var p in await _inventori.AmbilDaftarProdukAsync(_profilBisnisId, null, null, false)) DaftarProduk.Add(p);

            DaftarRingkasanStok.Clear();
            foreach (var rs in await _inventori.AmbilRingkasanStokAsync(_profilBisnisId)) DaftarRingkasanStok.Add(rs);

            DaftarStokMenipis.Clear();
            foreach (var sm in await _inventori.AmbilPeringatanStokMenipisAsync(_profilBisnisId)) DaftarStokMenipis.Add(sm);

            DaftarBatchAktif.Clear();
            foreach (var b in await _inventori.AmbilBatchAktifAsync(_profilBisnisId)) DaftarBatchAktif.Add(b);

            RiwayatMutasiStok.Clear();
            foreach (var m in await _inventori.AmbilRiwayatPergerakanStokAsync(_profilBisnisId)) RiwayatMutasiStok.Add(m);

            DaftarPemasok.Clear();
            foreach (var pm in await _pembelian.AmbilPemasokAsync(_profilBisnisId)) DaftarPemasok.Add(pm);
            PemasokPoDipilih ??= DaftarPemasok.FirstOrDefault();

            DaftarPo.Clear();
            foreach (var po in await _pembelian.AmbilPesananPembelianAsync(_profilBisnisId)) DaftarPo.Add(po);

            DaftarBahanBaku.Clear();
            foreach (var bh in await _inventori.AmbilBahanBakuAsync(_profilBisnisId)) DaftarBahanBaku.Add(bh);
        });
    }

    partial void OnProdukTerpilihChanged(Produk? value)
    {
        if (value is null) return;
        SkuInput = value.Sku;
        BarcodeInput = value.Barcode ?? string.Empty;
        NamaProdukInput = value.NamaProduk;
        HargaJualInput = value.HargaJual;
        HargaPokokAwalInput = value.HargaPokokRataRata;
        BatasMinInput = value.BatasStokMinimum;
        KategoriInput = DaftarKategori.FirstOrDefault(k => k.Id == value.KategoriId);
        SatuanInput = DaftarSatuan.FirstOrDefault(s => s.Id == value.SatuanDasarId);
    }

    [RelayCommand]
    public void SiapkanProdukBaru()
    {
        ProdukTerpilih = null;
        SkuInput = string.Empty;
        BarcodeInput = string.Empty;
        NamaProdukInput = string.Empty;
        HargaJualInput = 0m;
        HargaPokokAwalInput = 0m;
        StokAwalInput = 0m;
        BatasMinInput = 5m;
    }

    [RelayCommand]
    public async Task SimpanProdukAsync()
    {
        if (KategoriInput is null || SatuanInput is null)
        {
            PesanKesalahan = "Pilih kategori dan satuan dasar produk terlebih dahulu.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            var hasil = await _inventori.SimpanProdukAsync(new PermintaanSimpanProduk(
                ProdukTerpilih?.Id,
                _profilBisnisId,
                SkuInput,
                string.IsNullOrWhiteSpace(BarcodeInput) ? null : BarcodeInput,
                null,
                NamaProdukInput,
                "",
                KategoriInput.Id,
                null,
                SatuanInput.Id,
                HargaJualInput,
                HargaPokokAwalInput,
                null,
                BatasMinInput,
                true,
                false,
                false,
                false,
                false,
                true,
                null,
                5,
                StokAwalInput,
                DaftarGudang.FirstOrDefault()?.Id), _pelaksanaId);

            if (!string.IsNullOrWhiteSpace(PathGambarSumberInput) && File.Exists(PathGambarSumberInput))
            {
                await _gambar.UnggahDanProsesGambarAsync(_profilBisnisId, hasil.Id, PathGambarSumberInput);
                PathGambarSumberInput = string.Empty;
            }

            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Data produk dan gambar berhasil disimpan.");
    }

    [RelayCommand]
    public async Task ProsesGambarUntukProdukTerpilihAsync()
    {
        if (ProdukTerpilih is null || string.IsNullOrWhiteSpace(PathGambarSumberInput))
        {
            PesanKesalahan = "Pilih produk dan tentukan lokasi berkas gambar JPEG/PNG/WebP yang valid.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            await _gambar.UnggahDanProsesGambarAsync(_profilBisnisId, ProdukTerpilih.Id, PathGambarSumberInput);
            PathGambarSumberInput = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Gambar produk berhasil divalidasi, dipotong thumbnail, dan disimpan lokal.");
    }

    [RelayCommand]
    public async Task TambahKategoriAsync()
    {
        if (string.IsNullOrWhiteSpace(NamaKategoriBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var kode = string.IsNullOrWhiteSpace(KodeKategoriBaru)
                ? NamaKategoriBaru.Trim().ToUpperInvariant().Replace(' ', '_')
                : KodeKategoriBaru;
            await _inventori.SimpanKategoriAsync(_profilBisnisId, NamaKategoriBaru, kode);
            NamaKategoriBaru = string.Empty;
            KodeKategoriBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Kategori produk baru ditambahkan.");
    }

    [RelayCommand]
    public async Task TerapkanPenyesuaianStokAsync()
    {
        if (StokTerpilih is null || PerubahanStokInput == 0m)
        {
            PesanKesalahan = "Pilih baris stok produk dan masukkan selisih kuantitas bukan nol.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            await _inventori.SesuaikanStokAsync(
                _profilBisnisId,
                StokTerpilih.GudangId,
                StokTerpilih.ProdukId,
                null,
                PerubahanStokInput,
                StokTerpilih.HargaPokokRataRata,
                string.IsNullOrWhiteSpace(AlasanStokInput) ? "Penyesuaian stok operasional" : AlasanStokInput,
                _pelaksanaId);
            PerubahanStokInput = 0m;
            AlasanStokInput = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Penyesuaian stok berhasil dicatat ke buku besar inventori.");
    }

    [RelayCommand]
    public async Task TransferStokKeGudangLainAsync()
    {
        if (StokTerpilih is null || GudangTujuanTransfer is null || PerubahanStokInput <= 0m)
        {
            PesanKesalahan = "Pilih item stok asal, gudang tujuan, dan masukkan kuantitas transfer positif.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            await _inventori.TransferStokAntarGudangAsync(
                _profilBisnisId,
                StokTerpilih.GudangId,
                GudangTujuanTransfer.Id,
                StokTerpilih.ProdukId,
                PerubahanStokInput,
                string.IsNullOrWhiteSpace(AlasanStokInput) ? "Transfer stok antar gudang" : AlasanStokInput,
                _pelaksanaId);
            PerubahanStokInput = 0m;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Transfer stok antar gudang berhasil.");
    }

    [RelayCommand]
    public async Task TambahPemasokAsync()
    {
        if (string.IsNullOrWhiteSpace(NamaPemasokBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _pembelian.SimpanPemasokAsync(new Pemasok
            {
                ProfilBisnisId = _profilBisnisId,
                KodePemasok = string.IsNullOrWhiteSpace(KodePemasokBaru) ? $"PMS-{DateTime.UtcNow:HHmmss}" : KodePemasokBaru.Trim().ToUpperInvariant(),
                NamaPemasok = NamaPemasokBaru,
                Telepon = TeleponPemasokBaru
            }, _pelaksanaId);
            KodePemasokBaru = string.Empty;
            NamaPemasokBaru = string.Empty;
            TeleponPemasokBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Pemasok baru disimpan.");
    }

    [RelayCommand]
    public async Task BuatDanTerimaBarangPoAsync()
    {
        if (PemasokPoDipilih is null || ProdukPoDipilih is null || DaftarGudang.Count == 0)
        {
            PesanKesalahan = "Pilih pemasok, produk, dan pastikan gudang tersedia.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            var gudangId = DaftarGudang[0].Id;
            var biaya = BiayaSatuanPoInput > 0m ? BiayaSatuanPoInput : ProdukPoDipilih.HargaPokokRataRata;
            var po = await _pembelian.BuatPesananPembelianAsync(new PermintaanBuatPo(
                _profilBisnisId,
                PemasokPoDipilih.Id,
                gudangId,
                DateTimeOffset.UtcNow.AddDays(1),
                "Pengadaan stok lokal",
                true,
                [new ItemPoMasukan(ProdukPoDipilih.Id, KuantitasPoInput, biaya)]), _pelaksanaId);

            await _pembelian.TerimaBarangAsync(new PermintaanTerimaBarang(
                _profilBisnisId,
                po.Id,
                PemasokPoDipilih.Id,
                gudangId,
                $"SJ-{DateTime.UtcNow:yyyyMMddHHmm}",
                true,
                PemasokPoDipilih.TerminPembayaranHari,
                [new ItemTerimaBarangMasukan(ProdukPoDipilih.Id, KuantitasPoInput, biaya, string.IsNullOrWhiteSpace(NomorBatchTerimaInput) ? $"BTH-{DateTime.UtcNow:yyyyMMdd}" : NomorBatchTerimaInput, null, null, null)]),
                _pelaksanaId);

            NomorBatchTerimaInput = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "PO dibuat dan penerimaan barang beserta lapisan FIFO berhasil dicatat.");
    }

    [RelayCommand]
    public async Task TambahBahanBakuAsync()
    {
        if (string.IsNullOrWhiteSpace(NamaBahanBaru)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _inventori.SimpanBahanBakuAsync(new BahanBaku
            {
                ProfilBisnisId = _profilBisnisId,
                KodeBahan = string.IsNullOrWhiteSpace(KodeBahanBaru) ? $"BHN-{DateTime.UtcNow:HHmmss}" : KodeBahanBaru.Trim().ToUpperInvariant(),
                NamaBahan = NamaBahanBaru,
                SatuanPakai = SatuanBahanBaru,
                StokSaatIni = StokBahanBaru,
                BiayaPerSatuan = BiayaBahanBaru
            });
            KodeBahanBaru = string.Empty;
            NamaBahanBaru = string.Empty;
            await MuatAsync(_profilBisnisId, _pelaksanaId);
        }, "Bahan baku resep ditambahkan.");
    }
}
