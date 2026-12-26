using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TenantConfig : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> entity)
    {
        entity.Property(x => x.FullName)
        .HasMaxLength(110)
        .IsRequired();

        entity.Property(x => x.BusinessName)
            .HasMaxLength(110)
            .IsRequired();

        entity.Property(x => x.DomainName)
            .HasMaxLength(59)
            .IsRequired();

        // APP-004: one tenant per domain (the handler also compares canonical host forms under a lock).
        entity.HasIndex(x => x.DomainName)
            .IsUnique()
            .HasDatabaseName("UX_Tenant_DomainName");

        entity.Property(x => x.WebsiteUrl)
            .HasMaxLength(59)
            .IsRequired();

        entity.Property(x => x.BookingUrl)
            .HasMaxLength(59);

        entity.Property(x => x.Instagram)
            .HasMaxLength(59);

        entity.Property(x => x.BirthDate)
            .HasColumnType("date");

        entity.Property(x => x.ApiKey)
            .HasMaxLength(255)
            .IsRequired();

        // PERSIST-05: the API key identifies the tenant of public calls — it must be unique (and is looked up).
        entity.HasIndex(x => x.ApiKey)
            .IsUnique()
            .HasDatabaseName("UX_Tenant_ApiKey");

        entity.Property(x => x.Mobile)
            .HasMaxLength(20)
            .IsRequired();

        entity.Property(x => x.Tel)
            .HasMaxLength(32)
            .IsRequired(false);

        entity.Property(x => x.PostalCode)
            .HasMaxLength(32)
            .IsRequired(false);

        entity.Property(x => x.State)
            .HasMaxLength(32)
            .IsRequired(false);

        entity.Property(x => x.City)
            .HasMaxLength(32)
            .IsRequired(false);

        entity.Property(x => x.Address)
            .HasMaxLength(4000)
            .IsRequired(false);

        entity.Property(x => x.CreationTime)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("GETDATE()")
            .IsRequired();

        entity.Property(e => e.LastExportDate)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);


        entity.HasData(TenantSeed.Get());
    }
}
