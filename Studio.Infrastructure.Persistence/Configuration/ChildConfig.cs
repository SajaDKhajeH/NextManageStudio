using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ChildConfig : IEntityTypeConfiguration<Child>
{
    public void Configure(EntityTypeBuilder<Child> builder)
    {
        // تنظیم جدول و کلید اصلی
        builder.HasKey(c => c.Id);

        // تنظیم روابط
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
        .IsRequired(); // فیلد ضروری

        builder.Property(c => c.BirthDateMiladi); // این فیلد می‌تواند nullable باشد

        builder.Property(c => c.Gender)
        .IsRequired(); // فیلد ضروری
    }
}
