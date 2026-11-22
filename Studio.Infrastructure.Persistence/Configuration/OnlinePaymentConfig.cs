using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class OnlinePaymentConfig : IEntityTypeConfiguration<OnlinePayment>
{
    public void Configure(EntityTypeBuilder<OnlinePayment> entity)
    {
        entity.SetCreatableEntityConfig();

        // SEC-D03: tenant-owned (backfilled from the family by migration OnlinePaymentTenant).
        entity.Property(x => x.TenantId)
            .HasColumnType("int")
            .IsRequired();

        entity.Property(x => x.Guid)
             .IsRequired();

        entity.HasIndex(x => x.Guid)
            .IsUnique();

        entity.Property(x => x.Price)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        entity.Property(x => x.IsToman)
            .IsRequired();

        entity.Property(x => x.ClientJsonInfo)
            .HasMaxLength(4000)
            .IsRequired();

        entity.Property(x => x.Description)
            .HasMaxLength(4000);

        entity.Property(x => x.Authority)
            .HasMaxLength(1000);

        entity.Property(x => x.Message)
            .HasMaxLength(4000);

        entity.Property(x => x.VerifiedMessage)
            .HasMaxLength(4000);

        entity.Property(x => x.ResponseContent)
             .HasMaxLength(4000);

        entity.Property(x => x.PriceUnit)
            .HasColumnType("char(3)")
            .IsRequired(false);

        entity.Property(x => x.ClientPlatform)
            .IsRequired();

        entity.HasOne(x => x.Family)
            .WithMany()
            .HasForeignKey(x => x.FamilyId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasOne(x => x.ShortUrl)
            .WithMany()
            .HasForeignKey(x => x.ShortUrlId)
            .OnDelete(DeleteBehavior.NoAction);

    }
}