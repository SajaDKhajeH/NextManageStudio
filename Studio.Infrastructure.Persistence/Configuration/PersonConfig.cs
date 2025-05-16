using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class PersonConfig : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> entity)
    {
        entity.SetBaseEntityConfig();
        entity.HasKey(p => p.Id);

        entity.Property(p => p.FirstName)
        .HasMaxLength(59) 
        .IsRequired();

        entity.Property(p => p.LastName)
        .HasMaxLength(59)
        .IsRequired();

        entity.Property(p => p.Gender)
        .IsRequired();

        entity.Property(p => p.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsFixedLength()
        .IsRequired(false);

        entity.Property(e => e.BirthDateMiladi)
        .HasColumnType("datetime2(0)");

        entity.Property(p => p.Mobile)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasDefaultValue(string.Empty);

    }
}
