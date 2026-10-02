using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class CustomerFileReactionConfig : IEntityTypeConfiguration<CustomerFileReaction>
{
    public void Configure(EntityTypeBuilder<CustomerFileReaction> entity)
    {
        entity.SetBaseEntityConfig();
        entity.HasKey(e => e.Id);

        entity.Property(e => e.ProjectId)
            .IsRequired();

        //entity.Property(e => e.ProjectFileId)
        //    .IsRequired();

        entity.Property(e => e.CustomerId)
            .IsRequired();

        entity.Property(e => e.IsApproved)
            .IsRequired();

        entity.Property(e => e.RejectionReason)
            .HasMaxLength(500)
            .IsRequired(false);

        entity.Property(e => e.OverallNote)
            .HasMaxLength(1000)
            .IsRequired(false);

        entity.Property(e => e.ReactionTime)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        // Relationships
        entity.HasOne(e => e.Project)
            .WithMany()
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        //entity.HasOne(e => e.ProjectFile)
        //    .WithMany()
        //    .HasForeignKey(e => e.ProjectFileId)
        //    .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(e => e.Customer)
            .WithMany()
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes for faster lookups
        entity.HasIndex(e => e.ProjectId);
        entity.HasIndex(e => e.CustomerId);
        entity.HasIndex(e => new { e.ProjectId, e.CustomerId });
    }
}
