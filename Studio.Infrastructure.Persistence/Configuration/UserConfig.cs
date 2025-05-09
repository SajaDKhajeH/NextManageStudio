using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.FirstName)
            .HasMaxLength(59)
            .IsRequired();

        builder.Property(u => u.LastName)
            .HasMaxLength(59)
            .IsRequired();

        builder.Property(u => u.UserName)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(u => u.Password)
            .HasMaxLength(50)
            .IsRequired();


        builder.HasData(
         new User
         {
             Id = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF"),
             FirstName = "مدیر",
             LastName = "سیستم",
             Active = true,
             UserName = "admin",
             Password = "1",
             Gender = Domain.Enums.Gender.Male,
             CreatedBy = Guid.Empty,
             TenantId = 1,
             CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
         });

        builder.HasData(
         new User
         {
             Id = new Guid("98377E94-9A06-4592-8B76-45B4536839C8"),
             FirstName = "منشی",
             LastName = "سیس دار",
             Active = true,
             UserName = "m",
             Password = "1",
             Gender = Domain.Enums.Gender.Female,
             CreatedBy = Guid.Empty,
             TenantId = 1,
             CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
         });
    }
}