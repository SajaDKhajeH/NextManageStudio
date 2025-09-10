using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TransactionConfig : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.BesPrice)
            .HasColumnType("decimal(18,0)")
            .IsRequired();

        entity.Property(x => x.BedPrice)
            .HasColumnType("decimal(18,0)")
            .IsRequired();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.Property(c => c.MiladiDate)
            .HasColumnType("date")
            .IsRequired();

        entity.Property(x => x.TrackingCode)
            .HasMaxLength(59);

        entity.Property(x => x.Description)
            .HasMaxLength(4000);

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Transaction_Family_FamilyId")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
