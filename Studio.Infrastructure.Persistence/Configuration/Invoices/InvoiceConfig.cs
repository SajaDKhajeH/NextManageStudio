using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> entity)
    {
        entity.SetBaseEntityConfig();

        entity.HasKey(i => i.Id);

        entity
        .HasOne(i => i.Family)
        .WithMany()
        .HasForeignKey(i => i.FamilyId)
        .OnDelete(DeleteBehavior.Cascade);

        entity
        .HasMany(i => i.InvoiceDetails)
        .WithOne(d => d.Invoice)
        .HasForeignKey(d => d.InvoiceId)
        .OnDelete(DeleteBehavior.Cascade);

        entity.Property(i => i.Date)
        .HasMaxLength(10)
        .IsFixedLength()
        .IsUnicode(false)
        .IsRequired();

        entity.Property(i => i.DateMiladi)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(i => i.SumPrice)
        .IsRequired();

        entity.Property(i => i.Description)
        .HasMaxLength(4000)
        .IsRequired(false);

        entity.Property(i => i.IsArchive)
        .HasDefaultValue(false);
    }
}
