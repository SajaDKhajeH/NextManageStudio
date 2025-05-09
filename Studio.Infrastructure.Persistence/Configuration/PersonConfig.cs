using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class PersonConfig : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        // تنظیم کلید اصلی
        builder.HasKey(p => p.Id);

        // تنظیم فیلد‌ها با محدودیت‌ها و خصوصیات داده‌ها
        builder.Property(p => p.FirstName)
        .HasMaxLength(59) // طول حداکثر 100 کاراکتر
        .IsRequired(); // مطمئن شوید که مقدار وارد شده است

        builder.Property(p => p.LastName)
        .HasMaxLength(59)
        .IsRequired(); // فیلد ضروری است

        builder.Property(p => p.Gender)
        .IsRequired(); // فیلد ضروری است

        builder.Property(p => p.BirthDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsFixedLength()
        .IsRequired(false); // فیلد ضروری است

        builder.Property(p => p.Mobile)
        .HasMaxLength(20)
        .IsUnicode(false)
        .HasDefaultValue(string.Empty); // مقدار پیش‌فرض ""

    }
}
