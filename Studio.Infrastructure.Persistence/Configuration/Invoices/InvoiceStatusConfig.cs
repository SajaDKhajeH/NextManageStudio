using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceStatusConfig : IEntityTypeConfiguration<InvoiceStatus>
{
    public void Configure(EntityTypeBuilder<InvoiceStatus> entity)
    {
        entity.SetBaseEntityConfig();

        entity.HasKey(ic => ic.Id);

        entity.Property(ic => ic.Title)
        .HasMaxLength(110)
        .IsRequired();

 
        entity.Property(ic => ic.NotificationTemplate)
            .HasMaxLength(4000)
            .IsRequired();


        entity.Property(ic => ic.CreatedById)
        .IsRequired();

        entity.Property(ic => ic.CreationTime)
        .IsRequired();


        entity.HasData(InvoiceStatusSeed.Get());
    }
}
