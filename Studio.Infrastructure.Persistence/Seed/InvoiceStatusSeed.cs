using Studio.Domain.Entities.Invoices;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class InvoiceStatusSeed
{
    public static InvoiceStatus[] Get()
    {
        var creationTime = DateTime.Parse("2024-12-02T22:16:01.913");
        var createdBy = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF");
        var tenantId = 1;
        return
        [
            new InvoiceStatus
            {
                //Incomplete
                Id = 1,
                Title = "پیش فاکتور",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 1,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId

            },
            new InvoiceStatus
            {
                //WaitForAcceptCustomer
                Id = 2,
                Title = "در انتظار تایید مشتری",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما منتظر تایید شما برای ارسال به چاپخانه هست",
                Priority = 2,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //WaitForPay
                Id = 3,
                Title = "در انتظار انتخاب توسط مشتری",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 3,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyToDesign
                Id = 4,
                Title = "آماده برای طراحی",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 4,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //Designing
                Id = 5,
                Title = "در دست طراحی", 
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما در دست طراحی قرار گرفته است",
                Priority = 5,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyForPrint
                Id = 6,
                Title = "آماده برای چاپ", 
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده چاپ هست",
                Priority = 6,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //SendToPrintingHouse
                Id = 7,
                Title = "ارسال به چاپخانه",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما به چاپخانه ارسال شد",
                Priority = 7,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //ReadyToDeliver
                Id = 8,
                Title = "آماده تحویل",
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "سلام {{عنوان خانواده}} عزیز سفارش شما آماده تحویل هست",
                Priority = 8,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            },
            new InvoiceStatus
            {
                //DeliveredToCustomer
                Id = 9,
                Title = "تحویل به مشتری", 
                Active = true,
                IsEditable = true,
                IsRemovable = false,
                NotificationTemplate = "",
                Priority = 9,
                CreationTime = creationTime,
                CreatedById = createdBy,
                SendToFather = false,
                SendToMother = false,
                TenantId = tenantId
            }
        ];
    }
}
