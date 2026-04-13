using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class Customer : BaseEntity
{
    public string FullName { get; private set; }
    public PhoneNumber Phone { get; private set; }
    public Address DefaultAddress { get; private set; }

    private Customer() { }

    public Customer(string fullName, PhoneNumber phone, Address defaultAddress)
    {
        FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
        Phone = phone ?? throw new ArgumentNullException(nameof(phone));
        DefaultAddress = defaultAddress ?? throw new ArgumentNullException(nameof(defaultAddress));

        if (string.IsNullOrWhiteSpace(FullName.Trim())) throw new DomainValidationException(nameof(fullName), "El nombre completo es requerido.");
    }

    public void UpdateName(string newName)
    { 
        if (string.IsNullOrWhiteSpace(newName)) throw new DomainValidationException(nameof(newName), "El nombre no puede estar vacío.");
        FullName = newName.Trim();
        MarkAsUpdated();
    }

    public void UpdateContact(PhoneNumber phone, Address address)
    {
        Phone = phone ?? throw new ArgumentNullException(nameof(phone));
        DefaultAddress = address ?? throw new ArgumentNullException(nameof(address));
        MarkAsUpdated();
    }
}