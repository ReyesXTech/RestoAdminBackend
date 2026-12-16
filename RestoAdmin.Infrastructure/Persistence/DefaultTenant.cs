namespace RestoAdmin.Infrastructure.Persistence;

/// <summary>
/// Datos del restaurante que ya existía antes del SaaS (ReiSushi).
///
/// El Id es un GUID fijo a propósito: la migración lo usa para rellenar el
/// TenantId de todas las filas históricas, y el seed lo usa para asignar el
/// administrador inicial. Si fuera aleatorio, migración y seed no se podrían
/// encontrar sin consultar la base.
///
/// No es un secreto ni una credencial: es un identificador interno.
/// </summary>
public static class DefaultTenant
{
    public static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public const string Slug = "rei-sushi";
    public const string Name = "Rei Sushi";
}
