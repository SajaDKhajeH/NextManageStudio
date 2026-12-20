using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Configuration;

public class SiteProfileConfig : IEntityTypeConfiguration<SiteProfile>
{
    public void Configure(EntityTypeBuilder<SiteProfile> entity)
    {
        entity.ToTable("SiteProfile");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.PaymentMode).HasConversion<byte>().HasDefaultValue(SitePaymentMode.NoPayment);
        entity.Property(x => x.DepositAmount).HasColumnType("decimal(18,0)").HasDefaultValue(0m);
        entity.Property(x => x.HoldMinutes).HasDefaultValue(SiteProfile.DefaultHoldMinutes);
        entity.Property(x => x.MinLeadMinutes).HasDefaultValue(SiteProfile.DefaultMinLeadMinutes);
        entity.Property(x => x.OtpDailySmsCap).HasDefaultValue(SiteProfile.DefaultOtpDailySmsCap);
        entity.Property(x => x.SmsReceiptReceivedText).HasMaxLength(500);
        entity.Property(x => x.SmsBookedText).HasMaxLength(500);
        entity.Property(x => x.SmsNewRequestText).HasMaxLength(500);
        entity.Property(x => x.SmsRejectedText).HasMaxLength(500);
        entity.Property(x => x.StaffSmsNumbers).HasMaxLength(300);
        entity.Property(x => x.CreatedAtUtc).HasColumnType("datetime2(0)");
        entity.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2(0)");
        entity.HasOne(x => x.WebsiteBookingMethod).WithMany().HasForeignKey(x => x.WebsiteBookingMethodId).OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("UX_SiteProfile_TenantId");
    }
}
