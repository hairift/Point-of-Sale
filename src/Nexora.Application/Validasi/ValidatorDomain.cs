using FluentValidation;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;

namespace Nexora.Application.Validasi;

public sealed class ValidatorPermintaanCheckout : AbstractValidator<PermintaanCheckout>
{
    public ValidatorPermintaanCheckout()
    {
        RuleFor(x => x.ProfilBisnisId).NotEmpty().WithMessage("Profil bisnis wajib dipilih.");
        RuleFor(x => x.KunciIdempotensi).NotEmpty().MaximumLength(64);
        RuleFor(x => x.KasirId).NotEmpty().WithMessage("Kasir aktif wajib diisi.");
        RuleFor(x => x.GudangId).NotEmpty().WithMessage("Gudang pengeluaran stok wajib dipilih.");
        RuleFor(x => x.DaftarItem).NotEmpty().WithMessage("Keranjang belanja tidak boleh kosong.");
        RuleForEach(x => x.DaftarItem).ChildRules(item =>
        {
            item.RuleFor(i => i.Kuantitas).GreaterThan(0m).WithMessage("Kuantitas item harus lebih dari nol.");
            item.RuleFor(i => i.DiskonBarisNominal).GreaterThanOrEqualTo(0m);
            item.RuleFor(i => i.PersentaseDiskonBaris).InclusiveBetween(0m, 100m);
        });
        RuleFor(x => x.Tip).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.PersentaseDiskonTransaksi).InclusiveBetween(0m, 100m);
        RuleFor(x => x.DiskonTransaksiNominal).GreaterThanOrEqualTo(0m);
    }
}

public sealed class ValidatorSimpanProduk : AbstractValidator<PermintaanSimpanProduk>
{
    public ValidatorSimpanProduk()
    {
        RuleFor(x => x.ProfilBisnisId).NotEmpty();
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(60).WithMessage("SKU produk wajib diisi.");
        RuleFor(x => x.NamaProduk).NotEmpty().MaximumLength(180).WithMessage("Nama produk wajib diisi.");
        RuleFor(x => x.HargaJual).GreaterThanOrEqualTo(0m).WithMessage("Harga jual tidak boleh negatif.");
        RuleFor(x => x.HargaPokokAwal).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.BatasStokMinimum).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.KategoriId).NotEmpty().WithMessage("Kategori produk wajib dipilih.");
        RuleFor(x => x.SatuanDasarId).NotEmpty().WithMessage("Satuan dasar wajib dipilih.");
    }
}

public sealed class ValidatorPelanggan : AbstractValidator<Pelanggan>
{
    public ValidatorPelanggan()
    {
        RuleFor(x => x.ProfilBisnisId).NotEmpty();
        RuleFor(x => x.KodePelanggan).NotEmpty().MaximumLength(40);
        RuleFor(x => x.NamaLengkap).NotEmpty().MaximumLength(160).WithMessage("Nama pelanggan wajib diisi.");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Format alamat email pelanggan tidak valid.");
        RuleFor(x => x.SaldoPoin).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.SaldoDompet).GreaterThanOrEqualTo(0m);
    }
}

public sealed class ValidatorBebanOperasional : AbstractValidator<BebanOperasional>
{
    public ValidatorBebanOperasional()
    {
        RuleFor(x => x.ProfilBisnisId).NotEmpty();
        RuleFor(x => x.KategoriBeban).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Deskripsi).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Nominal).GreaterThan(0m).WithMessage("Nominal beban operasional harus lebih dari nol.");
    }
}

public sealed class ValidatorPerangkatKeras : AbstractValidator<PerangkatKeras>
{
    public ValidatorPerangkatKeras()
    {
        RuleFor(x => x.ProfilBisnisId).NotEmpty();
        RuleFor(x => x.NamaPerangkat).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Protokol).NotEmpty().MaximumLength(40);
    }
}
