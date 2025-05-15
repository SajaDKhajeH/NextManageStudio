using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Configuration.Invoices;

public class InvoiceStatusConfig : IEntityTypeConfiguration<InvoiceStatus>
{
    public void Configure(EntityTypeBuilder<InvoiceStatus> builder)
    {
        builder.HasKey(ic => ic.Id);

        builder.Property(ic => ic.Name)
        .HasMaxLength(110)
        .IsRequired();

        builder.Property(ic => ic.NotificationTemplate)
            .HasMaxLength(4000)
            .IsRequired();


        builder.Property(ic => ic.CreatedBy)
        .IsRequired();

        builder.Property(ic => ic.CreationTime)
        .IsRequired();

        var creationTime = DateTime.Parse("2024-12-02T22:16:01.913");
        var createdBy = Guid.Empty;
        var tenantId = 1;
        builder.HasData
        (
            new InvoiceStatus
            {
                //Incomplete
                Id = 1,
                Name = "پیش فاکتور",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 1,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId

            },
            new InvoiceStatus
            {
                //WaitForAcceptCustomer
                Id = 2,
                Name = "در انتظار تایید مشتری",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما منتظر تایید شما برای ارسال به چاپخانه هست",
                Priority = 2,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //WaitForPay
                Id = 3,
                Name = "در انتظار انتخاب توسط مشتری",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 3,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyToDesign
                Id = 4,
                Name = "آماده برای طراحی",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 4,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //Designing
                Id = 5,
                Name = "در دست طراحی",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما در دست طراحی قرار گرفته است",
                Priority = 5,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyForPrint
                Id = 6,
                Name = "آماده برای چاپ",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده چاپ هست",
                Priority = 6,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //SendToPrintingHouse
                Id = 7,
                Name = "ارسال به چاپخانه",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما به چاپخانه ارسال شد",
                Priority = 7,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyToDeliver
                Id = 8,
                Name = "آماده تحویل",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده تحویل هست",
                Priority = 8,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //DeliveredToCustomer
                Id = 9,
                Name = "تحویل به مشتری",
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 9,
                CreationTime = creationTime,
                CreatedBy = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            }
        );
    }
}
