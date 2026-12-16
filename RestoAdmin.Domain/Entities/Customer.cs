using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class Customer : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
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


    public void UpdateContact(string newName, Address newAddress)
    {
        FullName = newName ?? throw new ArgumentNullException(nameof(newName));
        DefaultAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
        MarkAsUpdated();
    }
}