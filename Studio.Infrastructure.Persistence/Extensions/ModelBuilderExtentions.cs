using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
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
        modelBuilder.Entity<Person>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<UserRole>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Family>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Child>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Invoice>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<InvoiceDetail>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<InvoiceStatus>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Product>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProductGroup>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Item>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Cost>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Pay>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Schedule>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Project>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectStatus>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

        modelBuilder.Entity<DataPermission>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

        modelBuilder.Entity<NotificationTemplate>().HasQueryFilter(x => x.TenantId == tenantId);
        modelBuilder.Entity<ViewFamily>().HasQueryFilter(x => x.TenantId == tenantId);
    }
    //public static void AddGlobalFilters(this ModelBuilder modelBuilder, int tenantId)
    //{
    //    modelBuilder.Entity<Person>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
    //}
}