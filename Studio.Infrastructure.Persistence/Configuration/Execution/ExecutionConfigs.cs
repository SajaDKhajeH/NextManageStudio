using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Execution;

// History tables: no cascade from project time / role / user, so deleting a parent can never silently drop evidence.

public class ExecutionRoleConfig : IEntityTypeConfiguration<ExecutionRole>
{
    public void Configure(EntityTypeBuilder<ExecutionRole> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.Title).HasMaxLength(100).IsRequired();
        entity.Property(x => x.SystemKey).HasMaxLength(30).IsUnicode(false);
        entity.Property(x => x.ProjectTypeIds).HasMaxLength(1000).IsUnicode(false);
        entity.Property(x => x.Version).IsConcurrencyToken();
        entity.HasIndex(x => new { x.TenantId, x.Title }).IsUnique().HasDatabaseName("UX_ExecutionRole_TenantId_Title");
    }
}

public class ExecutionRoleEligibilityConfig : IEntityTypeConfiguration<ExecutionRoleEligibility>
{
    public void Configure(EntityTypeBuilder<ExecutionRoleEligibility> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.HasIndex(x => new { x.TenantId, x.ExecutionRoleId, x.UserId }).IsUnique();
        entity.HasOne<ExecutionRole>().WithMany().HasForeignKey(x => x.ExecutionRoleId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ExecutionAssignmentConfig : IEntityTypeConfiguration<ExecutionAssignment>
{
    public void Configure(EntityTypeBuilder<ExecutionAssignment> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.HasIndex(x => new { x.TenantId, x.ProjectTimeId, x.ExecutionRoleId, x.UserId }).IsUnique();
        entity.HasOne(x => x.ProjectTime).WithMany().HasForeignKey(x => x.ProjectTimeId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ExecutionRole>().WithMany().HasForeignKey(x => x.ExecutionRoleId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Schedule>().WithMany().HasForeignKey(x => x.SourceScheduleId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ExecutionActivityConfig : IEntityTypeConfiguration<ExecutionActivity>
{
    public void Configure(EntityTypeBuilder<ExecutionActivity> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.CompletedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.CompletedDate).HasMaxLength(10).IsFixedLength().IsUnicode(false).IsRequired();
        entity.Property(x => x.Version).IsConcurrencyToken();
        // One completion per project time and role: the database stops a double count, not only the handler.
        entity.HasIndex(x => new { x.TenantId, x.ProjectTimeId, x.ExecutionRoleId }).IsUnique();
        entity.HasIndex(x => new { x.TenantId, x.CompletedDate });
        entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ProjectTime>().WithMany().HasForeignKey(x => x.ProjectTimeId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ExecutionRole>().WithMany().HasForeignKey(x => x.ExecutionRoleId).OnDelete(DeleteBehavior.NoAction);
        entity.HasMany(x => x.Performers).WithOne().HasForeignKey(x => x.ExecutionActivityId).OnDelete(DeleteBehavior.Cascade);
        entity.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.ExecutionActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ExecutionActivityPerformerConfig : IEntityTypeConfiguration<ExecutionActivityPerformer>
{
    public void Configure(EntityTypeBuilder<ExecutionActivityPerformer> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.HasIndex(x => new { x.ExecutionActivityId, x.UserId }).IsUnique();
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class ExecutionActivityEventConfig : IEntityTypeConfiguration<ExecutionActivityEvent>
{
    public void Configure(EntityTypeBuilder<ExecutionActivityEvent> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.OccurredAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
    }
}

public class ExecutionStatusMappingConfig : IEntityTypeConfiguration<ExecutionStatusMapping>
{
    public void Configure(EntityTypeBuilder<ExecutionStatusMapping> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.ProjectTypeIds).HasMaxLength(1000).IsUnicode(false);
        entity.HasIndex(x => new { x.TenantId, x.ProjectStatusId, x.ExecutionRoleId }).IsUnique();
        entity.HasOne<ProjectStatus>().WithMany().HasForeignKey(x => x.ProjectStatusId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ExecutionRole>().WithMany().HasForeignKey(x => x.ExecutionRoleId).OnDelete(DeleteBehavior.NoAction);
    }
}
