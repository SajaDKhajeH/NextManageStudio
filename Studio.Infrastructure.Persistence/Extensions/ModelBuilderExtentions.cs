using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using System.Reflection;

namespace Studio.Infrastructure.Persistence.Extensions;

public static class ModelBuilderExtentions
{
    public static void RegisterAllEntities<BaseType>(this ModelBuilder modelBuilder,
                                                     params Assembly[] assemblies) where BaseType : class
    {
        IEnumerable<Type> types = assemblies.SelectMany(a => a.GetExportedTypes())
            .Where(c => c.IsClass && !c.IsAbstract && c.IsPublic);

        foreach (var type in types)
        {
            modelBuilder.Entity(type);
        }
    }
    public static void AddGlobalFilters(this ModelBuilder modelBuilder, int tenantId)
    {
        modelBuilder.Entity<Person>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Family>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Child>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Invoice>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<InvoiceDetail>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<InvoiceStatus>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Product>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Item>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Cost>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Pay>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Schedule>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<NotificationTemplate>().HasQueryFilter(p => p.TenantId == tenantId);
        modelBuilder.Entity<ViewFamily>().HasQueryFilter(p => p.TenantId == tenantId);
    }
}