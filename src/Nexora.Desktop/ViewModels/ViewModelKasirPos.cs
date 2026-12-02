using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Desktop.ViewModels;

/// <summary>
/// Representasi visual satu produk pada kisi katalog kasir beserta bitmap gambar nyata tercache.
/// </summary>
public sealed class KartuProdukPos
{
    public Produk Produk { get; }
    public Bitmap? GambarThumbnail { get; }
    public bool PunyaGambar => GambarThumbnail is not null;
    public string NamaProduk => Produk.NamaProduk;
    public string SkuDanHarga => $"{Produk.Sku} · {KebijakanMoneter.FormatUang(Produk.HargaJual)}";
    public string HargaTampil => KebijakanMoneter.FormatUang(Produk.HargaJual);
    public string NamaKategori => Produk.Kategori?.NamaKategori ?? "Umum";
    public bool PunyaVarianAtauModifier => Produk.DaftarVarian.Count > 0 || Produk.DaftarModifier.Count > 0;

    public KartuProdukPos(Produk produk, Bitmap? gambarThumbnail)
    {
        Produk = produk;
        GambarThumbnail = gambarThumbnail;
    }
}

/// <summary>
/// Baris item dalam keranjang aktif kasir.
/// </summary>
public sealed partial class ItemKeranjangTampil : ObservableObject
{
    public Guid ProdukId { get; init; }
    public Guid? VarianProdukId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string NamaTampil { get; set; } = string.Empty;
    public string? DeskripsiModifier { get; set; }
    public decimal TambahanHargaModifier { get; set; }
    public bool WajibNomorSeri { get; init; }

    [ObservableProperty] private decimal _kuantitas = 1m;
    [ObservableProperty] private decimal _hargaSatuan;
    [ObservableProperty] private decimal _diskonNominal;
    [ObservableProperty] private decimal? _hargaOverride;
    [ObservableProperty] private string? _nomorSeri;

    public decimal SubtotalBaris => Math.Max(0m, ((HargaOverride ?? HargaSatuan) + TambahanHargaModifier) * Kuantitas - DiskonNominal);
    public string SubtotalTampil => KebijakanMoneter.FormatUang(SubtotalBaris);
    public string HargaSatuanTampil => KebijakanMoneter.FormatUang((HargaOverride ?? HargaSatuan) + TambahanHargaModifier);
}

/// <summary>
/// Satu sesi keranjang pelanggan (mendukung multi-keranjang paralel di terminal kasir).
/// </summary>
public sealed partial class SesiKeranjangKasir : ObservableObject
{
    public Guid IdSesi { get; } = Guid.NewGuid();
    [ObservableProperty] private string _judulSesi = "Sesi 1";
    [ObservableProperty] private Guid? _transaksiDiparkirId;
    [ObservableProperty] private Pelanggan? _pelangganTerpilih;
    [ObservableProperty] private MejaRestoran? _mejaTerpilih;
    [ObservableProperty] private JenisLayananOrder _jenisLayanan = JenisLayananOrder.BawaPulang;
    [ObservableProperty] private decimal _diskonPersenTransaksi;
    [ObservableProperty] private decimal _diskonNominalTransaksi;
    [ObservableProperty] private decimal _tip;
    [ObservableProperty] private string _kodeVoucher = string.Empty;
    [ObservableProperty] private string _catatan = string.Empty;
    public ObservableCollection<ItemKeranjangTampil> DaftarItem { get; } = new();
}

/// <summary>
/// Baris pembayaran sementara sebelum penyelesaian transaksi (mendukung pembayaran terpecah).
/// </summary>
public sealed record BarisPembayaranSementara(MetodePembayaran Metode, decimal Nominal, decimal UangDiterima, string? Referensi);

/// <summary>
/// ViewModel modul utama Point of Sale (Kasir, Multi-Keranjang, Parkir, Split Payment, Struk, Retur &amp; Void).
/// </summary>
public sealed partial class ViewModelKasirPos : ViewModelDasar
{
    private readonly ILayananCheckout _checkout;
    private readonly ILayananInventori _inventori;
    private readonly ILayananPelanggan _pelanggan;
    private readonly ILayananRestoran _restoran;
    private readonly ILayananLaporan _laporan;
    private readonly ILayananHardware _hardware;
    private readonly ILayananGambarProduk _gambar;

