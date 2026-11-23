using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Cheques;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

public class ChequeConfig : IEntityTypeConfiguration<Cheque>
{
    public void Configure(EntityTypeBuilder<Cheque> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Amount).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.CheckNumber).HasMaxLength(30).IsRequired();
        entity.Property(x => x.BankName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.BranchName).HasMaxLength(100);
        entity.Property(x => x.OwnerName).HasMaxLength(200).IsRequired();
        entity.Property(x => x.DueDate).HasMaxLength(10).IsFixedLength().IsUnicode(false).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(1000);
        entity.Property(x => x.ReceivedDate).HasMaxLength(10).IsFixedLength().IsUnicode(false).IsRequired();
        entity.Property(x => x.ReceivedTime).HasMaxLength(5).IsFixedLength().IsUnicode(false).IsRequired();
        entity.Property(x => x.TrackingCode).HasMaxLength(59);
        entity.Property(x => x.PaymentPurpose).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Version).IsRequired().HasDefaultValue(1);
        entity.Property(x => x.IdempotencyKey).HasMaxLength(64).IsUnicode(false);
        entity.Property(x => x.ClearedDate).HasMaxLength(10).IsFixedLength().IsUnicode(false);

        entity.HasOne(x => x.Family).WithMany().HasForeignKey(x => x.FamilyId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Schedule).WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.PayType).WithMany().HasForeignKey(x => x.PayTypeId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.CashBank).WithMany().HasForeignKey(x => x.CashBankId).OnDelete(DeleteBehavior.Restrict);

        // A payment (and a reversal) backs at most one cheque — enforced by the database, so a retry cannot book twice.
        entity.HasOne(x => x.PaymentTransaction).WithMany().HasForeignKey(x => x.PaymentTransactionId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => x.PaymentTransactionId)
            .IsUnique()
            .HasFilter("[PaymentTransactionId] IS NOT NULL")
            .HasDatabaseName("UX_Cheque_PaymentTransactionId");
        entity.HasOne(x => x.ReversalTransaction).WithMany().HasForeignKey(x => x.ReversalTransactionId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => x.ReversalTransactionId)
            .IsUnique()
            .HasFilter("[ReversalTransactionId] IS NOT NULL")
            .HasDatabaseName("UX_Cheque_ReversalTransactionId");

        // Listing: tenant + due date / status; idempotent resubmits: tenant + key.
        entity.HasIndex(x => new { x.TenantId, x.Status, x.DueDate }).HasDatabaseName("IX_Cheque_Tenant_Status_DueDate");
        entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
            .HasFilter("[IdempotencyKey] IS NOT NULL")
            .HasDatabaseName("IX_Cheque_Tenant_IdempotencyKey");
        entity.HasIndex(x => x.FamilyId);

        entity.HasMany(x => x.History).WithOne(x => x.Cheque).HasForeignKey(x => x.ChequeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ChequeHistoryConfig : IEntityTypeConfiguration<ChequeHistory>
{
    public void Configure(EntityTypeBuilder<ChequeHistory> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.Action).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Note).HasMaxLength(1000);
        entity.Property(x => x.ChangesJson).HasColumnType("nvarchar(max)");
        entity.HasIndex(x => x.ChequeId);
    }
}
