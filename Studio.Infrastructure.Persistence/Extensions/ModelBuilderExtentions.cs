using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.Tags;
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
        modelBuilder.Entity<Product>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Item>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Cost>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Transaction>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Schedule>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Domain.Entities.File>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

        modelBuilder.Entity<Project>().HasQueryFilter(x =>
            x.TenantId == tenantId && x.Deleted == false 
            //&& x.SubmitStatus == Domain.Enums.ProjectSubmitStatus.Submitted
        );
        modelBuilder.Entity<ProjectTime>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectStatus>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectLog>().HasQueryFilter(x => x.TenantId == tenantId);
        modelBuilder.Entity<ProjectAcceptedRule>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectStaff>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectAlbum>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectPhoto>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectVideo>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ProjectEquipment>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

        modelBuilder.Entity<Holiday>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Setting>().HasQueryFilter(x => x.TenantId == tenantId);

        modelBuilder.Entity<DataPermission>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

        modelBuilder.Entity<NotificationTemplate>().HasQueryFilter(x => x.TenantId == tenantId);
        modelBuilder.Entity<NotificationSchedule>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<ViewFamily>().HasQueryFilter(x => x.TenantId == tenantId);

        modelBuilder.Entity<TagGroup>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<Tag>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<FamilyTag>().HasQueryFilter(x => x.TenantId == tenantId);
        modelBuilder.Entity<ProjectTag>().HasQueryFilter(x => x.TenantId == tenantId);

        modelBuilder.Entity<StudioWorkDay>().HasQueryFilter(x => x.TenantId == tenantId);

        modelBuilder.Entity<Track>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
        modelBuilder.Entity<TrackDetail>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);

    }
    //public static void AddGlobalFilters(this ModelBuilder modelBuilder, int tenantId)
    //{
    //    modelBuilder.Entity<Person>().HasQueryFilter(x => x.TenantId == tenantId && x.Deleted == false);
    //}
}
