using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FamilyConfig : IEntityTypeConfiguration<Family>
{
    public void Configure(EntityTypeBuilder<Family> builder)
    {
        // تنظیم جدول و کلید اصلی
        builder.HasKey(f => f.Id);

        // تنظیم روابط

        builder
        .HasMany(f => f.Children)
        .WithOne()
        .HasForeignKey(c => c.FamilyId)
        .OnDelete(DeleteBehavior.Cascade); // حذف Cascade

        // تنظیم فیلد‌ها
        builder.Property(f => f.Title)
        .HasMaxLength(255)
        .IsRequired(); // فیلد ضروری و محدودیت طول

        builder.Property(f => f.MarriageDate)
        .HasMaxLength(10)
        .IsFixedLength()
        .IsUnicode(false)
        .IsRequired(false); 

        builder.Property(f => f.Tel)
        .HasMaxLength(20)
        .IsUnicode(false)
        .IsRequired(); // محدودیت طول و فیلد ضروری

        builder.Property(f => f.Desc)
        .HasMaxLength(500)
        .HasDefaultValue(string.Empty); // متن پیش‌فرض برای توضیحات
    }
}
