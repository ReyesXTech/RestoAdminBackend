using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class Order : BaseEntity
{
    public Guid CustomerId { get; private set; }
    public string ClientName { get; private set; }
    public Address DeliveryAddress { get; private set; }
    public PhoneNumber Phone { get; private set; }

    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total { get; private set; }

    public DateTime OrderTimeUtc { get; private set; }
    public DateTime DesiredDeliveryTimeUtc { get; private set; }
    public DateTime? ReadyTimeUtc { get; private set; }
    public DateTime? CanceledTimeUtc { get; private set; }
    public string? CancelReason { get; private set; }

    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    private Order() { } // EF Core

    public Order(Guid customerId, string clientName, PhoneNumber phone, Address deliveryAddress, DateTime desiredDeliveryTimeUtc)
    {
        if (customerId == Guid.Empty)
            throw new DomainValidationException(nameof(customerId), "El ID del cliente es requerido.");
        if (string.IsNullOrWhiteSpace(clientName))
            throw new DomainValidationException(nameof(clientName), "El nombre del cliente es requerido.");
        if (desiredDeliveryTimeUtc <= DateTime.UtcNow)
            throw new DomainException("La hora de entrega deseada debe ser futura.");

        if (desiredDeliveryTimeUtc.Date != DateTime.UtcNow.Date)
            throw new DomainException("La hora de entrega deseada debe ser para el día de hoy.");

        CustomerId = customerId;
        ClientName = clientName.Trim();
        Phone = phone;
        DeliveryAddress = deliveryAddress ?? throw new ArgumentNullException(nameof(deliveryAddress));
        OrderTimeUtc = DateTime.UtcNow;
        DesiredDeliveryTimeUtc = desiredDeliveryTimeUtc;
        Total = Money.Create(0);
    }

    public void AddItem(OrderItem item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se pueden agregar ítems a pedidos pendientes.");

        var existingItem = _items.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (existingItem != null)
        {
            // Sumar cantidades
            existingItem.UpdateQuantity(existingItem.Quantity + item.Quantity);
        }
        else
        {
            _items.Add(item);
        }
        RecalculateTotal();
        MarkAsUpdated();
    }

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
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("No se puede marcar como listo un pedido cancelado.");

        if (Status == OrderStatus.Pending)
        {
            Status = OrderStatus.Ready;
            ReadyTimeUtc = DateTime.UtcNow;
            MarkAsUpdated();
        }
        // Si ya está Ready, no hace nada (idempotente)
    }

    public void RevertToPending()
    {
        if (Status == OrderStatus.Pending)
            throw new DomainException("El pedido ya está en estado pendiente.");

        if (Status == OrderStatus.Ready || Status == OrderStatus.Cancelled)
        {
            Status = OrderStatus.Pending;
            ReadyTimeUtc = null;
            CanceledTimeUtc = null;
            CancelReason = null;
            MarkAsUpdated();
        }
    }

    public void Cancel(string? reason = null)
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("El pedido ya está cancelado.");
        if (Status == OrderStatus.Ready)
            throw new DomainException("No se puede cancelar un pedido que ya está listo.");

        CanceledTimeUtc = DateTime.UtcNow;
        Status = OrderStatus.Cancelled;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? "Cancelado por el usuario" : reason;
        MarkAsUpdated();
    }

    public void UpdateFromDraft(DraftOrder draft)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se pueden modificar pedidos en estado Pendiente.");

        if (!draft.IsComplete)
            throw new DomainException("El borrador no está completo.");

        ClientName = draft.ClientName!;
        Phone = draft.Phone!;
        DeliveryAddress = draft.DeliveryAddress!;
        DesiredDeliveryTimeUtc = draft.DesiredDeliveryTimeUtc!.Value;

        _items.Clear();
        foreach (var item in draft.Items)
        {
            var orderItem = new OrderItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice);
            _items.Add(orderItem);
        }

        RecalculateTotal();
        MarkAsUpdated();
    }

    public void UpdateDesiredDeliveryTime(DateTime newTimeUtc)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se puede cambiar la hora de entrega en pedidos pendientes.");
        if (newTimeUtc <= DateTime.UtcNow)
            throw new DomainException("La hora de entrega deseada debe ser futura.");
        if (newTimeUtc.Date != DateTime.UtcNow.Date)
            throw new DomainException("La hora de entrega deseada debe ser para el día de hoy.");

        DesiredDeliveryTimeUtc = newTimeUtc;
        MarkAsUpdated();
    }

    public void UpdateDeliveryAddress(Address newAddress)
    {
        DeliveryAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
        MarkAsUpdated();
    }

    public void UpdatePhone(PhoneNumber phone)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se puede actualizar el numero de contacto de contacto en pedidos pendientes.");

        Phone = phone;
        MarkAsUpdated();
    }

    public void UpdateClientName(string clientName)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Solo se puede actualizar el nombre del cliente en pedidos pendientes.");

        ClientName = clientName;
        MarkAsUpdated();
    }
}