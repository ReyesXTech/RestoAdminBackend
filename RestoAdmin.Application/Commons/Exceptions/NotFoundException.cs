namespace RestoAdmin.Application.Common.Exceptions;

/// <summary>
/// Excepción para indicar que una entidad no fue encontrada, es a nivel de aplicación y no de dominio..
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException()
        : base()
    {
    }

    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.")
    {
    }
}