    private Guid _profilBisnisId;
    private Guid _kasirId;
    private Guid? _shiftId;
    private Guid _gudangUtamaId;
    private string _kunciIdempotensiAktif = Guid.NewGuid().ToString("N");

    [ObservableProperty] private string _kataKunciCari = string.Empty;
    [ObservableProperty] private string _masukanBarcodeCepat = string.Empty;
    [ObservableProperty] private KategoriProduk? _kategoriTerpilih;
    [ObservableProperty] private SesiKeranjangKasir _sesiAktif = new();
    [ObservableProperty] private RingkasanPerhitunganKeranjang? _ringkasanTagihan;
    [ObservableProperty] private string _teksStrukTerakhir = string.Empty;
    [ObservableProperty] private TransaksiPenjualan? _transaksiTerakhir;
    [ObservableProperty] private bool _sedangMenampilkanStruk;
    [ObservableProperty] private bool _sedangMenampilkanVarian;
    [ObservableProperty] private Produk? _produkPilihVarian;
    [ObservableProperty] private VarianProduk? _varianDipilih;
    [ObservableProperty] private OpsiModifierProduk? _modifierDipilih;

    // Bidang pembayaran split / multi-metode
    [ObservableProperty] private MetodePembayaran _metodeBayarDipilih = MetodePembayaran.Tunai;
    [ObservableProperty] private decimal _nominalBayarInput;
    [ObservableProperty] private string _referensiBayarInput = string.Empty;
    [ObservableProperty] private decimal _poinDitukarInput;
    [ObservableProperty] private string _pinOtorisatorInput = string.Empty;

    // Riwayat & Batal/Retur
    [ObservableProperty] private string _kataKunciRiwayat = string.Empty;
    [ObservableProperty] private TransaksiPenjualan? _transaksiRiwayatDipilih;
    [ObservableProperty] private string _alasanBatalAtauRetur = string.Empty;

    public ObservableCollection<KartuProdukPos> KatalogTampil { get; } = new();
    public ObservableCollection<KategoriProduk> DaftarKategori { get; } = new();
    public ObservableCollection<SesiKeranjangKasir> DaftarSesiKeranjang { get; } = new();
    public ObservableCollection<TransaksiPenjualan> DaftarTransaksiDiparkir { get; } = new();
    public ObservableCollection<TransaksiPenjualan> RiwayatTransaksi { get; } = new();
    public ObservableCollection<Pelanggan> DaftarPelanggan { get; } = new();
    public ObservableCollection<MejaRestoran> DaftarMeja { get; } = new();
    public ObservableCollection<BarisPembayaranSementara> DaftarPembayaranSementara { get; } = new();

    public IReadOnlyList<MetodePembayaran> DaftarMetodePembayaran { get; } = Enum.GetValues<MetodePembayaran>();
    public IReadOnlyList<JenisLayananOrder> DaftarJenisLayanan { get; } = Enum.GetValues<JenisLayananOrder>();

    public string TotalAkhirTampil => KebijakanMoneter.FormatUang(RingkasanTagihan?.TotalAkhir ?? 0m);
    public string SubtotalTampil => KebijakanMoneter.FormatUang(RingkasanTagihan?.Subtotal ?? 0m);
    public string PajakTampil => KebijakanMoneter.FormatUang(RingkasanTagihan?.TotalPajak ?? 0m);
    public string DiskonTampil => KebijakanMoneter.FormatUang((RingkasanTagihan?.TotalDiskon ?? 0m) + (RingkasanTagihan?.PotonganVoucher ?? 0m));
    public decimal TotalSudahDibayarSementara => DaftarPembayaranSementara.Sum(p => p.Nominal) + (PoinDitukarInput * 100m);
    public decimal SisaTagihanSementara => Math.Max(0m, (RingkasanTagihan?.TotalAkhir ?? 0m) - TotalSudahDibayarSementara);
    public decimal PerkiraanKembalian => Math.Max(0m, TotalSudahDibayarSementara - (RingkasanTagihan?.TotalAkhir ?? 0m));
    public bool KatalogKosong => KatalogTampil.Count == 0;
    public bool KeranjangKosong => SesiAktif.DaftarItem.Count == 0;

