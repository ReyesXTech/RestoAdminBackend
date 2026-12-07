namespace RestoAdmin.Application.Common.Exceptions;

/// <summary>El usuario está autenticado pero no tiene permiso (HTTP 403).</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
