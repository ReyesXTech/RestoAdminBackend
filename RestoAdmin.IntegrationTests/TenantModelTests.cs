using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.IntegrationTests.Infrastructure;

namespace RestoAdmin.IntegrationTests;

/// <summary>
/// Verifica que el aislamiento está puesto en el MODELO, no solo en los tests.
///
/// Es el caso 6 del doc 01 §9: un test que recorre todas las entidades y exige
/// que tengan filtro. Si mañana alguien añade una entidad de negocio y se olvida
/// de marcarla, este test falla en CI en vez de filtrarse en producción.
/// </summary>
public class TenantModelTests : MultiTenantTestBase
{
    [Fact]
    public void TodaEntidadDeNegocio_TieneFiltroGlobal()
    {
        using var context = NewContext();

        var tenantEntities = context.Model.GetEntityTypes()
            .Where(e => typeof(ITenantEntity).IsAssignableFrom(e.ClrType))
            .ToList();

        Assert.NotEmpty(tenantEntities);

        var sinFiltro = tenantEntities
            .Where(e => e.GetQueryFilter() is null)
            .Select(e => e.ClrType.Name)
            .ToList();

        Assert.True(
            sinFiltro.Count == 0,
            $"Estas entidades de negocio no tienen filtro por tenant: {string.Join(", ", sinFiltro)}");
    }

    [Fact]
    public void LasEntidadesEsperadas_EstanProtegidas()
    {
        using var context = NewContext();

        var protegidas = context.Model.GetEntityTypes()
            .Where(e => typeof(ITenantEntity).IsAssignableFrom(e.ClrType))
            .Select(e => e.ClrType)
            .ToList();

        Type[] esperadas =
        {
            typeof(Product),
            typeof(Order),
            typeof(OrderItem),
            typeof(Customer),
            typeof(User),
            typeof(CurrentExchangeRate),
            typeof(IdempotencyKey)
        };

        foreach (var expected in esperadas)
            Assert.Contains(expected, protegidas);
    }

    [Fact]
    public void ElTenant_Raiz_NoTieneFiltro()
    {
        // Si Tenant se filtrara por sí mismo, no podríamos resolver un slug
        // antes de saber el tenant. Es un detalle fácil de romper "por simetría".
        using var context = NewContext();

        var tenantType = context.Model.FindEntityType(typeof(Tenant));

        Assert.NotNull(tenantType);
        Assert.Null(tenantType!.GetQueryFilter());
    }
}