    public ViewModelKasirPos(
        ILayananCheckout checkout,
        ILayananInventori inventori,
        ILayananPelanggan pelanggan,
        ILayananRestoran restoran,
        ILayananLaporan laporan,
        ILayananHardware hardware,
        ILayananGambarProduk gambar)
    {
        _checkout = checkout;
        _inventori = inventori;
        _pelanggan = pelanggan;
        _restoran = restoran;
        _laporan = laporan;
        _hardware = hardware;
        _gambar = gambar;

        DaftarSesiKeranjang.Add(SesiAktif);
    }

    public async Task MuatKonteksAsync(Guid profilBisnisId, Guid kasirId, Guid? shiftId)
    {
        _profilBisnisId = profilBisnisId;
        _kasirId = kasirId;
        _shiftId = shiftId;

        await JalankanDenganAmanAsync(async () =>
        {
            var gudangs = await _inventori.AmbilGudangAsync(_profilBisnisId);
            _gudangUtamaId = gudangs.FirstOrDefault()?.Id ?? Guid.Empty;

            DaftarKategori.Clear();
            DaftarKategori.Add(new KategoriProduk { Id = Guid.Empty, NamaKategori = "Semua Kategori", KodeKategori = "ALL" });
            foreach (var k in await _inventori.AmbilKategoriAsync(_profilBisnisId))
                DaftarKategori.Add(k);

            DaftarPelanggan.Clear();
            foreach (var plg in await _pelanggan.AmbilDaftarPelangganAsync(_profilBisnisId))
                DaftarPelanggan.Add(plg);

            DaftarMeja.Clear();
            foreach (var m in await _restoran.AmbilDaftarMejaAsync(_profilBisnisId))
                DaftarMeja.Add(m);

            await MuatKatalogAsync();
            await MuatParkirDanRiwayatAsync();
        });
    }

    [RelayCommand]
    public async Task MuatKatalogAsync()
    {
        if (_profilBisnisId == Guid.Empty) return;

        var katId = KategoriTerpilih is null || KategoriTerpilih.Id == Guid.Empty ? (Guid?)null : KategoriTerpilih.Id;
        var produk = await _inventori.AmbilDaftarProdukAsync(_profilBisnisId, KataKunciCari, katId, hanyaAktif: true);

        KatalogTampil.Clear();
        foreach (var p in produk)
        {
            KatalogTampil.Add(new KartuProdukPos(p, MuatBitmapProduk(p.PathThumbnail ?? p.PathGambarUtama)));
        }
        OnPropertyChanged(nameof(KatalogKosong));
    }

    partial void OnKataKunciCariChanged(string value) => _ = MuatKatalogAsync();
    partial void OnKategoriTerpilihChanged(KategoriProduk? value) => _ = MuatKatalogAsync();

    [RelayCommand]
    public async Task PindaiAtauCariKodeCepatAsync()
    {
        var kode = MasukanBarcodeCepat.Trim();
        if (string.IsNullOrWhiteSpace(kode)) return;

        await JalankanDenganAmanAsync(async () =>
        {
            var produk = await _checkout.CariProdukBerdasarkanKodeAsync(_profilBisnisId, kode);
            if (produk is null)
            {
                throw new PengecualianDomain("KODE_TIDAK_DITEMUKAN", $"Barcode/SKU/PLU '{kode}' tidak ditemukan pada bisnis aktif.");
            }
            MasukanBarcodeCepat = string.Empty;
            await TambahProdukKeKeranjangAsync(produk);
        });
    }

    [RelayCommand]
    public async Task PilihProdukDariKisiAsync(KartuProdukPos? kartu)
    {
        if (kartu is null) return;
        if (kartu.PunyaVarianAtauModifier)
        {
            ProdukPilihVarian = kartu.Produk;
            VarianDipilih = kartu.Produk.DaftarVarian.FirstOrDefault();
            ModifierDipilih = null;
            SedangMenampilkanVarian = true;
            return;
        }
        await TambahProdukKeKeranjangAsync(kartu.Produk);
    }

    [RelayCommand]
    public async Task KonfirmasiTambahDenganVarianAsync()
    {
        if (ProdukPilihVarian is null) return;
        SedangMenampilkanVarian = false;
        await TambahProdukKeKeranjangAsync(ProdukPilihVarian, VarianDipilih, ModifierDipilih);
    }

    [RelayCommand]
    public void BatalPilihVarian() => SedangMenampilkanVarian = false;

