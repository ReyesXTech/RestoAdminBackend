namespace RestoAdmin.Domain.Common;

/// <summary>
/// Marca una entidad como perteneciente a un restaurante (tenant).
///
/// Por qué existe: el filtro global de EF Core y el interceptor de sellado necesitan
/// una forma de descubrir "qué entidades son de negocio" sin listarlas a mano.
/// Si una entidad implementa esta interfaz, el sistema garantiza que:
///   1. Toda consulta la filtra por el tenant del request.
///   2. Todo INSERT recibe el TenantId del contexto, ignorando lo que mande el cliente.
/// </summary>
public interface ITenantEntity
{
    /// <summary>
    /// Restaurante dueño de la fila. Nunca debe ser <see cref="Guid.Empty"/>.
    /// El setter es público porque lo asigna el interceptor, no el código de negocio.
    /// </summary>
    Guid TenantId { get; set; }
}
