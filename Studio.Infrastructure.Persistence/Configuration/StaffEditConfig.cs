using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.StaffWork;

namespace Studio.Infrastructure.Persistence.Configuration;

public class StaffEditConfig : IEntityTypeConfiguration<StaffEdit>
{
    public void Configure(EntityTypeBuilder<StaffEdit> e)
    {
        e.ToTable("StaffEdit");
        e.Property(x => x.AtUtc).HasColumnType("datetime2(3)");
        e.Property(x => x.Subject).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint");
        e.Property(x => x.Title).HasMaxLength(StaffEdit.TitleMaxLength);
        e.HasMany(x => x.Fields).WithOne(x => x.StaffEdit).HasForeignKey(x => x.StaffEditId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.TenantId, x.AtUtc });
    }
}

public class StaffEditFieldConfig : IEntityTypeConfiguration<StaffEditField>
{
    public void Configure(EntityTypeBuilder<StaffEditField> e)
    {
        e.ToTable("StaffEditField");
        e.Property(x => x.Label).HasMaxLength(StaffEditField.LabelMaxLength).IsRequired();
        e.Property(x => x.FromText).HasMaxLength(StaffEditField.TextMaxLength);
        e.Property(x => x.ToText).HasMaxLength(StaffEditField.TextMaxLength);
        e.Property(x => x.FromAmount).HasColumnType("decimal(18,2)");
        e.Property(x => x.ToAmount).HasColumnType("decimal(18,2)");
    }
}
