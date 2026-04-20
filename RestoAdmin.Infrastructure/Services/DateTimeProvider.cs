using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services;

public class DateTimeProvider : IDateTimeProvider
{
    private static readonly TimeZoneInfo RestaurantTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("America/Havana");

    public DateTime UtcNow => DateTime.UtcNow;
    public DateOnly Today => DateOnly.FromDateTime(UtcNow);

    public DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, RestaurantTimeZone);

    public DateTime ConvertToLocal(DateTime utcDateTime) =>
        TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, RestaurantTimeZone);

    public bool IsSameLocalDay(DateTime utcDateTime1, DateTime utcDateTime2)
    {
        var local1 = ConvertToLocal(utcDateTime1);
        var local2 = ConvertToLocal(utcDateTime2);
        return local1.Date == local2.Date;
    }
}