using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceTemplateConfig : IEntityTypeConfiguration<InvoiceTemplate>
{
    public void Configure(EntityTypeBuilder<InvoiceTemplate> entity)
    {
        entity.SetBaseEntityConfig();
        entity.ToTable("InvoiceTemplates");
        entity.Property(x => x.ImageData).IsRequired();
        entity.Property(x => x.ContentType).HasMaxLength(20).IsRequired();
        entity.Property(x => x.PaperSize).HasMaxLength(2).IsRequired();
        entity.Property(x => x.Orientation).HasMaxLength(10).IsRequired();
        entity.Property(x => x.LayoutJson).IsRequired();
        entity.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_InvoiceTemplates_Tenant");
    }
}
