namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Plan comercial del restaurante. Los límites concretos viven en <c>Tenant.LimitsJson</c>
/// para poder cambiarlos sin desplegar código.
/// </summary>
public enum TenantPlan
{
    Basico = 1,
    Pro = 2,
    Premium = 3
}
