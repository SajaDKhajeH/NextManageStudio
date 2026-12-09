using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Extensions;

namespace Studio.Infrastructure.Persistence.Configuration;

/// <summary>Finance V3 (see <see cref="PaymentAllocation"/>).</summary>
public class PaymentAllocationConfig : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> entity)
    {
        entity.SetBaseEntityConfig();

        entity.Property(x => x.Amount).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.Kind).HasConversion<byte>().HasColumnType("tinyint").IsRequired();

        entity.HasOne(x => x.Payment)
            .WithMany(x => x.Allocations)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.RefundTransaction)
            .WithMany()
            .HasForeignKey(x => x.RefundTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        // An allocation pays exactly one invoice or one refund, with a positive amount.
        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PaymentAllocation_Target",
                "([InvoiceId] IS NOT NULL AND [RefundTransactionId] IS NULL) OR ([InvoiceId] IS NULL AND [RefundTransactionId] IS NOT NULL)");
            t.HasCheckConstraint("CK_PaymentAllocation_Amount", "[Amount] > 0");
        });

        // Sums per payment (remainder) and per invoice (paid), answered from the index.
        entity.HasIndex(x => new { x.TenantId, x.PaymentId })
            .IncludeProperties(x => new { x.Deleted, x.Amount, x.InvoiceId, x.RefundTransactionId })
            .HasDatabaseName("IX_PaymentAllocation_Tenant_Payment");
        entity.HasIndex(x => new { x.TenantId, x.InvoiceId })
            .IncludeProperties(x => new { x.Deleted, x.Amount, x.PaymentId })
            .HasFilter("[InvoiceId] IS NOT NULL")
            .HasDatabaseName("IX_PaymentAllocation_Tenant_Invoice");
        entity.HasIndex(x => x.RefundTransactionId)
            .HasFilter("[RefundTransactionId] IS NOT NULL")
            .HasDatabaseName("IX_PaymentAllocation_RefundTransactionId");
    }
}

/// <summary>Finance V3 audit log (append-only).</summary>
public class FinancialAuditLogConfig : IEntityTypeConfiguration<FinancialAuditLog>
{
    public void Configure(EntityTypeBuilder<FinancialAuditLog> entity)
    {
        entity.SetCreatableEntityConfig();
        entity.Property(x => x.TenantId).HasColumnType("int").IsRequired();
        entity.Property(x => x.Action).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(18,0)").IsRequired();
        entity.Property(x => x.Reason).HasMaxLength(500);
        entity.Property(x => x.DetailsJson).HasColumnType("nvarchar(max)");
        entity.HasIndex(x => new { x.TenantId, x.FamilyId }).HasDatabaseName("IX_FinancialAuditLog_Tenant_Family");
    }
}
