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
        entity.HasKey(c => c.Id);

        entity.HasOne<Family>()
        .WithMany(f => f.Children)
        .HasForeignKey(c => c.FamilyId)
        .OnDelete(DeleteBehavior.Cascade);

        entity.Property(c => c.FirstName)
        .HasMaxLength(59)
        .IsRequired();

        entity.Property(c => c.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsFixedLength()
        .IsRequired();

        entity.Property(c => c.BirthDateMiladi)
            .HasColumnType("datetime2(0)");

        entity.Property(c => c.Gender)
        .IsRequired();
    }
}
