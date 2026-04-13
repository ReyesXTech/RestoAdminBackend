using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class DraftOrder : BaseEntity
{
    private readonly List<DraftOrderItem> _items = new();

    public string? ClientName { get; private set; }
    public PhoneNumber? Phone { get; private set; }
    public Address? DeliveryAddress { get; private set; }
    public DateTime? DesiredDeliveryTimeUtc { get; private set; }

    public bool UpdateCustomerName { get; private set; }
    public bool UpdateCustomerAddress { get; private set; }

    public IReadOnlyCollection<DraftOrderItem> Items => _items.AsReadOnly();

    private DraftOrder() { } // Para EF Core

    public static DraftOrder CreateEmpty()
    {
        return new DraftOrder
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void SetClientInfo(string fullName, PhoneNumber phone)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("El nombre del cliente es obligatorio.");
        ClientName = fullName.Trim();
        Phone = phone ?? throw new ArgumentNullException(nameof(phone));
        MarkAsUpdated();
    }

    public void SetDeliveryAddress(Address address)
    {
        DeliveryAddress = address ?? throw new ArgumentNullException(nameof(address));
        MarkAsUpdated();
    }

    public void SetDesiredDeliveryTime(DateTime utcTime)
    {
        if (utcTime <= DateTime.UtcNow)
            throw new DomainException("La hora de entrega deseada debe ser futura.");
        DesiredDeliveryTimeUtc = utcTime;
        MarkAsUpdated();
    }

    public void AddItem(Guid productId, string productName, int quantity, Money unitPrice)
    {
        if (quantity <= 0) throw new DomainException("La cantidad debe ser mayor a cero.");
        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing != null)
            throw new DomainException("El producto ya está en el borrador. Use actualizar cantidad.");

        var item = new DraftOrderItem(productId, productName, quantity, unitPrice);
        _items.Add(item);
        MarkAsUpdated();
    }

    public void UpdateItemQuantity(Guid productId, int newQuantity)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new DomainException("El ítem no existe en el borrador.");
        item.UpdateQuantity(newQuantity);
        MarkAsUpdated();
    }

    public void RemoveItem(Guid productId)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new DomainException("El ítem no existe en el borrador.");
        _items.Remove(item);
        MarkAsUpdated();
    }

    public void SetUpdatePreferences(bool updateName, bool updateAddress)
    {
        UpdateCustomerName = updateName;
        UpdateCustomerAddress = updateAddress;
        MarkAsUpdated();
    }

    public bool IsComplete =>
        ClientName != null &&
        Phone != null &&
        DeliveryAddress != null &&
        _items.Any() &&
        DesiredDeliveryTimeUtc.HasValue;
}