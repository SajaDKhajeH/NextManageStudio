using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Common;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext(DbContextOptions<StudioDbContext> options,
    ICurrentUserService currentUserService,
    ITenantService tenantService)
    : DbContext(options)
{
    public int CurrentTenantId { get; set; }
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new SoftDeleteInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new CreationInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new ModifyInfoInterceptor(currentUserService));
        optionsBuilder.AddInterceptors(new SetTenantIdInterceptor(tenantService));
        optionsBuilder.AddInterceptors(new InvoiceNumberInterceptor(tenantService));
        CurrentTenantId = tenantService.CurrentTenant.TenantId;
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<BaseEntity>();

        // Specify that the entity maps to a view
        modelBuilder.Entity<ViewFamily>()
            .ToView("Vi_Family")
            .HasKey(v => v.Id);

        //#if DEBUG
        modelBuilder.AddGlobalFilters(CurrentTenantId);


        //modelBuilder.AddGlobalFilters(_tenantService.CurrentTenant.TenantId);

        //modelBuilder.AddGlobalFilters(1);
        //#else
        //        var tenantContext = tenantService.CurrentTenant;
        //        modelBuilder.AddGlobalFilters(tenantContext.TenantId);
        //#endif



        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        modelBuilder.Entity("RoleUser").HasData(RoleUserSeed.Get());

        base.OnModelCreating(modelBuilder);
    }
}