    public async Task TambahProdukKeKeranjangAsync(Produk produk, VarianProduk? varian = null, OpsiModifierProduk? modifier = null)
    {
        var deskripsiMod = modifier is not null ? $"{modifier.GrupModifier}: {modifier.NamaOpsi}" : null;
        var tambahanMod = modifier?.TambahanHarga ?? 0m;
        var hargaDasar = produk.HargaJual + (varian?.SelisihHargaJual ?? 0m);
        var nama = varian is not null ? $"{produk.NamaProduk} ({varian.NamaVarian})" : produk.NamaProduk;
        var sku = varian?.SkuVarian ?? produk.Sku;

        var sudahAda = SesiAktif.DaftarItem.FirstOrDefault(i =>
            i.ProdukId == produk.Id &&
            i.VarianProdukId == varian?.Id &&
            i.DeskripsiModifier == deskripsiMod &&
            !produk.WajibNomorSeri);

        if (sudahAda is not null)
        {
            sudahAda.Kuantitas += 1m;
        }
        else
        {
            SesiAktif.DaftarItem.Add(new ItemKeranjangTampil
            {
                ProdukId = produk.Id,
                VarianProdukId = varian?.Id,
                Sku = sku,
                NamaTampil = nama,
                DeskripsiModifier = deskripsiMod,
                TambahanHargaModifier = tambahanMod,
                HargaSatuan = hargaDasar,
                Kuantitas = 1m,
                WajibNomorSeri = produk.WajibNomorSeri
            });
        }

        OnPropertyChanged(nameof(KeranjangKosong));
        await HitungUlangTagihanAsync();
    }

    [RelayCommand]
    public async Task TambahKuantitasItemAsync(ItemKeranjangTampil? item)
    {
        if (item is null) return;
        item.Kuantitas += 1m;
        await HitungUlangTagihanAsync();
    }

    [RelayCommand]
    public async Task KurangiKuantitasItemAsync(ItemKeranjangTampil? item)
    {
        if (item is null) return;
        if (item.Kuantitas > 1m)
        {
            item.Kuantitas -= 1m;
        }
        else
        {
            SesiAktif.DaftarItem.Remove(item);
        }
        OnPropertyChanged(nameof(KeranjangKosong));
        await HitungUlangTagihanAsync();
    }

    [RelayCommand]
    public async Task HapusItemKeranjangAsync(ItemKeranjangTampil? item)
    {
        if (item is null) return;
        SesiAktif.DaftarItem.Remove(item);
        OnPropertyChanged(nameof(KeranjangKosong));
        await HitungUlangTagihanAsync();
    }

