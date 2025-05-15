using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ChildConfig : IEntityTypeConfiguration<Child>
{
    public void Configure(EntityTypeBuilder<Child> builder)
    {
        builder.HasKey(c => c.Id);

        builder
        .HasOne<Family>()
        .WithMany(f => f.Children)
        .HasForeignKey(c => c.FamilyId)
        .OnDelete(DeleteBehavior.Cascade); // حذف Cascade

        builder.Property(c => c.FirstName)
        .HasMaxLength(59)
        .IsRequired(); 

        builder.Property(c => c.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsFixedLength()
        .IsRequired(); 

        builder.Property(c => c.BirthDateMiladi); 

        builder.Property(c => c.Gender)
        .IsRequired();
    }
}
