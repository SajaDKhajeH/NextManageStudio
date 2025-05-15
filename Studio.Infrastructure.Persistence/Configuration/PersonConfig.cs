using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class PersonConfig : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.FirstName)
        .HasMaxLength(59) 
        .IsRequired();

        builder.Property(p => p.LastName)
        .HasMaxLength(59)
        .IsRequired();

        builder.Property(p => p.Gender)
        .IsRequired();

        builder.Property(p => p.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsFixedLength()
        .IsRequired(false);

        builder.Property(p => p.Mobile)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasDefaultValue(string.Empty);

    }
}
