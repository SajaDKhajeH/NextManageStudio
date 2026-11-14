using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence;

namespace Studio.UnitTests.Tenancy;

/// <summary>
/// CRIT-01 / MAJ-04 regression: tenant filters must be evaluated per query from the executing context,
/// with one shared EF model for all tenants. Uses ToQueryString(), so no database is needed.
/// </summary>
public class TenantQueryFilterTests
{
    private static string ProjectSql(StudioDbContext context) => context.Set<Project>().ToQueryString();

    [Fact]
    public void Each_context_filters_by_its_own_request_tenant()
    {
        using var tenant1 = TestStudioDbContext.Create(requestTenant: 1);
        using var tenant2 = TestStudioDbContext.Create(requestTenant: 2);

        var sql1 = ProjectSql(tenant1);
        var sql2 = ProjectSql(tenant2);

        Assert.Contains("CurrentTenantId", sql1);           // parameterized, not inlined
        Assert.Contains("int = 1;", sql1);
        Assert.Contains("int = 2;", sql2);
    }

    [Fact]
    public void All_tenants_share_a_single_model()
    {
        using var tenant1 = TestStudioDbContext.Create(requestTenant: 1);
        using var tenant2 = TestStudioDbContext.Create(requestTenant: 2);

        Assert.Same(tenant1.Model, tenant2.Model);
    }

    [Fact]
    public void Switching_tenant_after_the_first_query_takes_effect()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        Assert.Contains("int = 1;", ProjectSql(context));

        context.UseTenant(7);   // e.g. a background worker iterating tenants

        Assert.Contains("int = 7;", ProjectSql(context));
    }
}
