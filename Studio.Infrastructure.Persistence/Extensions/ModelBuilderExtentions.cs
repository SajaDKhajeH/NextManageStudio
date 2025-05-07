using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Shared.Tenancy;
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
        modelBuilder.Entity<User>().HasQueryFilter(p => p.Deleted == false && p.TenantId == tenantId);
    }
}