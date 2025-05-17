using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Infrastructure.Persistence.Seed;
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
        optionsBuilder.AddInterceptors(new CreationInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new ModifyInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new SetTenantIdInterceptor(tenantService));
        optionsBuilder.AddInterceptors(new InvoiceNumberInterceptor(tenantService));
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<BaseEntity>();

        //for migration
        modelBuilder.AddGlobalFilters(1);

        //TODO:
        //var tenantContext = tenantService.CurrentTenant;
        //modelBuilder.AddGlobalFilters(tenantContext.TenantId);

        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        modelBuilder.Entity("RoleUser").HasData(RoleUserSeed.Get());

        base.OnModelCreating(modelBuilder);
    }
}