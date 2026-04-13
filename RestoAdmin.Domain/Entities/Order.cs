using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class Order : BaseEntity
{
    public Guid CustomerId { get; private set; }
    public string ClientName { get; private set; } //snapshot del custome
    public Address DeliveryAddress { get; private set; } //snapshot del custome
    public PhoneNumber Phone { get; private set; } //snapshot del custome


    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total { get; private set; }

    public DateTime OrderTimeUtc { get; private set; }
    public DateTime DesiredDeliveryTimeUtc { get; private set; }
    public DateTime? ReadyTimeUtc { get; private set; }
    public DateTime? CanceledTimeUtc { get; private set; }

    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    private Order() { } // EF Core requirement

    public Order(Guid customerId, string clientName, PhoneNumber phone, Address deliveryAddress, DateTime desiredDeliveryTimeUtc)
    {
        if (customerId == Guid.Empty) throw new DomainValidationException(nameof(customerId), "El ID del cliente es requerido.");
        if (string.IsNullOrWhiteSpace(clientName)) throw new DomainValidationException(nameof(clientName), "El nombre del cliente es requerido.");

        CustomerId = customerId;
        ClientName = clientName.Trim();
        Phone = phone;
        DeliveryAddress = deliveryAddress ?? throw new ArgumentNullException(nameof(deliveryAddress));
        OrderTimeUtc = DateTime.UtcNow;
        DesiredDeliveryTimeUtc = desiredDeliveryTimeUtc.Kind == DateTimeKind.Utc ? desiredDeliveryTimeUtc : desiredDeliveryTimeUtc.ToUniversalTime();
        Total = Money.Create(0);
    }

    public void AddItem(OrderItem item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (Status != OrderStatus.Pending) 
            throw new DomainException("Solo se pueden agregar ítems a pedidos pendientes.");

        _items.Add(item);
        RecalculateTotal();
        MarkAsUpdated();
    }

    //Por implementar en la interfaz como opcion del operador
    public void RemoveItem(Guid productId)
        {
            var item = _items.FirstOrDefault(i => i.ProductId == productId);
            if (item is null) return;
            if (Status != OrderStatus.Pending) 
                throw new DomainException("Solo se pueden remover ítems de pedidos pendientes.");

            _items.Remove(item);
            RecalculateTotal();
            MarkAsUpdated();
        }

    public void UpdateItemQuantity(Guid productId, int newQuantity)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se pueden modificar ítems de pedidos pendientes.");

        var item = _items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
            throw new DomainException($"No existe el producto con Id {productId} en este pedido.");

        item.UpdateQuantity(newQuantity);
        RecalculateTotal();
        MarkAsUpdated();
    }

    private void RecalculateTotal() =>
        Total = _items.Select(i => i.CalculateSubtotal())
                      .Aggregate(Money.Create(0), (acc, m) => acc.Add(m));



    public void MarkAsReady()
    {
        if (Status != OrderStatus.Pending && Status != OrderStatus.Ready) throw new DomainException("El pedido debe estar pendiente o listo para actualizar su estado.");
        Status = OrderStatus.Ready;
        ReadyTimeUtc = DateTime.UtcNow;
        MarkAsUpdated();
    }

    public void RevertToPending()
    {
        if (Status != OrderStatus.Ready)
            throw new DomainException("Solo pedidos listos pueden volver a pendientes.");
        
        Status = OrderStatus.Pending;
        ReadyTimeUtc = null; // Opcional: limpiar el timestamp
        MarkAsUpdated();
    }

    public void Cancel(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainValidationException(nameof(reason), "Se requiere una razón para cancelar.");
        if (Status == OrderStatus.Cancelled) throw new DomainException("El pedido ya está cancelado.");

        CanceledTimeUtc = DateTime.UtcNow;
        Status = OrderStatus.Cancelled;
        MarkAsUpdated();
    }


    public void UpdateDeliveryAddress(Address newAddress)
    {
        DeliveryAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
        MarkAsUpdated();
    }

    public void UpdateContactInfo(PhoneNumber? phone)
    {
        Phone = phone;
        MarkAsUpdated();
    }
}