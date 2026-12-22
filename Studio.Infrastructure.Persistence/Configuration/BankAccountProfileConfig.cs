using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class BankAccountProfileConfig : IEntityTypeConfiguration<BankAccountProfile>
{
    public void Configure(EntityTypeBuilder<BankAccountProfile> entity)
    {
        entity.ToTable("BankAccountProfile");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.OwnerName).HasMaxLength(BankAccountProfile.OwnerMaxLength).IsRequired();
        entity.Property(x => x.CardNumber).HasMaxLength(16).IsUnicode(false);
        entity.Property(x => x.Sheba).HasMaxLength(26).IsUnicode(false);
        entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => x.ItemId).IsUnique().HasDatabaseName("UX_BankAccountProfile_Item");
    }
}

public class BankAccountChangeConfig : IEntityTypeConfiguration<BankAccountChange>
{
    public void Configure(EntityTypeBuilder<BankAccountChange> entity)
    {
        entity.ToTable("BankAccountChange");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ChangedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.ImpersonatedBy).HasMaxLength(100);
        entity.Property(x => x.OldOwnerName).HasMaxLength(BankAccountProfile.OwnerMaxLength);
        entity.Property(x => x.NewOwnerName).HasMaxLength(BankAccountProfile.OwnerMaxLength).IsRequired();
        entity.Property(x => x.OldCardNumber).HasMaxLength(16).IsUnicode(false);
        entity.Property(x => x.NewCardNumber).HasMaxLength(16).IsUnicode(false);
        entity.Property(x => x.OldSheba).HasMaxLength(26).IsUnicode(false);
        entity.Property(x => x.NewSheba).HasMaxLength(26).IsUnicode(false);
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex(x => new { x.TenantId, x.ItemId, x.ChangedAtUtc });
    }
}
