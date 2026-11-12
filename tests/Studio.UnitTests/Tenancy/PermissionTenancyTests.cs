using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Exceptions;
using Studio.Domain.Common;
using Studio.Domain.Entities.Permissions;
using Studio.Infrastructure.Persistence.Interceptors;

namespace Studio.UnitTests.Tenancy;

/// <summary>
/// SEC-A04: page permissions are tenant-owned — filtered on read (incl. through <c>Page.Permissions</c>, which the menu
/// and the permission editor use) and protected on write. Uses ToQueryString / the interceptor — no database.
/// </summary>
public class PermissionTenancyTests
{
    [Fact]
    public void Permission_is_a_tenant_entity_with_a_query_filter()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var entityType = context.Model.FindEntityType(typeof(Permission))!;

        Assert.True(typeof(BaseTenantEntity).IsAssignableFrom(entityType.ClrType));
        Assert.NotNull(entityType.GetQueryFilter());
    }

    [Fact]
    public void Menu_query_only_sees_the_request_tenants_grants()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 6);
        long userRoleId = 42;

        // Same shape as GetMenusHandler: pages with a grant for the user-role, through the navigation.
        var sql = context.Set<Page>()
            .Where(x => x.ShowOnMenu)
            .Where(x => x.Permissions.Any(y => y.UserRole.Id == userRoleId))
            .ToQueryString();

        Assert.Contains("[TenantId] = @__ef_filter__CurrentTenantId", sql);
        Assert.Contains("int = 6;", sql);
    }

    [Fact]
    public void Permission_editor_query_only_sees_the_request_tenants_grants()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 6);
        long userRoleId = 42;

        // Same shape as GetPermissionsHandler.
        var sql = context.Set<Page>()
            .Select(x => new { x.Id, HasPermission = x.Permissions.Any(y => y.UserRoleId == userRoleId) })
            .ToQueryString();

        Assert.Contains("[TenantId] = @__ef_filter__CurrentTenantId", sql);
    }

    [Fact]
    public void Granting_a_page_in_another_tenant_is_rejected()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        context.Add(new Permission { TenantId = 2, PageId = 1, UserRoleId = 3 });

        Assert.Throws<CrossTenantWriteException>(() => TenantIntegrityInterceptor.Enforce(context));
    }

    [Fact]
    public void New_grants_are_stamped_with_the_request_tenant()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 5);
        var permission = new Permission { PageId = 1, UserRoleId = 3 };
        context.Add(permission);

        TenantIntegrityInterceptor.Enforce(context);

        Assert.Equal(5, permission.TenantId);
    }
}
