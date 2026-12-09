using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class TransactionConfig : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.BesPrice)
            .HasColumnType("decimal(18,0)")
            .IsRequired();

        entity.Property(x => x.BedPrice)
            .HasColumnType("decimal(18,0)")
            .IsRequired();

        entity.Property(x => x.Date)
            .HasMaxLength(10)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();

        entity.Property(c => c.MiladiDate)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        entity.Property(x => x.TrackingCode)
            .HasMaxLength(59);

        entity.Property(x => x.Description)
            .HasMaxLength(4000);


        entity.Property(x => x.PriceUnit)
            .HasColumnType("char(3)")
            .IsRequired(false);

        // APP-301: an online payment is credited to the ledger at most once — enforced by the database, including
        // soft-deleted rows (a deleted credit is never silently re-created).
        entity.HasOne<OnlinePayment>()
            .WithMany()
            .HasForeignKey(x => x.OnlinePaymentId)
            .HasConstraintName("FK_Transaction_OnlinePayment_OnlinePaymentId")
            .OnDelete(DeleteBehavior.Restrict);

        // Family balances (SUM of debit - credit) of one tenant, answered from the index alone.
        entity.HasIndex(x => new { x.TenantId, x.FamilyId })
            .IncludeProperties(x => new { x.Deleted, x.BedPrice, x.BesPrice });

        entity.HasIndex(x => x.OnlinePaymentId)
            .IsUnique()
            .HasFilter("[OnlinePaymentId] IS NOT NULL")
            .HasDatabaseName("UX_Transaction_OnlinePaymentId");

        // Finance V3: void instead of delete. A row is cancelled by at most one counter-entry (database-enforced, so a
        // retried void can never cancel twice).
        entity.Property(x => x.RemainderToCredit).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        entity.Property(x => x.IsVoided).HasColumnType("bit").HasDefaultValue(false).IsRequired();
        entity.Property(x => x.VoidReason).HasMaxLength(500);
        entity.Property(x => x.VoidedTime).HasColumnType("datetime2(0)");
        entity.HasOne(x => x.VoidOf)
            .WithMany()
            .HasForeignKey(x => x.VoidOfTransactionId)
            .HasConstraintName("FK_Transaction_Transaction_VoidOfTransactionId")
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => x.VoidOfTransactionId)
            .IsUnique()
            .HasFilter("[VoidOfTransactionId] IS NOT NULL")
            .HasDatabaseName("UX_Transaction_VoidOfTransactionId");

    }
}
