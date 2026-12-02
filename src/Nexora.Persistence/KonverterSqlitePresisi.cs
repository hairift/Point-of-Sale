using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Nexora.Persistence;

/// <summary>
/// Mengonversi DateTimeOffset ke bilangan bulat UTC ticks (64-bit) agar SQLite mendukung pengurutan dan pemfilteran kronologis.
/// </summary>
public sealed class KonverterDateTimeOffsetUtcTicks()
    : ValueConverter<DateTimeOffset, long>(
        v => v.UtcDateTime.Ticks,
        v => new DateTimeOffset(v, TimeSpan.Zero));

/// <summary>
/// Mengonversi nilai decimal ke bilangan bulat titik-tetap berskala 10.000 (4 desimal) agar SQLite mendukung perbandingan,
/// pengurutan, dan kendala CHECK tanpa pernah memakai tipe floating-point.
/// </summary>
public sealed class KonverterDesimalTitikTetap()
    : ValueConverter<decimal, long>(
        v => decimal.ToInt64(decimal.Round(v * 10_000m, 0, MidpointRounding.AwayFromZero)),
        v => v / 10_000m);
