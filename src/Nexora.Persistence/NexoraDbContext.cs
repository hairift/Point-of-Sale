using Microsoft.EntityFrameworkCore;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;

namespace Nexora.Persistence;

/// <summary>
/// Konteks Entity Framework Core utama NEXORA dengan isolasi multi-bisnis, presisi decimal, dan konkurensi optimistik.
/// </summary>
public sealed class NexoraDbContext : DbContext
{
    public NexoraDbContext(DbContextOptions<NexoraDbContext> options) : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<KonverterDateTimeOffsetUtcTicks>();
        configurationBuilder.Properties<decimal>().HaveConversion<KonverterDesimalTitikTetap>();
    }

    public DbSet<ProfilBisnis> ProfilBisnis => Set<ProfilBisnis>();
    public DbSet<KonfigurasiModulBisnis> KonfigurasiModulBisnis => Set<KonfigurasiModulBisnis>();
    public DbSet<PenggunaKasir> PenggunaKasir => Set<PenggunaKasir>();
    public DbSet<LogAudit> LogAudit => Set<LogAudit>();

    public DbSet<KategoriProduk> KategoriProduk => Set<KategoriProduk>();
    public DbSet<MerekProduk> MerekProduk => Set<MerekProduk>();
    public DbSet<SatuanUkur> SatuanUkur => Set<SatuanUkur>();
    public DbSet<KonversiSatuan> KonversiSatuan => Set<KonversiSatuan>();
    public DbSet<Produk> Produk => Set<Produk>();
    public DbSet<VarianProduk> VarianProduk => Set<VarianProduk>();
    public DbSet<OpsiModifierProduk> OpsiModifierProduk => Set<OpsiModifierProduk>();
    public DbSet<KomponenBundel> KomponenBundel => Set<KomponenBundel>();
    public DbSet<MetadataGambarProduk> MetadataGambarProduk => Set<MetadataGambarProduk>();
    public DbSet<AturanHappyHour> AturanHappyHour => Set<AturanHappyHour>();

    public DbSet<Gudang> Gudang => Set<Gudang>();
    public DbSet<StokGudang> StokGudang => Set<StokGudang>();
    public DbSet<BatchStok> BatchStok => Set<BatchStok>();
    public DbSet<NomorSeriStok> NomorSeriStok => Set<NomorSeriStok>();
    public DbSet<PergerakanStok> PergerakanStok => Set<PergerakanStok>();
    public DbSet<StokOpname> StokOpname => Set<StokOpname>();
    public DbSet<ItemStokOpname> ItemStokOpname => Set<ItemStokOpname>();
    public DbSet<ReservasiStok> ReservasiStok => Set<ReservasiStok>();
    public DbSet<Pemasok> Pemasok => Set<Pemasok>();
    public DbSet<PesananPembelian> PesananPembelian => Set<PesananPembelian>();
    public DbSet<ItemPesananPembelian> ItemPesananPembelian => Set<ItemPesananPembelian>();
    public DbSet<PenerimaanBarang> PenerimaanBarang => Set<PenerimaanBarang>();
    public DbSet<ItemPenerimaanBarang> ItemPenerimaanBarang => Set<ItemPenerimaanBarang>();
    public DbSet<BahanBaku> BahanBaku => Set<BahanBaku>();
    public DbSet<ResepProduk> ResepProduk => Set<ResepProduk>();
    public DbSet<KomponenResep> KomponenResep => Set<KomponenResep>();

    public DbSet<ShiftKasir> ShiftKasir => Set<ShiftKasir>();
    public DbSet<AktivitasKas> AktivitasKas => Set<AktivitasKas>();
    public DbSet<TransaksiPenjualan> TransaksiPenjualan => Set<TransaksiPenjualan>();
    public DbSet<ItemTransaksi> ItemTransaksi => Set<ItemTransaksi>();
    public DbSet<PembayaranTransaksi> PembayaranTransaksi => Set<PembayaranTransaksi>();
    public DbSet<ReturPenjualan> ReturPenjualan => Set<ReturPenjualan>();
    public DbSet<ItemReturPenjualan> ItemReturPenjualan => Set<ItemReturPenjualan>();
    public DbSet<TemplateStruk> TemplateStruk => Set<TemplateStruk>();

    public DbSet<TingkatKeanggotaan> TingkatKeanggotaan => Set<TingkatKeanggotaan>();
    public DbSet<Pelanggan> Pelanggan => Set<Pelanggan>();
    public DbSet<MutasiPoinLoyalitas> MutasiPoinLoyalitas => Set<MutasiPoinLoyalitas>();
    public DbSet<HadiahLoyalitas> HadiahLoyalitas => Set<HadiahLoyalitas>();
    public DbSet<VoucherPelanggan> VoucherPelanggan => Set<VoucherPelanggan>();
    public DbSet<MutasiDompetPelanggan> MutasiDompetPelanggan => Set<MutasiDompetPelanggan>();
    public DbSet<UmpanBalikPelanggan> UmpanBalikPelanggan => Set<UmpanBalikPelanggan>();

    public DbSet<BebanOperasional> BebanOperasional => Set<BebanOperasional>();
    public DbSet<HutangUsaha> HutangUsaha => Set<HutangUsaha>();
    public DbSet<PiutangUsaha> PiutangUsaha => Set<PiutangUsaha>();
    public DbSet<AnggaranBisnis> AnggaranBisnis => Set<AnggaranBisnis>();

    public DbSet<ZonaMeja> ZonaMeja => Set<ZonaMeja>();
    public DbSet<MejaRestoran> MejaRestoran => Set<MejaRestoran>();
    public DbSet<PesananDapur> PesananDapur => Set<PesananDapur>();
    public DbSet<ItemPesananDapur> ItemPesananDapur => Set<ItemPesananDapur>();
    public DbSet<PesanSinkronisasiLan> PesanSinkronisasiLan => Set<PesanSinkronisasiLan>();

    public DbSet<AturanDeteksiFraud> AturanDeteksiFraud => Set<AturanDeteksiFraud>();
    public DbSet<PeringatanAnomali> PeringatanAnomali => Set<PeringatanAnomali>();
    public DbSet<PerangkatKeras> PerangkatKeras => Set<PerangkatKeras>();
    public DbSet<LogPerangkatKeras> LogPerangkatKeras => Set<LogPerangkatKeras>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var sekarangUtc = DateTimeOffset.UtcNow;
        foreach (var entri in ChangeTracker.Entries<EntitasDasar>())
        {
            if (entri.State == EntityState.Added)
            {
                if (entri.Entity.DibuatPadaUtc == default)
                {
                    entri.Entity.DibuatPadaUtc = sekarangUtc;
                }
            }
            else if (entri.State == EntityState.Modified)
            {
                entri.Entity.DiperbaruiPadaUtc = sekarangUtc;
                entri.Entity.VersiBaris += 1;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Konfigurasi kunci utama dan token konkurensi untuk seluruh turunan EntitasDasar
        foreach (var tipeEntitas in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(EntitasDasar).IsAssignableFrom(tipeEntitas.ClrType))
            {
                modelBuilder.Entity(tipeEntitas.ClrType).HasKey(nameof(EntitasDasar.Id));
                modelBuilder.Entity(tipeEntitas.ClrType)
                    .Property(nameof(EntitasDasar.VersiBaris))
                    .IsConcurrencyToken();
            }

            if (typeof(EntitasBisnisTerisolasi).IsAssignableFrom(tipeEntitas.ClrType))
            {
                modelBuilder.Entity(tipeEntitas.ClrType)
                    .HasIndex(nameof(EntitasBisnisTerisolasi.ProfilBisnisId));
            }
        }

        // Profil Bisnis & Modul
        modelBuilder.Entity<ProfilBisnis>(b =>
        {
            b.HasIndex(x => x.KodeBisnis).IsUnique();
            b.Property(x => x.NamaBisnis).HasMaxLength(160).IsRequired();
            b.Property(x => x.KodeMataUang).HasMaxLength(8).IsRequired();
            b.HasOne(x => x.KonfigurasiModul)
                .WithOne()
                .HasForeignKey<KonfigurasiModulBisnis>(m => m.ProfilBisnisId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PenggunaKasir>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodePengguna }).IsUnique();
            b.Property(x => x.NamaLengkap).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<LogAudit>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.DibuatPadaUtc });
            b.HasIndex(x => x.KategoriAksi);
        });

        // Produk & Katalog
        modelBuilder.Entity<KategoriProduk>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeKategori }).IsUnique());

        modelBuilder.Entity<SatuanUkur>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeSatuan }).IsUnique());

        modelBuilder.Entity<Produk>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.Sku }).IsUnique();
            b.HasIndex(x => new { x.ProfilBisnisId, x.Barcode }).IsUnique().HasFilter("[Barcode] IS NOT NULL");
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodePlu });
            b.ToTable(t => t.HasCheckConstraint("CK_Produk_HargaJual_NonNegatif", "[HargaJual] >= 0"));

            b.HasOne(x => x.Kategori).WithMany().HasForeignKey(x => x.KategoriId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Merek).WithMany().HasForeignKey(x => x.MerekId).OnDelete(DeleteBehavior.SetNull);
            b.HasOne(x => x.SatuanDasar).WithMany().HasForeignKey(x => x.SatuanDasarId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.DaftarVarian).WithOne(v => v.Produk).HasForeignKey(v => v.ProdukId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.DaftarModifier).WithOne().HasForeignKey(m => m.ProdukId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.KomponenBundel).WithOne().HasForeignKey(k => k.ProdukBundelId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VarianProduk>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.SkuVarian }).IsUnique());

        // Inventori & Gudang
        modelBuilder.Entity<Gudang>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeGudang }).IsUnique());

        modelBuilder.Entity<StokGudang>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.GudangId, x.ProdukId, x.VarianProdukId }).IsUnique();
            b.HasOne(x => x.Gudang).WithMany().HasForeignKey(x => x.GudangId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Produk).WithMany().HasForeignKey(x => x.ProdukId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BatchStok>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.GudangId, x.ProdukId, x.DiterimaPadaUtc });
            b.ToTable(t => t.HasCheckConstraint("CK_BatchStok_JumlahSisa_NonNegatif", "[JumlahSisa] >= 0"));
        });

        modelBuilder.Entity<NomorSeriStok>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorSeri }).IsUnique());

        modelBuilder.Entity<PergerakanStok>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.ProdukId, x.DibuatPadaUtc }));

        modelBuilder.Entity<StokOpname>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorOpname }).IsUnique();
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.StokOpnameId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Pemasok>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodePemasok }).IsUnique());

        modelBuilder.Entity<PesananPembelian>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorPo }).IsUnique();
            b.HasOne(x => x.Pemasok).WithMany().HasForeignKey(x => x.PemasokId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.PesananPembelianId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PenerimaanBarang>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorPenerimaan }).IsUnique();
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.PenerimaanBarangId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ResepProduk>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.ProdukId }).IsUnique();
            b.HasMany(x => x.DaftarKomponen).WithOne().HasForeignKey(k => k.ResepProdukId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<KomponenResep>(b =>
            b.HasOne(x => x.BahanBaku).WithMany().HasForeignKey(x => x.BahanBakuId).OnDelete(DeleteBehavior.Restrict));

        // Transaksi & Kasir
        modelBuilder.Entity<ShiftKasir>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeShift }).IsUnique();
            b.HasOne(x => x.Kasir).WithMany().HasForeignKey(x => x.KasirId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransaksiPenjualan>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorFaktur }).IsUnique();
            b.HasIndex(x => new { x.ProfilBisnisId, x.KunciIdempotensi }).IsUnique();
            b.HasIndex(x => new { x.ProfilBisnisId, x.WaktuTransaksiUtc });
            b.ToTable(t => t.HasCheckConstraint("CK_Transaksi_TotalAkhir_NonNegatif", "[TotalAkhir] >= 0"));

            b.HasOne(x => x.Kasir).WithMany().HasForeignKey(x => x.KasirId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Pelanggan).WithMany().HasForeignKey(x => x.PelangganId).OnDelete(DeleteBehavior.SetNull);
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.TransaksiPenjualanId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.DaftarPembayaran).WithOne().HasForeignKey(p => p.TransaksiPenjualanId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReturPenjualan>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorRetur }).IsUnique();
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.ReturPenjualanId).OnDelete(DeleteBehavior.Cascade);
        });

        // CRM & Keuangan
        modelBuilder.Entity<Pelanggan>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodePelanggan }).IsUnique();
            b.HasOne(x => x.TingkatKeanggotaan).WithMany().HasForeignKey(x => x.TingkatKeanggotaanId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<VoucherPelanggan>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeVoucher }).IsUnique());

        modelBuilder.Entity<AnggaranBisnis>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.Tahun, x.Bulan, x.Kategori }).IsUnique());

        // Restoran, KDS & LAN Sync
        modelBuilder.Entity<PesananDapur>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.NomorTiketDapur }).IsUnique();
            b.HasMany(x => x.DaftarItem).WithOne().HasForeignKey(i => i.PesananDapurId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PesanSinkronisasiLan>(b =>
        {
            b.HasIndex(x => new { x.ProfilBisnisId, x.IdPesanUnik }).IsUnique();
            b.HasIndex(x => new { x.Arah, x.SudahTerkirimAtauDiproses });
        });

        // Radar Fraud & Perangkat
        modelBuilder.Entity<AturanDeteksiFraud>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.KodeAturan }).IsUnique());

        modelBuilder.Entity<PeringatanAnomali>(b =>
            b.HasIndex(x => new { x.ProfilBisnisId, x.StatusInvestigasi, x.TerdeteksiPadaUtc }));
    }
}
