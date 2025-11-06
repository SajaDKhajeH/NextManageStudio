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
            new Page { Id = 20, Title = "داشبورد مدیریت", Name = "AdminDashboard.aspx", Priority = 2, ShowOnMenu = true },
            new Page { Id = 2, Title = "مدیریت پرسنل", Name = "Personnel.aspx", Priority = 10, ShowOnMenu = true },
            new Page { Id = ((short)Pages.Family), Title = "مدیریت خانواده ها", Name = "Family.aspx", Priority = 20, ShowOnMenu = true },
            new Page { Id = ((short)Pages.ManageInvoice), Title = "مدیریت فاکتورها", Name = "ManageInvoice.aspx", Priority = 30, ShowOnMenu = true },
            new Page { Id = 6, Title = "مدیریت پرداختی ها", Name = "FactorPaids.aspx", Priority = 50, ShowOnMenu = true },
            new Page { Id = 7, Title = "مدیریت کالاها", Name = "Products.aspx", Priority = 60, ShowOnMenu = true },
            new Page { Id = 8, Title = "هزینه ها", Name = "Cost.aspx", Priority = 70, ShowOnMenu = true },
            new Page { Id = 9, Title = "ارسال پیامک", Name = "SendSms.aspx", Priority = 80, ShowOnMenu = true },
            new Page { Id = 10, Title = "صف پیامک", Name = "QueueSMS.aspx", Priority = 90, ShowOnMenu = true },
            new Page { Id = 18, Title = "پیام های ارسالی", Name = "SentSms.aspx", Priority = 95, ShowOnMenu = true },
            new Page { Id = 11, Title = "اطلاعات پایه", Name = "BasicData.aspx", Priority = 100, ShowOnMenu = true },
            new Page { Id = 12, Title = "گزارش ها", Name = "Reports.aspx", Priority = 110, ShowOnMenu = true },
            new Page { Id = ((short)Pages.ManageProject), Title = "مدیریت پروژه", Name = "ManageProject.aspx", Priority = 21, ShowOnMenu = true },
            new Page { Id = ((short)Pages.DesignerSteps), Title = "آماده سازی عکس", Name = "DesignerProcessPhoto.aspx", Priority = 25, ShowOnMenu = true },
            new Page { Id = ((short)Pages.EditorSteps), Title = "آماده سازی فیلم", Name = "EditorProcessVideo.aspx", Priority = 28, ShowOnMenu = true }
        ];
    }
}
