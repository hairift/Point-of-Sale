using System.Text;
using Nexora.Domain.Dasar;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Security;
using Xunit;

namespace Nexora.Tests;

public sealed class KeamananDanRbacTests
{
    private static LayananKeamanan BuatKeamananUji() => new(new OpsiKeamananNexora
    {
        DirektoriKunciLokal = Path.Combine(Path.GetTempPath(), $"nexora_key_test_{Guid.NewGuid():N}"),
        KunciDatabaseOverrideUntukUji = "kunci-uji-terisolasi"
    });

    [Fact]
    public void HashingPin_Pbkdf2Sha512_HarusMemverifikasiPinBenarDanMenolakPinSalah()
    {
        var sec = BuatKeamananUji();
        var (hash, salt) = sec.BuatHashPin("482910");

        Assert.NotEqual("482910", hash);
        Assert.True(sec.VerifikasiPin("482910", hash, salt));
        Assert.False(sec.VerifikasiPin("482911", hash, salt));
        Assert.False(sec.VerifikasiPin("", hash, salt));
    }

    [Fact]
    public void Rbac_KasirTidakBolehMembatalkanTransaksiAtauBackupRestore()
    {
        var sec = BuatKeamananUji();
        var kasir = new PenggunaKasir
        {
            NamaLengkap = "Kasir Uji",
            Peran = PeranPengguna.Kasir,
            HakAkses = PetaHakAksesPeran.AmbilHakAksesBaku(PeranPengguna.Kasir),
            Aktif = true
        };

        Assert.True(sec.MilikiIzin(kasir, HakAkses.TransaksiKasir));
        Assert.False(sec.MilikiIzin(kasir, HakAkses.BatalTransaksi));
        Assert.Throws<PengecualianOtorisasi>(() => sec.PastikanIzin(kasir, HakAkses.BackupRestore, "Backup"));
    }

    [Fact]
    public void EnkripsiDekripsiCadangan_Aes256Gcm_HarusMendeteksiSandiSalahDanTamper()
    {
        var sec = BuatKeamananUji();
        var polos = Encoding.UTF8.GetBytes("Data Rahasia NEXORA POS " + new string('A', 200));
        var terenkripsi = sec.EnkripsiDataCadangan(polos, "SandiKuat#2026");

        var pulih = sec.DekripsiDataCadangan(terenkripsi, "SandiKuat#2026");
        Assert.Equal(polos, pulih);

        Assert.Throws<PengecualianDomain>(() => sec.DekripsiDataCadangan(terenkripsi, "SandiSalah#123"));

        // Ubah satu byte ciphertext untuk menguji deteksi autentikasi tag GCM
        var dimodifikasi = (byte[])terenkripsi.Clone();
        dimodifikasi[^1] ^= 0xFF;
        Assert.Throws<PengecualianDomain>(() => sec.DekripsiDataCadangan(dimodifikasi, "SandiKuat#2026"));
    }

    [Fact]
    public void PastikanPathAman_HarusMemblokirPathTraversal()
    {
        var sec = BuatKeamananUji();
        var dasar = Path.Combine(Path.GetTempPath(), "nexora_media_root");

        var aman = sec.PastikanPathAmanDiDalamDirektori(dasar, "produk/foto.jpg");
        Assert.StartsWith(Path.GetFullPath(dasar), aman);

        Assert.Throws<PengecualianDomain>(() => sec.PastikanPathAmanDiDalamDirektori(dasar, "../../Windows/System32/drivers/etc/hosts"));
        Assert.Throws<PengecualianDomain>(() => sec.PastikanPathAmanDiDalamDirektori(dasar, "abc\0.jpg"));
    }
}
