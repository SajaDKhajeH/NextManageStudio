using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Interceptors;
using System.Reflection;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext(DbContextOptions<StudioDbContext> options,
    ICurrentUserService currentUserService,
    ITenantService tenantService)
    : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new SoftDeleteInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new SetTenantIdInterceptor(tenantService));
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        //for migration
        //var tenantContext = tenantService.CurrentTenant;
        //modelBuilder.AddGlobalFilters(1);

        var tenantContext = tenantService.CurrentTenant;
        modelBuilder.AddGlobalFilters(tenantContext.TenantId);


        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}