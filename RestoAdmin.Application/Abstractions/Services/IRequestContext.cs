namespace RestoAdmin.Application.Abstractions.Services;

/// <summary>
/// Datos de la petición HTTP que la capa de aplicación necesita para auditar.
/// Se abstrae para no meter HttpContext en Application.
/// </summary>
public interface IRequestContext
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}
