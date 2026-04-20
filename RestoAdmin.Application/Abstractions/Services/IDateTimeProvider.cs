public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly Today { get; } // en UTC o local según convenga

    // Métodos para manejar la zona horaria del restaurante
    DateTime LocalNow { get; }
    DateTime ConvertToLocal(DateTime utcDateTime);
    bool IsSameLocalDay(DateTime utcDateTime1, DateTime utcDateTime2);
}