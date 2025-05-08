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

        // تنظیم فیلد‌ها
        builder.Property(c => c.FirstName)
        .HasMaxLength(100)
        .IsRequired(); // فیلد ضروری و محدودیت طول

        builder.Property(c => c.BirthDate)
        .HasMaxLength(50)
        .IsRequired(); // فیلد ضروری

        builder.Property(c => c.BirthDateMiladi); // این فیلد می‌تواند nullable باشد

        builder.Property(c => c.HospitalId)
        .IsRequired(); // فیلد ضروری

        builder.Property(c => c.Gender)
        .IsRequired(); // فیلد ضروری
    }
}