    [RelayCommand]
    public async Task HitungUlangTagihanAsync()
    {
        if (_profilBisnisId == Guid.Empty) return;
        if (SesiAktif.DaftarItem.Count == 0)
        {
            RingkasanTagihan = null;
            DaftarPembayaranSementara.Clear();
            NominalBayarInput = 0m;
            PerbaruiPropertiRingkasan();
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            var masukan = SesiAktif.DaftarItem.Select(i => new ItemKeranjangMasukan(
                i.ProdukId,
                i.VarianProdukId,
                i.Kuantitas,
                i.DiskonNominal,
                0m,
                i.HargaOverride,
                i.DeskripsiModifier,
                i.TambahanHargaModifier,
                i.NomorSeri)).ToList();

            RingkasanTagihan = await _checkout.HitungKeranjangAsync(new PermintaanHitungKeranjang(
                _profilBisnisId,
                masukan,
                SesiAktif.DiskonNominalTransaksi,
                SesiAktif.DiskonPersenTransaksi,
                SesiAktif.KodeVoucher,
                SesiAktif.Tip));

            if (DaftarPembayaranSementara.Count == 0)
            {
                NominalBayarInput = RingkasanTagihan.TotalAkhir;
            }
            else
            {
                NominalBayarInput = SisaTagihanSementara;
            }

            PerbaruiPropertiRingkasan();
        });
    }

    [RelayCommand]
    public void TambahSesiKeranjangBaru()
    {
        var nomor = DaftarSesiKeranjang.Count + 1;
        var sesiBaru = new SesiKeranjangKasir { JudulSesi = $"Sesi {nomor}" };
        DaftarSesiKeranjang.Add(sesiBaru);
        PilihSesiKeranjang(sesiBaru);
    }

    [RelayCommand]
    public void PilihSesiKeranjang(SesiKeranjangKasir? sesi)
    {
        if (sesi is null) return;
        SesiAktif = sesi;
        DaftarPembayaranSementara.Clear();
        _kunciIdempotensiAktif = Guid.NewGuid().ToString("N");
        OnPropertyChanged(nameof(KeranjangKosong));
        _ = HitungUlangTagihanAsync();
    }

    [RelayCommand]
    public void TambahBarisPembayaran()
    {
        if (NominalBayarInput <= 0m || RingkasanTagihan is null) return;

        var sisa = SisaTagihanSementara;
        var nominalDiterapkan = MetodeBayarDipilih == MetodePembayaran.Tunai
            ? Math.Min(NominalBayarInput, sisa > 0m ? sisa : NominalBayarInput)
            : NominalBayarInput;

        DaftarPembayaranSementara.Add(new BarisPembayaranSementara(
            MetodeBayarDipilih,
            nominalDiterapkan,
            NominalBayarInput,
            string.IsNullOrWhiteSpace(ReferensiBayarInput) ? null : ReferensiBayarInput.Trim()));

        ReferensiBayarInput = string.Empty;
        NominalBayarInput = SisaTagihanSementara;
        PerbaruiPropertiRingkasan();
    }

    [RelayCommand]
    public void HapusBarisPembayaran(BarisPembayaranSementara? baris)
    {
        if (baris is null) return;
        DaftarPembayaranSementara.Remove(baris);
        NominalBayarInput = SisaTagihanSementara;
        PerbaruiPropertiRingkasan();
    }

    [RelayCommand]
    public async Task SelesaikanCheckoutAsync()
    {
        if (SesiAktif.DaftarItem.Count == 0)
        {
            PesanKesalahan = "Keranjang masih kosong.";
            return;
        }

        await JalankanDenganAmanAsync(async () =>
        {
            await HitungUlangTagihanAsync();
            if (RingkasanTagihan is null) return;

            var daftarBayar = DaftarPembayaranSementara
                .Select(b => new MasukanPembayaran(b.Metode, b.Nominal, b.UangDiterima, b.Referensi))
                .ToList();

            // Jika kasir langsung menekan Bayar tanpa menambah baris split, gunakan input utama sebagai pembayaran tunggal
            if (daftarBayar.Count == 0)
            {
                var diterima = NominalBayarInput > 0m ? NominalBayarInput : RingkasanTagihan.TotalAkhir;
                var diterapkan = MetodeBayarDipilih == MetodePembayaran.Tunai
                    ? Math.Min(diterima, RingkasanTagihan.TotalAkhir)
                    : diterima;
                daftarBayar.Add(new MasukanPembayaran(
                    MetodeBayarDipilih,
                    diterapkan,
                    diterima,
                    string.IsNullOrWhiteSpace(ReferensiBayarInput) ? null : ReferensiBayarInput.Trim()));
            }

            var masukanItem = SesiAktif.DaftarItem.Select(i => new ItemKeranjangMasukan(
                i.ProdukId,
                i.VarianProdukId,
                i.Kuantitas,
                i.DiskonNominal,
                0m,
                i.HargaOverride,
                i.DeskripsiModifier,
                i.TambahanHargaModifier,
                i.NomorSeri)).ToList();

            var hasil = await _checkout.ProsesCheckoutAsync(new PermintaanCheckout(
                _profilBisnisId,
                _kunciIdempotensiAktif,
                _kasirId,
                _shiftId,
                _gudangUtamaId,
                SesiAktif.PelangganTerpilih?.Id,
                SesiAktif.MejaTerpilih?.Id,
                SesiAktif.JenisLayanan,
                masukanItem,
                daftarBayar,
                SesiAktif.DiskonNominalTransaksi,
                SesiAktif.DiskonPersenTransaksi,
                string.IsNullOrWhiteSpace(SesiAktif.KodeVoucher) ? null : SesiAktif.KodeVoucher.Trim(),
                PoinDitukarInput,
                SesiAktif.Tip,
                true,
                SesiAktif.Catatan,
                SesiAktif.TransaksiDiparkirId,
                string.IsNullOrWhiteSpace(PinOtorisatorInput) ? null : PinOtorisatorInput));

            TransaksiTerakhir = hasil;
            TeksStrukTerakhir = await _laporan.RenderTeksStrukAsync(_profilBisnisId, hasil.Id);
            SedangMenampilkanStruk = true;

            // Reset keranjang aktif dan buat kunci idempotensi baru untuk transaksi berikutnya
            SesiAktif.DaftarItem.Clear();
            SesiAktif.TransaksiDiparkirId = null;
            SesiAktif.KodeVoucher = string.Empty;
            SesiAktif.Catatan = string.Empty;
            SesiAktif.DiskonNominalTransaksi = 0m;
            SesiAktif.DiskonPersenTransaksi = 0m;
            SesiAktif.Tip = 0m;
            DaftarPembayaranSementara.Clear();
            PoinDitukarInput = 0m;
            PinOtorisatorInput = string.Empty;
            RingkasanTagihan = null;
            _kunciIdempotensiAktif = Guid.NewGuid().ToString("N");

            if (daftarBayar.Any(b => b.Metode == MetodePembayaran.Tunai))
            {
                await _hardware.BukaLaciKasirAsync(_profilBisnisId, null, $"Pembayaran tunai {hasil.NomorFaktur}", _kasirId);
            }

            await MuatKatalogAsync();
            await MuatParkirDanRiwayatAsync();
            PerbaruiPropertiRingkasan();
        }, "Transaksi selesai dan stok telah diperbarui secara atomik.");
    }

    [RelayCommand]
    public async Task ParkirTransaksiAktifAsync()
    {
        if (SesiAktif.DaftarItem.Count == 0) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var item = SesiAktif.DaftarItem.Select(i => new ItemKeranjangMasukan(
                i.ProdukId, i.VarianProdukId, i.Kuantitas, i.DiskonNominal, 0m, i.HargaOverride, i.DeskripsiModifier, i.TambahanHargaModifier, i.NomorSeri)).ToList();

            await _checkout.ParkirTransaksiAsync(new PermintaanCheckout(
                _profilBisnisId,
                Guid.NewGuid().ToString("N"),
                _kasirId,
                _shiftId,
                _gudangUtamaId,
                SesiAktif.PelangganTerpilih?.Id,
                SesiAktif.MejaTerpilih?.Id,
                SesiAktif.JenisLayanan,
                item,
                Array.Empty<MasukanPembayaran>(),
                SesiAktif.DiskonNominalTransaksi,
                SesiAktif.DiskonPersenTransaksi,
                null,
                0m,
                SesiAktif.Tip,
                true,
                SesiAktif.Catatan),
                SesiAktif.JudulSesi);

            SesiAktif.DaftarItem.Clear();
            RingkasanTagihan = null;
            await MuatParkirDanRiwayatAsync();
            PerbaruiPropertiRingkasan();
        }, "Transaksi diparkir dan stok sementara direservasi.");
    }

    [RelayCommand]
    public async Task LanjutkanTransaksiDiparkirAsync(TransaksiPenjualan? parkir)
    {
        if (parkir is null) return;
        SesiAktif.DaftarItem.Clear();
        SesiAktif.TransaksiDiparkirId = parkir.Id;
        SesiAktif.JudulSesi = parkir.LabelSesiKeranjang ?? parkir.NomorFaktur;
        SesiAktif.JenisLayanan = parkir.JenisLayanan;
        SesiAktif.Catatan = parkir.CatatanTransaksi;

        foreach (var it in parkir.DaftarItem)
        {
            SesiAktif.DaftarItem.Add(new ItemKeranjangTampil
            {
                ProdukId = it.ProdukId,
                VarianProdukId = it.VarianProdukId,
                Sku = it.SkuSnapshot,
                NamaTampil = it.NamaProdukSnapshot,
                DeskripsiModifier = it.DeskripsiModifier,
                Kuantitas = it.Kuantitas,
                HargaSatuan = it.HargaSatuan
            });
        }
        await HitungUlangTagihanAsync();
        OnPropertyChanged(nameof(KeranjangKosong));
    }

    [RelayCommand]
    public async Task MuatParkirDanRiwayatAsync()
    {
        if (_profilBisnisId == Guid.Empty) return;

        DaftarTransaksiDiparkir.Clear();
        foreach (var p in await _checkout.AmbilTransaksiDiparkirAsync(_profilBisnisId))
            DaftarTransaksiDiparkir.Add(p);

        RiwayatTransaksi.Clear();
        foreach (var r in await _checkout.CariRiwayatTransaksiAsync(_profilBisnisId, null, null, KataKunciRiwayat))
            RiwayatTransaksi.Add(r);
    }

    [RelayCommand]
    public async Task CetakUlangStrukRiwayatAsync(TransaksiPenjualan? trx)
    {
        if (trx is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            TransaksiTerakhir = trx;
            TeksStrukTerakhir = await _laporan.RenderTeksStrukAsync(_profilBisnisId, trx.Id);
            SedangMenampilkanStruk = true;
        });
    }

    [RelayCommand]
    public async Task KirimStrukKePrinterTermalAsync()
    {
        if (string.IsNullOrWhiteSpace(TeksStrukTerakhir)) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var perangkat = (await _hardware.AmbilPerangkatTerdaftarAsync(_profilBisnisId))
                .FirstOrDefault(p => p.JenisPerangkat is JenisPerangkatKeras.PrinterTermal80mm or JenisPerangkatKeras.PrinterTermal58mm);
            if (perangkat is null)
            {
                throw new PengecualianDomain("PRINTER_BELUM_DIATUR", "Belum ada printer termal 58mm/80mm terdaftar di Pusat Perangkat Keras.");
            }
            var hasil = await _hardware.UjiKoneksiDanCetakStrukAsync(_profilBisnisId, perangkat.Id, TeksStrukTerakhir);
            PesanStatus = hasil.Pesan;
        });
    }

    [RelayCommand]
    public void TutupPreviewStruk() => SedangMenampilkanStruk = false;

    [RelayCommand]
    public async Task BatalkanTransaksiTerpilihAsync()
    {
        if (TransaksiRiwayatDipilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            await _checkout.BatalkanTransaksiAsync(
                _profilBisnisId,
                TransaksiRiwayatDipilih.Id,
                _kasirId,
                PinOtorisatorInput,
                string.IsNullOrWhiteSpace(AlasanBatalAtauRetur) ? "Pembatalan transaksi kasir" : AlasanBatalAtauRetur);
            PinOtorisatorInput = string.Empty;
            AlasanBatalAtauRetur = string.Empty;
            await MuatParkirDanRiwayatAsync();
            await MuatKatalogAsync();
        }, "Transaksi dibatalkan dan stok dikembalikan ke gudang.");
    }

    [RelayCommand]
    public async Task ReturPenuhTransaksiTerpilihAsync()
    {
        if (TransaksiRiwayatDipilih is null) return;
        await JalankanDenganAmanAsync(async () =>
        {
            var detail = await _checkout.AmbilDetailTransaksiAsync(_profilBisnisId, TransaksiRiwayatDipilih.Id);
            var daftarRetur = detail.DaftarItem
                .Select(i => new ItemReturMasukan(i.Id, i.Kuantitas, true))
                .ToList();

            await _checkout.ProsesReturAtauTukarAsync(new PermintaanRetur(
                _profilBisnisId,
                detail.Id,
                _kasirId,
                PinOtorisatorInput,
                false,
                MetodePembayaran.Tunai,
                string.IsNullOrWhiteSpace(AlasanBatalAtauRetur) ? "Retur penuh pelanggan" : AlasanBatalAtauRetur,
                daftarRetur));

            PinOtorisatorInput = string.Empty;
            AlasanBatalAtauRetur = string.Empty;
            await MuatParkirDanRiwayatAsync();
            await MuatKatalogAsync();
        }, "Retur penuh diproses, dana dikembalikan, dan stok masuk kembali.");
    }

    private void PerbaruiPropertiRingkasan()
    {
        OnPropertyChanged(nameof(KeranjangKosong));
        OnPropertyChanged(nameof(TotalAkhirTampil));
        OnPropertyChanged(nameof(SubtotalTampil));
        OnPropertyChanged(nameof(PajakTampil));
        OnPropertyChanged(nameof(DiskonTampil));
        OnPropertyChanged(nameof(TotalSudahDibayarSementara));
        OnPropertyChanged(nameof(SisaTagihanSementara));
        OnPropertyChanged(nameof(PerkiraanKembalian));
    }

    private Bitmap? MuatBitmapProduk(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            if (path.StartsWith("avares://", StringComparison.OrdinalIgnoreCase))
            {
                using var s = AssetLoader.Open(new Uri(path));
                return new Bitmap(s);
            }

            var bytes = _gambar.MuatThumbnailDenganCache(path);
            if (bytes is not null)
            {
                using var ms = new MemoryStream(bytes);
                return new Bitmap(ms);
            }
        }
        catch
        {
            // Gunakan placeholder vektor bersih saat berkas gambar tidak tersedia
        }
        return null;
    }
}
