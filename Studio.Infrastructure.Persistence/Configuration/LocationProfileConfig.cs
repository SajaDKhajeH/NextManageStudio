using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class LocationProfileConfig : IEntityTypeConfiguration<LocationProfile>
{
    public void Configure(EntityTypeBuilder<LocationProfile> entity)
    {
        entity.ToTable("LocationProfile");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.City).HasMaxLength(LocationProfile.CityMaxLength).IsRequired();
        entity.Property(x => x.Address).HasMaxLength(LocationProfile.AddressMaxLength).IsRequired();
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => x.ItemId).IsUnique().HasDatabaseName("UX_LocationProfile_Item");
    }
}
