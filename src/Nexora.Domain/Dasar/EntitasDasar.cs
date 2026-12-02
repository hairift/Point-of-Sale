namespace Nexora.Domain.Dasar;

/// <summary>
/// Kelas dasar seluruh entitas domain NEXORA dengan identitas unik dan jejak waktu UTC.
/// </summary>
public abstract class EntitasDasar
{
    /// <summary>
    /// Identitas unik entitas (GUID v4).
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Stempel waktu pembuatan catatan dalam UTC.
    /// </summary>
    public DateTimeOffset DibuatPadaUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Stempel waktu pembaruan terakhir dalam UTC.
    /// </summary>
    public DateTimeOffset? DiperbaruiPadaUtc { get; set; }

    /// <summary>
    /// Nomor versi baris untuk kontrol konkurensi optimistik.
    /// </summary>
    public long VersiBaris { get; set; } = 1;
}

/// <summary>
/// Kelas dasar entitas yang terisolasi ketat per profil bisnis agar data antar bisnis tidak pernah tercampur.
/// </summary>
public abstract class EntitasBisnisTerisolasi : EntitasDasar
{
    /// <summary>
    /// Identitas profil bisnis pemilik data ini.
    /// </summary>
    public Guid ProfilBisnisId { get; set; }
}
