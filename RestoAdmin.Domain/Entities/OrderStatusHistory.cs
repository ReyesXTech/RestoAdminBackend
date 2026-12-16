using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Línea de tiempo de un pedido: quién lo cambió, de qué estado a cuál y cuándo.
/// Se escribe en cada transición para que el dashboard pueda mostrar el recorrido
/// y para no depender de suposiciones al analizar demoras o cancelaciones.
/// </summary>
public class OrderStatusHistory : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid OrderId { get; private set; }
    public OrderStatus FromStatus { get; private set; }
    public OrderStatus ToStatus { get; private set; }
    public string? Note { get; private set; }
    public Guid? ChangedByUserId { get; private set; }

    private OrderStatusHistory() { }

    public OrderStatusHistory(
        Guid orderId,
        OrderStatus fromStatus,
        OrderStatus toStatus,
        string? note = null,
        Guid? changedByUserId = null)
    {
        if (orderId == Guid.Empty)
            throw new DomainValidationException(nameof(orderId), "El pedido es requerido.");

        var trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed is { Length: > 300 })
            throw new DomainValidationException(nameof(note), "La nota del evento no puede exceder 300 caracteres.");

        OrderId = orderId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Note = trimmed;
        ChangedByUserId = changedByUserId;
    }
}
