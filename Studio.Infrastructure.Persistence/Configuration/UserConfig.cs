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


        var id = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF");
        builder.HasData(
         new User
         {
             Id = id,
             FirstName = "مدیر",
             LastName = "سیستم",
             Active = true,
             UserName = "admin",
             Password = "1",
             Gender = Domain.Enums.Gender.Male,
             CreatedBy = 0,
             CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
         });
    }
}