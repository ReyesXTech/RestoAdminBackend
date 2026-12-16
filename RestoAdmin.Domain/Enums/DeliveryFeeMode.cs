namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Quién cobra el envío en el restaurante.
/// </summary>
public enum DeliveryFeeMode
{
    /// <summary>El restaurante cobra el envío y forma parte de su ingreso.</summary>
    Restaurant = 0,

    /// <summary>El mensajero cobra el envío aparte; no es ingreso del restaurante.</summary>
    Messenger = 1,

    /// <summary>Se decide por zona o por pedido.</summary>
    Custom = 2
}

/// <summary>Dueño concreto del envío en un pedido.</summary>
public enum DeliveryFeeOwner
{
    Restaurant = 0,
    Messenger = 1
}
