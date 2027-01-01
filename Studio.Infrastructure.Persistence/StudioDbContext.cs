using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Infrastructure.Persistence.Seed;
using System.Reflection;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext(DbContextOptions<StudioDbContext> options,
    ICurrentUserService currentUserService,
    ICurrentTenantService tenantService,
    Application.Features.Alerts.IAlertEvaluationSignal alertSignal = null,
    Application.Features.Flows.FlowScope flowScope = null)
    : DbContext(options), IDataProtectionKeyContext
{
    /// <summary>
    /// The ASP.NET Data Protection key ring (platform-wide, not tenant data). Never purge it: the stored two-factor
    /// secrets can only be read with these keys.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

    private static readonly TenantIntegrityInterceptor TenantIntegrity = new();

    /// <summary>Tenant scope of this unit of work, used by query filters and write integrity checks. 0 = system scope.</summary>
    public int CurrentTenantId { get; private set; }

    private bool _tenantExplicitlySet;

    /// <summary>
    /// Switches the tenant scope (e.g. background jobs, tenant provisioning). Takes effect for subsequent queries and
    /// saves, and is not overridden by the request tenant.
    /// </summary>
    public void UseTenant(int tenantId)
    {
        CurrentTenantId = tenantId;
        _tenantExplicitlySet = true;
    }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Tenant integrity first: it must see the original Added/Modified/Deleted states.
        optionsBuilder.AddInterceptors(TenantIntegrity);
        optionsBuilder.AddInterceptors(new ProductionTransitionInterceptor(currentUserService));
        if (flowScope != null)
            optionsBuilder.AddInterceptors(new FlowEventInterceptor(currentUserService, flowScope));
        if (alertSignal != null)
            optionsBuilder.AddInterceptors(new AlertDirtyInterceptor(alertSignal));
        // Before the soft delete: it must still see which rows are being deleted.
        optionsBuilder.AddInterceptors(new StaffEditInterceptor(currentUserService, flowScope));
        optionsBuilder.AddInterceptors(new SoftDeleteInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new CreationInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new ModifyInfoInterceptor(currentUserService));
        if (!_tenantExplicitlySet && tenantService.CurrentTenant != null)
            CurrentTenantId = tenantService.CurrentTenant.TenantId;
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<BaseEntity>();

        // Specify that the entity maps to a view
        modelBuilder.Entity<ViewFamily>()
            .ToView("Vi_Family")
            .HasKey(v => v.Id);

        ApplyGlobalQueryFilters(modelBuilder);

        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        modelBuilder.Entity<Role>().HasData(RoleSeed.Get());

        base.OnModelCreating(modelBuilder);
    }
}