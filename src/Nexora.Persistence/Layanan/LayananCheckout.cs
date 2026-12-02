using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;

namespace Nexora.Persistence.Layanan;

/// <summary>
/// Layanan checkout POS atomik dengan perhitungan decimal presisi, FIFO/rata-rata HPP, idempotensi, dan pembatalan/retur terotorisasi.
/// </summary>
public sealed class LayananCheckout : ILayananCheckout
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILayananKeamanan _keamanan;
    private readonly ILayananKasir _layananKasir;
    private readonly ILayananAudit _audit;
    private readonly IValidator<PermintaanCheckout> _validatorCheckout;

    public LayananCheckout(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILayananKeamanan keamanan,
        ILayananKasir layananKasir,
        ILayananAudit audit,
        IValidator<PermintaanCheckout> validatorCheckout)
    {
        _pabrikDb = pabrikDb;
        _keamanan = keamanan;
        _layananKasir = layananKasir;
        _audit = audit;
        _validatorCheckout = validatorCheckout;
    }

    public async Task<Produk?> CariProdukBerdasarkanKodeAsync(
        Guid profilBisnisId,
        string kodeBarcodeAtauSkuAtauPlu,
        CancellationToken cancellationToken = default)
    {
        var kode = kodeBarcodeAtauSkuAtauPlu.Trim();
        if (string.IsNullOrWhiteSpace(kode))
        {
            return null;
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var produk = await db.Produk
            .Include(x => x.Kategori)
            .Include(x => x.DaftarVarian)
            .Include(x => x.DaftarModifier)
            .FirstOrDefaultAsync(x =>
                x.ProfilBisnisId == profilBisnisId &&
                x.Aktif &&
                x.TersediaUntukDijual &&
                (x.Barcode == kode || x.Sku == kode || x.KodePlu == kode),
                cancellationToken);

        if (produk is not null)
        {
            return produk;
        }

        var varian = await db.VarianProduk.AsNoTracking()
            .FirstOrDefaultAsync(v =>
                v.ProfilBisnisId == profilBisnisId &&
                v.Aktif &&
                (v.BarcodeVarian == kode || v.SkuVarian == kode),
                cancellationToken);

        if (varian is null)
        {
            return null;
        }

        return await db.Produk
            .Include(x => x.Kategori)
            .Include(x => x.DaftarVarian)
            .Include(x => x.DaftarModifier)
            .FirstOrDefaultAsync(x => x.Id == varian.ProdukId && x.Aktif, cancellationToken);
    }

    public async Task<RingkasanPerhitunganKeranjang> HitungKeranjangAsync(
        PermintaanHitungKeranjang permintaan,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var profil = await db.ProfilBisnis.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == permintaan.ProfilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PROFIL_TIDAK_DITEMUKAN", "Profil bisnis tidak ditemukan.");

        return await HitungInternalAsync(db, profil, permintaan, cancellationToken);
    }

    public async Task<TransaksiPenjualan> ProsesCheckoutAsync(
        PermintaanCheckout permintaan,
        CancellationToken cancellationToken = default)
    {
        var hasilValidasi = await _validatorCheckout.ValidateAsync(permintaan, cancellationToken);
        if (!hasilValidasi.IsValid)
        {
            throw new PengecualianDomain("VALIDASI_CHECKOUT_GAGAL", hasilValidasi.Errors[0].ErrorMessage);
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var sudahAda = await db.TransaksiPenjualan.AsNoTracking()
            .AnyAsync(t => t.ProfilBisnisId == permintaan.ProfilBisnisId &&
                           t.KunciIdempotensi == permintaan.KunciIdempotensi &&
                           t.Status != StatusTransaksi.Diparkir,
                cancellationToken);
        if (sudahAda)
        {
            throw new PengecualianTransaksiDuplikat(permintaan.KunciIdempotensi);
        }

        var profil = await db.ProfilBisnis.Include(x => x.KonfigurasiModul)
            .FirstOrDefaultAsync(x => x.Id == permintaan.ProfilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PROFIL_TIDAK_DITEMUKAN", "Profil bisnis tidak ditemukan.");

        var kasir = await db.PenggunaKasir
            .FirstOrDefaultAsync(x => x.Id == permintaan.KasirId && x.ProfilBisnisId == permintaan.ProfilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("KASIR_TIDAK_DITEMUKAN", "Profil kasir tidak ditemukan.");
        _keamanan.PastikanIzin(kasir, HakAkses.TransaksiKasir, "Menyelesaikan transaksi penjualan");

        var ringkasan = await HitungInternalAsync(
            db,
            profil,
            new PermintaanHitungKeranjang(
                permintaan.ProfilBisnisId,
                permintaan.DaftarItem,
                permintaan.DiskonTransaksiNominal,
                permintaan.PersentaseDiskonTransaksi,
                permintaan.KodeVoucher,
                permintaan.Tip,
                permintaan.TerapkanBiayaLayanan),
            cancellationToken);

        // Cek otorisasi tambahan jika ada penurunan harga manual atau diskon di atas 15%
        var adaUbahHarga = ringkasan.DaftarItem.Any(i => i.HargaDiubahManual);
        var diskonPersenEfektif = ringkasan.Subtotal > 0m ? (ringkasan.TotalDiskon / ringkasan.Subtotal) * 100m : 0m;
        if ((adaUbahHarga && !_keamanan.MilikiIzin(kasir, HakAkses.UbahHargaManual)) ||
            (diskonPersenEfektif > 15m && !_keamanan.MilikiIzin(kasir, HakAkses.DiskonBesar)))
        {
            var otorisator = !string.IsNullOrWhiteSpace(permintaan.PinOtorisatorOverrideHargaAtauDiskon)
                ? await _layananKasir.VerifikasiPinOtorisasiAsync(
                    permintaan.ProfilBisnisId,
                    permintaan.PinOtorisatorOverrideHargaAtauDiskon,
                    adaUbahHarga ? HakAkses.UbahHargaManual : HakAkses.DiskonBesar,
                    cancellationToken)
                : null;

            if (otorisator is null)
            {
                throw new PengecualianOtorisasi("Perubahan harga manual atau diskon di atas 15% memerlukan PIN otorisasi Supervisor/Manajer.");
            }
        }

        // Hitung nilai penukaran poin (1 poin = Rp 100) jika digunakan
        var nilaiTukarPoin = Math.Max(0m, permintaan.PoinLoyalitasDitukar) * 100m;
        var totalPembayaranMasuk = permintaan.DaftarPembayaran.Sum(p => Math.Max(0m, p.Nominal)) + nilaiTukarPoin;
        var adaTempo = permintaan.DaftarPembayaran.Any(p => p.Metode == MetodePembayaran.KreditTempo);

        if (totalPembayaranMasuk + 0.01m < ringkasan.TotalAkhir && !adaTempo)
        {
            throw new PengecualianDomain(
                "PEMBAYARAN_KURANG",
                $"Total pembayaran ({totalPembayaranMasuk:N0}) kurang dari tagihan ({ringkasan.TotalAkhir:N0}).");
        }

        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        // Lepas transaksi diparkir dan reservasinya jika melanjutkan transaksi parkir
        if (permintaan.TransaksiDiparkirId.HasValue)
        {
            var parkirLama = await db.TransaksiPenjualan
                .FirstOrDefaultAsync(x => x.Id == permintaan.TransaksiDiparkirId.Value &&
                                          x.ProfilBisnisId == permintaan.ProfilBisnisId &&
                                          x.Status == StatusTransaksi.Diparkir,
                    cancellationToken);
            if (parkirLama is not null)
            {
                var reservasiLama = await db.ReservasiStok
                    .Where(r => r.TransaksiId == parkirLama.Id && r.Aktif)
                    .ToListAsync(cancellationToken);
                foreach (var res in reservasiLama)
                {
                    var sg = await db.StokGudang.FirstOrDefaultAsync(
                        s => s.ProfilBisnisId == permintaan.ProfilBisnisId &&
                             s.GudangId == res.GudangId &&
                             s.ProdukId == res.ProdukId,
                        cancellationToken);
                    if (sg is not null)
                    {
                        sg.JumlahDireservasi = Math.Max(0m, sg.JumlahDireservasi - res.Kuantitas);
                    }
                    res.Aktif = false;
                }
                db.TransaksiPenjualan.Remove(parkirLama);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var nomorFaktur = await BuatNomorFakturBerikutnyaAsync(db, profil, cancellationToken);
        var kembalianTunai = 0m;
        foreach (var p in permintaan.DaftarPembayaran)
        {
            if (p.Metode == MetodePembayaran.Tunai && p.UangDiterima > p.Nominal)
            {
                kembalianTunai += p.UangDiterima - p.Nominal;
            }
        }

        var transaksi = new TransaksiPenjualan
        {
            ProfilBisnisId = permintaan.ProfilBisnisId,
            NomorFaktur = nomorFaktur,
            KunciIdempotensi = permintaan.KunciIdempotensi,
            KasirId = permintaan.KasirId,
            ShiftKasirId = permintaan.ShiftKasirId,
            GudangId = permintaan.GudangId,
            PelangganId = permintaan.PelangganId,
            MejaRestoranId = permintaan.MejaRestoranId,
            JenisLayanan = permintaan.JenisLayanan,
            Status = adaTempo && totalPembayaranMasuk < ringkasan.TotalAkhir
                ? StatusTransaksi.SebagianDibayar
                : StatusTransaksi.Selesai,
            WaktuTransaksiUtc = DateTimeOffset.UtcNow,
            Subtotal = ringkasan.Subtotal,
            TotalDiskon = ringkasan.TotalDiskon + ringkasan.PotonganVoucher + nilaiTukarPoin,
            BiayaLayanan = ringkasan.BiayaLayanan,
            TotalPajak = ringkasan.TotalPajak,
            Tip = ringkasan.Tip,
            Pembulatan = ringkasan.Pembulatan,
            TotalAkhir = ringkasan.TotalAkhir,
            TotalDibayar = totalPembayaranMasuk,
            Kembalian = kembalianTunai,
            KodeMataUang = profil.KodeMataUang,
            CatatanTransaksi = _keamanan.SanitasiTeksMasukan(permintaan.CatatanTransaksi, 300)
        };

        var totalHppTransaksi = 0m;
        var itemDapurKandidat = new List<(string Nama, decimal Qty, string? Catatan, string Stasiun)>();

        for (var idx = 0; idx < ringkasan.DaftarItem.Count; idx++)
        {
            var itemHitung = ringkasan.DaftarItem[idx];
            var masukan = permintaan.DaftarItem[idx];
            var produk = await db.Produk.FirstAsync(p => p.Id == itemHitung.ProdukId, cancellationToken);

            var pengaliVarian = 1m;
            if (itemHitung.VarianProdukId.HasValue)
            {
                var varian = await db.VarianProduk.FirstOrDefaultAsync(v => v.Id == itemHitung.VarianProdukId.Value, cancellationToken);
                if (varian is not null && varian.PengurangAtauPengaliStok > 0m)
                {
                    pengaliVarian = varian.PengurangAtauPengaliStok;
                }
            }

            var qtyStokKeluar = itemHitung.Kuantitas * pengaliVarian;
            var hppTotalItem = 0m;

            if (produk.LacakStok)
            {
                hppTotalItem = await KurangiStokDanHitungHppAsync(
                    db,
                    profil,
                    permintaan.GudangId,
                    produk,
                    itemHitung.VarianProdukId,
                    qtyStokKeluar,
                    nomorFaktur,
                    masukan.NomorSeri,
                    permintaan.KasirId,
                    transaksi.Id,
                    cancellationToken);
            }
            else
            {
                hppTotalItem = produk.HargaPokokRataRata * itemHitung.Kuantitas;
            }

            if (produk.GunakanResepBahanBaku)
            {
                await KurangiBahanBakuResepAsync(db, profil.Id, produk.Id, itemHitung.Kuantitas, cancellationToken);
            }

            var hppPerUnit = itemHitung.Kuantitas > 0m ? Math.Round(hppTotalItem / itemHitung.Kuantitas, 4) : 0m;
            totalHppTransaksi += hppTotalItem;

            transaksi.DaftarItem.Add(new ItemTransaksi
            {
                ProfilBisnisId = profil.Id,
                TransaksiPenjualanId = transaksi.Id,
                ProdukId = produk.Id,
                VarianProdukId = itemHitung.VarianProdukId,
                SkuSnapshot = itemHitung.Sku,
                NamaProdukSnapshot = itemHitung.NamaProduk,
                DeskripsiModifier = itemHitung.DeskripsiModifier,
                Kuantitas = itemHitung.Kuantitas,
                HargaSatuan = itemHitung.HargaSatuanEfektif,
                HargaDiubahManual = itemHitung.HargaDiubahManual,
                HargaKatalogAsli = itemHitung.HargaSatuanDasar,
                DiskonBaris = itemHitung.DiskonBarisTotal + itemHitung.DiskonHappyHour,
                PajakBaris = itemHitung.PajakBaris,
                TotalBaris = itemHitung.TotalBaris,
                HppPerUnitSnapshot = hppPerUnit,
                TotalHppBaris = hppTotalItem,
                NomorSeriTerjual = masukan.NomorSeri
            });

            if (!string.IsNullOrWhiteSpace(produk.StasiunDapur))
            {
                itemDapurKandidat.Add((itemHitung.NamaProduk, itemHitung.Kuantitas, itemHitung.DeskripsiModifier, produk.StasiunDapur!));
            }
        }

        transaksi.TotalHpp = totalHppTransaksi;

        // Catat metode pembayaran & mutasi dompet/voucher/piutang
        var kasTunaiMasukNet = 0m;
        foreach (var mp in permintaan.DaftarPembayaran)
        {
            var kembalianBaris = mp.Metode == MetodePembayaran.Tunai && mp.UangDiterima > mp.Nominal
                ? mp.UangDiterima - mp.Nominal
                : 0m;
            var diterima = mp.UangDiterima > 0m ? mp.UangDiterima : mp.Nominal;

            if (mp.Metode == MetodePembayaran.Tunai)
            {
                kasTunaiMasukNet += mp.Nominal;
            }
            else if (mp.Metode == MetodePembayaran.DompetPelanggan)
            {
                if (!permintaan.PelangganId.HasValue)
                {
                    throw new PengecualianDomain("PELANGGAN_WAJIB", "Pembayaran dompet pelanggan memerlukan data pelanggan.");
                }
                var plgDompet = await db.Pelanggan.FirstAsync(p => p.Id == permintaan.PelangganId.Value, cancellationToken);
                if (plgDompet.SaldoDompet < mp.Nominal)
                {
                    throw new PengecualianDomain("SALDO_DOMPET_KURANG", "Saldo dompet kredit toko pelanggan tidak mencukupi.");
                }
                plgDompet.SaldoDompet -= mp.Nominal;
                db.MutasiDompetPelanggan.Add(new MutasiDompetPelanggan
                {
                    ProfilBisnisId = profil.Id,
                    PelangganId = plgDompet.Id,
                    TransaksiPenjualanId = transaksi.Id,
                    NominalPerubahan = -mp.Nominal,
                    SaldoSesudah = plgDompet.SaldoDompet,
                    Keterangan = $"Pembayaran faktur {nomorFaktur}"
                });
            }
            else if (mp.Metode == MetodePembayaran.KreditTempo)
            {
                if (!permintaan.PelangganId.HasValue)
                {
                    throw new PengecualianDomain("PELANGGAN_WAJIB", "Penjualan kredit tempo memerlukan pelanggan terdaftar.");
                }
                db.PiutangUsaha.Add(new PiutangUsaha
                {
                    ProfilBisnisId = profil.Id,
                    PelangganId = permintaan.PelangganId.Value,
                    TransaksiPenjualanId = transaksi.Id,
                    NomorFaktur = nomorFaktur,
                    TotalPiutang = mp.Nominal,
                    TotalTertagih = 0m,
                    JatuhTempoUtc = DateTimeOffset.UtcNow.AddDays(14)
                });
            }

            transaksi.DaftarPembayaran.Add(new PembayaranTransaksi
            {
                ProfilBisnisId = profil.Id,
                TransaksiPenjualanId = transaksi.Id,
                Metode = mp.Metode,
                Nominal = mp.Nominal,
                UangDiterima = diterima,
                Kembalian = kembalianBaris,
                NomorReferensi = _keamanan.SanitasiTeksMasukan(mp.NomorReferensi, 80),
                CatatanPembayaran = _keamanan.SanitasiTeksMasukan(mp.Catatan, 200)
            });
        }

        // Tandai voucher terpakai bila ada
        if (!string.IsNullOrWhiteSpace(permintaan.KodeVoucher))
        {
            var kodeVoucher = permintaan.KodeVoucher.Trim().ToUpperInvariant();
            var voucher = await db.VoucherPelanggan.FirstOrDefaultAsync(
                v => v.ProfilBisnisId == profil.Id && v.KodeVoucher == kodeVoucher && !v.SudahDigunakan,
                cancellationToken);
            if (voucher is not null)
            {
                voucher.SudahDigunakan = true;
                voucher.DigunakanPadaTransaksiId = transaksi.Id;
            }
        }

        // Perbarui statistik dan poin loyalitas pelanggan
        if (permintaan.PelangganId.HasValue)
        {
            var pelanggan = await db.Pelanggan.Include(p => p.TingkatKeanggotaan)
                .FirstOrDefaultAsync(p => p.Id == permintaan.PelangganId.Value && p.ProfilBisnisId == profil.Id, cancellationToken);
            if (pelanggan is not null)
            {
                if (permintaan.PoinLoyalitasDitukar > 0m)
                {
                    if (pelanggan.SaldoPoin < permintaan.PoinLoyalitasDitukar)
                    {
                        throw new PengecualianDomain("POIN_TIDAK_CUKUP", "Saldo poin loyalitas pelanggan tidak mencukupi.");
                    }
                    pelanggan.SaldoPoin -= permintaan.PoinLoyalitasDitukar;
                    db.MutasiPoinLoyalitas.Add(new MutasiPoinLoyalitas
                    {
                        ProfilBisnisId = profil.Id,
                        PelangganId = pelanggan.Id,
                        TransaksiPenjualanId = transaksi.Id,
                        PerubahanPoin = -permintaan.PoinLoyalitasDitukar,
                        SaldoSesudah = pelanggan.SaldoPoin,
                        Keterangan = $"Penukaran poin faktur {nomorFaktur}"
                    });
                }

                pelanggan.TotalAkumulasiBelanja += ringkasan.TotalAkhir;
                pelanggan.JumlahKunjungan += 1;
                pelanggan.KunjunganTerakhirUtc = DateTimeOffset.UtcNow;

                if (profil.KonfigurasiModul?.AktifkanProgramLoyalitas == true && ringkasan.TotalAkhir >= 10_000m)
                {
                    var pengali = pelanggan.TingkatKeanggotaan?.PengaliPoin ?? 1m;
                    var poinBaru = Math.Floor((ringkasan.TotalAkhir / 10_000m) * pengali);
                    if (poinBaru > 0m)
                    {
                        pelanggan.SaldoPoin += poinBaru;
                        db.MutasiPoinLoyalitas.Add(new MutasiPoinLoyalitas
                        {
                            ProfilBisnisId = profil.Id,
                            PelangganId = pelanggan.Id,
                            TransaksiPenjualanId = transaksi.Id,
                            PerubahanPoin = poinBaru,
                            SaldoSesudah = pelanggan.SaldoPoin,
                            Keterangan = $"Perolehan poin transaksi {nomorFaktur}"
                        });
                    }
                }

                // Evaluasi naik tingkat keanggotaan otomatis
                var tingkatBaru = await db.TingkatKeanggotaan
                    .Where(t => t.ProfilBisnisId == profil.Id && t.MinimalTotalBelanja <= pelanggan.TotalAkumulasiBelanja)
                    .OrderByDescending(t => t.MinimalTotalBelanja)
                    .FirstOrDefaultAsync(cancellationToken);
                if (tingkatBaru is not null)
                {
                    pelanggan.TingkatKeanggotaanId = tingkatBaru.Id;
                }
            }
        }

        // Perbarui ekspektasi kas laci shift kasir
        if (permintaan.ShiftKasirId.HasValue && kasTunaiMasukNet > 0m)
        {
            var shift = await db.ShiftKasir.FirstOrDefaultAsync(
                s => s.Id == permintaan.ShiftKasirId.Value && s.ProfilBisnisId == profil.Id && s.MasihTerbuka,
                cancellationToken);
            if (shift is not null)
            {
                shift.KasDiharapkan += kasTunaiMasukNet;
            }
        }

        // Perbarui status meja restoran bila dine-in
        string? nomorMejaLabel = null;
        if (permintaan.MejaRestoranId.HasValue)
        {
            var meja = await db.MejaRestoran.FirstOrDefaultAsync(
                m => m.Id == permintaan.MejaRestoranId.Value && m.ProfilBisnisId == profil.Id,
                cancellationToken);
            if (meja is not null)
            {
                nomorMejaLabel = meja.NomorMeja;
                meja.Status = StatusMeja.Terisi;
                meja.TransaksiAktifId = transaksi.Id;
            }
        }

        // Buat tiket dapur KDS & antrean sinkronisasi LAN bila modul aktif
        if (profil.KonfigurasiModul?.AktifkanMejaDanDapur == true && itemDapurKandidat.Count > 0)
        {
            var tiket = new PesananDapur
            {
                ProfilBisnisId = profil.Id,
                NomorTiketDapur = $"KDS-{DateTime.UtcNow:HHmmss}-{transaksi.Id.ToString()[..4].ToUpperInvariant()}",
                TransaksiPenjualanId = transaksi.Id,
                NomorFaktur = nomorFaktur,
                LabelMejaAtauPelanggan = nomorMejaLabel is not null ? $"Meja {nomorMejaLabel}" : transaksi.JenisLayanan.ToString(),
                JenisLayanan = transaksi.JenisLayanan,
                StasiunTujuan = itemDapurKandidat[0].Stasiun,
                Status = StatusPesananDapur.Menunggu,
                TargetMenitSaji = 10
            };
            foreach (var it in itemDapurKandidat)
            {
                tiket.DaftarItem.Add(new ItemPesananDapur
                {
                    ProfilBisnisId = profil.Id,
                    PesananDapurId = tiket.Id,
                    NamaItem = it.Nama,
                    Kuantitas = it.Qty,
                    CatatanPersiapan = it.Catatan
                });
            }
            db.PesananDapur.Add(tiket);

            if (profil.KonfigurasiModul.AktifkanSinkronisasiDapurLan)
            {
                db.PesanSinkronisasiLan.Add(new PesanSinkronisasiLan
                {
                    ProfilBisnisId = profil.Id,
                    Arah = "Keluar",
                    Topik = "KDS_PESANAN",
                    VersiDokumen = tiket.VersiSinkronisasi,
                    PayloadJson = JsonSerializer.Serialize(new
                    {
                        tiket.Id,
                        tiket.NomorTiketDapur,
                        tiket.NomorFaktur,
                        tiket.LabelMejaAtauPelanggan,
                        tiket.JenisLayanan,
                        tiket.StasiunTujuan,
                        Status = tiket.Status.ToString(),
                        Item = tiket.DaftarItem.Select(d => new { d.NamaItem, d.Kuantitas, d.CatatanPersiapan })
                    })
                });
            }
        }

        db.TransaksiPenjualan.Add(transaksi);
        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            profil.Id,
            kasir.Id,
            kasir.NamaLengkap,
            "CHECKOUT_SELESAI",
            nameof(TransaksiPenjualan),
            transaksi.Id.ToString(),
            $"Menyelesaikan faktur {nomorFaktur} senilai {transaksi.TotalAkhir:N0} ({transaksi.DaftarItem.Count} baris item).",
            new { transaksi.NomorFaktur, transaksi.TotalAkhir, transaksi.TotalHpp },
            true,
            cancellationToken);

        return transaksi;
    }

    public async Task<TransaksiPenjualan> ParkirTransaksiAsync(
        PermintaanCheckout permintaan,
        string labelSesi,
        CancellationToken cancellationToken = default)
    {
        if (permintaan.DaftarItem.Count == 0)
        {
            throw new PengecualianDomain("KERANJANG_KOSONG", "Tidak dapat memarkir keranjang yang kosong.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var profil = await db.ProfilBisnis.FirstOrDefaultAsync(x => x.Id == permintaan.ProfilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("PROFIL_TIDAK_DITEMUKAN", "Profil bisnis tidak ditemukan.");

        var ringkasan = await HitungInternalAsync(
            db,
            profil,
            new PermintaanHitungKeranjang(
                permintaan.ProfilBisnisId,
                permintaan.DaftarItem,
                permintaan.DiskonTransaksiNominal,
                permintaan.PersentaseDiskonTransaksi,
                permintaan.KodeVoucher,
                permintaan.Tip,
                permintaan.TerapkanBiayaLayanan),
            cancellationToken);

        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);
        var nomorParkir = $"PARK-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";

        var entitas = new TransaksiPenjualan
        {
            ProfilBisnisId = profil.Id,
            NomorFaktur = nomorParkir,
            KunciIdempotensi = Guid.NewGuid().ToString("N"),
            KasirId = permintaan.KasirId,
            ShiftKasirId = permintaan.ShiftKasirId,
            GudangId = permintaan.GudangId,
            PelangganId = permintaan.PelangganId,
            MejaRestoranId = permintaan.MejaRestoranId,
            LabelSesiKeranjang = string.IsNullOrWhiteSpace(labelSesi) ? nomorParkir : _keamanan.SanitasiTeksMasukan(labelSesi, 80),
            JenisLayanan = permintaan.JenisLayanan,
            Status = StatusTransaksi.Diparkir,
            Subtotal = ringkasan.Subtotal,
            TotalDiskon = ringkasan.TotalDiskon,
            BiayaLayanan = ringkasan.BiayaLayanan,
            TotalPajak = ringkasan.TotalPajak,
            Tip = ringkasan.Tip,
            Pembulatan = ringkasan.Pembulatan,
            TotalAkhir = ringkasan.TotalAkhir,
            KodeMataUang = profil.KodeMataUang,
            CatatanTransaksi = _keamanan.SanitasiTeksMasukan(permintaan.CatatanTransaksi, 300)
        };

        foreach (var item in ringkasan.DaftarItem)
        {
            entitas.DaftarItem.Add(new ItemTransaksi
            {
                ProfilBisnisId = profil.Id,
                TransaksiPenjualanId = entitas.Id,
                ProdukId = item.ProdukId,
                VarianProdukId = item.VarianProdukId,
                SkuSnapshot = item.Sku,
                NamaProdukSnapshot = item.NamaProduk,
                DeskripsiModifier = item.DeskripsiModifier,
                Kuantitas = item.Kuantitas,
                HargaSatuan = item.HargaSatuanEfektif,
                HargaDiubahManual = item.HargaDiubahManual,
                HargaKatalogAsli = item.HargaSatuanDasar,
                DiskonBaris = item.DiskonBarisTotal,
                PajakBaris = item.PajakBaris,
                TotalBaris = item.TotalBaris
            });

            // Kunci stok sementara (reservasi) selama pesanan diparkir
            var stokGudang = await db.StokGudang.FirstOrDefaultAsync(
                s => s.ProfilBisnisId == profil.Id && s.GudangId == permintaan.GudangId && s.ProdukId == item.ProdukId,
                cancellationToken);
            if (stokGudang is not null)
            {
                stokGudang.JumlahDireservasi += item.Kuantitas;
                db.ReservasiStok.Add(new ReservasiStok
                {
                    ProfilBisnisId = profil.Id,
                    GudangId = permintaan.GudangId,
                    ProdukId = item.ProdukId,
                    TransaksiId = entitas.Id,
                    Kuantitas = item.Kuantitas,
                    Aktif = true
                });
            }
        }

        db.TransaksiPenjualan.Add(entitas);
        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);
        return entitas;
    }

    public async Task<IReadOnlyList<TransaksiPenjualan>> AmbilTransaksiDiparkirAsync(
        Guid profilBisnisId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarItem)
            .Include(t => t.Pelanggan)
            .Where(t => t.ProfilBisnisId == profilBisnisId && t.Status == StatusTransaksi.Diparkir)
            .OrderByDescending(t => t.WaktuTransaksiUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<TransaksiPenjualan> AmbilDetailTransaksiAsync(
        Guid profilBisnisId,
        Guid transaksiId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        return await db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarItem)
            .Include(t => t.DaftarPembayaran)
            .Include(t => t.Kasir)
            .Include(t => t.Pelanggan)
            .FirstOrDefaultAsync(t => t.Id == transaksiId && t.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("TRANSAKSI_TIDAK_DITEMUKAN", "Transaksi penjualan tidak ditemukan.");
    }

    public async Task HapusTransaksiDiparkirAsync(
        Guid profilBisnisId,
        Guid transaksiId,
        Guid pelaksanaId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);
        var entitas = await db.TransaksiPenjualan
            .FirstOrDefaultAsync(t => t.Id == transaksiId && t.ProfilBisnisId == profilBisnisId && t.Status == StatusTransaksi.Diparkir, cancellationToken)
            ?? throw new PengecualianDomain("PARKIR_TIDAK_DITEMUKAN", "Transaksi diparkir tidak ditemukan.");

        var reservasi = await db.ReservasiStok.Where(r => r.TransaksiId == transaksiId && r.Aktif).ToListAsync(cancellationToken);
        foreach (var res in reservasi)
        {
            var sg = await db.StokGudang.FirstOrDefaultAsync(
                s => s.ProfilBisnisId == profilBisnisId && s.GudangId == res.GudangId && s.ProdukId == res.ProdukId,
                cancellationToken);
            if (sg is not null)
            {
                sg.JumlahDireservasi = Math.Max(0m, sg.JumlahDireservasi - res.Kuantitas);
            }
            res.Aktif = false;
        }

        db.TransaksiPenjualan.Remove(entitas);
        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            pelaksanaId,
            "Kasir",
            "HAPUS_PARKIR",
            nameof(TransaksiPenjualan),
            transaksiId.ToString(),
            $"Menghapus transaksi diparkir '{entitas.LabelSesiKeranjang ?? entitas.NomorFaktur}'.",
            null,
            true,
            cancellationToken);
    }

    public async Task<IReadOnlyList<TransaksiPenjualan>> CariRiwayatTransaksiAsync(
        Guid profilBisnisId,
        DateTimeOffset? dariUtc = null,
        DateTimeOffset? sampaiUtc = null,
        string? kataKunci = null,
        StatusTransaksi? status = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var kueri = db.TransaksiPenjualan.AsNoTracking()
            .Include(t => t.DaftarItem)
            .Include(t => t.DaftarPembayaran)
            .Include(t => t.Kasir)
            .Include(t => t.Pelanggan)
            .Where(t => t.ProfilBisnisId == profilBisnisId && t.Status != StatusTransaksi.Diparkir);

        if (dariUtc.HasValue) kueri = kueri.Where(t => t.WaktuTransaksiUtc >= dariUtc.Value);
        if (sampaiUtc.HasValue) kueri = kueri.Where(t => t.WaktuTransaksiUtc <= sampaiUtc.Value);
        if (status.HasValue) kueri = kueri.Where(t => t.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(kataKunci))
        {
            var cari = kataKunci.Trim().ToLowerInvariant();
            kueri = kueri.Where(t =>
                t.NomorFaktur.ToLower().Contains(cari) ||
                (t.Pelanggan != null && t.Pelanggan.NamaLengkap.ToLower().Contains(cari)) ||
                t.CatatanTransaksi.ToLower().Contains(cari));
        }

        return await kueri
            .OrderByDescending(t => t.WaktuTransaksiUtc)
            .Take(250)
            .ToListAsync(cancellationToken);
    }

    public async Task<TransaksiPenjualan> BatalkanTransaksiAsync(
        Guid profilBisnisId,
        Guid transaksiId,
        Guid kasirPelaksanaId,
        string pinOtorisator,
        string alasanPembatalan,
        CancellationToken cancellationToken = default)
    {
        var otorisator = await _layananKasir.VerifikasiPinOtorisasiAsync(
            profilBisnisId,
            pinOtorisator,
            HakAkses.BatalTransaksi,
            cancellationToken)
            ?? throw new PengecualianOtorisasi("PIN otorisasi Supervisor/Manajer untuk pembatalan transaksi tidak valid.");

        if (string.IsNullOrWhiteSpace(alasanPembatalan))
        {
            throw new PengecualianDomain("ALASAN_BATAL_WAJIB", "Alasan pembatalan wajib diisi.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        var transaksi = await db.TransaksiPenjualan
            .Include(t => t.DaftarItem)
            .Include(t => t.DaftarPembayaran)
            .FirstOrDefaultAsync(t => t.Id == transaksiId && t.ProfilBisnisId == profilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("TRANSAKSI_TIDAK_DITEMUKAN", "Transaksi tidak ditemukan.");

        if (transaksi.Status == StatusTransaksi.Dibatalkan)
        {
            throw new PengecualianDomain("SUDAH_DIBATALKAN", "Transaksi ini sudah dibatalkan sebelumnya.");
        }

        transaksi.Status = StatusTransaksi.Dibatalkan;
        transaksi.AlasanPembatalan = _keamanan.SanitasiTeksMasukan(alasanPembatalan, 300);
        transaksi.DiotorisasiBatalOlehId = otorisator.Id;

        // Kembalikan stok ke gudang dan buat lapisan batch pengembalian
        foreach (var item in transaksi.DaftarItem)
        {
            var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == item.ProdukId, cancellationToken);
            if (produk is not null && produk.LacakStok)
            {
                await KembalikanStokAsync(db, profilBisnisId, transaksi.GudangId, produk, item.VarianProdukId, item.Kuantitas, item.HppPerUnitSnapshot, transaksi.NomorFaktur, "Pembatalan transaksi (Void)", kasirPelaksanaId, cancellationToken);
            }
        }

        // Kurangi kas diharapkan pada shift bila ada pembayaran tunai
        var totalTunai = transaksi.DaftarPembayaran.Where(p => p.Metode == MetodePembayaran.Tunai).Sum(p => p.Nominal);
        if (transaksi.ShiftKasirId.HasValue && totalTunai > 0m)
        {
            var shift = await db.ShiftKasir.FirstOrDefaultAsync(s => s.Id == transaksi.ShiftKasirId.Value, cancellationToken);
            if (shift is not null && shift.MasihTerbuka)
            {
                shift.KasDiharapkan = Math.Max(0m, shift.KasDiharapkan - totalTunai);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            profilBisnisId,
            kasirPelaksanaId,
            otorisator.NamaLengkap,
            "VOID_TRANSAKSI",
            nameof(TransaksiPenjualan),
            transaksi.Id.ToString(),
            $"Membatalkan transaksi {transaksi.NomorFaktur} senilai {transaksi.TotalAkhir:N0}. Alasan: {alasanPembatalan}. Diotorisasi oleh {otorisator.NamaLengkap}.",
            new { transaksi.NomorFaktur, transaksi.TotalAkhir, OtorisatorId = otorisator.Id },
            true,
            cancellationToken);

        return transaksi;
    }

    public async Task<ReturPenjualan> ProsesReturAtauTukarAsync(
        PermintaanRetur permintaan,
        CancellationToken cancellationToken = default)
    {
        var otorisator = await _layananKasir.VerifikasiPinOtorisasiAsync(
            permintaan.ProfilBisnisId,
            permintaan.PinOtorisator,
            HakAkses.ReturDana,
            cancellationToken)
            ?? throw new PengecualianOtorisasi("PIN otorisasi retur dana tidak valid atau peran tidak berhak.");

        if (permintaan.DaftarItem.Count == 0)
        {
            throw new PengecualianDomain("ITEM_RETUR_KOSONG", "Pilih minimal satu item untuk diretur.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        await using var trx = await db.Database.BeginTransactionAsync(cancellationToken);

        var transaksiAsal = await db.TransaksiPenjualan
            .Include(t => t.DaftarItem)
            .FirstOrDefaultAsync(t => t.Id == permintaan.TransaksiAsalId && t.ProfilBisnisId == permintaan.ProfilBisnisId, cancellationToken)
            ?? throw new PengecualianDomain("TRANSAKSI_TIDAK_DITEMUKAN", "Transaksi asal retur tidak ditemukan.");

        if (transaksiAsal.Status is StatusTransaksi.Dibatalkan or StatusTransaksi.Diparkir)
        {
            throw new PengecualianDomain("STATUS_TIDAK_SAH", "Transaksi dibatalkan atau diparkir tidak dapat diretur.");
        }

        var retur = new ReturPenjualan
        {
            ProfilBisnisId = permintaan.ProfilBisnisId,
            NomorRetur = $"RTR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..5].ToUpperInvariant()}",
            TransaksiAsalId = transaksiAsal.Id,
            KasirId = permintaan.KasirId,
            DiotorisasiOlehId = otorisator.Id,
            AdalahPenukaran = permintaan.AdalahPenukaran,
            MetodePengembalian = permintaan.MetodePengembalian,
            AlasanRetur = _keamanan.SanitasiTeksMasukan(permintaan.AlasanRetur, 300)
        };

        var totalRefund = 0m;
        foreach (var baris in permintaan.DaftarItem)
        {
            var itemAsal = transaksiAsal.DaftarItem.FirstOrDefault(i => i.Id == baris.ItemTransaksiAsalId)
                ?? throw new PengecualianDomain("ITEM_ASAL_TIDAK_DITEMUKAN", "Baris item transaksi asal tidak ditemukan.");

            if (baris.KuantitasDiretur <= 0m || baris.KuantitasDiretur > itemAsal.Kuantitas)
            {
                throw new PengecualianDomain("KUANTITAS_RETUR_TIDAK_SAH", $"Kuantitas retur '{itemAsal.NamaProdukSnapshot}' melebihi kuantitas pembelian.");
            }

            var proporsi = baris.KuantitasDiretur / itemAsal.Kuantitas;
            var nominalRefundItem = Math.Round(itemAsal.TotalBaris * proporsi, 2, MidpointRounding.AwayFromZero);
            totalRefund += nominalRefundItem;

            retur.DaftarItem.Add(new ItemReturPenjualan
            {
                ProfilBisnisId = permintaan.ProfilBisnisId,
                ReturPenjualanId = retur.Id,
                ItemTransaksiAsalId = itemAsal.Id,
                ProdukId = itemAsal.ProdukId,
                KuantitasDiretur = baris.KuantitasDiretur,
                NominalRefund = nominalRefundItem,
                KembalikanKeStokLayakJual = baris.KembalikanKeStokLayakJual
            });

            if (baris.KembalikanKeStokLayakJual)
            {
                var produk = await db.Produk.FirstOrDefaultAsync(p => p.Id == itemAsal.ProdukId, cancellationToken);
                if (produk is not null && produk.LacakStok)
                {
                    await KembalikanStokAsync(db, permintaan.ProfilBisnisId, transaksiAsal.GudangId, produk, itemAsal.VarianProdukId, baris.KuantitasDiretur, itemAsal.HppPerUnitSnapshot, retur.NomorRetur, "Pengembalian barang retur", permintaan.KasirId, cancellationToken);
                }
            }
        }

        retur.TotalPengembalianDana = totalRefund;

        if (permintaan.MetodePengembalian == MetodePembayaran.DompetPelanggan && transaksiAsal.PelangganId.HasValue)
        {
            var plg = await db.Pelanggan.FirstOrDefaultAsync(p => p.Id == transaksiAsal.PelangganId.Value, cancellationToken);
            if (plg is not null)
            {
                plg.SaldoDompet += totalRefund;
                db.MutasiDompetPelanggan.Add(new MutasiDompetPelanggan
                {
                    ProfilBisnisId = permintaan.ProfilBisnisId,
                    PelangganId = plg.Id,
                    TransaksiPenjualanId = transaksiAsal.Id,
                    NominalPerubahan = totalRefund,
                    SaldoSesudah = plg.SaldoDompet,
                    Keterangan = $"Kredit toko dari retur {retur.NomorRetur}"
                });
            }
        }
        else if (permintaan.MetodePengembalian == MetodePembayaran.Tunai && transaksiAsal.ShiftKasirId.HasValue)
        {
            var shift = await db.ShiftKasir.FirstOrDefaultAsync(s => s.Id == transaksiAsal.ShiftKasirId.Value && s.MasihTerbuka, cancellationToken);
            if (shift is not null)
            {
                shift.KasDiharapkan = Math.Max(0m, shift.KasDiharapkan - totalRefund);
            }
        }

        var semuaDiretur = totalRefund + 0.5m >= transaksiAsal.TotalAkhir;
        transaksiAsal.Status = semuaDiretur ? StatusTransaksi.DireturPenuh : StatusTransaksi.DireturSebagian;

        db.ReturPenjualan.Add(retur);
        await db.SaveChangesAsync(cancellationToken);
        await trx.CommitAsync(cancellationToken);

        await _audit.CatatAsync(
            permintaan.ProfilBisnisId,
            permintaan.KasirId,
            otorisator.NamaLengkap,
            "RETUR_PENJUALAN",
            nameof(ReturPenjualan),
            retur.Id.ToString(),
            $"Memproses {(permintaan.AdalahPenukaran ? "penukaran" : "retur")} {retur.NomorRetur} atas faktur {transaksiAsal.NomorFaktur} sebesar {totalRefund:N0}.",
            new { retur.NomorRetur, totalRefund, Metode = permintaan.MetodePengembalian.ToString() },
            true,
            cancellationToken);

        return retur;
    }

    private static async Task<RingkasanPerhitunganKeranjang> HitungInternalAsync(
        NexoraDbContext db,
        ProfilBisnis profil,
        PermintaanHitungKeranjang permintaan,
        CancellationToken cancellationToken)
    {
        var produkIds = permintaan.DaftarItem.Select(i => i.ProdukId).Distinct().ToList();
        var kamusProduk = await db.Produk.AsNoTracking()
            .Include(p => p.DaftarVarian)
            .Where(p => p.ProfilBisnisId == profil.Id && produkIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var waktuLokal = KonversiKeWaktuLokal(DateTimeOffset.UtcNow, profil.ZonaWaktuIana);
        var jamSekarang = TimeOnly.FromDateTime(waktuLokal);
        var kodeHari = ((int)waktuLokal.DayOfWeek).ToString();

        var promoHappyHour = await db.AturanHappyHour.AsNoTracking()
            .Where(h => h.ProfilBisnisId == profil.Id && h.Aktif)
            .ToListAsync(cancellationToken);

        var hasilItem = new List<RincianItemTerhitung>();
        var subtotalSemua = 0m;
        var totalDiskonItem = 0m;
        var totalPajak = 0m;
        string? pesanPromo = null;

        foreach (var masukan in permintaan.DaftarItem)
        {
            if (!kamusProduk.TryGetValue(masukan.ProdukId, out var produk))
            {
                throw new PengecualianDomain("PRODUK_TIDAK_DITEMUKAN", $"Produk dengan ID {masukan.ProdukId} tidak terdaftar pada bisnis ini.");
            }

            var selisihVarian = 0m;
            var namaTampil = produk.NamaProduk;
            var skuTampil = produk.Sku;
            if (masukan.VarianProdukId.HasValue)
            {
                var varian = produk.DaftarVarian.FirstOrDefault(v => v.Id == masukan.VarianProdukId.Value);
                if (varian is not null)
                {
                    selisihVarian = varian.SelisihHargaJual;
                    namaTampil = $"{produk.NamaProduk} ({varian.NamaVarian})";
                    skuTampil = varian.SkuVarian;
                }
            }

            var hargaDasar = produk.HargaJual + selisihVarian + masukan.TambahanHargaModifier;
            var hargaEfektif = masukan.HargaManualOverride.HasValue && masukan.HargaManualOverride.Value >= 0m
                ? masukan.HargaManualOverride.Value
                : hargaDasar;
            var hargaDiubah = masukan.HargaManualOverride.HasValue && masukan.HargaManualOverride.Value < hargaDasar;

            var kotorBaris = hargaEfektif * masukan.Kuantitas;

            // Cek aturan Happy Hour yang berlaku saat ini
            var promoCocok = promoHappyHour.FirstOrDefault(h =>
                h.HariAktifCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).Contains(kodeHari) &&
                ApakahJamDalamRentang(jamSekarang, h.JamMulai, h.JamSelesai) &&
                (h.ProdukId == produk.Id || h.KategoriId == produk.KategoriId || (h.ProdukId is null && h.KategoriId is null)));

            var diskonHappyHour = promoCocok is not null
                ? Math.Round(kotorBaris * (promoCocok.PersentaseDiskon / 100m), profil.JumlahDesimalMataUang, MidpointRounding.AwayFromZero)
                : 0m;
            if (promoCocok is not null)
            {
                pesanPromo = $"Promo Happy Hour aktif: {promoCocok.NamaPromo} ({promoCocok.PersentaseDiskon:N0}%)";
            }

            var diskonPersen = Math.Round((kotorBaris - diskonHappyHour) * (masukan.PersentaseDiskonBaris / 100m), profil.JumlahDesimalMataUang, MidpointRounding.AwayFromZero);
            var diskonBaris = Math.Min(kotorBaris - diskonHappyHour, masukan.DiskonBarisNominal + diskonPersen);
            var bersihBaris = Math.Max(0m, kotorBaris - diskonHappyHour - diskonBaris);

            var tarifPajak = produk.TarifPajakKhusus ?? profil.PersentasePajakDefault;
            var (_, nominalPajak, totalSetelahPajak) = KebijakanMoneter.HitungPajak(bersihBaris, tarifPajak, profil.PajakInklusif, profil.JumlahDesimalMataUang);

            subtotalSemua += kotorBaris;
            totalDiskonItem += diskonHappyHour + diskonBaris;
            totalPajak += nominalPajak;

            hasilItem.Add(new RincianItemTerhitung(
                produk.Id,
                masukan.VarianProdukId,
                skuTampil,
                namaTampil,
                masukan.DeskripsiModifier,
                masukan.Kuantitas,
                hargaDasar,
                hargaEfektif,
                hargaDiubah,
                diskonHappyHour,
                diskonBaris,
                nominalPajak,
                totalSetelahPajak));
        }

        var bersihSetelahDiskonItem = Math.Max(0m, subtotalSemua - totalDiskonItem);
        var diskonTrxPersen = Math.Round(bersihSetelahDiskonItem * (permintaan.PersentaseDiskonTransaksi / 100m), profil.JumlahDesimalMataUang, MidpointRounding.AwayFromZero);
        var diskonTrxTotal = Math.Min(bersihSetelahDiskonItem, permintaan.DiskonTransaksiNominal + diskonTrxPersen);

        var potonganVoucher = 0m;
        if (!string.IsNullOrWhiteSpace(permintaan.KodeVoucher))
        {
            var kodeVoucher = permintaan.KodeVoucher.Trim().ToUpperInvariant();
            var voucher = await db.VoucherPelanggan.AsNoTracking()
                .FirstOrDefaultAsync(v => v.ProfilBisnisId == profil.Id && v.KodeVoucher == kodeVoucher, cancellationToken);
            if (voucher is null || voucher.SudahDigunakan || voucher.BerlakuHinggaUtc < DateTimeOffset.UtcNow)
            {
                throw new PengecualianDomain("VOUCHER_TIDAK_BERLAKU", "Kode voucher tidak ditemukan, sudah digunakan, atau kedaluwarsa.");
            }
            if (bersihSetelahDiskonItem < voucher.MinimalBelanja)
            {
                throw new PengecualianDomain("MINIMAL_BELANJA_VOUCHER", $"Minimal belanja untuk voucher ini adalah {voucher.MinimalBelanja:N0}.");
            }

            potonganVoucher = voucher.AdalahPersentase
                ? Math.Round(bersihSetelahDiskonItem * (voucher.NilaiPotongan / 100m), profil.JumlahDesimalMataUang, MidpointRounding.AwayFromZero)
                : voucher.NilaiPotongan;
            potonganVoucher = Math.Min(Math.Max(0m, bersihSetelahDiskonItem - diskonTrxTotal), potonganVoucher);
            pesanPromo = $"Voucher {voucher.KodeVoucher} diterapkan (-{potonganVoucher:N0})";
        }

        var basisLayanan = Math.Max(0m, bersihSetelahDiskonItem - diskonTrxTotal - potonganVoucher);
        var biayaLayanan = permintaan.TerapkanBiayaLayanan && profil.PersentaseBiayaLayanan > 0m
            ? Math.Round(basisLayanan * (profil.PersentaseBiayaLayanan / 100m), profil.JumlahDesimalMataUang, MidpointRounding.AwayFromZero)
            : 0m;

        var totalSebelumBulat = profil.PajakInklusif
            ? Math.Max(0m, basisLayanan + biayaLayanan + permintaan.Tip)
            : Math.Max(0m, basisLayanan + biayaLayanan + totalPajak + permintaan.Tip);

        var totalDibulatkan = KebijakanMoneter.Bulatkan(totalSebelumBulat, profil.KebijakanPembulatan, profil.JumlahDesimalMataUang);
        var pembulatan = totalDibulatkan - totalSebelumBulat;

        return new RingkasanPerhitunganKeranjang(
            hasilItem,
            subtotalSemua,
            totalDiskonItem + diskonTrxTotal,
            potonganVoucher,
            biayaLayanan,
            totalPajak,
            permintaan.Tip,
            pembulatan,
            totalDibulatkan,
            pesanPromo);
    }

    private static async Task<decimal> KurangiStokDanHitungHppAsync(
        NexoraDbContext db,
        ProfilBisnis profil,
        Guid gudangId,
        Produk produk,
        Guid? varianProdukId,
        decimal kuantitasKeluar,
        string nomorFaktur,
        string? nomorSeri,
        Guid kasirId,
        Guid transaksiId,
        CancellationToken cancellationToken)
    {
        var stokGudang = await db.StokGudang.FirstOrDefaultAsync(
            s => s.ProfilBisnisId == profil.Id &&
                 s.GudangId == gudangId &&
                 s.ProdukId == produk.Id &&
                 s.VarianProdukId == varianProdukId,
            cancellationToken);

        // Fallback ke stok level produk utama bila varian tidak dilacak terpisah
        stokGudang ??= await db.StokGudang.FirstOrDefaultAsync(
            s => s.ProfilBisnisId == profil.Id &&
                 s.GudangId == gudangId &&
                 s.ProdukId == produk.Id &&
                 s.VarianProdukId == null,
            cancellationToken);

        var tersediaBebas = stokGudang?.JumlahBebas ?? 0m;
        if (tersediaBebas < kuantitasKeluar)
        {
            throw new PengecualianStokTidakCukup(produk.Id, produk.NamaProduk, kuantitasKeluar, tersediaBebas);
        }

        if (produk.WajibNomorSeri)
        {
            if (string.IsNullOrWhiteSpace(nomorSeri))
            {
                throw new PengecualianDomain("NOMOR_SERI_WAJIB", $"Produk '{produk.NamaProduk}' mewajibkan input nomor seri saat penjualan.");
            }

            var unitSeri = await db.NomorSeriStok.FirstOrDefaultAsync(
                n => n.ProfilBisnisId == profil.Id && n.ProdukId == produk.Id && n.NomorSeri == nomorSeri.Trim() && !n.SudahTerjual,
                cancellationToken)
                ?? throw new PengecualianDomain("NOMOR_SERI_TIDAK_VALID", $"Nomor seri '{nomorSeri}' tidak tersedia di stok.");
            unitSeri.SudahTerjual = true;
            unitSeri.TransaksiPenjualanId = transaksiId;
        }

        var stokSebelum = stokGudang!.JumlahTersedia;
        stokGudang.JumlahTersedia -= kuantitasKeluar;

        var totalHpp = 0m;
        if (profil.KebijakanHargaPokok == KebijakanHargaPokok.Fifo)
        {
            var sisaButuh = kuantitasKeluar;
            var daftarBatch = await db.BatchStok
                .Where(b => b.ProfilBisnisId == profil.Id && b.GudangId == gudangId && b.ProdukId == produk.Id && b.JumlahSisa > 0m)
                .OrderBy(b => b.TanggalKadaluarsa ?? DateOnly.MaxValue)
                .ThenBy(b => b.DiterimaPadaUtc)
                .ToListAsync(cancellationToken);

            foreach (var batch in daftarBatch)
            {
                if (sisaButuh <= 0m) break;
                var diambil = Math.Min(batch.JumlahSisa, sisaButuh);
                batch.JumlahSisa -= diambil;
                sisaButuh -= diambil;
                totalHpp += diambil * batch.BiayaPerUnit;

                db.PergerakanStok.Add(new PergerakanStok
                {
                    ProfilBisnisId = profil.Id,
                    GudangId = gudangId,
                    ProdukId = produk.Id,
                    VarianProdukId = varianProdukId,
                    BatchStokId = batch.Id,
                    JenisPergerakan = JenisPergerakanStok.KeluarPenjualan,
                    PerubahanKuantitas = -diambil,
                    StokSebelum = stokSebelum,
                    StokSesudah = stokSebelum - diambil,
                    BiayaPerUnit = batch.BiayaPerUnit,
                    NomorReferensi = nomorFaktur,
                    Catatan = $"Penjualan FIFO (Batch {batch.NomorBatch})",
                    PenggunaId = kasirId
                });
                stokSebelum -= diambil;
            }

            if (sisaButuh > 0m)
            {
                // Cadangan jika stok awal dibuat tanpa lapisan batch penuh
                var biayaFallback = stokGudang.BiayaRataRataSaatIni > 0m ? stokGudang.BiayaRataRataSaatIni : produk.HargaPokokRataRata;
                totalHpp += sisaButuh * biayaFallback;
                db.PergerakanStok.Add(new PergerakanStok
                {
                    ProfilBisnisId = profil.Id,
                    GudangId = gudangId,
                    ProdukId = produk.Id,
                    VarianProdukId = varianProdukId,
                    JenisPergerakan = JenisPergerakanStok.KeluarPenjualan,
                    PerubahanKuantitas = -sisaButuh,
                    StokSebelum = stokSebelum,
                    StokSesudah = stokGudang.JumlahTersedia,
                    BiayaPerUnit = biayaFallback,
                    NomorReferensi = nomorFaktur,
                    Catatan = "Penjualan kasir",
                    PenggunaId = kasirId
                });
            }
        }
        else
        {
            var biayaAvg = stokGudang.BiayaRataRataSaatIni > 0m ? stokGudang.BiayaRataRataSaatIni : produk.HargaPokokRataRata;
            totalHpp = kuantitasKeluar * biayaAvg;
            db.PergerakanStok.Add(new PergerakanStok
            {
                ProfilBisnisId = profil.Id,
                GudangId = gudangId,
                ProdukId = produk.Id,
                VarianProdukId = varianProdukId,
                JenisPergerakan = JenisPergerakanStok.KeluarPenjualan,
                PerubahanKuantitas = -kuantitasKeluar,
                StokSebelum = stokSebelum,
                StokSesudah = stokGudang.JumlahTersedia,
                BiayaPerUnit = biayaAvg,
                NomorReferensi = nomorFaktur,
                Catatan = "Penjualan metode rata-rata tertimbang",
                PenggunaId = kasirId
            });
        }

        return Math.Round(totalHpp, 4, MidpointRounding.AwayFromZero);
    }

    private static async Task KurangiBahanBakuResepAsync(
        NexoraDbContext db,
        Guid profilBisnisId,
        Guid produkId,
        decimal porsiTerjual,
        CancellationToken cancellationToken)
    {
        var resep = await db.ResepProduk
            .Include(r => r.DaftarKomponen)
            .ThenInclude(k => k.BahanBaku)
            .FirstOrDefaultAsync(r => r.ProfilBisnisId == profilBisnisId && r.ProdukId == produkId, cancellationToken);

        if (resep is null || resep.PorsiHasil <= 0m)
        {
            return;
        }

        var pengali = porsiTerjual / resep.PorsiHasil;
        foreach (var komp in resep.DaftarKomponen)
        {
            if (komp.BahanBaku is not null)
            {
                komp.BahanBaku.StokSaatIni = Math.Max(0m, komp.BahanBaku.StokSaatIni - (komp.Takaran * pengali));
            }
        }
    }

    private static async Task KembalikanStokAsync(
        NexoraDbContext db,
        Guid profilBisnisId,
        Guid gudangId,
        Produk produk,
        Guid? varianId,
        decimal kuantitas,
        decimal biayaPerUnit,
        string nomorRef,
        string catatan,
        Guid penggunaId,
        CancellationToken cancellationToken)
    {
        var sg = await db.StokGudang.FirstOrDefaultAsync(
            s => s.ProfilBisnisId == profilBisnisId && s.GudangId == gudangId && s.ProdukId == produk.Id && s.VarianProdukId == null,
            cancellationToken);

        if (sg is null)
        {
            sg = new StokGudang
            {
                ProfilBisnisId = profilBisnisId,
                GudangId = gudangId,
                ProdukId = produk.Id,
                JumlahTersedia = 0m,
                BiayaRataRataSaatIni = biayaPerUnit
            };
            db.StokGudang.Add(sg);
        }

        var sebelum = sg.JumlahTersedia;
        sg.JumlahTersedia += kuantitas;

        var batchRetur = new BatchStok
        {
            ProfilBisnisId = profilBisnisId,
            GudangId = gudangId,
            ProdukId = produk.Id,
            VarianProdukId = varianId,
            NomorBatch = $"RTR-{nomorRef}",
            JumlahAwal = kuantitas,
            JumlahSisa = kuantitas,
            BiayaPerUnit = biayaPerUnit
        };
        db.BatchStok.Add(batchRetur);

        db.PergerakanStok.Add(new PergerakanStok
        {
            ProfilBisnisId = profilBisnisId,
            GudangId = gudangId,
            ProdukId = produk.Id,
            VarianProdukId = varianId,
            BatchStokId = batchRetur.Id,
            JenisPergerakan = JenisPergerakanStok.ReturPenjualan,
            PerubahanKuantitas = kuantitas,
            StokSebelum = sebelum,
            StokSesudah = sg.JumlahTersedia,
            BiayaPerUnit = biayaPerUnit,
            NomorReferensi = nomorRef,
            Catatan = catatan,
            PenggunaId = penggunaId
        });
    }

    private static async Task<string> BuatNomorFakturBerikutnyaAsync(NexoraDbContext db, ProfilBisnis profil, CancellationToken cancellationToken)
    {
        var awalan = $"INV-{DateTime.UtcNow:yyyyMMdd}-";
        var jumlahHariIni = await db.TransaksiPenjualan.CountAsync(
            t => t.ProfilBisnisId == profil.Id && t.NomorFaktur.StartsWith(awalan),
            cancellationToken);
        return $"{awalan}{(jumlahHariIni + 1):D4}-{Guid.NewGuid().ToString()[..3].ToUpperInvariant()}";
    }

    private static DateTime KonversiKeWaktuLokal(DateTimeOffset utc, string zonaWaktuIana)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(zonaWaktuIana);
            return TimeZoneInfo.ConvertTimeFromUtc(utc.UtcDateTime, tz);
        }
        catch
        {
            return utc.LocalDateTime;
        }
    }

    private static bool ApakahJamDalamRentang(TimeOnly sekarang, TimeOnly mulai, TimeOnly selesai)
    {
        return mulai <= selesai
            ? sekarang >= mulai && sekarang <= selesai
            : sekarang >= mulai || sekarang <= selesai;
    }
}
