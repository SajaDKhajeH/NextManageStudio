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
    ICurrentTenantService tenantService)
    : DbContext(options)
{
    public int CurrentTenantId { get; set; }
    public void UseTenant(int tenantId)
    {
        CurrentTenantId = tenantId;
    }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new SoftDeleteInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new CreationInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new ModifyInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new SetTenantIdInterceptor(tenantService));
        optionsBuilder.AddInterceptors(new InvoiceNumberInterceptor(tenantService));
        if (tenantService.CurrentTenant != null)
            CurrentTenantId = tenantService.CurrentTenant.TenantId;
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<BaseEntity>();

        // Specify that the entity maps to a view
        modelBuilder.Entity<ViewFamily>()
            .ToView("Vi_Family")
            .HasKey(v => v.Id);

        modelBuilder.AddGlobalFilters(CurrentTenantId);

        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        modelBuilder.Entity<Role>().HasData(RoleSeed.Get());

        base.OnModelCreating(modelBuilder);
    }
}