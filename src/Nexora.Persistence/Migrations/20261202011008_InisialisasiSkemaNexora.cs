using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nexora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InisialisasiSkemaNexora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AktivitasKas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShiftKasirId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PenggunaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    JenisAktivitas = table.Column<string>(type: "TEXT", nullable: false),
                    Nominal = table.Column<long>(type: "INTEGER", nullable: false),
                    Alasan = table.Column<string>(type: "TEXT", nullable: false),
                    DiotorisasiOlehId = table.Column<Guid>(type: "TEXT", nullable: true),
                    TerjadiPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AktivitasKas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AnggaranBisnis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tahun = table.Column<int>(type: "INTEGER", nullable: false),
                    Bulan = table.Column<int>(type: "INTEGER", nullable: false),
                    Kategori = table.Column<string>(type: "TEXT", nullable: false),
                    JenisAkun = table.Column<int>(type: "INTEGER", nullable: false),
                    BatasAnggaran = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnggaranBisnis", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AturanDeteksiFraud",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeAturan = table.Column<string>(type: "TEXT", nullable: false),
                    NamaAturan = table.Column<string>(type: "TEXT", nullable: false),
                    Deskripsi = table.Column<string>(type: "TEXT", nullable: false),
                    AmbangBatasNilai = table.Column<long>(type: "INTEGER", nullable: false),
                    AmbangBatasFrekuensi = table.Column<int>(type: "INTEGER", nullable: false),
                    JendelaMenit = table.Column<int>(type: "INTEGER", nullable: false),
                    BobotSkorRisiko = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AturanDeteksiFraud", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AturanHappyHour",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaPromo = table.Column<string>(type: "TEXT", nullable: false),
                    KategoriId = table.Column<Guid>(type: "TEXT", nullable: true),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PersentaseDiskon = table.Column<long>(type: "INTEGER", nullable: false),
                    JamMulai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    JamSelesai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    HariAktifCsv = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AturanHappyHour", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BahanBaku",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeBahan = table.Column<string>(type: "TEXT", nullable: false),
                    NamaBahan = table.Column<string>(type: "TEXT", nullable: false),
                    SatuanPakai = table.Column<string>(type: "TEXT", nullable: false),
                    StokSaatIni = table.Column<long>(type: "INTEGER", nullable: false),
                    BatasMinimum = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaPerSatuan = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BahanBaku", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BatchStok",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VarianProdukId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NomorBatch = table.Column<string>(type: "TEXT", nullable: false),
                    NomorLot = table.Column<string>(type: "TEXT", nullable: true),
                    TanggalKadaluarsa = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    DiterimaPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    JumlahAwal = table.Column<long>(type: "INTEGER", nullable: false),
                    JumlahSisa = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaPerUnit = table.Column<long>(type: "INTEGER", nullable: false),
                    PenerimaanBarangId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchStok", x => x.Id);
                    table.CheckConstraint("CK_BatchStok_JumlahSisa_NonNegatif", "[JumlahSisa] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "BebanOperasional",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorReferensi = table.Column<string>(type: "TEXT", nullable: false),
                    KategoriBeban = table.Column<string>(type: "TEXT", nullable: false),
                    Deskripsi = table.Column<string>(type: "TEXT", nullable: false),
                    Nominal = table.Column<long>(type: "INTEGER", nullable: false),
                    MetodeBayar = table.Column<int>(type: "INTEGER", nullable: false),
                    TanggalBebanUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DicatatOlehId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BebanOperasional", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gudang",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeGudang = table.Column<string>(type: "TEXT", nullable: false),
                    NamaGudang = table.Column<string>(type: "TEXT", nullable: false),
                    Alamat = table.Column<string>(type: "TEXT", nullable: false),
                    GudangUtama = table.Column<bool>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gudang", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HadiahLoyalitas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaHadiah = table.Column<string>(type: "TEXT", nullable: false),
                    BiayaPoin = table.Column<long>(type: "INTEGER", nullable: false),
                    NilaiPotonganNominal = table.Column<long>(type: "INTEGER", nullable: false),
                    ProdukGratisId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HadiahLoyalitas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HutangUsaha",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PemasokId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorReferensi = table.Column<string>(type: "TEXT", nullable: false),
                    TotalTagihan = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalTerbayar = table.Column<long>(type: "INTEGER", nullable: false),
                    JatuhTempoUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HutangUsaha", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KategoriProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaKategori = table.Column<string>(type: "TEXT", nullable: false),
                    KodeKategori = table.Column<string>(type: "TEXT", nullable: false),
                    UrutanTampil = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KategoriProduk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KonversiSatuan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SatuanAsalId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SatuanTujuanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FaktorPengali = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KonversiSatuan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LogAudit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PenggunaId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NamaPenggunaSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    KategoriAksi = table.Column<string>(type: "TEXT", nullable: false),
                    NamaEntitas = table.Column<string>(type: "TEXT", nullable: false),
                    IdEntitas = table.Column<string>(type: "TEXT", nullable: false),
                    RingkasanPerubahan = table.Column<string>(type: "TEXT", nullable: false),
                    DetailJson = table.Column<string>(type: "TEXT", nullable: false),
                    SumberPerangkat = table.Column<string>(type: "TEXT", nullable: false),
                    Berhasil = table.Column<bool>(type: "INTEGER", nullable: false),
                    HashIntegritas = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogAudit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LogPerangkatKeras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PerangkatKerasId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Aksi = table.Column<string>(type: "TEXT", nullable: false),
                    Berhasil = table.Column<bool>(type: "INTEGER", nullable: false),
                    Pesan = table.Column<string>(type: "TEXT", nullable: false),
                    DicatatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogPerangkatKeras", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MejaRestoran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ZonaMejaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorMeja = table.Column<string>(type: "TEXT", nullable: false),
                    KapasitasKursi = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    PosisiKolom = table.Column<int>(type: "INTEGER", nullable: false),
                    PosisiBaris = table.Column<int>(type: "INTEGER", nullable: false),
                    TransaksiAktifId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MejaRestoran", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MerekProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaMerek = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerekProduk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MetadataGambarProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaFileAman = table.Column<string>(type: "TEXT", nullable: false),
                    PathRelatifAsli = table.Column<string>(type: "TEXT", nullable: false),
                    PathRelatifThumbnail = table.Column<string>(type: "TEXT", nullable: false),
                    TipeMime = table.Column<string>(type: "TEXT", nullable: false),
                    UkuranByte = table.Column<long>(type: "INTEGER", nullable: false),
                    LebarPiksel = table.Column<int>(type: "INTEGER", nullable: false),
                    TinggiPiksel = table.Column<int>(type: "INTEGER", nullable: false),
                    HashSha256 = table.Column<string>(type: "TEXT", nullable: false),
                    InformasiLisensi = table.Column<string>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetadataGambarProduk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MutasiDompetPelanggan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NominalPerubahan = table.Column<long>(type: "INTEGER", nullable: false),
                    SaldoSesudah = table.Column<long>(type: "INTEGER", nullable: false),
                    Keterangan = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MutasiDompetPelanggan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MutasiPoinLoyalitas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PerubahanPoin = table.Column<long>(type: "INTEGER", nullable: false),
                    SaldoSesudah = table.Column<long>(type: "INTEGER", nullable: false),
                    Keterangan = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MutasiPoinLoyalitas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NomorSeriStok",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BatchStokId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NomorSeri = table.Column<string>(type: "TEXT", nullable: false),
                    SudahTerjual = table.Column<bool>(type: "INTEGER", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NomorSeriStok", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pemasok",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodePemasok = table.Column<string>(type: "TEXT", nullable: false),
                    NamaPemasok = table.Column<string>(type: "TEXT", nullable: false),
                    KontakNarahubung = table.Column<string>(type: "TEXT", nullable: false),
                    Telepon = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Alamat = table.Column<string>(type: "TEXT", nullable: false),
                    TerminPembayaranHari = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pemasok", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PenerimaanBarang",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorPenerimaan = table.Column<string>(type: "TEXT", nullable: false),
                    PesananPembelianId = table.Column<Guid>(type: "TEXT", nullable: true),
                    PemasokId = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorSuratJalan = table.Column<string>(type: "TEXT", nullable: false),
                    TanggalTerimaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalNilaiPenerimaan = table.Column<long>(type: "INTEGER", nullable: false),
                    DiterimaOlehId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PenerimaanBarang", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PenggunaKasir",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaLengkap = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    KodePengguna = table.Column<string>(type: "TEXT", nullable: false),
                    Peran = table.Column<int>(type: "INTEGER", nullable: false),
                    HakAkses = table.Column<long>(type: "INTEGER", nullable: false),
                    HashPin = table.Column<string>(type: "TEXT", nullable: false),
                    SaltPin = table.Column<string>(type: "TEXT", nullable: false),
                    PercobaanGagalBerturut = table.Column<int>(type: "INTEGER", nullable: false),
                    TerkunciHinggaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    LoginTerakhirUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PenggunaKasir", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PerangkatKeras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaPerangkat = table.Column<string>(type: "TEXT", nullable: false),
                    JenisPerangkat = table.Column<int>(type: "INTEGER", nullable: false),
                    ProfilKompatibilitas = table.Column<string>(type: "TEXT", nullable: false),
                    JalurKoneksi = table.Column<string>(type: "TEXT", nullable: false),
                    Protokol = table.Column<string>(type: "TEXT", nullable: false),
                    PengaturanJson = table.Column<string>(type: "TEXT", nullable: false),
                    StatusKoneksi = table.Column<int>(type: "INTEGER", nullable: false),
                    PerangkatUtama = table.Column<bool>(type: "INTEGER", nullable: false),
                    TerakhirDiperiksaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    PesanStatusTerakhir = table.Column<string>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerangkatKeras", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PergerakanStok",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VarianProdukId = table.Column<Guid>(type: "TEXT", nullable: true),
                    BatchStokId = table.Column<Guid>(type: "TEXT", nullable: true),
                    JenisPergerakan = table.Column<int>(type: "INTEGER", nullable: false),
                    PerubahanKuantitas = table.Column<long>(type: "INTEGER", nullable: false),
                    StokSebelum = table.Column<long>(type: "INTEGER", nullable: false),
                    StokSesudah = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaPerUnit = table.Column<long>(type: "INTEGER", nullable: false),
                    NomorReferensi = table.Column<string>(type: "TEXT", nullable: false),
                    Catatan = table.Column<string>(type: "TEXT", nullable: false),
                    PenggunaId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PergerakanStok", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PeringatanAnomali",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeAturan = table.Column<string>(type: "TEXT", nullable: false),
                    JudulAnomali = table.Column<string>(type: "TEXT", nullable: false),
                    PenjelasanBukti = table.Column<string>(type: "TEXT", nullable: false),
                    KasirTerkaitId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NamaKasirSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    ReferensiTransaksiAtauEntitas = table.Column<string>(type: "TEXT", nullable: true),
                    SkorRisiko = table.Column<int>(type: "INTEGER", nullable: false),
                    TingkatRisiko = table.Column<int>(type: "INTEGER", nullable: false),
                    StatusInvestigasi = table.Column<int>(type: "INTEGER", nullable: false),
                    CatatanInvestigasi = table.Column<string>(type: "TEXT", nullable: false),
                    DiinvestigasiOlehId = table.Column<Guid>(type: "TEXT", nullable: true),
                    TerdeteksiPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiselesaikanPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeringatanAnomali", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PesananDapur",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorTiketDapur = table.Column<string>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorFaktur = table.Column<string>(type: "TEXT", nullable: false),
                    LabelMejaAtauPelanggan = table.Column<string>(type: "TEXT", nullable: true),
                    JenisLayanan = table.Column<int>(type: "INTEGER", nullable: false),
                    StasiunTujuan = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    TargetMenitSaji = table.Column<int>(type: "INTEGER", nullable: false),
                    DiterimaPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    SelesaiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiSinkronisasi = table.Column<int>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PesananDapur", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PesanSinkronisasiLan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    IdPesanUnik = table.Column<string>(type: "TEXT", nullable: false),
                    Arah = table.Column<string>(type: "TEXT", nullable: false),
                    Topik = table.Column<string>(type: "TEXT", nullable: false),
                    PayloadJson = table.Column<string>(type: "TEXT", nullable: false),
                    VersiDokumen = table.Column<int>(type: "INTEGER", nullable: false),
                    JumlahPercobaan = table.Column<int>(type: "INTEGER", nullable: false),
                    SudahTerkirimAtauDiproses = table.Column<bool>(type: "INTEGER", nullable: false),
                    TerjadiKonflik = table.Column<bool>(type: "INTEGER", nullable: false),
                    PesanKesalahanTerakhir = table.Column<string>(type: "TEXT", nullable: true),
                    PercobaanBerikutnyaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PesanSinkronisasiLan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PiutangUsaha",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NomorFaktur = table.Column<string>(type: "TEXT", nullable: false),
                    TotalPiutang = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalTertagih = table.Column<long>(type: "INTEGER", nullable: false),
                    JatuhTempoUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PiutangUsaha", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProfilBisnis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeBisnis = table.Column<string>(type: "TEXT", nullable: false),
                    NamaBisnis = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    JenisIndustri = table.Column<int>(type: "INTEGER", nullable: false),
                    Alamat = table.Column<string>(type: "TEXT", nullable: false),
                    NomorTelepon = table.Column<string>(type: "TEXT", nullable: false),
                    NpwpAtauNomorPajak = table.Column<string>(type: "TEXT", nullable: false),
                    KodeMataUang = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                    KodeLokal = table.Column<string>(type: "TEXT", nullable: false),
                    ZonaWaktuIana = table.Column<string>(type: "TEXT", nullable: false),
                    PersentasePajakDefault = table.Column<long>(type: "INTEGER", nullable: false),
                    PajakInklusif = table.Column<bool>(type: "INTEGER", nullable: false),
                    PersentaseBiayaLayanan = table.Column<long>(type: "INTEGER", nullable: false),
                    KebijakanHargaPokok = table.Column<int>(type: "INTEGER", nullable: false),
                    KebijakanPembulatan = table.Column<int>(type: "INTEGER", nullable: false),
                    JumlahDesimalMataUang = table.Column<int>(type: "INTEGER", nullable: false),
                    PesanFooterStrukDefault = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfilBisnis", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ResepProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaResep = table.Column<string>(type: "TEXT", nullable: false),
                    PorsiHasil = table.Column<long>(type: "INTEGER", nullable: false),
                    InstruksiSingkat = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResepProduk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReservasiStok",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Kuantitas = table.Column<long>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservasiStok", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReturPenjualan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorRetur = table.Column<string>(type: "TEXT", nullable: false),
                    TransaksiAsalId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KasirId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DiotorisasiOlehId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AdalahPenukaran = table.Column<bool>(type: "INTEGER", nullable: false),
                    TotalPengembalianDana = table.Column<long>(type: "INTEGER", nullable: false),
                    MetodePengembalian = table.Column<int>(type: "INTEGER", nullable: false),
                    AlasanRetur = table.Column<string>(type: "TEXT", nullable: false),
                    TanggalReturUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturPenjualan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SatuanUkur",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeSatuan = table.Column<string>(type: "TEXT", nullable: false),
                    NamaSatuan = table.Column<string>(type: "TEXT", nullable: false),
                    MendukungDesimal = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SatuanUkur", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StokOpname",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorOpname = table.Column<string>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PenggunaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TanggalOpnameUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    Catatan = table.Column<string>(type: "TEXT", nullable: false),
                    SudahDisahkan = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StokOpname", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TemplateStruk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaTemplate = table.Column<string>(type: "TEXT", nullable: false),
                    LebarKarakter = table.Column<int>(type: "INTEGER", nullable: false),
                    HeaderTambahan = table.Column<string>(type: "TEXT", nullable: false),
                    FooterTambahan = table.Column<string>(type: "TEXT", nullable: false),
                    TampilkanLogoTeks = table.Column<bool>(type: "INTEGER", nullable: false),
                    TampilkanKasir = table.Column<bool>(type: "INTEGER", nullable: false),
                    TampilkanPajakTerpisah = table.Column<bool>(type: "INTEGER", nullable: false),
                    TampilkanBarcodeFaktur = table.Column<bool>(type: "INTEGER", nullable: false),
                    TemplateDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TemplateStruk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TingkatKeanggotaan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaTingkat = table.Column<string>(type: "TEXT", nullable: false),
                    MinimalTotalBelanja = table.Column<long>(type: "INTEGER", nullable: false),
                    PengaliPoin = table.Column<long>(type: "INTEGER", nullable: false),
                    DiskonOtomatisPersen = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TingkatKeanggotaan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UmpanBalikPelanggan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: true),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    SkorKepuasan = table.Column<int>(type: "INTEGER", nullable: false),
                    Komentar = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmpanBalikPelanggan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VoucherPelanggan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeVoucher = table.Column<string>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: true),
                    NilaiPotongan = table.Column<long>(type: "INTEGER", nullable: false),
                    AdalahPersentase = table.Column<bool>(type: "INTEGER", nullable: false),
                    MinimalBelanja = table.Column<long>(type: "INTEGER", nullable: false),
                    BerlakuHinggaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    SudahDigunakan = table.Column<bool>(type: "INTEGER", nullable: false),
                    DigunakanPadaTransaksiId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoucherPelanggan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ZonaMeja",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaZona = table.Column<string>(type: "TEXT", nullable: false),
                    Urutan = table.Column<int>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZonaMeja", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PesananPembelian",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorPo = table.Column<string>(type: "TEXT", nullable: false),
                    PemasokId = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangTujuanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    TanggalPoUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    PerkiraanTibaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    TotalBiaya = table.Column<long>(type: "INTEGER", nullable: false),
                    Catatan = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatOlehId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PesananPembelian", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PesananPembelian_Pemasok_PemasokId",
                        column: x => x.PemasokId,
                        principalTable: "Pemasok",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemPenerimaanBarang",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PenerimaanBarangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KuantitasDiterima = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaSatuan = table.Column<long>(type: "INTEGER", nullable: false),
                    NomorBatch = table.Column<string>(type: "TEXT", nullable: false),
                    NomorLot = table.Column<string>(type: "TEXT", nullable: true),
                    TanggalKadaluarsa = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    DaftarNomorSeriCsv = table.Column<string>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemPenerimaanBarang", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemPenerimaanBarang_PenerimaanBarang_PenerimaanBarangId",
                        column: x => x.PenerimaanBarangId,
                        principalTable: "PenerimaanBarang",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShiftKasir",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodeShift = table.Column<string>(type: "TEXT", nullable: false),
                    KasirId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DisetujuiOlehId = table.Column<Guid>(type: "TEXT", nullable: true),
                    WaktuBukaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    WaktuTutupUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    KasAwal = table.Column<long>(type: "INTEGER", nullable: false),
                    KasDiharapkan = table.Column<long>(type: "INTEGER", nullable: false),
                    KasAktual = table.Column<long>(type: "INTEGER", nullable: true),
                    SelisihKas = table.Column<long>(type: "INTEGER", nullable: true),
                    CatatanPenutupan = table.Column<string>(type: "TEXT", nullable: false),
                    MasihTerbuka = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftKasir", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShiftKasir_PenggunaKasir_KasirId",
                        column: x => x.KasirId,
                        principalTable: "PenggunaKasir",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemPesananDapur",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PesananDapurId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaItem = table.Column<string>(type: "TEXT", nullable: false),
                    Kuantitas = table.Column<long>(type: "INTEGER", nullable: false),
                    CatatanPersiapan = table.Column<string>(type: "TEXT", nullable: true),
                    SelesaiDisiapkan = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemPesananDapur", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemPesananDapur_PesananDapur_PesananDapurId",
                        column: x => x.PesananDapurId,
                        principalTable: "PesananDapur",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KonfigurasiModulBisnis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    AktifkanMejaDanDapur = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanResepBahanBaku = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanPelacakanBatchKadaluarsa = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanPelacakanNomorSeri = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanTimbanganDigital = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanProgramLoyalitas = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanRadarAnomaliKasir = table.Column<bool>(type: "INTEGER", nullable: false),
                    AktifkanSinkronisasiDapurLan = table.Column<bool>(type: "INTEGER", nullable: false),
                    PortSinkronisasiLan = table.Column<int>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KonfigurasiModulBisnis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KonfigurasiModulBisnis_ProfilBisnis_ProfilBisnisId",
                        column: x => x.ProfilBisnisId,
                        principalTable: "ProfilBisnis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KomponenResep",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ResepProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BahanBakuId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Takaran = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KomponenResep", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KomponenResep_BahanBaku_BahanBakuId",
                        column: x => x.BahanBakuId,
                        principalTable: "BahanBaku",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KomponenResep_ResepProduk_ResepProdukId",
                        column: x => x.ResepProdukId,
                        principalTable: "ResepProduk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ItemReturPenjualan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReturPenjualanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ItemTransaksiAsalId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KuantitasDiretur = table.Column<long>(type: "INTEGER", nullable: false),
                    NominalRefund = table.Column<long>(type: "INTEGER", nullable: false),
                    KembalikanKeStokLayakJual = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemReturPenjualan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemReturPenjualan_ReturPenjualan_ReturPenjualanId",
                        column: x => x.ReturPenjualanId,
                        principalTable: "ReturPenjualan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Produk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Sku = table.Column<string>(type: "TEXT", nullable: false),
                    Barcode = table.Column<string>(type: "TEXT", nullable: true),
                    KodePlu = table.Column<string>(type: "TEXT", nullable: true),
                    NamaProduk = table.Column<string>(type: "TEXT", nullable: false),
                    Deskripsi = table.Column<string>(type: "TEXT", nullable: false),
                    KategoriId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MerekId = table.Column<Guid>(type: "TEXT", nullable: true),
                    SatuanDasarId = table.Column<Guid>(type: "TEXT", nullable: false),
                    HargaJual = table.Column<long>(type: "INTEGER", nullable: false),
                    HargaPokokTerakhir = table.Column<long>(type: "INTEGER", nullable: false),
                    HargaPokokRataRata = table.Column<long>(type: "INTEGER", nullable: false),
                    TarifPajakKhusus = table.Column<long>(type: "INTEGER", nullable: true),
                    BatasStokMinimum = table.Column<long>(type: "INTEGER", nullable: false),
                    LacakStok = table.Column<bool>(type: "INTEGER", nullable: false),
                    WajibNomorSeri = table.Column<bool>(type: "INTEGER", nullable: false),
                    WajibTanggalKadaluarsa = table.Column<bool>(type: "INTEGER", nullable: false),
                    ProdukTimbangan = table.Column<bool>(type: "INTEGER", nullable: false),
                    AdalahPaketBundel = table.Column<bool>(type: "INTEGER", nullable: false),
                    GunakanResepBahanBaku = table.Column<bool>(type: "INTEGER", nullable: false),
                    TersediaUntukDijual = table.Column<bool>(type: "INTEGER", nullable: false),
                    StasiunDapur = table.Column<string>(type: "TEXT", nullable: true),
                    EstimasiMenitSaji = table.Column<int>(type: "INTEGER", nullable: false),
                    PathGambarUtama = table.Column<string>(type: "TEXT", nullable: true),
                    PathThumbnail = table.Column<string>(type: "TEXT", nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Produk", x => x.Id);
                    table.CheckConstraint("CK_Produk_HargaJual_NonNegatif", "[HargaJual] >= 0");
                    table.ForeignKey(
                        name: "FK_Produk_KategoriProduk_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "KategoriProduk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Produk_MerekProduk_MerekId",
                        column: x => x.MerekId,
                        principalTable: "MerekProduk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Produk_SatuanUkur_SatuanDasarId",
                        column: x => x.SatuanDasarId,
                        principalTable: "SatuanUkur",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemStokOpname",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    StokOpnameId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    StokSistem = table.Column<long>(type: "INTEGER", nullable: false),
                    StokFisik = table.Column<long>(type: "INTEGER", nullable: false),
                    AlasanSelisih = table.Column<string>(type: "TEXT", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemStokOpname", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemStokOpname_StokOpname_StokOpnameId",
                        column: x => x.StokOpnameId,
                        principalTable: "StokOpname",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Pelanggan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    KodePelanggan = table.Column<string>(type: "TEXT", nullable: false),
                    NamaLengkap = table.Column<string>(type: "TEXT", nullable: false),
                    Telepon = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Alamat = table.Column<string>(type: "TEXT", nullable: false),
                    SegmenPelanggan = table.Column<string>(type: "TEXT", nullable: false),
                    TingkatKeanggotaanId = table.Column<Guid>(type: "TEXT", nullable: true),
                    SaldoPoin = table.Column<long>(type: "INTEGER", nullable: false),
                    SaldoDompet = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalAkumulasiBelanja = table.Column<long>(type: "INTEGER", nullable: false),
                    JumlahKunjungan = table.Column<int>(type: "INTEGER", nullable: false),
                    KunjunganTerakhirUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    CatatanPreferensi = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pelanggan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pelanggan_TingkatKeanggotaan_TingkatKeanggotaanId",
                        column: x => x.TingkatKeanggotaanId,
                        principalTable: "TingkatKeanggotaan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ItemPesananPembelian",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PesananPembelianId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KuantitasDipesan = table.Column<long>(type: "INTEGER", nullable: false),
                    KuantitasDiterima = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaSatuan = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemPesananPembelian", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemPesananPembelian_PesananPembelian_PesananPembelianId",
                        column: x => x.PesananPembelianId,
                        principalTable: "PesananPembelian",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KomponenBundel",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukBundelId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukKomponenId = table.Column<Guid>(type: "TEXT", nullable: false),
                    KuantitasKomponen = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KomponenBundel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KomponenBundel_Produk_ProdukBundelId",
                        column: x => x.ProdukBundelId,
                        principalTable: "Produk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OpsiModifierProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    GrupModifier = table.Column<string>(type: "TEXT", nullable: false),
                    NamaOpsi = table.Column<string>(type: "TEXT", nullable: false),
                    TambahanHarga = table.Column<long>(type: "INTEGER", nullable: false),
                    WajibPilih = table.Column<bool>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpsiModifierProduk", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpsiModifierProduk_Produk_ProdukId",
                        column: x => x.ProdukId,
                        principalTable: "Produk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StokGudang",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VarianProdukId = table.Column<Guid>(type: "TEXT", nullable: true),
                    JumlahTersedia = table.Column<long>(type: "INTEGER", nullable: false),
                    JumlahDireservasi = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaRataRataSaatIni = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StokGudang", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StokGudang_Gudang_GudangId",
                        column: x => x.GudangId,
                        principalTable: "Gudang",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokGudang_Produk_ProdukId",
                        column: x => x.ProdukId,
                        principalTable: "Produk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VarianProduk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    NamaVarian = table.Column<string>(type: "TEXT", nullable: false),
                    SkuVarian = table.Column<string>(type: "TEXT", nullable: false),
                    BarcodeVarian = table.Column<string>(type: "TEXT", nullable: true),
                    SelisihHargaJual = table.Column<long>(type: "INTEGER", nullable: false),
                    PengurangAtauPengaliStok = table.Column<long>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VarianProduk", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VarianProduk_Produk_ProdukId",
                        column: x => x.ProdukId,
                        principalTable: "Produk",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransaksiPenjualan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NomorFaktur = table.Column<string>(type: "TEXT", nullable: false),
                    KunciIdempotensi = table.Column<string>(type: "TEXT", nullable: false),
                    KasirId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShiftKasirId = table.Column<Guid>(type: "TEXT", nullable: true),
                    GudangId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PelangganId = table.Column<Guid>(type: "TEXT", nullable: true),
                    MejaRestoranId = table.Column<Guid>(type: "TEXT", nullable: true),
                    LabelSesiKeranjang = table.Column<string>(type: "TEXT", nullable: true),
                    JenisLayanan = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    WaktuTransaksiUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    Subtotal = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalDiskon = table.Column<long>(type: "INTEGER", nullable: false),
                    BiayaLayanan = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalPajak = table.Column<long>(type: "INTEGER", nullable: false),
                    Tip = table.Column<long>(type: "INTEGER", nullable: false),
                    Pembulatan = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalAkhir = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalDibayar = table.Column<long>(type: "INTEGER", nullable: false),
                    Kembalian = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHpp = table.Column<long>(type: "INTEGER", nullable: false),
                    KodeMataUang = table.Column<string>(type: "TEXT", nullable: false),
                    CatatanTransaksi = table.Column<string>(type: "TEXT", nullable: false),
                    AlasanPembatalan = table.Column<string>(type: "TEXT", nullable: true),
                    DiotorisasiBatalOlehId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransaksiPenjualan", x => x.Id);
                    table.CheckConstraint("CK_Transaksi_TotalAkhir_NonNegatif", "[TotalAkhir] >= 0");
                    table.ForeignKey(
                        name: "FK_TransaksiPenjualan_Pelanggan_PelangganId",
                        column: x => x.PelangganId,
                        principalTable: "Pelanggan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TransaksiPenjualan_PenggunaKasir_KasirId",
                        column: x => x.KasirId,
                        principalTable: "PenggunaKasir",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemTransaksi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProdukId = table.Column<Guid>(type: "TEXT", nullable: false),
                    VarianProdukId = table.Column<Guid>(type: "TEXT", nullable: true),
                    SkuSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    NamaProdukSnapshot = table.Column<string>(type: "TEXT", nullable: false),
                    DeskripsiModifier = table.Column<string>(type: "TEXT", nullable: true),
                    Kuantitas = table.Column<long>(type: "INTEGER", nullable: false),
                    HargaSatuan = table.Column<long>(type: "INTEGER", nullable: false),
                    HargaDiubahManual = table.Column<bool>(type: "INTEGER", nullable: false),
                    HargaKatalogAsli = table.Column<long>(type: "INTEGER", nullable: false),
                    DiskonBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    PajakBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    HppPerUnitSnapshot = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHppBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    NomorSeriTerjual = table.Column<string>(type: "TEXT", nullable: true),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemTransaksi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemTransaksi_TransaksiPenjualan_TransaksiPenjualanId",
                        column: x => x.TransaksiPenjualanId,
                        principalTable: "TransaksiPenjualan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PembayaranTransaksi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TransaksiPenjualanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Metode = table.Column<int>(type: "INTEGER", nullable: false),
                    Nominal = table.Column<long>(type: "INTEGER", nullable: false),
                    UangDiterima = table.Column<long>(type: "INTEGER", nullable: false),
                    Kembalian = table.Column<long>(type: "INTEGER", nullable: false),
                    NomorReferensi = table.Column<string>(type: "TEXT", nullable: true),
                    CatatanPembayaran = table.Column<string>(type: "TEXT", nullable: true),
                    DibayarPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DibuatPadaUtc = table.Column<long>(type: "INTEGER", nullable: false),
                    DiperbaruiPadaUtc = table.Column<long>(type: "INTEGER", nullable: true),
                    VersiBaris = table.Column<long>(type: "INTEGER", nullable: false),
                    ProfilBisnisId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PembayaranTransaksi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PembayaranTransaksi_TransaksiPenjualan_TransaksiPenjualanId",
                        column: x => x.TransaksiPenjualanId,
                        principalTable: "TransaksiPenjualan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AktivitasKas_ProfilBisnisId",
                table: "AktivitasKas",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_AnggaranBisnis_ProfilBisnisId",
                table: "AnggaranBisnis",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_AnggaranBisnis_ProfilBisnisId_Tahun_Bulan_Kategori",
                table: "AnggaranBisnis",
                columns: new[] { "ProfilBisnisId", "Tahun", "Bulan", "Kategori" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AturanDeteksiFraud_ProfilBisnisId",
                table: "AturanDeteksiFraud",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_AturanDeteksiFraud_ProfilBisnisId_KodeAturan",
                table: "AturanDeteksiFraud",
                columns: new[] { "ProfilBisnisId", "KodeAturan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AturanHappyHour_ProfilBisnisId",
                table: "AturanHappyHour",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_BahanBaku_ProfilBisnisId",
                table: "BahanBaku",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_BatchStok_ProfilBisnisId",
                table: "BatchStok",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_BatchStok_ProfilBisnisId_GudangId_ProdukId_DiterimaPadaUtc",
                table: "BatchStok",
                columns: new[] { "ProfilBisnisId", "GudangId", "ProdukId", "DiterimaPadaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BebanOperasional_ProfilBisnisId",
                table: "BebanOperasional",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Gudang_ProfilBisnisId",
                table: "Gudang",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Gudang_ProfilBisnisId_KodeGudang",
                table: "Gudang",
                columns: new[] { "ProfilBisnisId", "KodeGudang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HadiahLoyalitas_ProfilBisnisId",
                table: "HadiahLoyalitas",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_HutangUsaha_ProfilBisnisId",
                table: "HutangUsaha",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPenerimaanBarang_PenerimaanBarangId",
                table: "ItemPenerimaanBarang",
                column: "PenerimaanBarangId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPenerimaanBarang_ProfilBisnisId",
                table: "ItemPenerimaanBarang",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPesananDapur_PesananDapurId",
                table: "ItemPesananDapur",
                column: "PesananDapurId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPesananDapur_ProfilBisnisId",
                table: "ItemPesananDapur",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPesananPembelian_PesananPembelianId",
                table: "ItemPesananPembelian",
                column: "PesananPembelianId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemPesananPembelian_ProfilBisnisId",
                table: "ItemPesananPembelian",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemReturPenjualan_ProfilBisnisId",
                table: "ItemReturPenjualan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemReturPenjualan_ReturPenjualanId",
                table: "ItemReturPenjualan",
                column: "ReturPenjualanId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemStokOpname_ProfilBisnisId",
                table: "ItemStokOpname",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemStokOpname_StokOpnameId",
                table: "ItemStokOpname",
                column: "StokOpnameId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTransaksi_ProfilBisnisId",
                table: "ItemTransaksi",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTransaksi_TransaksiPenjualanId",
                table: "ItemTransaksi",
                column: "TransaksiPenjualanId");

            migrationBuilder.CreateIndex(
                name: "IX_KategoriProduk_ProfilBisnisId",
                table: "KategoriProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_KategoriProduk_ProfilBisnisId_KodeKategori",
                table: "KategoriProduk",
                columns: new[] { "ProfilBisnisId", "KodeKategori" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KomponenBundel_ProdukBundelId",
                table: "KomponenBundel",
                column: "ProdukBundelId");

            migrationBuilder.CreateIndex(
                name: "IX_KomponenBundel_ProfilBisnisId",
                table: "KomponenBundel",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_KomponenResep_BahanBakuId",
                table: "KomponenResep",
                column: "BahanBakuId");

            migrationBuilder.CreateIndex(
                name: "IX_KomponenResep_ProfilBisnisId",
                table: "KomponenResep",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_KomponenResep_ResepProdukId",
                table: "KomponenResep",
                column: "ResepProdukId");

            migrationBuilder.CreateIndex(
                name: "IX_KonfigurasiModulBisnis_ProfilBisnisId",
                table: "KonfigurasiModulBisnis",
                column: "ProfilBisnisId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KonversiSatuan_ProfilBisnisId",
                table: "KonversiSatuan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_LogAudit_KategoriAksi",
                table: "LogAudit",
                column: "KategoriAksi");

            migrationBuilder.CreateIndex(
                name: "IX_LogAudit_ProfilBisnisId",
                table: "LogAudit",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_LogAudit_ProfilBisnisId_DibuatPadaUtc",
                table: "LogAudit",
                columns: new[] { "ProfilBisnisId", "DibuatPadaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LogPerangkatKeras_ProfilBisnisId",
                table: "LogPerangkatKeras",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_MejaRestoran_ProfilBisnisId",
                table: "MejaRestoran",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_MerekProduk_ProfilBisnisId",
                table: "MerekProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_MetadataGambarProduk_ProfilBisnisId",
                table: "MetadataGambarProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_MutasiDompetPelanggan_ProfilBisnisId",
                table: "MutasiDompetPelanggan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_MutasiPoinLoyalitas_ProfilBisnisId",
                table: "MutasiPoinLoyalitas",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_NomorSeriStok_ProfilBisnisId",
                table: "NomorSeriStok",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_NomorSeriStok_ProfilBisnisId_NomorSeri",
                table: "NomorSeriStok",
                columns: new[] { "ProfilBisnisId", "NomorSeri" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpsiModifierProduk_ProdukId",
                table: "OpsiModifierProduk",
                column: "ProdukId");

            migrationBuilder.CreateIndex(
                name: "IX_OpsiModifierProduk_ProfilBisnisId",
                table: "OpsiModifierProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Pelanggan_ProfilBisnisId",
                table: "Pelanggan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Pelanggan_ProfilBisnisId_KodePelanggan",
                table: "Pelanggan",
                columns: new[] { "ProfilBisnisId", "KodePelanggan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pelanggan_TingkatKeanggotaanId",
                table: "Pelanggan",
                column: "TingkatKeanggotaanId");

            migrationBuilder.CreateIndex(
                name: "IX_Pemasok_ProfilBisnisId",
                table: "Pemasok",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Pemasok_ProfilBisnisId_KodePemasok",
                table: "Pemasok",
                columns: new[] { "ProfilBisnisId", "KodePemasok" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PembayaranTransaksi_ProfilBisnisId",
                table: "PembayaranTransaksi",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PembayaranTransaksi_TransaksiPenjualanId",
                table: "PembayaranTransaksi",
                column: "TransaksiPenjualanId");

            migrationBuilder.CreateIndex(
                name: "IX_PenerimaanBarang_ProfilBisnisId",
                table: "PenerimaanBarang",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PenerimaanBarang_ProfilBisnisId_NomorPenerimaan",
                table: "PenerimaanBarang",
                columns: new[] { "ProfilBisnisId", "NomorPenerimaan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PenggunaKasir_ProfilBisnisId",
                table: "PenggunaKasir",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PenggunaKasir_ProfilBisnisId_KodePengguna",
                table: "PenggunaKasir",
                columns: new[] { "ProfilBisnisId", "KodePengguna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerangkatKeras_ProfilBisnisId",
                table: "PerangkatKeras",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PergerakanStok_ProfilBisnisId",
                table: "PergerakanStok",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PergerakanStok_ProfilBisnisId_ProdukId_DibuatPadaUtc",
                table: "PergerakanStok",
                columns: new[] { "ProfilBisnisId", "ProdukId", "DibuatPadaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PeringatanAnomali_ProfilBisnisId",
                table: "PeringatanAnomali",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PeringatanAnomali_ProfilBisnisId_StatusInvestigasi_TerdeteksiPadaUtc",
                table: "PeringatanAnomali",
                columns: new[] { "ProfilBisnisId", "StatusInvestigasi", "TerdeteksiPadaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PesananDapur_ProfilBisnisId",
                table: "PesananDapur",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PesananDapur_ProfilBisnisId_NomorTiketDapur",
                table: "PesananDapur",
                columns: new[] { "ProfilBisnisId", "NomorTiketDapur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PesananPembelian_PemasokId",
                table: "PesananPembelian",
                column: "PemasokId");

            migrationBuilder.CreateIndex(
                name: "IX_PesananPembelian_ProfilBisnisId",
                table: "PesananPembelian",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PesananPembelian_ProfilBisnisId_NomorPo",
                table: "PesananPembelian",
                columns: new[] { "ProfilBisnisId", "NomorPo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PesanSinkronisasiLan_Arah_SudahTerkirimAtauDiproses",
                table: "PesanSinkronisasiLan",
                columns: new[] { "Arah", "SudahTerkirimAtauDiproses" });

            migrationBuilder.CreateIndex(
                name: "IX_PesanSinkronisasiLan_ProfilBisnisId",
                table: "PesanSinkronisasiLan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_PesanSinkronisasiLan_ProfilBisnisId_IdPesanUnik",
                table: "PesanSinkronisasiLan",
                columns: new[] { "ProfilBisnisId", "IdPesanUnik" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PiutangUsaha_ProfilBisnisId",
                table: "PiutangUsaha",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Produk_KategoriId",
                table: "Produk",
                column: "KategoriId");

            migrationBuilder.CreateIndex(
                name: "IX_Produk_MerekId",
                table: "Produk",
                column: "MerekId");

            migrationBuilder.CreateIndex(
                name: "IX_Produk_ProfilBisnisId",
                table: "Produk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_Produk_ProfilBisnisId_Barcode",
                table: "Produk",
                columns: new[] { "ProfilBisnisId", "Barcode" },
                unique: true,
                filter: "[Barcode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Produk_ProfilBisnisId_KodePlu",
                table: "Produk",
                columns: new[] { "ProfilBisnisId", "KodePlu" });

            migrationBuilder.CreateIndex(
                name: "IX_Produk_ProfilBisnisId_Sku",
                table: "Produk",
                columns: new[] { "ProfilBisnisId", "Sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Produk_SatuanDasarId",
                table: "Produk",
                column: "SatuanDasarId");

            migrationBuilder.CreateIndex(
                name: "IX_ProfilBisnis_KodeBisnis",
                table: "ProfilBisnis",
                column: "KodeBisnis",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResepProduk_ProfilBisnisId",
                table: "ResepProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ResepProduk_ProfilBisnisId_ProdukId",
                table: "ResepProduk",
                columns: new[] { "ProfilBisnisId", "ProdukId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservasiStok_ProfilBisnisId",
                table: "ReservasiStok",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturPenjualan_ProfilBisnisId",
                table: "ReturPenjualan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturPenjualan_ProfilBisnisId_NomorRetur",
                table: "ReturPenjualan",
                columns: new[] { "ProfilBisnisId", "NomorRetur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SatuanUkur_ProfilBisnisId",
                table: "SatuanUkur",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_SatuanUkur_ProfilBisnisId_KodeSatuan",
                table: "SatuanUkur",
                columns: new[] { "ProfilBisnisId", "KodeSatuan" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftKasir_KasirId",
                table: "ShiftKasir",
                column: "KasirId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftKasir_ProfilBisnisId",
                table: "ShiftKasir",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftKasir_ProfilBisnisId_KodeShift",
                table: "ShiftKasir",
                columns: new[] { "ProfilBisnisId", "KodeShift" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StokGudang_GudangId",
                table: "StokGudang",
                column: "GudangId");

            migrationBuilder.CreateIndex(
                name: "IX_StokGudang_ProdukId",
                table: "StokGudang",
                column: "ProdukId");

            migrationBuilder.CreateIndex(
                name: "IX_StokGudang_ProfilBisnisId",
                table: "StokGudang",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_StokGudang_ProfilBisnisId_GudangId_ProdukId_VarianProdukId",
                table: "StokGudang",
                columns: new[] { "ProfilBisnisId", "GudangId", "ProdukId", "VarianProdukId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StokOpname_ProfilBisnisId",
                table: "StokOpname",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_StokOpname_ProfilBisnisId_NomorOpname",
                table: "StokOpname",
                columns: new[] { "ProfilBisnisId", "NomorOpname" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TemplateStruk_ProfilBisnisId",
                table: "TemplateStruk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_TingkatKeanggotaan_ProfilBisnisId",
                table: "TingkatKeanggotaan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_KasirId",
                table: "TransaksiPenjualan",
                column: "KasirId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_PelangganId",
                table: "TransaksiPenjualan",
                column: "PelangganId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_ProfilBisnisId",
                table: "TransaksiPenjualan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_ProfilBisnisId_KunciIdempotensi",
                table: "TransaksiPenjualan",
                columns: new[] { "ProfilBisnisId", "KunciIdempotensi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_ProfilBisnisId_NomorFaktur",
                table: "TransaksiPenjualan",
                columns: new[] { "ProfilBisnisId", "NomorFaktur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransaksiPenjualan_ProfilBisnisId_WaktuTransaksiUtc",
                table: "TransaksiPenjualan",
                columns: new[] { "ProfilBisnisId", "WaktuTransaksiUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UmpanBalikPelanggan_ProfilBisnisId",
                table: "UmpanBalikPelanggan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_VarianProduk_ProdukId",
                table: "VarianProduk",
                column: "ProdukId");

            migrationBuilder.CreateIndex(
                name: "IX_VarianProduk_ProfilBisnisId",
                table: "VarianProduk",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_VarianProduk_ProfilBisnisId_SkuVarian",
                table: "VarianProduk",
                columns: new[] { "ProfilBisnisId", "SkuVarian" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VoucherPelanggan_ProfilBisnisId",
                table: "VoucherPelanggan",
                column: "ProfilBisnisId");

            migrationBuilder.CreateIndex(
                name: "IX_VoucherPelanggan_ProfilBisnisId_KodeVoucher",
                table: "VoucherPelanggan",
                columns: new[] { "ProfilBisnisId", "KodeVoucher" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ZonaMeja_ProfilBisnisId",
                table: "ZonaMeja",
                column: "ProfilBisnisId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AktivitasKas");

            migrationBuilder.DropTable(
                name: "AnggaranBisnis");

            migrationBuilder.DropTable(
                name: "AturanDeteksiFraud");

            migrationBuilder.DropTable(
                name: "AturanHappyHour");

            migrationBuilder.DropTable(
                name: "BatchStok");

            migrationBuilder.DropTable(
                name: "BebanOperasional");

            migrationBuilder.DropTable(
                name: "HadiahLoyalitas");

            migrationBuilder.DropTable(
                name: "HutangUsaha");

            migrationBuilder.DropTable(
                name: "ItemPenerimaanBarang");

            migrationBuilder.DropTable(
                name: "ItemPesananDapur");

            migrationBuilder.DropTable(
                name: "ItemPesananPembelian");

            migrationBuilder.DropTable(
                name: "ItemReturPenjualan");

            migrationBuilder.DropTable(
                name: "ItemStokOpname");

            migrationBuilder.DropTable(
                name: "ItemTransaksi");

            migrationBuilder.DropTable(
                name: "KomponenBundel");

            migrationBuilder.DropTable(
                name: "KomponenResep");

            migrationBuilder.DropTable(
                name: "KonfigurasiModulBisnis");

            migrationBuilder.DropTable(
                name: "KonversiSatuan");

            migrationBuilder.DropTable(
                name: "LogAudit");

            migrationBuilder.DropTable(
                name: "LogPerangkatKeras");

            migrationBuilder.DropTable(
                name: "MejaRestoran");

            migrationBuilder.DropTable(
                name: "MetadataGambarProduk");

            migrationBuilder.DropTable(
                name: "MutasiDompetPelanggan");

            migrationBuilder.DropTable(
                name: "MutasiPoinLoyalitas");

            migrationBuilder.DropTable(
                name: "NomorSeriStok");

            migrationBuilder.DropTable(
                name: "OpsiModifierProduk");

            migrationBuilder.DropTable(
                name: "PembayaranTransaksi");

            migrationBuilder.DropTable(
                name: "PerangkatKeras");

            migrationBuilder.DropTable(
                name: "PergerakanStok");

            migrationBuilder.DropTable(
                name: "PeringatanAnomali");

            migrationBuilder.DropTable(
                name: "PesanSinkronisasiLan");

            migrationBuilder.DropTable(
                name: "PiutangUsaha");

            migrationBuilder.DropTable(
                name: "ReservasiStok");

            migrationBuilder.DropTable(
                name: "ShiftKasir");

            migrationBuilder.DropTable(
                name: "StokGudang");

            migrationBuilder.DropTable(
                name: "TemplateStruk");

            migrationBuilder.DropTable(
                name: "UmpanBalikPelanggan");

            migrationBuilder.DropTable(
                name: "VarianProduk");

            migrationBuilder.DropTable(
                name: "VoucherPelanggan");

            migrationBuilder.DropTable(
                name: "ZonaMeja");

            migrationBuilder.DropTable(
                name: "PenerimaanBarang");

            migrationBuilder.DropTable(
                name: "PesananDapur");

            migrationBuilder.DropTable(
                name: "PesananPembelian");

            migrationBuilder.DropTable(
                name: "ReturPenjualan");

            migrationBuilder.DropTable(
                name: "StokOpname");

            migrationBuilder.DropTable(
                name: "BahanBaku");

            migrationBuilder.DropTable(
                name: "ResepProduk");

            migrationBuilder.DropTable(
                name: "ProfilBisnis");

            migrationBuilder.DropTable(
                name: "TransaksiPenjualan");

            migrationBuilder.DropTable(
                name: "Gudang");

            migrationBuilder.DropTable(
                name: "Produk");

            migrationBuilder.DropTable(
                name: "Pemasok");

            migrationBuilder.DropTable(
                name: "Pelanggan");

            migrationBuilder.DropTable(
                name: "PenggunaKasir");

            migrationBuilder.DropTable(
                name: "KategoriProduk");

            migrationBuilder.DropTable(
                name: "MerekProduk");

            migrationBuilder.DropTable(
                name: "SatuanUkur");

            migrationBuilder.DropTable(
                name: "TingkatKeanggotaan");
        }
    }
}
