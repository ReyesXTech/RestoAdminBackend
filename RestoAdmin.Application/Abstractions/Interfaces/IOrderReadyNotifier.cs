namespace RestoAdmin.Application.Abstractions.Interfaces;

/// <summary>
/// Datos mínimos que necesita el canal de WhatsApp para avisar que un pedido
/// está listo. La instancia se resuelve por tenant del lado de n8n.
/// </summary>
public record OrderReadyNotification(
    Guid OrderId,
    Guid TenantId,
    string RestaurantName,
    string ClientName,
    string Phone,
    string Message
);

public interface IOrderReadyNotifier
{
    Task NotifyAsync(OrderReadyNotification notification, CancellationToken ct = default);
}
