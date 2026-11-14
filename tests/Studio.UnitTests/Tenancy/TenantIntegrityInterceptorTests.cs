using Studio.Application.Common.Exceptions;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Interceptors;

namespace Studio.UnitTests.Tenancy;

/// <summary>CRIT-02 / MAJ-03: writes are confined to the unit of work's tenant.</summary>
public class TenantIntegrityInterceptorTests
{
    [Fact]
    public void New_entity_without_tenant_is_stamped_with_scope_tenant()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var holiday = new Holiday { Date = "1405/01/01" };
        context.Add(holiday);

        TenantIntegrityInterceptor.Enforce(context);

        Assert.Equal(1, holiday.TenantId);
    }

    [Fact]
    public void Inserting_into_another_tenant_is_rejected()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        context.Add(new Holiday { TenantId = 2 });

        var ex = Assert.Throws<CrossTenantWriteException>(() => TenantIntegrityInterceptor.Enforce(context));
        Assert.Equal("insert", ex.Operation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Updating_or_deleting_another_tenants_row_is_rejected(bool delete)
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var foreign = new Holiday { Id = 10, TenantId = 2, Description = "x" };
        context.Attach(foreign);
        if (delete) context.Remove(foreign); else foreign.Description = "changed";

        Assert.Throws<CrossTenantWriteException>(() => TenantIntegrityInterceptor.Enforce(context));
    }

    [Fact]
    public void Moving_a_row_to_another_tenant_is_rejected_even_in_system_scope()
    {
        using var context = TestStudioDbContext.Create(requestTenant: null);
        var holiday = new Holiday { Id = 10, TenantId = 1 };
        context.Attach(holiday);
        holiday.TenantId = 2;

        var ex = Assert.Throws<CrossTenantWriteException>(() => TenantIntegrityInterceptor.Enforce(context));
        Assert.Equal("tenant reassignment", ex.Operation);
    }

    [Fact]
    public void Own_tenant_updates_pass()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var own = new Holiday { Id = 10, TenantId = 1, Description = "x" };
        context.Attach(own);
        own.Description = "changed";

        TenantIntegrityInterceptor.Enforce(context);
    }

    [Fact]
    public void System_scope_trusts_explicit_tenant_but_requires_one()
    {
        using var context = TestStudioDbContext.Create(requestTenant: null);
        context.Add(new Holiday { TenantId = 5 });
        TenantIntegrityInterceptor.Enforce(context);

        context.Add(new Holiday());
        Assert.Throws<InvalidOperationException>(() => TenantIntegrityInterceptor.Enforce(context));
    }

    [Fact]
    public void UseTenant_scopes_provisioning_writes_to_the_new_tenant()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1); // system admin request on tenant 1
        context.UseTenant(42);                                             // CreateTenant switches scope
        var seeded = new Holiday { TenantId = 42 };
        context.Add(seeded);

        TenantIntegrityInterceptor.Enforce(context);
        Assert.Equal(42, seeded.TenantId);
    }
}
