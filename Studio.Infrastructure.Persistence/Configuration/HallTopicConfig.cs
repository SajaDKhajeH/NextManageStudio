using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class HallTopicConfig : IEntityTypeConfiguration<HallTopic>
{
    public void Configure(EntityTypeBuilder<HallTopic> entity)
    {
        entity.ToTable("HallTopic");
        entity.HasKey(x => x.Id);
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Item>().WithMany().HasForeignKey(x => x.HallId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(x => x.SiteTopic).WithMany().HasForeignKey(x => x.SiteTopicId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(x => x.PatternOverride).WithMany().HasForeignKey(x => x.PatternOverrideId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.HallId, x.SiteTopicId }).IsUnique().HasDatabaseName("UX_HallTopic_Tenant_Hall_Topic");
        entity.HasIndex(x => x.SiteTopicId);
    }
}
