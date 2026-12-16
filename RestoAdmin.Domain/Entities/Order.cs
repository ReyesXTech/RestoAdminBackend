using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class Order : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid CustomerId { get; private set; }
    public string ClientName { get; private set; }
    public Address DeliveryAddress { get; private set; }
    public PhoneNumber Phone { get; private set; }

    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public Money Total { get; private set; }

    /// <summary>Zona de entrega elegida (snapshot del nombre al crear el pedido).</summary>
    public string? DeliveryZoneName { get; private set; }

    /// <summary>Costo de envío. Puede ser null si no se cobra o no se conoce.</summary>
    public Money? DeliveryFee { get; private set; }

    /// <summary>Quién cobra ese envío: restaurante o mensajero.</summary>
    public DeliveryFeeOwner? DeliveryFeeOwner { get; private set; }

    /// <summary>
    /// Lo que paga el cliente al restaurante por los productos. Puede estar en
    /// una moneda distinta al total del menú (por ejemplo, total CUP y pago USD).
    /// </summary>
    public Money? RestaurantPayment { get; private set; }

    /// <summary>
    /// Todas las fechas se almacenan en UTC.
    /// La conversión a hora local de Cuba se realiza en los DTO al exponer los datos.
    /// </summary>
    public DateTime CreationAtUtc { get; private set; }
    public DateTime DesiredDeliveryAtUtc { get; private set; }                                   
    public DateTime? ReadyAtUtc { get; private set; }
    public DateTime? ReadyNotificationSentAtUtc { get; private set; }
    public DateTime? CanceledAtUtc { get; private set; }


    public string? CancelReason { get; private set; }

    /// <summary>Nota interna del equipo (no la ve el cliente).</summary>
    public string? InternalNote { get; private set; }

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

    public void MarkReadyNotificationSent(DateTime utcNow)
    {
        ReadyNotificationSentAtUtc = utcNow;
        MarkAsUpdated();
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

    public void Cancel(string? reason, DateTime utcNow)    {
        if (Status == OrderStatus.Cancelado)
            throw new DomainException("El pedido ya está cancelado.");
        if (Status == OrderStatus.Listo)
            throw new DomainException("No se puede cancelar un pedido que ya está listo.");

        CanceledAtUtc = utcNow;
        Status = OrderStatus.Cancelado;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? "Cancelado por el usuario" : reason;
        MarkAsUpdated();
    }


    public void SetDeliveryDetails(string? zoneName, Money? deliveryFee, DeliveryFeeOwner? feeOwner)
    {
        if ((deliveryFee is null) != (feeOwner is null))
            throw new DomainValidationException(nameof(deliveryFee), "El costo y el dueño del envío deben ir juntos.");

        DeliveryZoneName = string.IsNullOrWhiteSpace(zoneName) ? null : zoneName.Trim();
        DeliveryFee = deliveryFee;
        DeliveryFeeOwner = feeOwner;
        MarkAsUpdated();
    }

    public void SetRestaurantPayment(Money payment)
    {
        RestaurantPayment = payment ?? throw new ArgumentNullException(nameof(payment));
        MarkAsUpdated();
    }

    public void SetInternalNote(string? note)    {
        var trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed is { Length: > 500 })
            throw new DomainValidationException(nameof(note), "La nota no puede exceder 500 caracteres.");

        InternalNote = trimmed;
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