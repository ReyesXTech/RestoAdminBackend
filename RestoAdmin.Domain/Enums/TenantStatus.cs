namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Ciclo de vida de un restaurante dentro del SaaS.
/// Trial y Active dan acceso; Suspended y Cancelled lo bloquean.
/// </summary>
public enum TenantStatus
{
    Trial = 1,
    Active = 2,
    Suspended = 3,
    Cancelled = 4
}
