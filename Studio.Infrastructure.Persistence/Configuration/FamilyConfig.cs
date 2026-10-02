using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;
using System.Reflection.Emit;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FamilyConfig : IEntityTypeConfiguration<Family>
{
    public void Configure(EntityTypeBuilder<Family> entity)
    {
        entity.SetBaseEntityConfig();

        entity.HasKey(f => f.Id);

        entity
        .HasMany(f => f.Children)
        .WithOne()
        .HasForeignKey(c => c.FamilyId)
        .OnDelete(DeleteBehavior.Cascade); 

        entity.Property(f => f.Title)
        .HasMaxLength(255)
        .IsRequired(); 

        entity.Property(f => f.MarriageDate)
        .HasMaxLength(10)
        .IsUnicode(false)
        .IsRequired(false); 

        entity.Property(f => f.Tel)
        .HasMaxLength(20)
        .IsUnicode(false)
        .IsRequired(false);

        entity.Property(f => f.Address)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(f => f.Description)
        .HasMaxLength(500)
        .HasDefaultValue(string.Empty);

        entity.Property(e => e.MarriageDateMiladi)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        entity.Property(f => f.RequireSettlementForMediaApproval)
            .IsRequired(true)
            .HasDefaultValue(true);
    }
}
