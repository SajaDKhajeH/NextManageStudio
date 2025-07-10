using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class PageSeed
{
    public static Page[] Get()
    {
        return
        [
            new Page { Id = ((short)Pages.Dashboard), Title = "داشبورد", Name = "Dashboard.aspx", Priority = 1, ShowOnMenu = true },
            new Page { Id = 2, Title = "مدیریت پرسنل", Name = "Personnel.aspx", Priority = 10, ShowOnMenu = true },
            new Page { Id = ((short)Pages.Family), Title = "مدیریت خانواده ها", Name = "Family.aspx", Priority = 20, ShowOnMenu = true },
            new Page { Id = ((short)Pages.ManageInvoice), Title = "مدیریت فاکتورها", Name = "ManageInvoice.aspx", Priority = 30, ShowOnMenu = true },
            new Page { Id = ((short)Pages.InvoiceStatus), Title = "وضعیت فاکتورها", Name = "RequestStatus.aspx", Priority = 40, ShowOnMenu = true },
            new Page { Id = 6, Title = "مدیریت پرداختی ها", Name = "FactorPaids.aspx", Priority = 50, ShowOnMenu = true },
            new Page { Id = 7, Title = "مدیریت کالاها", Name = "Products.aspx", Priority = 60, ShowOnMenu = true },
            new Page { Id = 8, Title = "هزینه ها", Name = "Cost.aspx", Priority = 70, ShowOnMenu = true },
            new Page { Id = 9, Title = "ارسال پیامک", Name = "SendSms.aspx", Priority = 80, ShowOnMenu = true },
            new Page { Id = 10, Title = "صف پیامک", Name = "QueueSMS.aspx", Priority = 90, ShowOnMenu = true },
            new Page { Id = 11, Title = "اطلاعات پایه", Name = "BasicData.aspx", Priority = 100, ShowOnMenu = true },
            new Page { Id = 12, Title = "گزارش ها", Name = "Reports.aspx", Priority = 110, ShowOnMenu = true },
            new Page { Id = ((short)Pages.AddEditInvoice), Title = "ثبت فاکتور", Name = "AddEditFactor.aspx", Priority = 120, ShowOnMenu = false },
            new Page { Id = 14, Title = "تنظیمات نوبت دهی آنلاین", Name = "OnlineAppointmentSettings.aspx", Priority = 130, ShowOnMenu = true },
            new Page { Id = 15, Title = "دسترسی ها", Name = "Permission.aspx", Priority = 140, ShowOnMenu = true },
            new Page { Id = ((short)Pages.AddEditProject), Title = "مدیریت پروژه", Name = "AddEditProject.aspx", Priority = 21, ShowOnMenu = true },
        ];
    }
}
