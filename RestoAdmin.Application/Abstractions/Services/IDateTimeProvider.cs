public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly Today { get; } // día actual en la zona horaria del restaurante (Cuba)

    // Métodos para manejar la zona horaria del restaurante
    DateTime LocalNow { get; }
    DateTime ConvertToLocal(DateTime utcDateTime);
    DateTime ConvertLocalToUtc(DateTime localDateTime);
    bool IsSameLocalDay(DateTime utcDateTime1, DateTime utcDateTime2);
}