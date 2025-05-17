using Microsoft.EntityFrameworkCore;
using Studio.Domain.Common;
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

        //modelBuilder.Entity<User>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        //Unable to create a 'DbContext' of type 'StudioDbContext'. The exception 'The filter expression 'p => ((p.Deleted == False) AndAlso (p.TenantId == value(Studio.Infrastructure.Persistence.Extensions.ModelBuilderExtentions+<>c__DisplayClass1_0).tenantId))' cannot be specified for entity type 'User'. A filter may only be applied to the root entity type 'Person'.' was thrown while attempting to create an instance. For the different patterns supported at design time, see https://go.microsoft.com/fwlink/?linkid=851728

        modelBuilder.Entity<Invoice>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<InvoiceDetail>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<InvoiceStatus>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Product>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
        modelBuilder.Entity<Item>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
    }
}