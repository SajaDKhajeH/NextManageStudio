using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ChildConfig : IEntityTypeConfiguration<Child>
{
    public void Configure(EntityTypeBuilder<Child> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(c => c.FirstName)
        .HasMaxLength(59)
        .IsRequired();

        entity.Property(c => c.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsRequired();

        entity.Property(c => c.BirthDateMiladi)
            .HasColumnType("datetime2(0)");

        entity.Property(c => c.Gender)
        .IsRequired();

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .HasConstraintName("FK_Child_Family_FamilyId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
