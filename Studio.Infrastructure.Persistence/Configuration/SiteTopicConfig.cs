using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SiteTopicConfig : IEntityTypeConfiguration<SiteTopic>
{
    public void Configure(EntityTypeBuilder<SiteTopic> entity)
    {
        entity.ToTable("SiteTopic");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Description).HasMaxLength(SiteTopic.DescriptionMaxLength);
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne(x => x.Pattern).WithMany().HasForeignKey(x => x.PatternId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.ItemId }).IsUnique().HasDatabaseName("UX_SiteTopic_Tenant_Item");
    }
}

public class SiteMediaConfig : IEntityTypeConfiguration<SiteMedia>
{
    public void Configure(EntityTypeBuilder<SiteMedia> entity)
    {
        entity.ToTable("SiteMedia");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Purpose).HasConversion<byte>();
        entity.Property(x => x.ContentType).HasMaxLength(30).IsUnicode(false).IsRequired();
        entity.Property(x => x.Content).IsRequired();
        entity.Property(x => x.CreatedUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.SiteTopicId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => x.PublicId).IsUnique().HasDatabaseName("UX_SiteMedia_PublicId");
        entity.HasIndex(x => new { x.TenantId, x.SiteTopicId });
        // One logo per studio.
        entity.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_SiteMedia_Logo").HasFilter("[Purpose] = 1");
    }
}
