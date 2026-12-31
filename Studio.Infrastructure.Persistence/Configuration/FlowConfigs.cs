using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Flows;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FlowConfig : IEntityTypeConfiguration<Flow>
{
    public void Configure(EntityTypeBuilder<Flow> e)
    {
        e.SetBaseEntityConfig();
        e.ToTable("Flow");
        e.Property(x => x.Title).HasMaxLength(Flow.TitleMaxLength).IsRequired();
        e.Property(x => x.Trigger).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.MinDeposit).HasColumnType("decimal(18,2)");
        e.HasMany(x => x.Actions).WithOne(x => x.Flow).HasForeignKey(x => x.FlowId).OnDelete(DeleteBehavior.Cascade);
        // Asked by the interceptor on saves of projects, appointments and payments.
        e.HasIndex(x => new { x.TenantId, x.Enabled }).HasFilter("[Deleted] = 0");
    }
}

public class FlowActionConfig : IEntityTypeConfiguration<FlowAction>
{
    public void Configure(EntityTypeBuilder<FlowAction> e)
    {
        e.ToTable("FlowAction");
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Text).HasMaxLength(FlowAction.TextMaxLength);
        e.HasIndex(x => new { x.FlowId, x.Kind }).IsUnique();
    }
}

public class FlowEventConfig : IEntityTypeConfiguration<FlowEvent>
{
    public void Configure(EntityTypeBuilder<FlowEvent> e)
    {
        e.ToTable("FlowEvent");
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Work).HasConversion<byte?>().HasColumnType("tinyint");
        e.Property(x => x.AtUtc).HasColumnType("datetime2(3)");
        e.Property(x => x.NextAttemptAtUtc).HasColumnType("datetime2(0)");
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        e.HasOne(x => x.Schedule).WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.NoAction);
        e.HasIndex(x => new { x.TenantId, x.Id });
    }
}

public class FlowRunConfig : IEntityTypeConfiguration<FlowRun>
{
    public void Configure(EntityTypeBuilder<FlowRun> e)
    {
        e.ToTable("FlowRun");
        e.Property(x => x.FlowTitle).HasMaxLength(Flow.TitleMaxLength).IsRequired();
        e.Property(x => x.Reason).HasMaxLength(FlowRun.ReasonMaxLength).IsRequired();
        e.Property(x => x.Trigger).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.State).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Work).HasConversion<byte?>().HasColumnType("tinyint");
        e.Property(x => x.AtUtc).HasColumnType("datetime2(0)");
        e.Property(x => x.UndoneAtUtc).HasColumnType("datetime2(0)");
        e.OwnsMany(x => x.Results, r => r.ToJson());
        e.HasIndex(x => new { x.TenantId, x.ProjectId });
        e.HasIndex(x => new { x.TenantId, x.ScheduleId });
        e.HasIndex(x => new { x.TenantId, x.FlowId, x.AtUtc });
    }
}
