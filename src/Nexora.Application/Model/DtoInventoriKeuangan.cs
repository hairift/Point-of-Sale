using Nexora.Domain.Enum;

namespace Nexora.Application.Model;

public sealed record PermintaanSimpanProduk(
    Guid? Id,
    Guid ProfilBisnisId,
    string Sku,
    string? Barcode,
    string? KodePlu,
    string NamaProduk,
    string Deskripsi,
    Guid KategoriId,
    Guid? MerekId,
    Guid SatuanDasarId,
    decimal HargaJual,
    decimal HargaPokokAwal,
    decimal? TarifPajakKhusus,
    decimal BatasStokMinimum,
    bool LacakStok,
    bool WajibNomorSeri,
    bool WajibTanggalKadaluarsa,
    bool ProdukTimbangan,
    bool GunakanResepBahanBaku,
    bool TersediaUntukDijual,
    string? StasiunDapur,
    int EstimasiMenitSaji,
    decimal StokAwalJikaBaru,
    Guid? GudangStokAwalId);

public sealed record RingkasanStokProduk(
    Guid ProdukId,
    string Sku,
    string NamaProduk,
    string NamaKategori,
    Guid GudangId,
    string NamaGudang,
    decimal JumlahTersedia,
    decimal JumlahDireservasi,
    decimal JumlahBebas,
    decimal BatasMinimum,
    decimal HargaPokokRataRata,
    decimal NilaiPersediaan,
    bool StokMenipis);

public sealed record ItemPoMasukan(Guid ProdukId, decimal Kuantitas, decimal BiayaSatuan);

public sealed record PermintaanBuatPo(
    Guid ProfilBisnisId,
    Guid PemasokId,
    Guid GudangTujuanId,
    DateTimeOffset? PerkiraanTibaUtc,
    string Catatan,
    bool LangsungKirimKePemasok,
    IReadOnlyList<ItemPoMasukan> DaftarItem);

public sealed record ItemTerimaBarangMasukan(
    Guid ProdukId,
    decimal KuantitasDiterima,
    decimal BiayaSatuan,
    string NomorBatch,
    string? NomorLot,
    DateOnly? TanggalKadaluarsa,
    string? DaftarNomorSeriCsv);

public sealed record PermintaanTerimaBarang(
    Guid ProfilBisnisId,
    Guid? PesananPembelianId,
    Guid PemasokId,
    Guid GudangId,
    string NomorSuratJalan,
    bool CatatSebagaiHutangUsaha,
    int TerminHariHutang,
    IReadOnlyList<ItemTerimaBarangMasukan> DaftarItem);

public sealed record LaporanKeuanganRingkas(
    DateTimeOffset DariUtc,
    DateTimeOffset SampaiUtc,
    int JumlahTransaksiSelesai,
    int JumlahTransaksiDibatalkan,
    decimal PenjualanKotor,
    decimal TotalDiskon,
    decimal TotalRetur,
    decimal PenjualanBersih,
    decimal TotalPajakTerkumpul,
    decimal TotalBiayaLayanan,
    decimal TotalTip,
    decimal HargaPokokPenjualan,
    decimal LabaKotor,
    decimal TotalBebanOperasional,
    decimal LabaBersih,
    decimal KasMasukPenjualan,
    decimal KasKeluarBebanDanRetur,
    decimal ArusKasBersih,
    decimal TotalHutangBelumLunas,
    decimal TotalPiutangBelumLunas);

public sealed record TitikGrafikPenjualan(
    DateOnly Tanggal,
    string LabelTanggal,
    decimal PenjualanBersih,
    decimal LabaKotor,
    int JumlahTransaksi);

public sealed record LaporanPerformaKasir(
    Guid KasirId,
    string NamaKasir,
    int JumlahTransaksi,
    decimal TotalPenjualan,
    int JumlahPembatalan,
    int JumlahRetur,
    int JumlahShift,
    decimal TotalSelisihKas);

public sealed record LaporanValuasiInventori(
    Guid ProdukId,
    string Sku,
    string NamaProduk,
    decimal TotalUnitTersedia,
    decimal NilaiFifo,
    decimal NilaiRataRataTertimbang,
    decimal PotensiNilaiJual);

public sealed record RekonsiliasiPembayaranItem(
    MetodePembayaran Metode,
    int JumlahPembayaran,
    decimal TotalNominalTercatat);

public sealed record RealisasiAnggaranItem(
    string Kategori,
    JenisAkunKeuangan JenisAkun,
    decimal BatasAnggaran,
    decimal RealisasiAktual,
    decimal SisaAnggaran,
    decimal PersentaseSerapan);
