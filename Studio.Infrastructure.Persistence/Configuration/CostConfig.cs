using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class CostConfig : IEntityTypeConfiguration<Cost>
{
    public void Configure(EntityTypeBuilder<Cost> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.ExpenseTypeId)
            .IsRequired();

        entity.Property(x => x.Price)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.TrackingCode)
            .HasMaxLength(59);

        entity.Property(x => x.PayFromId)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000);

        entity.HasOne(x => x.ExpenseType)
            .WithMany()
            .HasForeignKey(x => x.ExpenseTypeId)
            .HasConstraintName("FK_Cost_Item_ExpenseTypeId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.PayType)
            .WithMany()
            .HasForeignKey(x => x.PayTypeId)
            .HasConstraintName("FK_Cost_Item_PayTypeId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedById)
            .HasConstraintName("FK_Cost_Person_CreatedById")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.PayFrom)
            .WithMany()
            .HasForeignKey(x => x.PayFromId)
            .HasConstraintName("FK_Cost_Person_PayFromId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.PayTo)
            .WithMany()
            .HasForeignKey(x => x.PayToId)
            .HasConstraintName("FK_Cost_Person_PayToId")
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .HasConstraintName("FK_Cost_Project_ProjectId")
            .OnDelete(DeleteBehavior.NoAction);

    }
}