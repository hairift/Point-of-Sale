using Nexora.Domain.Enum;

namespace Nexora.Security;

/// <summary>
/// Pemetaan hak akses baku per peran pengguna sesuai prinsip hak istimewa minimal (least privilege).
/// </summary>
public static class PetaHakAksesPeran
{
    public static HakAkses AmbilHakAksesBaku(PeranPengguna peran) => peran switch
    {
        PeranPengguna.Pemilik => HakAkses.SemuaIzin,
        PeranPengguna.Manajer => HakAkses.SemuaIzin & ~HakAkses.BackupRestore,
        PeranPengguna.Supervisor =>
            HakAkses.TransaksiKasir |
            HakAkses.DiskonBesar |
            HakAkses.BatalTransaksi |
            HakAkses.ReturDana |
            HakAkses.BukaLaciManual |
            HakAkses.KelolaShift |
            HakAkses.UbahHargaManual |
            HakAkses.KelolaProduk |
            HakAkses.KelolaInventori |
            HakAkses.KelolaPelanggan |
            HakAkses.KelolaDapurMeja |
            HakAkses.LihatRadarAnomali,
        PeranPengguna.Kasir =>
            HakAkses.TransaksiKasir |
            HakAkses.KelolaShift |
            HakAkses.KelolaPelanggan |
            HakAkses.KelolaDapurMeja,
        PeranPengguna.Gudang =>
            HakAkses.KelolaProduk |
            HakAkses.KelolaInventori |
            HakAkses.KelolaPembelian,
        PeranPengguna.Dapur => HakAkses.KelolaDapurMeja,
        _ => HakAkses.TidakAda
    };
}
