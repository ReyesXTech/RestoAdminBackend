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

    /// <summary>
    /// Todas las fechas se almacenan en UTC.
    /// La conversión a hora local de Cuba se realiza en los DTO al exponer los datos.
    /// </summary>
    public DateTime CreationAtUtc { get; private set; }
    public DateTime DesiredDeliveryAtUtc { get; private set; }                                   
    public DateTime? ReadyAtUtc { get; private set; }
    public DateTime? CanceledAtUtc { get; private set; }


    public string? CancelReason { get; private set; }

    public OrderStatus Status { get; private set; } = OrderStatus.Pendiente;

    private Order() { } // EF Core

    public Order(Guid customerId, string clientName, PhoneNumber phone, Address deliveryAddress, DateTime desiredDeliveryTimeUtc, DateTime createdAtUtc)
    {
        if (customerId == Guid.Empty)
            throw new DomainValidationException(nameof(customerId), "El ID del cliente es requerido.");
        if (string.IsNullOrWhiteSpace(clientName))
            throw new DomainValidationException(nameof(clientName), "El nombre del cliente es requerido.");


        CustomerId = customerId;
        ClientName = clientName.Trim();
        Phone = phone;
        DeliveryAddress = deliveryAddress ?? throw new ArgumentNullException(nameof(deliveryAddress));
        CreationAtUtc = createdAtUtc;
        DesiredDeliveryAtUtc = desiredDeliveryTimeUtc;
        Total = Money.Create(0);
    }

    public void AddItem(OrderItem item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (Status != OrderStatus.Pendiente)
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
        if (Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se pueden remover ítems de pedidos pendientes.");

        _items.Remove(item);
        RecalculateTotal();
        MarkAsUpdated();
    }

    public void UpdateItemQuantity(Guid productId, int newQuantity)
    {
        if (Status != OrderStatus.Pendiente)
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

    public void MarkAsReady(DateTime readyAtUtc)
    {
        if (Status == OrderStatus.Cancelado)
            throw new DomainException("No se puede marcar como listo un pedido cancelado.");

        if (Status == OrderStatus.Pendiente)
        {
            Status = OrderStatus.Listo;
            ReadyAtUtc = readyAtUtc; // Hora local de Cuba
            MarkAsUpdated();
        }
    }

    public void RevertToPending()
    {
        if (Status == OrderStatus.Pendiente)
            throw new DomainException("El pedido ya está en estado pendiente.");

        if (Status == OrderStatus.Listo || Status == OrderStatus.Cancelado)
        {
            Status = OrderStatus.Pendiente;
            ReadyAtUtc = null;
            CanceledAtUtc = null;
            CancelReason = null;
            MarkAsUpdated();
        }
    }

    public void Cancel(string? reason, DateTime utcNow)
    {
        if (Status == OrderStatus.Cancelado)
            throw new DomainException("El pedido ya está cancelado.");
        if (Status == OrderStatus.Listo)
            throw new DomainException("No se puede cancelar un pedido que ya está listo.");

        CanceledAtUtc = utcNow;
        Status = OrderStatus.Cancelado;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? "Cancelado por el usuario" : reason;
        MarkAsUpdated();
    }

    public void UpdateFromDraft(DraftOrder draft)
    {
        if (Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se pueden modificar pedidos en estado Pendiente.");

        if (!draft.IsComplete)
            throw new DomainException("El borrador no está completo.");

        ClientName = draft.ClientName!;
        Phone = draft.Phone!;
        DeliveryAddress = draft.DeliveryAddress!;
        DesiredDeliveryAtUtc = draft.DesiredDeliveryAtUtc!.Value;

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
        if (Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se puede cambiar la hora de entrega en pedidos pendientes.");


        DesiredDeliveryAtUtc = newTimeUtc;
        MarkAsUpdated();
    }

    public void UpdateDeliveryAddress(Address newAddress)
    {
        DeliveryAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
        MarkAsUpdated();
    }

    public void UpdatePhone(PhoneNumber phone)
    {
        if (Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se puede actualizar el numero de contacto de contacto en pedidos pendientes.");

        Phone = phone;
        MarkAsUpdated();
    }

    public void UpdateClientName(string clientName)
    {
        if (Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se puede actualizar el nombre del cliente en pedidos pendientes.");

        ClientName = clientName;
        MarkAsUpdated();
    }


}