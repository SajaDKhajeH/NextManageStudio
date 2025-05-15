using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FamilyConfig : IEntityTypeConfiguration<Family>
{
    public void Configure(EntityTypeBuilder<Family> builder)
    {
        builder.HasKey(f => f.Id);

        builder
        .HasMany(f => f.Children)
        .WithOne()
        .HasForeignKey(c => c.FamilyId)
        .OnDelete(DeleteBehavior.Cascade); 

        builder.Property(f => f.Title)
        .HasMaxLength(255)
        .IsRequired(); 

        builder.Property(f => f.MarriageDate)
        .HasMaxLength(10)
        .IsFixedLength()
        .IsUnicode(false)
        .IsRequired(false); 

        builder.Property(f => f.Tel)
        .HasMaxLength(20)
        .IsUnicode(false)
        .IsRequired(); 

        builder.Property(f => f.Desc)
        .HasMaxLength(500)
        .HasDefaultValue(string.Empty);
    }
}
