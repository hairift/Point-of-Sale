using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Security;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan manajemen profil bisnis terisolasi beserta generator templat industri dan katalog awal berlisensi.
/// </summary>
public sealed class LayananProfilBisnis : ILayananProfilBisnis
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananAudit _audit;

    public LayananProfilBisnis(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananAudit audit)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _audit = audit;
    }

    public async Task<IReadOnlyList<ProfilBisnis>> AmbilSemuaProfilAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.ProfilBisnis
            .Include(x => x.KonfigurasiModul)
            .OrderBy(x => x.DibuatPadaUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProfilBisnis?> AmbilProfilDenganModulAsync(Guid profilBisnisId, CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.ProfilBisnis
            .Include(x => x.KonfigurasiModul)
            .FirstOrDefaultAsync(x => x.Id == profilBisnisId, cancellationToken);
    }

    public async Task<ProfilBisnis> BuatProfilDariTemplatAsync(
        string namaBisnis,
        JenisIndustri jenisIndustri,
        string alamat,
        string telepon,
        bool muatDataContohIndustri,
        CancellationToken cancellationToken = default)
    {
        var namaBersih = _keamanan.SanitasiTeksMasukan(namaBisnis, 150);
        if (string.IsNullOrWhiteSpace(namaBersih))
        {
            throw new PengecualianDomain("NAMA_BISNIS_KOSONG", "Nama profil bisnis tidak boleh kosong.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        var kodeBisnis = $"NX-{jenisIndustri.ToString()[..Math.Min(3, jenisIndustri.ToString().Length)].ToUpperInvariant()}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var fnb = jenisIndustri is JenisIndustri.KedaiKopi or JenisIndustri.Restoran or JenisIndustri.TokoRoti;

        var profil = new ProfilBisnis
        {
            KodeBisnis = kodeBisnis,
            NamaBisnis = namaBersih,
            JenisIndustri = jenisIndustri,
            Alamat = _keamanan.SanitasiTeksMasukan(alamat, 250),
            NomorTelepon = _keamanan.SanitasiTeksMasukan(telepon, 40),
            KodeMataUang = "IDR",
            KodeLokal = "id-ID",
            ZonaWaktuIana = "Asia/Jakarta",
            PersentasePajakDefault = 11m,
            PajakInklusif = fnb,
            PersentaseBiayaLayanan = jenisIndustri == JenisIndustri.Restoran ? 5m : 0m,
            KebijakanHargaPokok = KebijakanHargaPokok.Fifo,
            KebijakanPembulatan = KebijakanPembulatan.BulatSeratusTerdekat,
            JumlahDesimalMataUang = 0,
            Aktif = true
        };
        db.ProfilBisnis.Add(profil);

        var modul = new KonfigurasiModulBisnis
        {
            ProfilBisnisId = profil.Id,
            AktifkanMejaDanDapur = jenisIndustri is JenisIndustri.KedaiKopi or JenisIndustri.Restoran,
            AktifkanResepBahanBaku = fnb,
            AktifkanPelacakanBatchKadaluarsa = jenisIndustri is JenisIndustri.Apotek or JenisIndustri.Supermarket or JenisIndustri.Kelontong or JenisIndustri.TokoRoti,
            AktifkanPelacakanNomorSeri = jenisIndustri is JenisIndustri.Elektronik,
            AktifkanTimbanganDigital = jenisIndustri is JenisIndustri.Supermarket or JenisIndustri.Kelontong or JenisIndustri.Grosir,
            AktifkanProgramLoyalitas = true,
            AktifkanRadarAnomaliKasir = true,
            AktifkanSinkronisasiDapurLan = jenisIndustri is JenisIndustri.KedaiKopi or JenisIndustri.Restoran,
            PortSinkronisasiLan = 48120
        };
        db.KonfigurasiModulBisnis.Add(modul);

        // Akun awal Pemilik & Kasir agar terminal dapat langsung diautentikasi
        var (hashPemilik, saltPemilik) = _keamanan.BuatHashPin("123456");
        var pemilik = new PenggunaKasir
        {
            ProfilBisnisId = profil.Id,
            NamaLengkap = "Pemilik Toko",
            KodePengguna = "OWNER01",
            Peran = PeranPengguna.Pemilik,
            HakAkses = PetaHakAksesPeran.AmbilHakAksesBaku(PeranPengguna.Pemilik),
            HashPin = hashPemilik,
            SaltPin = saltPemilik,
            Aktif = true
        };
        var (hashKasir, saltKasir) = _keamanan.BuatHashPin("112233");
        var kasir = new PenggunaKasir
        {
            ProfilBisnisId = profil.Id,
            NamaLengkap = "Kasir Utama",
            KodePengguna = "KASIR01",
            Peran = PeranPengguna.Kasir,
            HakAkses = PetaHakAksesPeran.AmbilHakAksesBaku(PeranPengguna.Kasir),
            HashPin = hashKasir,
            SaltPin = saltKasir,
            Aktif = true
        };
        db.PenggunaKasir.AddRange(pemilik, kasir);

        // Gudang utama, satuan dasar, tingkat loyalitas, template struk, dan aturan radar anomali
        var gudangUtama = new Gudang
        {
            ProfilBisnisId = profil.Id,
            KodeGudang = "GDG-UTAMA",
            NamaGudang = "Toko & Gudang Utama",
            Alamat = profil.Alamat,
            GudangUtama = true,
            Aktif = true
        };
        db.Gudang.Add(gudangUtama);

        var satuanPcs = new SatuanUkur { ProfilBisnisId = profil.Id, KodeSatuan = "PCS", NamaSatuan = "Buah / Pcs", MendukungDesimal = false };
        var satuanCup = new SatuanUkur { ProfilBisnisId = profil.Id, KodeSatuan = "CUP", NamaSatuan = "Gelas / Cup", MendukungDesimal = false };
        var satuanKg = new SatuanUkur { ProfilBisnisId = profil.Id, KodeSatuan = "KG", NamaSatuan = "Kilogram", MendukungDesimal = true };
        var satuanBox = new SatuanUkur { ProfilBisnisId = profil.Id, KodeSatuan = "BOX", NamaSatuan = "Kotak / Dus", MendukungDesimal = false };
        db.SatuanUkur.AddRange(satuanPcs, satuanCup, satuanKg, satuanBox);

        db.TemplateStruk.Add(new TemplateStruk
        {
            ProfilBisnisId = profil.Id,
            NamaTemplate = "Termal 80mm Standar",
            LebarKarakter = 42,
            HeaderTambahan = profil.NamaBisnis,
            FooterTambahan = profil.PesanFooterStrukDefault,
            TemplateDefault = true
        });

        var tingkatReguler = new TingkatKeanggotaan { ProfilBisnisId = profil.Id, NamaTingkat = "Reguler", MinimalTotalBelanja = 0m, PengaliPoin = 1m };
        var tingkatPerak = new TingkatKeanggotaan { ProfilBisnisId = profil.Id, NamaTingkat = "Perak", MinimalTotalBelanja = 1_500_000m, PengaliPoin = 1.5m, DiskonOtomatisPersen = 2m };
        var tingkatEmas = new TingkatKeanggotaan { ProfilBisnisId = profil.Id, NamaTingkat = "Emas", MinimalTotalBelanja = 5_000_000m, PengaliPoin = 2m, DiskonOtomatisPersen = 5m };
        db.TingkatKeanggotaan.AddRange(tingkatReguler, tingkatPerak, tingkatEmas);

        TambahAturanRadarBaku(db, profil.Id);

        if (muatDataContohIndustri)
        {
            MuatKatalogContohIndustri(db, profil.Id, jenisIndustri, gudangUtama.Id, satuanPcs, satuanCup, satuanKg, tingkatReguler.Id, pemilik.Id);
        }

        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            profil.Id,
            pemilik.Id,
            pemilik.NamaLengkap,
            "PROFIL_BISNIS",
            nameof(ProfilBisnis),
            profil.Id.ToString(),
            $"Membuat profil bisnis '{profil.NamaBisnis}' dengan templat industri {profil.JenisIndustri}.",
            null,
            true,
            cancellationToken);

        profil.KonfigurasiModul = modul;
        return profil;
    }

    public async Task PerbaruiPengaturanBisnisAsync(
        ProfilBisnis profil,
        KonfigurasiModulBisnis modul,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var entriProfil = await db.ProfilBisnis.Include(x => x.KonfigurasiModul)
            .FirstOrDefaultAsync(x => x.Id == profil.Id, cancellationToken)
            ?? throw new PengecualianDomain("PROFIL_TIDAK_DITEMUKAN", "Profil bisnis tidak ditemukan.");

        entriProfil.NamaBisnis = _keamanan.SanitasiTeksMasukan(profil.NamaBisnis, 150);
        entriProfil.Alamat = _keamanan.SanitasiTeksMasukan(profil.Alamat, 250);
        entriProfil.NomorTelepon = _keamanan.SanitasiTeksMasukan(profil.NomorTelepon, 40);
        entriProfil.NpwpAtauNomorPajak = _keamanan.SanitasiTeksMasukan(profil.NpwpAtauNomorPajak, 60);
        entriProfil.KodeMataUang = profil.KodeMataUang;
        entriProfil.KodeLokal = profil.KodeLokal;
        entriProfil.ZonaWaktuIana = profil.ZonaWaktuIana;
        entriProfil.PersentasePajakDefault = Math.Clamp(profil.PersentasePajakDefault, 0m, 100m);
        entriProfil.PajakInklusif = profil.PajakInklusif;
        entriProfil.PersentaseBiayaLayanan = Math.Clamp(profil.PersentaseBiayaLayanan, 0m, 50m);
        entriProfil.KebijakanHargaPokok = profil.KebijakanHargaPokok;
        entriProfil.KebijakanPembulatan = profil.KebijakanPembulatan;
        entriProfil.PesanFooterStrukDefault = _keamanan.SanitasiTeksMasukan(profil.PesanFooterStrukDefault, 250);

        if (entriProfil.KonfigurasiModul is not null)
        {
            entriProfil.KonfigurasiModul.AktifkanMejaDanDapur = modul.AktifkanMejaDanDapur;
            entriProfil.KonfigurasiModul.AktifkanResepBahanBaku = modul.AktifkanResepBahanBaku;
            entriProfil.KonfigurasiModul.AktifkanPelacakanBatchKadaluarsa = modul.AktifkanPelacakanBatchKadaluarsa;
            entriProfil.KonfigurasiModul.AktifkanPelacakanNomorSeri = modul.AktifkanPelacakanNomorSeri;
            entriProfil.KonfigurasiModul.AktifkanTimbanganDigital = modul.AktifkanTimbanganDigital;
            entriProfil.KonfigurasiModul.AktifkanProgramLoyalitas = modul.AktifkanProgramLoyalitas;
            entriProfil.KonfigurasiModul.AktifkanRadarAnomaliKasir = modul.AktifkanRadarAnomaliKasir;
            entriProfil.KonfigurasiModul.AktifkanSinkronisasiDapurLan = modul.AktifkanSinkronisasiDapurLan;
            entriProfil.KonfigurasiModul.PortSinkronisasiLan = modul.PortSinkronisasiLan;
        }

        await db.SaveChangesAsync(cancellationToken);
        await _audit.CatatAsync(
            profil.Id,
            pelaksanaId,
            "Pengelola",
            "PENGATURAN_BISNIS",
            nameof(ProfilBisnis),
            profil.Id.ToString(),
            $"Memperbarui pengaturan bisnis '{entriProfil.NamaBisnis}' dan modul aktif.",
            null,
            true,
            cancellationToken);
    }

    private static void TambahAturanRadarBaku(NexoraDbContext db, Guid profilBisnisId)
    {
        db.AturanDeteksiFraud.AddRange(
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "VOID_BERULANG", NamaAturan = "Pembatalan Transaksi Berulang", Deskripsi = "Memantau frekuensi pembatalan transaksi oleh satu kasir dalam satu jendela waktu.", AmbangBatasFrekuensi = 3, AmbangBatasNilai = 0m, JendelaMenit = 120, BobotSkorRisiko = 30 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "RETUR_TIDAK_WAJAR", NamaAturan = "Pengembalian Dana Bernilai Besar", Deskripsi = "Memantau nilai atau frekuensi retur di atas ambang kewajaran operasional.", AmbangBatasFrekuensi = 2, AmbangBatasNilai = 250_000m, JendelaMenit = 240, BobotSkorRisiko = 35 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "DISKON_BERLEBIH", NamaAturan = "Pemberian Diskon di Atas Batas", Deskripsi = "Memantau persentase diskon transaksi yang melebihi kebijakan normal.", AmbangBatasFrekuensi = 1, AmbangBatasNilai = 30m, JendelaMenit = 60, BobotSkorRisiko = 25 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "UBAH_HARGA_MANUAL", NamaAturan = "Perubahan Harga Manual di Kasir", Deskripsi = "Memantau item yang harganya diturunkan secara manual saat checkout.", AmbangBatasFrekuensi = 1, AmbangBatasNilai = 15m, JendelaMenit = 60, BobotSkorRisiko = 25 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "LACI_BUKA_MANUAL", NamaAturan = "Pembukaan Laci Kas Manual Tanpa Penjualan", Deskripsi = "Memantau frekuensi pembukaan laci kasir manual berulang.", AmbangBatasFrekuensi = 3, AmbangBatasNilai = 0m, JendelaMenit = 120, BobotSkorRisiko = 25 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "SELISIH_KAS_SHIFT", NamaAturan = "Selisih Kas Penutupan Shift", Deskripsi = "Memantau kekurangan kas aktual terhadap kas diharapkan saat tutup shift.", AmbangBatasFrekuensi = 1, AmbangBatasNilai = 50_000m, JendelaMenit = 1440, BobotSkorRisiko = 35 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "PENYESUAIAN_STOK_BESAR", NamaAturan = "Pengurangan Stok Manual Tidak Wajar", Deskripsi = "Memantau penyesuaian pengurangan stok di luar transaksi penjualan.", AmbangBatasFrekuensi = 1, AmbangBatasNilai = 10m, JendelaMenit = 1440, BobotSkorRisiko = 30 },
            new AturanDeteksiFraud { ProfilBisnisId = profilBisnisId, KodeAturan = "JAM_TRANSAKSI_TIDAK_WAJAR", NamaAturan = "Aktivitas Transaksi Di Luar Jam Operasional", Deskripsi = "Memantau transaksi atau retur pada jam tutup (00:00-05:00 waktu lokal).", AmbangBatasFrekuensi = 1, AmbangBatasNilai = 0m, JendelaMenit = 60, BobotSkorRisiko = 20 }
        );
    }

    private static void MuatKatalogContohIndustri(
        NexoraDbContext db,
        Guid profilBisnisId,
        JenisIndustri jenisIndustri,
        Guid gudangUtamaId,
        SatuanUkur satuanPcs,
        SatuanUkur satuanCup,
        SatuanUkur satuanKg,
        Guid tingkatRegulerId,
        Guid pembuatId)
    {
        var katKopi = new KategoriProduk { ProfilBisnisId = profilBisnisId, KodeKategori = "MINUMAN", NamaKategori = "Minuman & Kopi", UrutanTampil = 1 };
        var katRoti = new KategoriProduk { ProfilBisnisId = profilBisnisId, KodeKategori = "PASTRY", NamaKategori = "Roti & Pastry", UrutanTampil = 2 };
        var katRitel = new KategoriProduk { ProfilBisnisId = profilBisnisId, KodeKategori = "RITEL", NamaKategori = "Perlengkapan & Ritel", UrutanTampil = 3 };
        db.KategoriProduk.AddRange(katKopi, katRoti, katRitel);

        var pemasok = new Pemasok
        {
            ProfilBisnisId = profilBisnisId,
            KodePemasok = "PMS-001",
            NamaPemasok = "PT Roastery & Bahan Pangan Nusantara",
            KontakNarahubung = "Bagian Penjualan B2B",
            Telepon = "021-5550192",
            Alamat = "Kawasan Industri Pergudangan Blok C2"
        };
        db.Pemasok.Add(pemasok);

        // Bahan baku resep untuk produk kedai kopi / roti
        var bahanEspresso = new BahanBaku { ProfilBisnisId = profilBisnisId, KodeBahan = "BHN-ESP", NamaBahan = "Biji Kopi Arabika Panggang", SatuanPakai = "gram", StokSaatIni = 5000m, BatasMinimum = 500m, BiayaPerSatuan = 320m };
        var bahanSusu = new BahanBaku { ProfilBisnisId = profilBisnisId, KodeBahan = "BHN-SUSU", NamaBahan = "Susu Segar UHT", SatuanPakai = "ml", StokSaatIni = 12000m, BatasMinimum = 2000m, BiayaPerSatuan = 22m };
        var bahanMatcha = new BahanBaku { ProfilBisnisId = profilBisnisId, KodeBahan = "BHN-MTC", NamaBahan = "Bubuk Matcha Uji", SatuanPakai = "gram", StokSaatIni = 1500m, BatasMinimum = 200m, BiayaPerSatuan = 950m };
        db.BahanBaku.AddRange(bahanEspresso, bahanSusu, bahanMatcha);

        // Produk contoh beserta path aset foto CC0 bawaan (avares://Nexora.Desktop/Assets/DemoProduk/...)
        var daftarContoh = new List<(string Sku, string Barcode, string Plu, string Nama, Guid KatId, Guid SatId, decimal Harga, decimal Hpp, decimal Stok, string? AsetFoto, string Stasiun, bool Resep, bool Serial)>
        {
            ("KP-ESP-01", "8991001000011", "101", "Espresso Ganda", katKopi.Id, satuanCup.Id, 24_000m, 7_200m, 120m, "avares://Nexora.Desktop/Assets/DemoProduk/kopi-espresso.jpg", "Bar Kopi", true, false),
            ("KP-LAT-02", "8991001000028", "102", "Caffe Latte Hangat", katKopi.Id, satuanCup.Id, 34_000m, 10_500m, 100m, "avares://Nexora.Desktop/Assets/DemoProduk/kopi-latte.jpg", "Bar Kopi", true, false),
            ("KP-CAP-03", "8991001000035", "103", "Cappuccino Klasik", katKopi.Id, satuanCup.Id, 32_000m, 9_800m, 95m, "avares://Nexora.Desktop/Assets/DemoProduk/kopi-cappuccino.jpg", "Bar Kopi", true, false),
            ("KP-MTC-04", "8991001000042", "104", "Es Matcha Latte", katKopi.Id, satuanCup.Id, 38_000m, 13_400m, 80m, "avares://Nexora.Desktop/Assets/DemoProduk/kopi-matcha.jpg", "Bar Kopi", true, false),
            ("RT-CRS-05", "8991001000059", "201", "Butter Croissant Panggang", katRoti.Id, satuanPcs.Id, 28_000m, 11_000m, 45m, "avares://Nexora.Desktop/Assets/DemoProduk/roti-croissant.jpg", "Oven Pastry", false, false),
            ("RT-SRD-06", "8991001000066", "202", "Roti Sourdough Artisan", katRoti.Id, satuanPcs.Id, 52_000m, 22_000m, 20m, "avares://Nexora.Desktop/Assets/DemoProduk/roti-sourdough.jpg", "Oven Pastry", false, false),
            ("RT-MFN-07", "8991001000073", "203", "Muffin Vanila Gula Halus", katRoti.Id, satuanPcs.Id, 26_000m, 9_500m, 36m, "avares://Nexora.Desktop/Assets/DemoProduk/roti-muffin.jpg", "Oven Pastry", false, false),
            ("RT-PST-08", "8991001000080", "204", "Aneka Danish Pastry", katRoti.Id, satuanPcs.Id, 31_000m, 12_500m, 30m, "avares://Nexora.Desktop/Assets/DemoProduk/roti-pastry.jpg", "Oven Pastry", false, false),
            ("RL-TEH-09", "8991001000097", "301", "Set Poci & Cangkir Keramik", katRitel.Id, satuanPcs.Id, 185_000m, 98_000m, 12m, "avares://Nexora.Desktop/Assets/DemoProduk/ritel-teh.jpg", "Ritel", false, false),
            ("RL-KBD-10", "8991001000103", "302", "Papan Ketik Kantor USB", katRitel.Id, satuanPcs.Id, 245_000m, 145_000m, 15m, "avares://Nexora.Desktop/Assets/DemoProduk/ritel-keyboard.jpg", "Ritel", false, jenisIndustri == JenisIndustri.Elektronik)
        };

        foreach (var item in daftarContoh)
        {
            var prod = new Produk
            {
                ProfilBisnisId = profilBisnisId,
                Sku = item.Sku,
                Barcode = item.Barcode,
                KodePlu = item.Plu,
                NamaProduk = item.Nama,
                Deskripsi = $"Katalog awal terverifikasi ({item.Sku})",
                KategoriId = item.KatId,
                SatuanDasarId = item.SatId,
                HargaJual = item.Harga,
                HargaPokokTerakhir = item.Hpp,
                HargaPokokRataRata = item.Hpp,
                BatasStokMinimum = 5m,
                LacakStok = true,
                GunakanResepBahanBaku = item.Resep,
                WajibNomorSeri = item.Serial,
                StasiunDapur = item.Stasiun,
                EstimasiMenitSaji = item.KatId == katKopi.Id ? 4 : 6,
                PathGambarUtama = item.AsetFoto,
                PathThumbnail = item.AsetFoto,
                TersediaUntukDijual = true,
                Aktif = true
            };
            db.Produk.Add(prod);

            if (item.KatId == katKopi.Id)
            {
                db.DaftarVarianSeedHelper(profilBisnisId, prod);
            }

            var batch = new BatchStok
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangUtamaId,
                ProdukId = prod.Id,
                NomorBatch = $"BATCH-AWAL-{item.Sku}",
                JumlahAwal = item.Stok,
                JumlahSisa = item.Stok,
                BiayaPerUnit = item.Hpp,
                TanggalKadaluarsa = item.KatId == katRoti.Id ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)) : null
            };
            db.BatchStok.Add(batch);

            db.StokGudang.Add(new StokGudang
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangUtamaId,
                ProdukId = prod.Id,
                JumlahTersedia = item.Stok,
                JumlahDireservasi = 0m,
                BiayaRataRataSaatIni = item.Hpp
            });

            db.PergerakanStok.Add(new PergerakanStok
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangUtamaId,
                ProdukId = prod.Id,
                BatchStokId = batch.Id,
                JenisPergerakan = JenisPergerakanStok.MasukPembelian,
                PerubahanKuantitas = item.Stok,
                StokSebelum = 0m,
                StokSesudah = item.Stok,
                BiayaPerUnit = item.Hpp,
                NomorReferensi = "SALDO-AWAL",
                Catatan = "Stok awal templat katalog industri",
                PenggunaId = pembuatId
            });

            if (item.Sku == "KP-LAT-02")
            {
                var resep = new ResepProduk
                {
                    ProfilBisnisId = profilBisnisId,
                    ProdukId = prod.Id,
                    NamaResep = "Resep Standar Caffe Latte",
                    PorsiHasil = 1m,
                    InstruksiSingkat = "Ekstrak 18g espresso 28 detik, tuang 180ml susu steam."
                };
                resep.DaftarKomponen.Add(new KomponenResep { ProfilBisnisId = profilBisnisId, ResepProdukId = resep.Id, BahanBakuId = bahanEspresso.Id, Takaran = 18m });
                resep.DaftarKomponen.Add(new KomponenResep { ProfilBisnisId = profilBisnisId, ResepProdukId = resep.Id, BahanBakuId = bahanSusu.Id, Takaran = 180m });
                db.ResepProduk.Add(resep);
            }
        }

        if (jenisIndustri is JenisIndustri.KedaiKopi or JenisIndustri.Restoran)
        {
            var zonaDalam = new ZonaMeja { ProfilBisnisId = profilBisnisId, NamaZona = "Ruang Utama", Urutan = 1 };
            var zonaTeras = new ZonaMeja { ProfilBisnisId = profilBisnisId, NamaZona = "Teras Depan", Urutan = 2 };
            db.ZonaMeja.AddRange(zonaDalam, zonaTeras);

            for (var i = 1; i <= 6; i++)
            {
                db.MejaRestoran.Add(new MejaRestoran
                {
                    ProfilBisnisId = profilBisnisId,
                    ZonaMejaId = i <= 4 ? zonaDalam.Id : zonaTeras.Id,
                    NomorMeja = $"M-{i:D2}",
                    KapasitasKursi = i % 2 == 0 ? 4 : 2,
                    Status = StatusMeja.Tersedia,
                    PosisiKolom = (i - 1) % 3,
                    PosisiBaris = (i - 1) / 3
                });
            }
        }

        db.Pelanggan.Add(new Pelanggan
        {
            ProfilBisnisId = profilBisnisId,
            KodePelanggan = "PLG-UMUM",
            NamaLengkap = "Pelanggan Umum",
            SegmenPelanggan = "Reguler",
            TingkatKeanggotaanId = tingkatRegulerId,
            Aktif = true
        });
    }
}

internal static class EkstensiSeedVarian
{
    public static void DaftarVarianSeedHelper(this NexoraDbContext db, Guid profilBisnisId, Produk prod)
    {
        db.VarianProduk.AddRange(
            new VarianProduk { ProfilBisnisId = profilBisnisId, ProdukId = prod.Id, NamaVarian = "Reguler (M)", SkuVarian = $"{prod.Sku}-M", SelisihHargaJual = 0m, Aktif = true },
            new VarianProduk { ProfilBisnisId = profilBisnisId, ProdukId = prod.Id, NamaVarian = "Besar (L)", SkuVarian = $"{prod.Sku}-L", SelisihHargaJual = 6_000m, Aktif = true }
        );
        db.OpsiModifierProduk.AddRange(
            new OpsiModifierProduk { ProfilBisnisId = profilBisnisId, ProdukId = prod.Id, GrupModifier = "Susu", NamaOpsi = "Susu Oat", TambahanHarga = 8_000m },
            new OpsiModifierProduk { ProfilBisnisId = profilBisnisId, ProdukId = prod.Id, GrupModifier = "Ekstra", NamaOpsi = "Tambah Shot Espresso", TambahanHarga = 7_000m }
        );
    }
}
