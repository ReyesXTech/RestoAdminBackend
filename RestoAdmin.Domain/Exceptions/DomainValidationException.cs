namespace RestoAdmin.Domain.Exceptions;

public class DomainValidationException : DomainException
{
    public string PropertyName { get; }

    public DomainValidationException(string propertyName, string message)
        : base(message) => PropertyName = propertyName;
}