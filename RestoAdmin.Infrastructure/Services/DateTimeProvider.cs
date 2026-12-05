using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services;

public class DateTimeProvider : IDateTimeProvider
{
    private static readonly TimeZoneInfo CubaTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("America/Havana");

    public DateTime UtcNow => DateTime.UtcNow;
    // El "hoy" del restaurante es el de Cuba, no el UTC (entre 19:00 y 24:00 en Cuba
    // el UTC ya es el día siguiente).
    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    public DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, CubaTimeZone);

    public DateTime ConvertToLocal(DateTime utcDateTime) =>
        TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, CubaTimeZone);

    public DateTime ConvertLocalToUtc(DateTime localDateTime)
    {
        // Si ya es UTC, lo devolvemos tal cual (no hacemos doble conversión)
        if (localDateTime.Kind == DateTimeKind.Utc)
            return localDateTime;

        // Consideramos que el valor representa una hora en la zona horaria de Cuba.
        // Especificamos Kind=Unspecified para que TimeZoneInfo no asuma que ya está en otra zona.
        var unspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, CubaTimeZone);
    }

    public bool IsSameLocalDay(DateTime utcDateTime1, DateTime utcDateTime2)
    {
        var local1 = ConvertToLocal(utcDateTime1);
        var local2 = ConvertToLocal(utcDateTime2);
        return local1.Date == local2.Date;
    }
}