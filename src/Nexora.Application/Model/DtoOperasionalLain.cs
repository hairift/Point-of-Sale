using Nexora.Domain.Enum;

namespace Nexora.Application.Model;

public sealed record ProfilKompatibilitasPerangkat(
    string KodeProfil,
    string NamaProfil,
    JenisPerangkatKeras JenisPerangkat,
    string ProtokolKomunikasi,
    string KeteranganDukungan,
    string PengaturanDefaultJson);

public sealed record InfoPerangkatTerdeteksi(
    string NamaTampil,
    JenisPerangkatKeras PerkiraanJenis,
    string JalurKoneksi,
    string Protokol,
    string SumberDeteksi);

public sealed record HasilUjiPerangkat(
    bool Berhasil,
    string Pesan,
    string? DataHasil = null,
    DateTimeOffset DiujiPadaUtc = default);

public sealed record ItemLinimasaKasir(
    DateTimeOffset WaktuUtc,
    string Sumber,
    string Judul,
    string Detail,
    bool BerisikoTinggi);

public sealed record HasilSinkronisasiLan(
    int JumlahTerkirim,
    int JumlahGagal,
    string Ringkasan);

public sealed record HasilOperasiBackup(
    bool Berhasil,
    string PathFile,
    long UkuranByte,
    string HashSha256,
    string Pesan);

public sealed record HasilVerifikasiIntegritas(
    bool IntegritasValid,
    bool KunciEnkripsiAktif,
    string HasilSqliteIntegrityCheck,
    string PesanRingkas);
