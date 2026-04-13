namespace RestoAdmin.Application.Abstractions.Services;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }   //Da la fecha sin la hora
}