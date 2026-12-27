using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SiteLeadConfig : IEntityTypeConfiguration<SiteLead>
{
    public void Configure(EntityTypeBuilder<SiteLead> entity)
    {
        entity.ToTable("SiteLead");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ReferenceCode).HasMaxLength(SiteLead.ReferenceCodeMaxLength);
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Family>().WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Track>().WithMany().HasForeignKey(x => x.TrackId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.LeadId }).IsUnique().HasDatabaseName("UX_SiteLead_Tenant_Lead");
    }
}
