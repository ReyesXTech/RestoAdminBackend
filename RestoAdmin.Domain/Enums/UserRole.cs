namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Roles dentro de un restaurante.
///
/// Owner  = dueño del restaurante. Puede todo dentro de SU tenant, incluida la
///          facturación y la conexión de WhatsApp. No existe fuera de un tenant.
/// Admin  = encargado. Gestiona menú, pedidos y usuarios.
/// Operador = cocina/mostrador. Solo opera pedidos.
/// </summary>
public enum UserRole
{
    Admin = 1,
    Operador = 2,
    Owner = 3
}
