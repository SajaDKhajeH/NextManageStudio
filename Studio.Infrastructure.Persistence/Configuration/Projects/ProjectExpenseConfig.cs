using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Projects;

public class ProjectExpenseConfig : IEntityTypeConfiguration<ProjectExpense>
{
    public void Configure(EntityTypeBuilder<ProjectExpense> entity)
    {
        entity.SetCreatableEntityConfig();

        entity.Property(x => x.Title)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.Price)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        entity.Property(x => x.ProjectExpenseType)
            .HasColumnType("tinyint")
            .IsRequired();

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_ProjectExpense_Project_ProjectId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}